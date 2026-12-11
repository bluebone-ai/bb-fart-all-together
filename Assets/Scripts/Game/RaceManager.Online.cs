using System.Collections.Generic;
using System.Linq;
using FartTogether.Net;
using FartTogether.UI;
using UnityEngine;

namespace FartTogether.Game
{
    // Online team race (the original TeamRaceManager, over LanSession). Everyone shares one raft: the host
    // simulates it with every rider's input and streams the state 20 times a second; clients send their
    // own rider's steer/toot/boost and draw the host's state. Robots fill empty or dropped seats.
    public sealed partial class RaceManager
    {
        private const float SendInterval = .05f, ReadyTimeout = 8f;

        private static bool Online => LanSession.Active && LanSession.Instance.InGame;

        private LanSession net;
        private bool IsHost => net && net.IsHost;
        private readonly HashSet<int> readySeats = new HashSet<int>();
        private readonly float[] netSteer = new float[LanSession.MaxSeats];
        private readonly bool[] netToot = new bool[LanSession.MaxSeats];
        private readonly int[] netBoostCount = new int[LanSession.MaxSeats];
        private readonly bool[] robotResting = new bool[LanSession.MaxSeats];
        private List<TrackPickup> pickups = new List<TrackPickup>();
        private float sendTimer, waitTimer;
        private bool goSent, gotState;
        private int localBoosts, sentBoosts;
        private Vector3 statePos, stateVel;

        private void StartOnline()
        {
            net = LanSession.Instance;
            int n = net.SeatCount;
            var colors = new Color[n];
            var robots = new bool[n];
            for (int i = 0; i < n; i++)
            {
                LanSession.Seat seat = net.Seats[i];
                colors[i] = seat.used ? seat.color : new Color(.7f, .7f, .75f);
                robots[i] = seat.robot || !seat.used;
            }
            player.SetColor(PlayerRaftColor);
            player.SetupTeam(colors, robots);
            foreach (RaftController.Rider r in player.Team)
                ParticleFx.TintPuffs(r.puffs, Cosmetics.Tabs[Cosmetics.Toot][0]);
            if (net.LocalSeat < player.Team.Length)
                ParticleFx.TintPuffs(player.Team[net.LocalSeat].puffs, Cosmetics.Current(Cosmetics.Toot));

            player.IsPlayer = IsHost;
            player.SetRemote(!IsHost);
            player.RiderOverheated += RiderOverheat;
            WorldMarker.Attach(player.transform);
            statePos = player.transform.position;

            net.HostReceived += OnHostMessage;
            net.ClientReceived += OnClientMessage;
            net.Closed += OnSessionClosed;
            ui.HoldCountdown = true;
        }

        private void OnlineAfterInit()
        {
            // Pickups are spawned in the same order on every machine (seeded by level); sort by position so
            // indices match without relying on spawn order.
            pickups = FindObjectsOfType<TrackPickup>(true)
                .OrderBy(p => Mathf.Round(p.transform.position.z * 10f))
                .ThenBy(p => Mathf.Round(p.transform.position.x * 10f))
                .ToList();
            if (IsHost)
                readySeats.Add(net.LocalSeat);
            else
                net.SendToHost("READY");
        }

        private void OnDestroyOnline()
        {
            if (!net)
                return;
            net.HostReceived -= OnHostMessage;
            net.ClientReceived -= OnClientMessage;
            net.Closed -= OnSessionClosed;
        }

        // ---------------- Per frame ----------------

        private void OnlineUpdate()
        {
            if (IsHost && !goSent)
            {
                waitTimer += Time.unscaledDeltaTime;
                bool allReady = Enumerable.Range(0, net.SeatCount)
                    .All(i => !net.Seats[i].used || net.Seats[i].robot || readySeats.Contains(i));
                if (allReady || waitTimer > ReadyTimeout)
                {
                    goSent = true;
                    net.Broadcast("GO");
                    ui.BeginCountdown();
                }
            }

            if (!IsHost && gotState)
            {
                // Smoothly follow the host's raft, leading by its velocity to hide the network delay.
                Vector3 target = statePos + stateVel * .05f;
                Vector3 p = Vector3.Lerp(player.transform.position, target, 1f - Mathf.Exp(-14f * Time.deltaTime));
                if ((p - target).sqrMagnitude > 64f)
                    p = target;
                player.transform.position = p;
                player.RemoteVelocity = stateVel;
            }
        }

        private void OnlineFixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            elapsed += dt;
            int me = net.LocalSeat;
            RaftController.Rider mine = me < player.Team.Length ? player.Team[me] : null;
            bool boost = ui.TakeBoost();

