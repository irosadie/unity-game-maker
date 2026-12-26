using System;
using System.Collections.Generic;
using System.Linq;
using Acuan.Core;
using UnityEngine;

namespace Acuan.Tests
{
    /// <summary>
    /// Memeriksa satu misi sekali jalan: semua pilot disimulasikan satu kali, lalu setiap aturan menulis keluhannya
    /// ke Problems dengan nama aturannya. Dipakai MissionContentTests.
    /// </summary>
    public sealed class MissionAudit
    {
        public enum Rule { Text, Structure, Surface, Channel, Landmark, Duration, Lanes, Kittens, Secret, Target, Goal }

        public readonly MissionDefinition Mission;
        public readonly RouteProfile Route;
        public readonly List<Vector3> Fish;
        public readonly CourseField Course;
        public readonly List<(Rule rule, string text)> Problems = new List<(Rule, string)>();

        /// <summary>Pilot jejak ikan (RoutePilot), dipakai untuk lama main.</summary>
        public float GuideDuration;
        public PilotRun Skilful, Casual, Floaty, Passive, Left, Right, SecretRun, CollectRun, TargetRun, SkyRun;
        /// <summary>Tinggi pemain saat melewati landmark (Skilful) dan jarak pertama terlihat jelas.</summary>
        public float LandmarkPassAltitude = -1f, LandmarkSeenFrom = -1f;

        readonly GlideTuning tuning;
        static readonly string[] Crossing = { "jembatan_akar", "gerbang_karst" };
        static readonly string[] OnIsland = { "pohon_purba", "mercusuar" };
        static readonly string[][] LandmarksOf =
        {
            new[] { "pohon_purba", "jembatan_akar" }, new[] { "air_terjun_terbalik", "gerbang_karst" }, new[] { "paus", "mercusuar" }
        };

        public MissionAudit(MissionDefinition mission, GlideTuning tuning)
        {
            Mission = mission; this.tuning = tuning;
            Route = new RouteProfile(mission);
            Fish = FishPlanner.Plan(Route, tuning);
            Course = CoursePlanner.Plan(Route, tuning, Fish);
            Simulate();
            CheckText(); CheckStructure(); CheckSurface(); CheckChannel(); CheckLandmark(); CheckPlay();
        }

        void Fail(Rule rule, string text) => Problems.Add((rule, $"{Mission.id}: {text}"));
        MissionSim Pilot(PilotStyle style) => new MissionSim(Route, tuning, Fish) { Style = style, Course = Course, UseBoost = style == PilotStyle.Skilful };

        void Simulate()
        {
            GuideDuration = RoutePilot.Simulate(Route, tuning, new RoutePilot(Route) { Lane = z => 0.42f * Mathf.Sin(z * 0.012f) }, 1f)[^1].time;
            Skilful = Pilot(PilotStyle.Skilful).Run(true);
            Casual = Pilot(PilotStyle.Casual).Run();
            Floaty = Pilot(PilotStyle.Floaty).Run();
            Passive = Pilot(PilotStyle.Passive).Run(true);
            var left = Pilot(PilotStyle.Skilful); left.Lane = _ => -0.75f; left.ChaseFish = false; Left = left.Run();
            var right = Pilot(PilotStyle.Skilful); right.Lane = _ => 0.75f; right.ChaseFish = false; Right = right.Run();

            var sky = Pilot(PilotStyle.Floaty); sky.Visit.AddRange(Mission.thermals); SkyRun = sky.Run();
            SecretRun = Attempt(r => r.secret, Mission.secret);
            if (Mission.kittens.Length > 0) CollectRun = Attempt(r => r.kittens >= Mission.kittens.Length, Mission.kittens);
            if (Mission.target != null && Mission.target.Exists) TargetRun = Attempt(r => r.bullseye >= 0f && r.GoalMet(Mission), Mission.target);
        }

