using System;
using FartTogether.UI;
using UnityEngine;
using UnityEngine.Rendering;

namespace FartTogether.Game
{
    public sealed partial class RaceManager : MonoBehaviour
    {
        public GameplayUI ui;
        public TrackPath track;
        public RaftController player;
        public RaftController[] rivals;
        public CameraFollow cameraFollow;
        public float continueShield, threeStarSpeed, twoStarSpeed, aiPowerMin, aiPowerMax;
        public int maxLives;
        public float[] rivalLanes;
        public static RaceManager Instance { get; private set; }

        // Rival rafts as in the original recording: ROBO ZIP red ring / yellow robot, ROBO BOLT purple ring /
        // pink robot, ROBO BLIP blue ring / teal robot. Raft colours also tint the ranking dots.
        private static readonly Color[] RivalColors = { new Color32(232, 70, 70, 255),
            new Color32(140, 95, 225, 255), new Color32(40, 165, 235, 255) };
        private static readonly Color[] RivalRiderColors = { new Color32(250, 205, 50, 255),
            new Color32(250, 120, 170, 255), new Color32(60, 200, 200, 255) };
        // As in the original: a green bean on an orange ring. Extra crewmates (online crews) get their own colours.
        private static readonly Color[] PlayerCrewColors = { new Color32(98, 201, 66, 255),
            new Color32(255, 122, 172, 255), new Color32(86, 190, 255, 255), new Color32(255, 200, 55, 255) };
        private static readonly Color PlayerRaftColor = new Color32(255, 138, 58, 255);
        private static readonly string[] RacerNames = { "YOU", "ROBO ZIP", "ROBO BOLT", "ROBO BLIP" };
        private readonly float[] progress = new float[4];
        private readonly int[] order = { 0, 1, 2, 3 };
        private float elapsed, startDistance, checkpoint;
        private int lives, overheats, coins;
        private bool halfway;
        private HurdleSpawner spawner;

        private void Awake() => Instance = this;

        private void Start()
        {
            // Lighting from the original Gameplay scene: trilight ambient, linear fog 120-380, sun shadows.
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(.72f, .85f, 1f);
            RenderSettings.ambientEquatorColor = new Color(.62f, .75f, .7f);
            RenderSettings.ambientGroundColor = new Color(.35f, .42f, .3f);
            RenderSettings.ambientIntensity = 1f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 120f;
            RenderSettings.fogEndDistance = 380f;
            RenderSettings.fogColor = new Color(.8117647f, .9333333f, 1f);
            QualitySettings.shadowDistance = 50f;
            foreach (Light sun in FindObjectsOfType<Light>())
                if (sun.type == LightType.Directional)
                    sun.shadows = LightShadows.Hard;

            player.IsPlayer = true;
            player.HitHurdle += Crash;
            player.Overheated += Overheat;
            startDistance = track.Project(player.transform.position);
            Place(player, startDistance, 0f);
            // Equipped customisation: character colour, raft colour and toot colour.
            PlayerCrewColors[0] = Cosmetics.Current(Cosmetics.Character).color;
            player.SetCrew(LocalGame.Crew, false, PlayerCrewColors);
            player.SetColor(Cosmetics.Current(Cosmetics.Raft).color);
            ParticleFx.AttachRaft(player);
            ParticleFx.TintPuffs(player.puffs, Cosmetics.Current(Cosmetics.Toot));
            WorldMarker.Attach(player.transform);
            cameraFollow.target = player.transform;
            lives = maxLives;
            if (Online)
                StartOnline();

            for (int i = 0; i < rivals.Length; i++)
            {
                RaftController rival = rivals[i];
                rival.gameObject.SetActive(LocalGame.Robots);
                if (!LocalGame.Robots)
                    continue;
                rival.power = Mathf.Lerp(aiPowerMin, aiPowerMax, i / (float)Mathf.Max(1, rivals.Length - 1));
                Place(rival, startDistance - (i == 2 ? 7f : 0f), rivalLanes[i]);
                rival.SetCrew(LocalGame.Crew, true, TeamPalette(RivalRiderColors[i]));
                rival.SetColor(RivalColors[i]);
                ParticleFx.AttachRaft(rival);
            }

            PaintCrowd();
            spawner = FindObjectOfType<HurdleSpawner>();
            if (spawner)
                spawner.Generate(LocalGame.Level);
            ui.Initialize(RacerNames, RivalColors, lives);
            if (Online)
                OnlineAfterInit();
            LocalAudio.Music(true);
        }