            if (IsHost)
            {
                for (int i = 0; i < player.Team.Length; i++)
                {
                    RaftController.Rider r = player.Team[i];
                    if (i == me)
                    {
                        r.steer = -ui.Steer;
                        r.toot = ui.Toot;
                        r.boost |= boost;
                    }
                    else if (net.Seats[i].robot || !net.Seats[i].used)
                    {
                        DriveTeamRobot(i, r);
                    }
                    else
                    {
                        r.steer = netSteer[i];
                        r.toot = netToot[i];
                    }
                }
            }
            else if (boost)
            {
                localBoosts++;
            }

            float distance = track.Project(player.transform.position);
            ui.SetProgress(0, distance / track.Length);
            if (mine != null)
            {
                ui.SetMeters(mine.gas, mine.heat);
                LocalAudio.Toot(mine.tooting);
            }

            sendTimer -= dt;
            if (sendTimer <= 0f)
            {
                sendTimer = SendInterval;
                if (IsHost)
                    SendState();
                else
                    net.SendToHost("IN", LanSession.F(-ui.Steer), ui.Toot ? "1" : "0", localBoosts.ToString());
            }

            if (!IsHost)
                return;
            if (distance >= track.Length * .5f && !halfway)
            {
                halfway = true;
                checkpoint = distance;
                Announce("CHECKPOINT", new Color32(89, 233, 234, 255), "checkpoint");
            }
            if (distance >= track.Length - 1.5f)
                Finish();
        }

        private void DriveTeamRobot(int seat, RaftController.Rider r)
        {
            float distance = track.Project(player.transform.position);
            float lookAhead = Mathf.Min(track.Length, distance + 12f);
            Vector3 aim = track.PointAt(lookAhead) - player.transform.position;
            float desired = Mathf.Atan2(aim.x, aim.z) * Mathf.Rad2Deg;
            r.steer = Mathf.Clamp(Mathf.DeltaAngle(r.yaw, desired) / 22f, -1f, 1f);
            if (r.heat > .8f || r.gas < .1f)
                robotResting[seat] = true;
            else if (r.heat < .35f && r.gas > .4f)
                robotResting[seat] = false;
            // Robots only toot when facing roughly the right way, so they never push the raft backwards.
            r.toot = !robotResting[seat] && Mathf.Abs(Mathf.DeltaAngle(r.yaw, desired)) < 70f;
        }

        // ---------------- Host side ----------------

        private void SendState()
        {
            Transform t = player.transform;
            Vector3 v = player.GetComponent<Rigidbody>().velocity;
            var f = new List<string>
            {
                "ST", LanSession.F(t.position.x), LanSession.F(t.position.z), LanSession.F(v.x), LanSession.F(v.z),
                lives.ToString(), coins.ToString(),
            };
            foreach (RaftController.Rider r in player.Team)
                f.Add($"{LanSession.F(r.yaw)},{(r.tooting ? 1 : 0)},{LanSession.F(r.gas)},{LanSession.F(r.heat)}");
            net.Broadcast(f.ToArray());
        }

        private void OnHostMessage(int seat, string[] f)
        {
            if (seat < 0)
                return;
            switch (f[0])
            {
                case "READY":
                    readySeats.Add(seat);
                    break;
                case "IN" when f.Length >= 4 && seat < player.Team.Length:
                    netSteer[seat] = Mathf.Clamp(LanSession.P(f[1]), -1f, 1f);
                    netToot[seat] = f[2] == "1";
                    int count = int.Parse(f[3]);
                    if (count > netBoostCount[seat])
                    {
                        netBoostCount[seat] = count;
                        player.Team[seat].boost = true;
                    }
                    break;
            }
        }

        // Banner + sound on every screen.
        private void Announce(string text, Color color, string sound)
        {
            ui.Message(text, color);
            if (!string.IsNullOrEmpty(sound))
                LocalAudio.Play(sound);
            if (IsHost)
                net.Broadcast("EV", "MSG", text, LanSession.Hex(color), sound ?? "");
        }

        private void RiderOverheat(int seat)
        {
            if (seat == net.LocalSeat)
            {
                ui.Message("OVERHEAT!", new Color32(255, 119, 88, 255));
                LocalAudio.Play("overheat");
            }
            net.Broadcast("EV", "OVH", seat.ToString());
        }

        private bool OnlineCollect(TrackPickup pickup)
        {
            if (!Online)
                return false;
            int index = pickups.IndexOf(pickup);
            net.Broadcast("EV", "PICK", index.ToString(), pickup.kind == TrackPickup.Kind.Gas ? "gas" : "coin");
            if (pickup.kind == TrackPickup.Kind.Gas)
            {
                foreach (RaftController.Rider r in player.Team)
                    r.gas = 1f;
                LocalAudio.Play("gasRefill");
            }
            else
            {
                coins += Mathf.Max(1, pickup.coins);
                ui.SetCoins(coins);
                LocalAudio.Play("coin");
            }
            return true;
        }