        /// <summary>Beberapa cara wajar mendatangi titik, seperti pemain yang mencoba lagi; berhenti pada yang pertama berhasil.</summary>
        PilotRun Attempt(Func<PilotRun, bool> done, params SpotDefinition[] spots)
        {
            bool landing = spots[0] == Mission.target;
            PilotRun best = null;
            for (int variant = 0; variant < 6; variant++)
            {
                var p = Pilot(variant == 1 || variant == 3 ? PilotStyle.Floaty : PilotStyle.Skilful);
                p.Visit.AddRange(spots);
                if (landing) { p.LandOn = spots[0]; p.LandShift = variant * 4f; }
                if (variant == 2 || variant == 3)
                    foreach (var th in Mission.thermals) if (!spots.Any(s => Mathf.Abs(s.z - th.z) < 25f)) p.Visit.Add(th);
                if (variant >= 4) p.ChaseFish = false;
                var run = p.Run();
                if (done(run)) return run;
                if (best == null || (landing && run.bullseye >= 0f && (best.bullseye < 0f || run.bullseye < best.bullseye)) || run.kittens > best.kittens) best = run;
            }
            return best;
        }

        void CheckText()
        {
            var m = Mission;
            if (m.id != $"w{m.world}_m{m.index:00}") Fail(Rule.Text, "id tidak cocok dengan world/index");
            foreach (var s in new[] { m.titleId, m.titleEn }) if (string.IsNullOrWhiteSpace(s) || s.Length > 26) Fail(Rule.Text, $"judul kosong atau terlalu panjang: '{s}'");
            foreach (var s in new[] { m.briefId, m.briefEn }) if (string.IsNullOrWhiteSpace(s) || s.Length > 92 || s.Contains("\u2014")) Fail(Rule.Text, $"ringkasan kosong atau terlalu panjang ({s?.Length}): '{s}'");
            if (!NpcIds.All.Contains(m.recipient)) Fail(Rule.Text, $"penerima {m.recipient}");
            if (!KittenIds.All.Contains(m.secret?.id)) Fail(Rule.Text, $"rahasia {m.secret?.id}");
            if (m.kittens.Any(k => KittenIds.All.Contains(k.id)) || m.kittens.Select(k => k.id).Distinct().Count() != m.kittens.Length) Fail(Rule.Text, "id adik kucing bentrok");
            if (m.kittens.Length != (m.type == "kittens" ? 3 : 0)) Fail(Rule.Text, "jumlah adik kucing");
            if ((m.type == "landing") != (m.target != null && m.target.Exists)) Fail(Rule.Text, "sasaran hanya untuk misi landing");
            if (m.type != "delivery" && m.type != "landing" && m.type != "kittens") Fail(Rule.Text, $"jenis {m.type}");
        }

        void CheckStructure()
        {
            bool first = Mission.id == "w1_m01";
            if (first ? Route.Length < 4000f || Route.Length > 6500f : Route.Length < 8500f || Route.Length > 14000f) Fail(Rule.Structure, $"panjang {Route.Length:0} m");
            if (Route.Falls.Length == 0) Fail(Rule.Structure, "tanpa air terjun");
            foreach (var f in Route.Falls)
                if (f.z + RouteProfile.FallsLength > Route.Length - Route.FinishZone - 90f) Fail(Rule.Structure, $"air terjun di {f.z:0} terlalu dekat zona akhir");
            foreach (var s in Mission.islands.Concat(Mission.thermals).Concat(Mission.kittens).Append(Mission.secret).Append(Mission.landmark))
                if (s.z < 40f || s.z > Route.Length - Route.FinishZone || Mathf.Abs(s.offset) > 0.9f) Fail(Rule.Structure, $"titik di z={s.z:0} di luar jalur");
        }

