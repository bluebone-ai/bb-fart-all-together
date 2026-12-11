using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using UnityEngine;

namespace FartTogether.Net
{
    // Local-network multiplayer (replaces the original Unity Relay/Lobby session, which needs a cloud
    // project). The host listens on TCP 47777 and simulates the race; clients send their inputs and draw
    // the host's state. Hosts announce rooms by UDP broadcast on 47778 so Quick Match can find them.
    // Room codes encode the host's last two IPv4 octets; a full IP address also works as a code.
    public sealed class LanSession : MonoBehaviour
    {
        public const int TcpPort = 47777, UdpPort = 47778, MaxSeats = 4;
        public const string Beacon = "FARTLAN1";

        public enum Role { None, Host, Client }

        public sealed class Seat
        {
            public bool used, robot;
            public string name = "";
            public int avatar;
            public Color color = Color.white;
            public int clientId = -1;
        }

        public static LanSession Instance { get; private set; }
        public static bool Active => Instance && Instance.role != Role.None;

        public Role role { get; private set; }
        public bool IsHost => role == Role.Host;
        public int SeatCount { get; private set; } = 2;
        public int LocalSeat { get; private set; }
        public bool IsPublic { get; private set; }
        public string RoomCode { get; private set; } = "";
        public bool InGame { get; set; }
        public readonly Seat[] Seats = Enumerable.Range(0, MaxSeats).Select(_ => new Seat()).ToArray();

        // Gameplay hooks: (fromClientSeat, fields) on the host for inputs; fields on clients for state/events.
        public event Action RosterChanged;
        public event Action<string> Closed;
        public event Action<int, int> ChatReceived;
        public event Action<int, string[]> HostReceived;
        public event Action<string[]> ClientReceived;

        private TcpListener listener;
        private TcpClient hostConnection;
        private UdpClient beaconSender;
        private float beaconTimer;
        private int nextClientId = 1;
        private readonly Dictionary<int, TcpClient> clients = new Dictionary<int, TcpClient>();
        private readonly ConcurrentQueue<(int id, string line)> inbox = new ConcurrentQueue<(int, string)>();
        private readonly ConcurrentQueue<int> dropped = new ConcurrentQueue<int>();
        private volatile bool running;

        // ---------------- Lifetime ----------------

        public static LanSession Ensure()
        {
            if (Instance)
                return Instance;
            var go = new GameObject("LanSession");
            DontDestroyOnLoad(go);
            Instance = go.AddComponent<LanSession>();
            return Instance;
        }

        private void OnApplicationQuit() => Leave();
        private void OnDestroy() => Shutdown();

        // ---------------- Host ----------------

        public bool Host(int seats, bool isPublic, out string error)
        {
            Leave();
            error = null;
            try
            {
                listener = new TcpListener(IPAddress.Any, TcpPort);
                listener.Start();
            }
            catch (Exception e)
            {
                error = "Port busy: " + e.Message;
                return false;
            }
            role = Role.Host;
            running = true;
            SeatCount = Mathf.Clamp(seats, 2, MaxSeats);
            IsPublic = isPublic;
            InGame = false;
            RoomCode = CodeFor(LocalAddress());
            ResetSeats();
            Seats[0].used = true;
            Seats[0].name = LocalGame.PlayerName;
            Seats[0].avatar = LocalGame.AvatarIndex;
            Seats[0].color = Cosmetics.Current(Cosmetics.Character).color;
            LocalSeat = 0;
            new Thread(AcceptLoop) { IsBackground = true }.Start();
            beaconSender = new UdpClient { EnableBroadcast = true };
            Debug.Log($"[Online] hosting {SeatCount} seats on {LocalAddress()}:{TcpPort}, code {RoomCode}, public={isPublic}");
            RosterChanged?.Invoke();
            return true;
        }

        private void AcceptLoop()
        {
            while (running)
            {
                try
                {
                    TcpClient c = listener.AcceptTcpClient();
                    c.NoDelay = true;
                    int id = Interlocked.Increment(ref nextClientId);
                    lock (clients)
                        clients[id] = c;
                    new Thread(() => ReadLoop(id, c)) { IsBackground = true }.Start();
                }
                catch
                {
                    if (!running)
                        return;
                }
            }
        }