        // The original Crowd component gave each fan at the victory lagoon a random party colour.
        private static readonly Color[] CrowdColors =
        {
            new Color(1f, .294f, .294f), new Color(1f, .788f, .235f), new Color(.42f, .831f, .145f),
            new Color(.161f, .714f, .965f), new Color(1f, .365f, .635f), new Color(.557f, .361f, .969f),
            new Color(1f, .541f, .239f), new Color(.149f, .776f, .627f),
        };

        private static void PaintCrowd()
        {
            foreach (Transform t in FindObjectsOfType<Transform>())
            {
                if (t.name != "VictoryLagoon")
                    continue;
                foreach (BeanCharacter fan in t.GetComponentsInChildren<BeanCharacter>(true))
                    fan.Paint(CrowdColors[UnityEngine.Random.Range(0, CrowdColors.Length)], false);
            }
        }

        // Shades of one team colour, so every rider on a rival raft matches its raft and ranking dot.
        private static Color[] TeamPalette(Color team) => new[]
        {
            team, Color.Lerp(team, Color.white, .25f), Color.Lerp(team, Color.black, .15f), Color.Lerp(team, Color.white, .45f),
        };

        private void OnDestroy()
        {
            OnDestroyOnline();
            if (Instance == this)
                Instance = null;
        }

        // Test shortcut, only with the -debugkeys launch argument: F9 jumps to just before the finish.
        private static readonly bool DebugKeys =
            Array.IndexOf(Environment.GetCommandLineArgs(), "-debugkeys") >= 0;

        private void Update()
        {
            if (Online)
                OnlineUpdate();
            if (DebugKeys && ui.IsRacing && Input.GetKeyDown(KeyCode.F9))
                Place(player, track.Length - 12f, 0f);
        }

        private void FixedUpdate()
        {
            if (!ui.IsRacing)
                return;
            if (Online)
            {
                OnlineFixedUpdate();
                return;
            }

            elapsed += Time.fixedDeltaTime;
            // The original PlayerRaftInput negates the UI steer: right moves the rider right around the ring.
            player.SetInput(-ui.Steer, ui.Toot, ui.TakeBoost());
            float distance = track.Project(player.transform.position);
            progress[0] = distance;

            if (distance >= track.Length * .5f && !halfway)
            {
                halfway = true;
                checkpoint = distance;
                ui.Message("CHECKPOINT", new Color32(89, 233, 234, 255));
                LocalAudio.Play("checkpoint");
            }

            if (LocalGame.Robots)
            {
                for (int i = 0; i < rivals.Length; i++)
                    DriveRobot(i);

                Array.Sort(order, (left, right) => progress[right].CompareTo(progress[left]));
                ui.SetRanking(order);
            }
            for (int i = 0; i < (LocalGame.Robots ? progress.Length : 1); i++)
                ui.SetProgress(i, progress[i] / track.Length);

            ui.SetMeters(player.Gas, player.Heat);
            LocalAudio.Toot(player.Tooting);

            if (distance >= track.Length - 1.5f)
                Finish();
        }

        private void DriveRobot(int index)
        {
            RaftController rival = rivals[index];
            float distance = track.Project(rival.transform.position);
            progress[index + 1] = distance;
            float lookAhead = Mathf.Min(track.Length, distance + 11f);
            float lane = RobotLane(index, distance);
            Vector3 target = track.PointAt(lookAhead) + track.RightAt(lookAhead) * lane;
            Vector3 aim = target - rival.transform.position;
            float angle = Vector3.SignedAngle(rival.AimDirection, aim, Vector3.up);
            bool toot = rival.Heat < .83f && rival.Gas > .08f;
            rival.SetInput(Mathf.Clamp(angle / 22f, -1f, 1f), toot, false);
        }