        void CheckSurface()
        {
            bool NearFalls(float z) => Route.Falls.Any(f => z > f.z - 4f && z < f.z + RouteProfile.FallsLength + 4f);
            float worst = 0f, worstZ = 0f, bend = 0f, bendZ = 0f, steep = 0f;
            for (float z = 3f; z < Route.Length; z += 1f)
            {
                float turn = Mathf.Abs(Route.CenterX(z + 2f) - 2f * Route.CenterX(z) + Route.CenterX(z - 2f)) / 4f;
                if (turn > bend) { bend = turn; bendZ = z; }
                if (NearFalls(z)) continue;
                steep = Mathf.Max(steep, Mathf.Abs(Route.WaterHeight(z + 1f) - Route.WaterHeight(z - 1f)) * 0.5f);
                float kink = Mathf.Abs(Route.WaterHeight(z + 1f) - 2f * Route.WaterHeight(z) + Route.WaterHeight(z - 1f));
                if (kink > worst) { worst = kink; worstZ = z; }
            }
            if (worst > 0.07f) Fail(Rule.Surface, $"patahan air {worst:0.000} di {worstZ:0}");
            if (steep > 0.34f) Fail(Rule.Surface, $"ombak terlalu curam {steep:0.00}");
            if (bend > 0.02f) Fail(Rule.Surface, $"tikungan terlalu tajam {bend:0.000} di {bendZ:0}");
        }

        void CheckChannel()
        {
            for (float z = 10f; z < Route.Length + 20f; z += 3f)
            {
                float c = Route.CenterX(z), half = Route.HalfWidth(z);
                if (!Route.IsWater(c, z)) { Fail(Rule.Channel, $"daratan menembus tengah sungai di {z:0}"); return; }
                float run = 0f, widest = 0f;
                for (float x = c - half; x <= c + half; x += 1f) { run = Route.IsWater(x, z) ? run + 1f : 0f; widest = Mathf.Max(widest, run); }
                if (widest < Mathf.Min(16f, half * 1.1f)) { Fail(Rule.Channel, $"alur hanya {widest:0} m di {z:0}"); return; }
            }
        }

        void CheckLandmark()
        {
            var mark = Mission.landmark;
            if (mark == null || !LandmarksOf[Mission.world - 1].Contains(mark.id)) { Fail(Rule.Landmark, $"landmark {mark?.id}"); return; }
            float half = Route.HalfWidth(mark.z);
            if (Crossing.Contains(mark.id))
            {
                if (mark.offset != 0f || half < 40f || half > 60f) Fail(Rule.Landmark, $"{mark.id} harus di tengah, lebar {half:0}");
                if (Mission.islands.Any(i => Mathf.Abs(i.z - mark.z) < i.radius + 40f)) Fail(Rule.Landmark, "pulau menutupi lengkungan");
            }
            else
            {
                if (Mathf.Abs(mark.offset) < 0.5f || Mathf.Abs(mark.offset) > 0.7f) Fail(Rule.Landmark, $"offset {mark.offset}");
                bool island = Mission.islands.Any(i => Mathf.Abs(i.z - mark.z) < 4f && Mathf.Abs(i.offset - mark.offset) < 0.05f && i.radius >= 22f);
                bool crowded = Mission.islands.Any(i => Vector3.Distance(Route.SpotPosition(i), Route.SpotPosition(mark)) < i.radius + 25f);
                if (OnIsland.Contains(mark.id) ? !island : crowded) Fail(Rule.Landmark, "pulau landmark");
            }
            foreach (var run in new[] { Skilful, Passive })
            {
                float seen = -1f;
                foreach (var s in run.samples)
                {
                    float ahead = mark.z - s.state.position.z;
                    if (ahead < 120f || ahead > 320f || !s.state.Airborne) continue;
                    if (Visible(s.state)) { seen = ahead; break; }
                }
                if (seen < 0f) Fail(Rule.Landmark, $"tidak terlihat dari udara ({(run == Skilful ? "mahir" : "pasif")})");
                else if (run == Skilful) LandmarkSeenFrom = seen;
            }
            LandmarkPassAltitude = AltitudeAt(Skilful, mark.z);
            if (Crossing.Contains(mark.id) && LandmarkPassAltitude > 40f) Fail(Rule.Landmark, $"pemain lewat setinggi {LandmarkPassAltitude:0} m, di atas lengkungan");
        }

