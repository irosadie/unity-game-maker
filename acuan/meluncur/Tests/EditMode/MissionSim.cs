using System;
using System.Collections.Generic;
using Acuan.Core;
using UnityEngine;

namespace Acuan.Tests
{
    public enum PilotStyle
    {
        /// <summary>Tidak pernah menyentuh layar.</summary>
        Passive,
        /// <summary>Menahan di turunan, melepas di puncak, menukik lalu mengayun, mengejar ikan.</summary>
        Skilful,
        /// <summary>Seperti Skilful tetapi di udara hanya melayang dan mencari angin naik.</summary>
        Floaty,
        /// <summary>Pemain biasa: reaksi lambat, kadang lupa menahan, hanya mengejar ikan yang dekat.</summary>
        Casual,
        /// <summary>Menekan dan membelok acak.</summary>
        Masher
    }

    /// <summary>Hasil satu kali main tanpa grafis, memakai aturan yang sama dengan PickupField dan GameDirector.</summary>
    public sealed class PilotRun
    {
        public string mission;
        public bool finished;
        public float duration, airTime, maxSpeed, maxAltitude, longestStuck;
        /// <summary>Lompatan yang berbunyi (lebih dari 0,35 dtk) dan yang lebih dari 1 dtk.</summary>
        public int launches, hops, canopies, crashes;
        public int smooth, okay, splash;
        public int fish, fishTotal, maxCombo;
        public float bullseye = -1f;
        public int kittens;
        public bool secret;
        public readonly List<float> swoopGains = new List<float>();
        public readonly List<float> airTimes = new List<float>();
        public readonly List<RoutePilot.Sample> samples = new List<RoutePilot.Sample>();

        public float AirRatio => airTime / Mathf.Max(1f, duration);
        public int Landings => smooth + okay + splash;
        public int Reward(MissionDefinition m) => Mathf.RoundToInt(m.baseReward + fish + (m.baseReward + fish) * ComboTracker.Bonus(maxCombo));

        public bool GoalMet(MissionDefinition m)
        {
            float n = m.optionalGoal.count;
            switch (m.optionalGoal.type)
            {
                case "smooth_landing": return smooth >= n;
                case "fish": return fish >= n;
                case "combo": return maxCombo >= n;
                case "air_time": return airTime >= n;
                case "bullseye": return bullseye >= 0f && bullseye <= n;
                case "all_kittens": return kittens >= m.kittens.Length;
                default: return false;
            }
        }
    }

    /// <summary>Pemain tiruan. Keputusan diambil 60 kali per detik dan terlambat Reaction detik, seperti jempol manusia.</summary>
    public sealed class MissionSim
    {
        public PilotStyle Style = PilotStyle.Skilful;
        public Func<float, float> Lane = _ => 0f;
        /// <summary>Titik yang sengaja didatangi: anak kucing, rahasia, atau sasaran.</summary>
        public readonly List<SpotDefinition> Visit = new List<SpotDefinition>();
        /// <summary>Titik terakhir di Visit adalah sasaran mendarat.</summary>
        public SpotDefinition LandOn;
        /// <summary>Pemain membidik sedikit lebih jauh atau lebih dekat pada percobaan berikutnya.</summary>
        public float LandShift;
        public bool ChaseFish = true;
        public float Reaction = 0.1f;
        public CourseField Course;
        /// <summary>Menekan boost begitu energinya penuh.</summary>
        public bool UseBoost;
        public int Seed = 1;

        const float MagnetReach = 2.9f, FrameStep = 1f / 60f;
        readonly RouteProfile route;
        readonly GlideTuning tuning;
        readonly List<Vector3> fish;
        System.Random random;
        bool diving, mash, lazy;
        float mashUntil, mashSteer;

        public MissionSim(RouteProfile route, GlideTuning tuning, List<Vector3> plannedFish)
        {
            this.route = route; this.tuning = tuning;
            fish = new List<Vector3>(plannedFish);
            fish.Sort((a, b) => a.z.CompareTo(b.z));
        }