        // Robots take every empty seat (used when the host starts with seats left).
        public void FillWithRobots()
        {
            string[] names = { "ROBO ZIP", "ROBO BOLT", "ROBO BLIP" };
            Color[] colors = { new Color32(250, 205, 50, 255), new Color32(250, 120, 170, 255), new Color32(60, 200, 200, 255) };
            int r = 0;
            for (int i = 0; i < SeatCount; i++)
            {
                if (Seats[i].used)
                    continue;
                Seats[i].used = Seats[i].robot = true;
                Seats[i].name = names[r % names.Length];
                Seats[i].color = colors[r % colors.Length];
                r++;
            }
            BroadcastRoster();
        }

        public int HumanCount => Seats.Take(SeatCount).Count(s => s.used && !s.robot);
        public bool IsFull => Seats.Take(SeatCount).All(s => s.used);

        // ---------------- Client ----------------

        public bool Join(string code, out string error)
        {
            Leave();
            error = null;
            IPAddress address = ResolveCode(code);
            Debug.Log($"[Online] join code '{code}' resolves to {address}");
            if (address == null)
            {
                error = "Room not found";
                return false;
            }
            try
            {
                var client = new TcpClient { NoDelay = true };
                IAsyncResult attempt = client.BeginConnect(address, TcpPort, null, null);
                if (!attempt.AsyncWaitHandle.WaitOne(TimeSpan.FromSeconds(3)) || !client.Connected)
                {
                    client.Close();
                    error = "Room not found";
                    return false;
                }
                client.EndConnect(attempt);
                hostConnection = client;
            }
            catch
            {
                error = "Room not found";
                return false;
            }
            role = Role.Client;
            running = true;
            Debug.Log($"[Online] joined {address}:{TcpPort} with code {code}");
            RoomCode = code.Trim().ToUpperInvariant();
            ResetSeats();
            new Thread(() => ReadLoop(0, hostConnection)) { IsBackground = true }.Start();
            Color c = Cosmetics.Current(Cosmetics.Character).color;
            SendToHost("HELLO", LocalGame.PlayerName.Replace("|", ""), LocalGame.AvatarIndex.ToString(), Hex(c));
            return true;
        }

        // Quick Match: look for a public room with a free seat for a moment, else host one.
        public static (IPAddress address, string code)? FindPublicRoom(float seconds)
        {
            try
            {
                using var udp = new UdpClient();
                udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                udp.Client.Bind(new IPEndPoint(IPAddress.Any, UdpPort));
                udp.Client.ReceiveTimeout = 300;
                DateTime end = DateTime.UtcNow.AddSeconds(seconds);
                while (DateTime.UtcNow < end)
                {
                    try
                    {
                        var from = new IPEndPoint(IPAddress.Any, 0);
                        string[] f = Encoding.UTF8.GetString(udp.Receive(ref from)).Split('|');
                        // FARTLAN1|code|public|used|seats|inGame
                        if (f.Length >= 6 && f[0] == Beacon && f[2] == "1" && f[5] == "0" && int.Parse(f[3]) < int.Parse(f[4]))
                            return (from.Address, f[1]);
                    }
                    catch (SocketException) { }
                }
            }
            catch { }
            return null;
        }

        // ---------------- Leaving ----------------

        public void Leave()
        {
            if (role != Role.None)
                Debug.Log($"[Online] leaving as {role}");
            if (role == Role.Client)
                SendToHost("BYE");
            else if (role == Role.Host)
                Broadcast("CLOSE");
            Shutdown();
        }

        private void Shutdown()
        {
            running = false;
            role = Role.None;
            InGame = false;
            try { listener?.Stop(); } catch { }
            listener = null;
            try { hostConnection?.Close(); } catch { }
            hostConnection = null;
            lock (clients)
            {
                foreach (TcpClient c in clients.Values)
                    try { c.Close(); } catch { }
                clients.Clear();
            }
            try { beaconSender?.Close(); } catch { }
            beaconSender = null;
        }

        private void ResetSeats()
        {
            foreach (Seat s in Seats)
            {
                s.used = s.robot = false;
                s.name = "";
                s.clientId = -1;
            }
        }

        // ---------------- Messaging ----------------

        public void SendToHost(params string[] fields)
        {
            if (role == Role.Client && hostConnection != null)
                Write(hostConnection, string.Join("|", fields));
        }