        private bool OnlineCrash()
        {
            if (!Online)
                return false;
            lives--;
            ui.SetLives(lives);
            if (lives <= 0)
            {
                SetControls(false);
                const string title = "RAFT WRECKED!", reason = "Avoid the logs and buoys.";
                net.Broadcast("EV", "LOSE", title, reason);
                ui.Lose(title, reason);
                return true;
            }
            float distance = Mathf.Max(startDistance, track.Project(player.transform.position) - 9f);
            player.Recover(continueShield);
            Place(player, distance, 0f);
            player.ResetTeamAims();
            Announce("WATCH OUT!", new Color32(255, 119, 88, 255), "splash");
            return true;
        }

        private bool OnlineContinue()
        {
            if (!Online)
                return false;
            if (!IsHost)
                return true;
            lives = maxLives;
            player.Recover(continueShield);
            Place(player, Mathf.Max(startDistance, checkpoint), 0f);
            player.ResetTeamAims();
            ui.SetLives(lives);
            net.Broadcast("EV", "CONT");
            return true;
        }

        private bool OnlineFinish()
        {
            if (!Online)
                return false;
            SetControls(false);
            float averageSpeed = (track.Length - startDistance) / Mathf.Max(1f, elapsed);
            int stars = averageSpeed >= threeStarSpeed ? 3 : averageSpeed >= twoStarSpeed ? 2 : 1;
            int bonus = coins + stars * 25;
            net.Broadcast("EV", "WIN", stars.ToString(), bonus.ToString());
            ShowWin(stars, bonus);
            return true;
        }

        private void ShowWin(int stars, int bonus)
        {
            LocalGame.Complete(stars, bonus);
            ParticleFx.Celebrate();
            ui.Win(stars, bonus, 0);
        }

        // ---------------- Client side ----------------

        private void OnClientMessage(string[] f)
        {
            switch (f[0])
            {
                case "GO":
                    ui.BeginCountdown();
                    break;
                case "ST" when f.Length >= 7:
                    gotState = true;
                    statePos = new Vector3(LanSession.P(f[1]), player.transform.position.y, LanSession.P(f[2]));
                    stateVel = new Vector3(LanSession.P(f[3]), 0f, LanSession.P(f[4]));
                    int newLives = int.Parse(f[5]), newCoins = int.Parse(f[6]);
                    if (newLives != lives)
                        ui.SetLives(lives = newLives);
                    if (newCoins != coins)
                        ui.SetCoins(coins = newCoins);
                    for (int i = 0; i < player.Team.Length && 7 + i < f.Length; i++)
                    {
                        string[] r = f[7 + i].Split(',');
                        RaftController.Rider rider = player.Team[i];
                        rider.yaw = LanSession.P(r[0]);
                        rider.tooting = r[1] == "1";
                        rider.gas = LanSession.P(r[2]);
                        rider.heat = LanSession.P(r[3]);
                    }
                    break;
                case "EV":
                    OnEvent(f);
                    break;
                case "LOAD":
                    LocalGame.Level = int.Parse(f[1]);
                    LoadingScreen.Load("Gameplay");
                    break;
            }
        }

        private void OnEvent(string[] f)
        {
            switch (f[1])
            {
                case "MSG":
                    ui.Message(f[2], LanSession.FromHex(f[3]));
                    if (f.Length > 4 && f[4].Length > 0)
                        LocalAudio.Play(f[4]);
                    break;
                case "OVH":
                    if (int.Parse(f[2]) == net.LocalSeat)
                    {
                        ui.Message("OVERHEAT!", new Color32(255, 119, 88, 255));
                        LocalAudio.Play("overheat");
                    }
                    break;
                case "PICK":
                    int index = int.Parse(f[2]);
                    if (index >= 0 && index < pickups.Count)
                        pickups[index].gameObject.SetActive(false);
                    LocalAudio.Play(f[3] == "gas" ? "gasRefill" : "coin");
                    break;
                case "LOSE":
                    SetControls(false);
                    ui.Lose(f[2], f[3]);
                    break;
                case "CONT":
                    ui.HideLose();
                    SetControls(true);
                    break;
                case "WIN":
                    SetControls(false);
                    ShowWin(int.Parse(f[2]), int.Parse(f[3]));
                    break;
            }
        }

        private void OnSessionClosed(string reason)
        {
            SetControls(false);
            ui.Message(reason, new Color32(255, 119, 88, 255));
            Invoke(nameof(BackToMenu), 1.6f);
        }

        private void BackToMenu() => LoadingScreen.Load("MainMenu");
    }
}