        private float RobotLane(int index, float distance)
        {
            float lane = rivalLanes[index];
            if (!spawner)
                return lane;

            foreach (Hurdle hurdle in spawner.Placed)
            {
                float gap = hurdle.trackDistance - distance;
                if (gap < -3f || gap > 28f)
                    continue;

                if (hurdle.name.StartsWith("SideLogLeft", StringComparison.Ordinal))
                    return Mathf.Max(lane, 4f);
                if (hurdle.name.StartsWith("SideLogRight", StringComparison.Ordinal))
                    return Mathf.Min(lane, -4f);

                Vector3 center = track.PointAt(hurdle.trackDistance);
                float offset = Vector3.Dot(hurdle.transform.position - center, track.RightAt(hurdle.trackDistance));
                if (Mathf.Abs(lane - offset) < hurdle.halfWidth + 2.2f)
                    return (lane < offset ? -1f : 1f) * (track.width * .5f - 2.4f);
            }
            return lane;
        }

        public void SetControls(bool enabled)
        {
            player.ControlsEnabled = enabled;
            foreach (RaftController rival in rivals)
                rival.ControlsEnabled = enabled;
            if (!enabled)
                LocalAudio.Toot(false);
        }

        public void Collect(TrackPickup pickup)
        {
            if (OnlineCollect(pickup))
                return;
            if (pickup.kind == TrackPickup.Kind.Gas)
            {
                player.RefillGas();
                LocalAudio.Play("gasRefill");
            }
            else
            {
                coins += Mathf.Max(1, pickup.coins);
                ui.SetCoins(coins);
                LocalAudio.Play("coin");
            }
        }

        private void Crash(Hurdle hurdle)
        {
            if (OnlineCrash())
                return;
            lives--;
            ui.SetLives(lives);
            LocalAudio.Play("splash");
            if (lives <= 0)
            {
                SetControls(false);
                ui.Lose("RAFT WRECKED!", "Avoid the logs and buoys.");
                return;
            }

            float distance = Mathf.Max(startDistance, track.Project(player.transform.position) - 9f);
            player.Recover(continueShield);
            Place(player, distance, 0f);
            ui.Message("WATCH OUT!", new Color32(255, 119, 88, 255));
        }

        private void Overheat()
        {
            overheats++;
            LocalAudio.Play("overheat");
            ui.Message("OVERHEAT!", new Color32(255, 119, 88, 255));
            if (overheats < 3)
                return;

            SetControls(false);
            ui.Lose("OVERHEAT!", "Your bums overheated 3 times. Short toots keep you cool!");
        }

        public void Continue()
        {
            if (OnlineContinue())
                return;
            lives = maxLives;
            overheats = 0;
            player.Recover(continueShield);
            Place(player, Mathf.Max(startDistance, checkpoint), 0f);
            ui.SetLives(lives);
        }

        private void Finish()
        {
            if (OnlineFinish())
                return;
            SetControls(false);
            int place = LocalGame.Robots ? Array.IndexOf(order, 0) + 1 : 0;
            float averageSpeed = (track.Length - startDistance) / Mathf.Max(1f, elapsed);
            int stars = LocalGame.Robots
                ? Mathf.Clamp(4 - place, 1, 3)
                : averageSpeed >= threeStarSpeed ? 3 : averageSpeed >= twoStarSpeed ? 2 : 1;

            int bonus = coins + stars * 25;
            LocalGame.Complete(stars, bonus);
            ParticleFx.Celebrate();
            ui.Win(stars, bonus, place);
        }

        private void Place(RaftController raft, float distance, float lane)
        {
            Vector3 position = track.PointAt(distance) + track.RightAt(distance) * lane;
            raft.Place(position, track.DirectionAt(distance));
        }
    }
}