        public void Broadcast(params string[] fields)
        {
            if (role != Role.Host)
                return;
            string line = string.Join("|", fields);
            lock (clients)
                foreach (TcpClient c in clients.Values)
                    Write(c, line);
        }

        private static void Write(TcpClient c, string line)
        {
            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(line + "\n");
                c.GetStream().Write(bytes, 0, bytes.Length);
            }
            catch { }
        }

        private void ReadLoop(int id, TcpClient c)
        {
            try
            {
                var buffer = new byte[8192];
                var pending = new StringBuilder();
                NetworkStream stream = c.GetStream();
                while (running)
                {
                    int n = stream.Read(buffer, 0, buffer.Length);
                    if (n <= 0)
                        break;
                    pending.Append(Encoding.UTF8.GetString(buffer, 0, n));
                    string all = pending.ToString();
                    int nl;
                    while ((nl = all.IndexOf('\n')) >= 0)
                    {
                        inbox.Enqueue((id, all.Substring(0, nl)));
                        all = all.Substring(nl + 1);
                    }
                    pending.Clear().Append(all);
                }
            }
            catch { }
            dropped.Enqueue(id);
        }

        private void Update()
        {
            while (inbox.TryDequeue(out (int id, string line) msg))
            {
                string[] f = msg.line.Split('|');
                if (role == Role.Host)
                    HandleOnHost(msg.id, f);
                else if (role == Role.Client)
                    HandleOnClient(f);
            }
            while (dropped.TryDequeue(out int id))
            {
                if (role == Role.Client && id == 0)
                {
                    Shutdown();
                    Closed?.Invoke("Disconnected");
                }
                else if (role == Role.Host)
                {
                    lock (clients)
                        clients.Remove(id);
                    for (int i = 0; i < MaxSeats; i++)
                    {
                        if (Seats[i].clientId != id)
                            continue;
                        string name = Seats[i].name;
                        if (InGame)
                        {
                            // A rider who drops mid-race is taken over by a robot.
                            Seats[i].robot = true;
                            Seats[i].clientId = -1;
                        }
                        else
                        {
                            Seats[i] = new Seat();
                        }
                        BroadcastRoster();
                        Broadcast("NOTE", name + " left");
                    }
                }
            }

            if (role == Role.Host && beaconSender != null && (beaconTimer -= Time.unscaledDeltaTime) <= 0f)
            {
                beaconTimer = 1f;
                int used = Seats.Take(SeatCount).Count(s => s.used);
                byte[] beacon = Encoding.UTF8.GetBytes(
                    $"{Beacon}|{RoomCode}|{(IsPublic ? 1 : 0)}|{used}|{SeatCount}|{(InGame ? 1 : 0)}");
                try { beaconSender.Send(beacon, beacon.Length, new IPEndPoint(IPAddress.Broadcast, UdpPort)); } catch { }
            }
        }

        private void HandleOnHost(int id, string[] f)
        {
            switch (f[0])
            {
                case "HELLO":
                {
                    int seat = Array.FindIndex(Seats, 0, SeatCount, s => !s.used);
                    TcpClient c;
                    lock (clients)
                        clients.TryGetValue(id, out c);
                    if (seat < 0 || InGame)
                    {
                        if (c != null)
                            Write(c, "FULL");
                        return;
                    }
                    Seats[seat].used = true;
                    Seats[seat].robot = false;
                    Seats[seat].clientId = id;
                    Seats[seat].name = f.Length > 1 && f[1].Length > 0 ? f[1] : "Player";
                    Seats[seat].avatar = f.Length > 2 && int.TryParse(f[2], out int a) ? a : 0;
                    Seats[seat].color = f.Length > 3 ? FromHex(f[3]) : Color.white;
                    if (c != null)
                        Write(c, $"WELCOME|{seat}|{SeatCount}");
                    BroadcastRoster();
                    break;
                }
                case "BYE":
                    lock (clients)
                        if (clients.TryGetValue(id, out TcpClient c2))
                            c2.Close();
                    break;
                case "CHAT":
                {
                    int seat = SeatOf(id);
                    if (seat >= 0 && f.Length > 1 && int.TryParse(f[1], out int phrase))
                    {
                        Broadcast("CHAT", seat.ToString(), phrase.ToString());
                        ChatReceived?.Invoke(seat, phrase);
                    }
                    break;
                }
                default:
                    HostReceived?.Invoke(SeatOf(id), f);
                    break;
            }
        }