        public PilotRun Run(bool keepSamples = false, float maxTime = 1500f)
        {
            var m = route.Mission;
            var run = new PilotRun { mission = m.id, fishTotal = fish.Count };
            var motor = new GlideMotor(route, tuning) { Course = Course };
            motor.Crashed += _ => run.crashes++;
            var combo = new ComboTracker();
            var taken = new bool[fish.Count];
            var kittens = new List<SpotDefinition>(m.kittens);
            var delayed = new Queue<GlideInput>();
            int lag = Mathf.RoundToInt(Reaction / FrameStep), firstFish = 0;
            if (Style == PilotStyle.Casual) lag = Mathf.RoundToInt(0.22f / FrameStep);
            random = new System.Random(Seed); lazy = false; diving = false; mashUntil = 0f;
            float time = 0f, dive0 = 0f, best = float.MinValue, stuck = 0f, lastZ = 0f, airborne = 0f, air = 0f;
            bool swooping = false;
            motor.Launched += (_, __) => run.launches++;
            motor.CanopyOpened += () => run.canopies++;
            motor.Landed += (kind, water, speed) =>
            {
                combo.AddLanding(kind);
                if (kind == LandingKind.Smooth) run.smooth++; else if (kind == LandingKind.Okay) run.okay++; else run.splash++;
                run.airTimes.Add(air); if (air > 1f) run.hops++;
                if (m.target != null && m.target.Exists)
                {
                    float miss = Flat(motor.State.position, route.SpotPosition(m.target)) / m.target.radius;
                    if (miss <= 1f && (run.bullseye < 0f || miss < run.bullseye)) run.bullseye = miss;
                }
            };
            Vector3 last = motor.State.position;
            while (time < maxTime && motor.State.mode != GlideMode.Finished)
            {
                if (keepSamples) run.samples.Add(new RoutePilot.Sample { state = motor.State, time = time });
                while (firstFish < fish.Count && (taken[firstFish] || fish[firstFish].z < motor.State.position.z - 5f)) firstFish++;
                if (UseBoost && Style != PilotStyle.Passive && motor.State.energy > 0.95f) motor.TryBoost();
                delayed.Enqueue(Decide(motor.State, time, taken, firstFish));
                var input = delayed.Count > lag ? delayed.Dequeue() : default;
                for (int i = 0; i < 2; i++) { motor.Step(input, GlideMotor.StepSize); air = motor.State.Airborne ? motor.State.airTime : air; }
                time += FrameStep;
                combo.Tick(FrameStep);

                var s = motor.State;
                if (s.Airborne) airborne += FrameStep;
                run.maxSpeed = Mathf.Max(run.maxSpeed, s.speed);
                run.maxAltitude = Mathf.Max(run.maxAltitude, s.altitude);
                if (s.position.z > lastZ + 0.5f) { lastZ = s.position.z; stuck = 0f; } else run.longestStuck = Mathf.Max(run.longestStuck, stuck += FrameStep);

                // Kenaikan ayunan: dari titik terendah setelah menukik sampai puncaknya.
                if (s.mode == GlideMode.Dive) { swooping = true; dive0 = s.position.y; best = dive0; }
                else if (swooping)
                {
                    if (s.position.y < dive0) { dive0 = s.position.y; best = dive0; }
                    best = Mathf.Max(best, s.position.y);
                    if (!s.Airborne || s.speed < tuning.glideSpeed + 1.5f) { swooping = false; if (best - dive0 > 2f) run.swoopGains.Add(best - dive0); }
                }

                Vector3 body = s.position + Vector3.up * 1.1f, before = last + Vector3.up * 1.1f;
                for (int i = firstFish; i < fish.Count && fish[i].z < body.z + 6f; i++)
                    if (!taken[i] && SegmentDistance(before, body, fish[i]) < MagnetReach) { taken[i] = true; run.fish++; combo.AddFish(); motor.AddEnergy(tuning.fishEnergy); }
                for (int i = kittens.Count - 1; i >= 0; i--)
                    if (Reaches(body, kittens[i], 10f)) { kittens.RemoveAt(i); run.kittens++; }
                if (!run.secret && m.secret != null && m.secret.Exists && Reaches(body, m.secret, 8f)) run.secret = true;
                last = s.position;
            }
            run.finished = motor.State.mode == GlideMode.Finished;
            run.duration = time; run.airTime = airborne; run.maxCombo = combo.Max;
            return run;
        }

        public static Vector3 KittenPoint(RouteProfile route, SpotDefinition spot)
        {
            Vector3 p = route.SpotPosition(spot);
            p.y = Mathf.Max(p.y, route.SurfaceHeight(p.x, p.z)) + Mathf.Max(0f, spot.height);
            return p;
        }

        bool Reaches(Vector3 body, SpotDefinition spot, float radius)
        {
            if (Mathf.Abs(body.z - spot.z) > radius) return false;
            Vector3 flat = body - KittenPoint(route, spot); flat.y *= 0.55f;
            return flat.magnitude < radius;
        }