        static float AltitudeAt(PilotRun run, float z)
        {
            foreach (var s in run.samples) if (s.state.position.z >= z) return s.state.altitude;
            return 0f;
        }

        /// <summary>Di dalam bingkai potret (setengah sudut mendatar sekitar 16 derajat) dan tidak terhalang bukit.</summary>
        bool Visible(in GlideState s)
        {
            Vector3 eye = s.position + Vector3.up * 3f, goal = Route.SpotPosition(Mission.landmark, 25f);
            float yaw = Mathf.Atan2(goal.x - eye.x, goal.z - eye.z) * Mathf.Rad2Deg;
            if (Mathf.Abs(Mathf.DeltaAngle(s.yaw, yaw)) > 19f) return false; // kamera kini lebih lebar (62-80 derajat tegak)
            for (int i = 1; i < 24; i++)
            {
                Vector3 p = Vector3.Lerp(eye, goal, i / 24f);
                if (Route.SurfaceHeight(p.x, p.z) > p.y) return false;
            }
            return true;
        }

        void CheckPlay()
        {
            var m = Mission;
            bool first = m.id == "w1_m01";
            float min = first ? 200f : 390f, max = first ? 360f : 850f;
            if (GuideDuration < min || GuideDuration > max) Fail(Rule.Duration, $"pilot penuntun {GuideDuration:0} dtk");
            if (Casual.duration < min || Casual.duration > max + 10f) Fail(Rule.Duration, $"pemain biasa {Casual.duration:0} dtk");
            // Pemain mahir memakai boost, jadi boleh jauh lebih cepat.
            if (Skilful.duration < min * 0.6f || Passive.duration > max + 30f) Fail(Rule.Duration, $"mahir {Skilful.duration:0}, pasif {Passive.duration:0} dtk");

            foreach (var (name, run) in new[] { ("mahir", Skilful), ("biasa", Casual), ("melayang", Floaty), ("pasif", Passive), ("kiri", Left), ("kanan", Right), ("rahasia", SecretRun) })
                if (!run.finished || run.longestStuck > 2f) Fail(Rule.Lanes, $"{name} tersangkut {run.longestStuck:0.0} dtk");

            if (!SecretRun.secret) Fail(Rule.Secret, "tidak terjangkau");
            if (Passive.secret || Skilful.secret) Fail(Rule.Secret, "didapat tanpa mencari");
            if (CollectRun != null && CollectRun.kittens < m.kittens.Length) Fail(Rule.Kittens, $"hanya {CollectRun.kittens} adik kucing terjangkau");
            if (CollectRun != null && Passive.kittens >= m.kittens.Length) Fail(Rule.Kittens, "semua didapat tanpa kemudi");
            if (TargetRun != null && TargetRun.bullseye < 0f) Fail(Rule.Target, "tidak bisa mendarat di sasaran");

            bool achievable = new[] { Skilful, Floaty, SkyRun, SecretRun, CollectRun, TargetRun }.Any(r => r != null && r.GoalMet(m));
            if (!achievable) Fail(Rule.Goal, $"{m.optionalGoal.type} {m.optionalGoal.count} tidak tercapai (mahir: ikan {Skilful.fish}, kombo {Skilful.maxCombo}, mulus {Skilful.smooth}, udara {Mathf.Max(SkyRun.airTime, Floaty.airTime):0})");
            if (Passive.GoalMet(m)) Fail(Rule.Goal, $"{m.optionalGoal.type} {m.optionalGoal.count} tercapai tanpa bermain");
        }
    }
}