        private void HandleOnClient(string[] f)
        {
            switch (f[0])
            {
                case "WELCOME":
                    LocalSeat = int.Parse(f[1]);
                    SeatCount = int.Parse(f[2]);
                    break;
                case "FULL":
                    Shutdown();
                    Closed?.Invoke("Room is full");
                    break;
                case "CLOSE":
                    Shutdown();
                    Closed?.Invoke("Disconnected");
                    break;
                case "ROSTER":
                    SeatCount = int.Parse(f[1]);
                    for (int i = 0; i < MaxSeats; i++)
                    {
                        string[] s = (f.Length > 2 + i ? f[2 + i] : "0,0,,0,FFFFFF").Split(',');
                        Seats[i].used = s[0] == "1";
                        Seats[i].robot = s[1] == "1";
                        Seats[i].name = s[2];
                        Seats[i].avatar = int.Parse(s[3]);
                        Seats[i].color = FromHex(s[4]);
                    }
                    RosterChanged?.Invoke();
                    break;
                case "CHAT":
                    ChatReceived?.Invoke(int.Parse(f[1]), int.Parse(f[2]));
                    break;
                default:
                    ClientReceived?.Invoke(f);
                    break;
            }
        }

        public void SendChat(int phrase)
        {
            if (role == Role.Client)
                SendToHost("CHAT", phrase.ToString());
            else if (role == Role.Host)
            {
                Broadcast("CHAT", "0", phrase.ToString());
                ChatReceived?.Invoke(0, phrase);
            }
        }

        public void BroadcastRoster()
        {
            var parts = new List<string> { "ROSTER", SeatCount.ToString() };
            for (int i = 0; i < MaxSeats; i++)
            {
                Seat s = Seats[i];
                parts.Add($"{(s.used ? 1 : 0)},{(s.robot ? 1 : 0)},{s.name.Replace(",", "").Replace("|", "")},{s.avatar},{Hex(s.color)}");
            }
            Broadcast(parts.ToArray());
            RosterChanged?.Invoke();
        }

        private int SeatOf(int clientId) => Array.FindIndex(Seats, s => s.clientId == clientId);

        // ---------------- Addresses and codes ----------------

        public static IPAddress LocalAddress()
        {
            foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (nic.OperationalStatus != OperationalStatus.Up || nic.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                    continue;
                foreach (UnicastIPAddressInformation a in nic.GetIPProperties().UnicastAddresses)
                    if (a.Address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(a.Address)
                        && !a.Address.ToString().StartsWith("169.254"))
                        return a.Address;
            }
            return IPAddress.Loopback;
        }

        private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

        // Four letters encode the last two octets of the host's address (same-subnet LAN).
        public static string CodeFor(IPAddress address)
        {
            byte[] b = address.GetAddressBytes();
            int value = b[2] * 256 + b[3];
            var sb = new StringBuilder();
            for (int i = 0; i < 4; i++)
            {
                sb.Insert(0, Alphabet[value % Alphabet.Length]);
                value /= Alphabet.Length;
            }
            return sb.ToString();
        }

        private static IPAddress ResolveCode(string code)
        {
            code = (code ?? "").Trim().ToUpperInvariant();
            if (IPAddress.TryParse(code, out IPAddress direct) && code.Count(ch => ch == '.') == 3)
                return direct;
            if (code.Length != 4 || code.Any(ch => Alphabet.IndexOf(ch) < 0))
                return null;
            int value = 0;
            foreach (char ch in code)
                value = value * Alphabet.Length + Alphabet.IndexOf(ch);
            if (value > 0xFFFF)
                return null;
            byte[] mine = LocalAddress().GetAddressBytes();
            return new IPAddress(new[] { mine[0], mine[1], (byte)(value >> 8), (byte)(value & 0xFF) });
        }

        public static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
        public static Color FromHex(string hex) => ColorUtility.TryParseHtmlString("#" + hex, out Color c) ? c : Color.white;
        public static string F(float v) => v.ToString("0.###", CultureInfo.InvariantCulture);
        public static float P(string s) => float.Parse(s, CultureInfo.InvariantCulture);
    }
}