        GlideInput Decide(in GlideState s, float time, bool[] taken, int firstFish)
        {
            if (Style == PilotStyle.Passive) return default;
            if (Style == PilotStyle.Masher)
            {
                if (time >= mashUntil) { mash = !mash; mashUntil = time + 0.12f + 0.5f * (float)random.NextDouble(); mashSteer = (float)random.NextDouble() * 2f - 1f; }
                return new GlideInput { steer = mashSteer, dive = mash };
            }

            // Kemudi: titik tujuan > ikan terdekat yang masih terjangkau > lajur.
            float look = Mathf.Max(16f, s.speed * 1.3f);
            float z = s.position.z + look;
            Vector3 aim = new Vector3(route.CenterX(z) + Mathf.Clamp(Lane(z), -0.9f, 0.9f) * route.HalfWidth(z), 0f, z);
            SpotDefinition visit = null;
            foreach (var v in Visit)
                if (v.z > s.position.z + 2f && v.z < s.position.z + (v == LandOn ? 420f : 260f) && (visit == null || v.z < visit.z)) visit = v;
            float fishY = float.NaN, fishAhead = 0f;
            if (visit != null) aim = route.SpotPosition(visit);
            else if (ChaseFish)
                for (int i = firstFish; i < fish.Count && fish[i].z < s.position.z + (Style == PilotStyle.Casual ? 38f : 75f); i++)
                {
                    if (taken[i] || fish[i].z < s.position.z + 5f) continue;
                    float dz = fish[i].z - s.position.z;
                    if (Mathf.Abs(fish[i].x - s.position.x) > dz * 0.6f + 1f || Mathf.Abs(fish[i].y - 1.1f - s.position.y) > dz * 0.7f + 2f) continue;
                    aim = fish[i]; fishY = fish[i].y - 1.1f; fishAhead = dz;
                    break;
                }
            float across = (aim.x - route.CenterX(aim.z)) - (s.position.x - route.CenterX(s.position.z));
            float want = route.TangentYaw(s.position.z) + Mathf.Atan2(across, Mathf.Max(4f, aim.z - s.position.z)) * Mathf.Rad2Deg;
            float steer = Mathf.Clamp(Mathf.DeltaAngle(s.yaw, want) / 14f, -1f, 1f);

            if (!s.Airborne)
            {
                // Tahan sejak permukaan menurun, lepas tepat sebelum puncak ombak berikutnya.
                float lead = s.speed * (Reaction + 0.05f);
                Vector3 p = s.position + s.Forward * lead;
                float ahead = SlopeAt(p, s.Forward);
                if (ahead < -0.02f) diving = true;
                else if (diving && s.surfaceSlope > 1f && ahead < 0.03f) diving = false;
            }
            else if (s.mode == GlideMode.Launch) diving = false;
            else diving = AirDive(s, visit, fishY, fishAhead);
            if (Style == PilotStyle.Casual)
            {
                // Setiap dua detik ada peluang sepertiga untuk tidak menyentuh apa-apa.
                if (time >= mashUntil) { lazy = random.NextDouble() < 0.33; mashUntil = time + 2f; }
                if (lazy) return default;
            }
            return new GlideInput { steer = steer, dive = diving };
        }

        bool AirDive(in GlideState s, SpotDefinition visit, float fishY, float fishAhead)
        {
            float pullOut = 5f + Mathf.Max(0f, s.speed - 18f) * 0.75f;
            if (s.altitude < pullOut && (visit == null || visit != LandOn)) return false;
            if (visit != null)
            {
                bool land = visit == LandOn;
                if (Array.IndexOf(route.Mission.thermals, visit) >= 0) return false;
                Vector3 goal = land ? route.SpotPosition(visit) : KittenPoint(route, visit);
                float dz = goal.z - s.position.z;
                if (land)
                {
                    // Garis lurus ke sasaran: ketuk-ketuk supaya sudut lintasan mengikutinya.
                    float line = Mathf.Atan2(s.position.y - goal.y + 1.5f, Mathf.Max(1f, dz - 4f + LandShift)) * Mathf.Rad2Deg;
                    return line > (diving ? 7f : 11f) && s.pitch > -line - 1f;
                }
                // Menukik bila melayang biasa akan lewat di atasnya.
                float above = s.position.y - goal.y;
                return above > (diving ? 3f : 7f) && above > dz * (diving ? 0.09f : 0.14f);
            }
            if (Style == PilotStyle.Floaty || route.Updraft(s.position) > 0.5f) return false;
            if (!float.IsNaN(fishY) && fishAhead > 8f)
            {
                float line = (fishY - s.position.y) / fishAhead;
                if (line < -0.22f) return true;
                if (line > -0.12f && fishAhead < 40f) return false;
            }
            return diving ? s.speed < 38f : s.altitude > 17f && s.speed < 19.5f && s.modeTime > 0.5f;
        }

        float SlopeAt(Vector3 p, Vector3 dir) =>
            (route.SurfaceHeight(p.x + dir.x * 0.5f, p.z + dir.z * 0.5f) - route.SurfaceHeight(p.x - dir.x * 0.5f, p.z - dir.z * 0.5f));

        static float Flat(Vector3 a, Vector3 b) { float x = a.x - b.x, z = a.z - b.z; return Mathf.Sqrt(x * x + z * z); }

        static float SegmentDistance(Vector3 a, Vector3 b, Vector3 p)
        {
            Vector3 ab = b - a; float t = ab.sqrMagnitude < 1e-6f ? 0f : Mathf.Clamp01(Vector3.Dot(p - a, ab) / ab.sqrMagnitude);
            return Vector3.Distance(p, a + ab * t);
        }
    }
}
