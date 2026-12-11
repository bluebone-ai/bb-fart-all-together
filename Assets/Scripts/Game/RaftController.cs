using System;
using UnityEngine;

namespace FartTogether.Game
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class RaftController : MonoBehaviour
    {
        public float tootAccel, aimSpeed, boostSpeed, sideGrip, power;
        public float gasUse, gasRegen, heatRise, heatCool, overheatSeconds;
        public Transform visual;
        public Renderer tube;
        public ParticleSystem puffs, wake, splash;
        public float wakeRate;
        public BeanCharacter[] seats;
        public float rimRadius, puffRate;

        public bool IsPlayer { get; set; }
        public bool ControlsEnabled { get; set; }
        public float Gas { get; private set; } = 1f;
        public float Heat { get; private set; }
        public bool Tooting { get; private set; }
        public float Invulnerable { get; private set; }
        public Vector3 AimDirection => Quaternion.Euler(0f, heading, 0f) * Vector3.forward;
        public float Speed => body.velocity.magnitude;
        public event Action Overheated;
        public event Action<Hurdle> HitHurdle;

        // ---- Online team raft (the original TeamRaftController): up to four riders share one raft. Each
        // rider turns around the rim and toots on their own; the raft is pushed by everyone tooting. ----
        public sealed class Rider
        {
            public float yaw, steer, gas = 1f, heat, overheat;
            public bool toot, boost, tooting, robot;
            public ParticleSystem puffs;
            public Vector3 Aim => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
        }

        private const float TeamThrust = .75f, MinSpacing = 50f;
        public Rider[] Team { get; private set; }
        public bool Remote { get; set; }              // client copy: positions come from the host
        public event Action<int> RiderOverheated;

        private Rigidbody body;
        private float heading, overheatTimer, steer;
        private bool held, boostRequested;
        private Vector3 visualOrigin;

        private void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.useGravity = false;
            body.constraints = RigidbodyConstraints.FreezePositionY | RigidbodyConstraints.FreezeRotation;
            body.interpolation = RigidbodyInterpolation.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            visualOrigin = visual.localPosition;
        }

        public void SetInput(float turn, bool toot, bool boost)
        {
            steer = turn;
            held = toot;
            boostRequested |= boost;
        }

        public void Place(Vector3 position, Vector3 direction)
        {
            body.position = position;
            transform.position = position;
            body.velocity = Vector3.zero;
            heading = Mathf.Atan2(direction.x, direction.z) * Mathf.Rad2Deg;
            SetInput(0f, false, false);
            boostRequested = false;
        }

        // palette[i] is the body colour of seat i; it wraps when there are more seats than colours.
        public void SetCrew(int count, bool robots, Color[] palette)
        {
            for (int i = 0; i < seats.Length; i++)
            {
                seats[i].gameObject.SetActive(i < count);
                bool robot = robots || i > 0;
                seats[i].Paint(palette[i % palette.Length], robot);
            }
        }

        public void SetColor(Color color) => tube.material.color = color;

        public void SetupTeam(Color[] colors, bool[] robots)
        {
            int count = colors.Length;
            float[] offsets = { 0f, MinSpacing, -MinSpacing, MinSpacing * 2f };
            Team = new Rider[count];
            for (int i = 0; i < seats.Length; i++)
            {
                seats[i].gameObject.SetActive(i < count);
                if (i >= count)
                    continue;
                seats[i].Paint(colors[i], robots[i]);
                Team[i] = new Rider { yaw = heading + offsets[i], robot = robots[i] };
                Team[i].puffs = i == 0 || !puffs ? puffs : Instantiate(puffs, puffs.transform.parent);
            }
        }

        public void ResetTeamAims()
        {
            if (Team == null)
                return;
            float[] offsets = { 0f, MinSpacing, -MinSpacing, MinSpacing * 2f };
            for (int i = 0; i < Team.Length; i++)
            {
                Team[i].yaw = heading + offsets[i];
                Team[i].heat = Team[i].overheat = 0f;
                Team[i].gas = 1f;
            }
        }

        public void SetRemote(bool remote)
        {
            Remote = remote;
            body.isKinematic = remote;
            body.interpolation = remote ? RigidbodyInterpolation.None : RigidbodyInterpolation.Interpolate;
        }

        private void TeamFixedUpdate(float dt)
        {
            Vector3 force = Vector3.zero, sum = Vector3.zero;
            for (int i = 0; i < Team.Length; i++)
            {
                Rider r = Team[i];
                r.overheat = Mathf.Max(0f, r.overheat - dt);
                r.yaw += r.steer * aimSpeed * dt;
            }
            Spread();
            for (int i = 0; i < Team.Length; i++)
            {
                Rider r = Team[i];
                Vector3 aim = r.Aim;
                sum += aim;
                r.tooting = r.toot && r.gas > 0f && r.overheat <= 0f;
                r.gas = Mathf.Clamp01(r.gas + (r.tooting ? -gasUse : gasRegen) * dt);
                r.heat = Mathf.Clamp01(r.heat + (r.tooting ? heatRise : -heatCool) * dt);
                if (r.tooting)
                    force += aim;
                if (r.heat >= 1f && r.tooting)
                {
                    r.overheat = overheatSeconds;
                    r.tooting = false;
                    RiderOverheated?.Invoke(i);
                }
                if (r.boost && r.overheat <= 0f)
                {
                    body.AddForce(aim * boostSpeed * .6f, ForceMode.VelocityChange);
                    if (r.puffs)
                        r.puffs.Emit(10);
                }
                r.boost = false;
            }
            if (force.sqrMagnitude > 0f)
                body.AddForce(force * (tootAccel * power * TeamThrust), ForceMode.Acceleration);
            Vector3 dir = force.sqrMagnitude > .01f ? force : sum;
            if (dir.sqrMagnitude > .01f)
                heading = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            Tooting = Array.Exists(Team, r => r.tooting);

            Vector3 along = AimDirection;
            Vector3 forwardVelocity = Vector3.Project(body.velocity, along);
            Vector3 sideVelocity = body.velocity - forwardVelocity;
            body.velocity = Vector3.ClampMagnitude(
                forwardVelocity * Mathf.Exp(-0.72f * dt)
                + sideVelocity * Mathf.Exp(-(0.72f + sideGrip) * dt), 19f);
        }

        // Riders cannot sit on top of each other: push yaws apart to at least MinSpacing degrees.
        private void Spread()
        {
            for (int pass = 0; pass < 3; pass++)
                for (int i = 0; i < Team.Length; i++)
                    for (int j = i + 1; j < Team.Length; j++)
                    {
                        float d = Mathf.DeltaAngle(Team[i].yaw, Team[j].yaw);
                        if (Mathf.Abs(d) >= MinSpacing)
                            continue;
                        float push = (MinSpacing - Mathf.Abs(d)) * .5f * (d >= 0f ? 1f : -1f);
                        Team[i].yaw -= push;
                        Team[j].yaw += push;
                    }
        }

        private void TeamUpdate()
        {
            for (int i = 0; i < Team.Length && i < seats.Length; i++)
            {
                Rider r = Team[i];
                Vector3 local = visual.InverseTransformDirection(r.Aim);
                Transform rider = seats[i].transform;
                rider.localPosition = new Vector3(-local.x * rimRadius, rider.localPosition.y, -local.z * rimRadius);
                rider.rotation = Quaternion.LookRotation(r.Aim);
                seats[i].Tooting = r.tooting;
                seats[i].SetHeat(r.heat);
                if (r.puffs)
                {
                    Vector3 back = new Vector3(-local.x, 0f, -local.z) * (rimRadius + .2f);
                    r.puffs.transform.position = visual.TransformPoint(back) + Vector3.up * .6f;
                    r.puffs.transform.rotation = Quaternion.LookRotation(-r.Aim);
                    SetEmission(r.puffs, r.tooting ? puffRate : 0f);
                }
            }
        }

        // Used by clients: the host's velocity drives the wake and the bobbing water.
        public Vector3 RemoteVelocity { get; set; }

        public void RefillGas() => Gas = 1f;

        public void Recover(float shield)
        {
            Invulnerable = shield;
            Heat = 0f;
            overheatTimer = 0f;
            RefillGas();
        }

        private void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            Invulnerable = Mathf.Max(0f, Invulnerable - dt);
            overheatTimer = Mathf.Max(0f, overheatTimer - dt);

            if (Remote)
                return;
            if (!ControlsEnabled)
            {
                Tooting = false;
                boostRequested = false;
                body.velocity = Vector3.zero;
                if (Team != null)
                    foreach (Rider r in Team)
                        r.tooting = r.boost = false;
                return;
            }
            if (Team != null)
            {
                TeamFixedUpdate(dt);
                return;
            }

            heading += steer * aimSpeed * dt;
            Vector3 aim = AimDirection;
            Tooting = held && Gas > 0f && overheatTimer <= 0f;
            Gas = Mathf.Clamp01(Gas + (Tooting ? -gasUse : gasRegen) * dt);
            Heat = Mathf.Clamp01(Heat + (Tooting ? heatRise : -heatCool) * dt);
            if (Tooting)
                body.AddForce(aim * (tootAccel * power), ForceMode.Acceleration);

            if (Heat >= 1f && Tooting)
            {
                overheatTimer = overheatSeconds;
                Tooting = false;
                Overheated?.Invoke();
            }

            if (boostRequested && overheatTimer <= 0f)
            {
                body.AddForce(aim * boostSpeed, ForceMode.VelocityChange);
                if (puffs)
                    puffs.Emit(14);
            }
            boostRequested = false;

            Vector3 forwardVelocity = Vector3.Project(body.velocity, aim);
            Vector3 sideVelocity = body.velocity - forwardVelocity;
            body.velocity = Vector3.ClampMagnitude(
                forwardVelocity * Mathf.Exp(-0.72f * dt)
                + sideVelocity * Mathf.Exp(-(0.72f + sideGrip) * dt), 19f);
        }

        private void Update()
        {
            if (Team != null)
            {
                TeamUpdate();
                float waterHeight = WaterWaves.Instance ? WaterWaves.Instance.HeightAt(transform.position) : 0f;
                visual.localPosition = visualOrigin + Vector3.up * waterHeight;
                float speed = Remote ? RemoteVelocity.magnitude : Speed;
                SetEmission(wake, Mathf.Min(wakeRate * speed / 4f, wakeRate));
                return;
            }
            if (seats.Length > 0 && seats[0].gameObject.activeSelf)
            {
                Transform rider = seats[0].transform;
                Vector3 local = visual.InverseTransformDirection(AimDirection);
                rider.localPosition = new Vector3(-local.x * rimRadius, rider.localPosition.y, -local.z * rimRadius);
                rider.rotation = Quaternion.LookRotation(AimDirection);

                // Puffs come out of the rider's bum, just outside the rim, blowing away from the aim.
                if (puffs)
                {
                    Vector3 back = new Vector3(-local.x, 0f, -local.z) * (rimRadius + .2f);
                    puffs.transform.position = visual.TransformPoint(back) + Vector3.up * .6f;
                    puffs.transform.rotation = Quaternion.LookRotation(-AimDirection);
                }
            }

            float water = WaterWaves.Instance ? WaterWaves.Instance.HeightAt(transform.position) : 0f;
            visual.localPosition = visualOrigin + Vector3.up * water;
            foreach (BeanCharacter rider in seats)
            {
                rider.Tooting = Tooting;
                rider.SetHeat(Heat);
            }
            SetEmission(puffs, Tooting ? puffRate : 0f);
            SetEmission(wake, Mathf.Min(wakeRate * Speed / 4f, wakeRate));
        }

        private static void SetEmission(ParticleSystem particles, float rate)
        {
            if (!particles)
                return;
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = rate;
        }

        private void OnCollisionEnter(Collision collision)
        {
            if (!ControlsEnabled || !IsPlayer || Invulnerable > 0f)
                return;

            Hurdle hurdle = collision.collider.GetComponentInParent<Hurdle>();
            if (hurdle)
            {
                Debug.Log($"[Hit] {collision.collider.name} of {hurdle.name} at {collision.GetContact(0).point} " +
                          $"visible={collision.collider.GetComponent<Renderer>()?.isVisible}");
                HitHurdle?.Invoke(hurdle);
            }

            if (collision.relativeVelocity.magnitude > 3f)
            {
                if (splash)
                    splash.Emit(8);
                LocalAudio.Play("bump");
            }
        }
    }
}
