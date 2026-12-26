using System;
using System.Collections.Generic;
using System.Linq;
using Example.Core;
using UnityEngine;

namespace Example.Tests
{
    /// <summary>
    /// Checks one mission in a single pass: every pilot is simulated once, then each rule writes its complaint
    /// to Problems with the rule's name. Used by MissionContentTests.
    /// </summary>
    public sealed class MissionAudit
    {
        public enum Rule { Text, Structure, Surface, Channel, Landmark, Duration, Lanes, Kittens, Secret, Target, Goal }

        public readonly MissionDefinition Mission;
        public readonly RouteProfile Route;
        public readonly List<Vector3> Fish;
        public readonly CourseField Course;
        public readonly List<(Rule rule, string text)> Problems = new List<(Rule, string)>();

        /// <summary>The fish trail pilot (RoutePilot), used for the play duration.</summary>
        public float GuideDuration;
        public PilotRun Skilful, Casual, Floaty, Passive, Left, Right, SecretRun, CollectRun, TargetRun, SkyRun;
        /// <summary>Player height when passing the landmark (Skilful) and the distance at which it is first clearly visible.</summary>
        public float LandmarkPassAltitude = -1f, LandmarkSeenFrom = -1f;

        readonly GlideTuning tuning;
        static readonly string[] Crossing = { "root_bridge", "karst_gate" };
        static readonly string[] OnIsland = { "ancient_tree", "lighthouse" };
        static readonly string[][] LandmarksOf =
        {
            new[] { "ancient_tree", "root_bridge" }, new[] { "inverted_waterfall", "karst_gate" }, new[] { "paus", "lighthouse" }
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

        /// <summary>Several reasonable ways to approach a point, like a player trying again; stops at the first that works.</summary>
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
            if (m.id != $"w{m.world}_m{m.index:00}") Fail(Rule.Text, "id does not match world/index");
            foreach (var s in new[] { m.titleId, m.titleEn }) if (string.IsNullOrWhiteSpace(s) || s.Length > 26) Fail(Rule.Text, $"title empty or too long: '{s}'");
            foreach (var s in new[] { m.briefId, m.briefEn }) if (string.IsNullOrWhiteSpace(s) || s.Length > 92 || s.Contains("\u2014")) Fail(Rule.Text, $"summary empty or too long ({s?.Length}): '{s}'");
            if (!NpcIds.All.Contains(m.recipient)) Fail(Rule.Text, $"receiver {m.recipient}");
            if (!KittenIds.All.Contains(m.secret?.id)) Fail(Rule.Text, $"secret {m.secret?.id}");
            if (m.kittens.Any(k => KittenIds.All.Contains(k.id)) || m.kittens.Select(k => k.id).Distinct().Count() != m.kittens.Length) Fail(Rule.Text, "kitten id clash");
            if (m.kittens.Length != (m.type == "kittens" ? 3 : 0)) Fail(Rule.Text, "kitten count");
            if ((m.type == "landing") != (m.target != null && m.target.Exists)) Fail(Rule.Text, "a target is only for landing missions");
            if (m.type != "delivery" && m.type != "landing" && m.type != "kittens") Fail(Rule.Text, $"type {m.type}");
        }

        void CheckStructure()
        {
            bool first = Mission.id == "w1_m01";
            if (first ? Route.Length < 4000f || Route.Length > 6500f : Route.Length < 8500f || Route.Length > 14000f) Fail(Rule.Structure, $"length {Route.Length:0} m");
            if (Route.Falls.Length == 0) Fail(Rule.Structure, "no waterfall");
            foreach (var f in Route.Falls)
                if (f.z + RouteProfile.FallsLength > Route.Length - Route.FinishZone - 90f) Fail(Rule.Structure, $"waterfall at {f.z:0} too close to the end zone");
            foreach (var s in Mission.islands.Concat(Mission.thermals).Concat(Mission.kittens).Append(Mission.secret).Append(Mission.landmark))
                if (s.z < 40f || s.z > Route.Length - Route.FinishZone || Mathf.Abs(s.offset) > 0.9f) Fail(Rule.Structure, $"point at z={s.z:0} outside the path");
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
            if (worst > 0.07f) Fail(Rule.Surface, $"water break {worst:0.000} at {worstZ:0}");
            if (steep > 0.34f) Fail(Rule.Surface, $"waves too steep {steep:0.00}");
            if (bend > 0.02f) Fail(Rule.Surface, $"bend too sharp {bend:0.000} at {bendZ:0}");
        }

        void CheckChannel()
        {
            for (float z = 10f; z < Route.Length + 20f; z += 3f)
            {
                float c = Route.CenterX(z), half = Route.HalfWidth(z);
                if (!Route.IsWater(c, z)) { Fail(Rule.Channel, $"land pokes into the middle of the river at {z:0}"); return; }
                float run = 0f, widest = 0f;
                for (float x = c - half; x <= c + half; x += 1f) { run = Route.IsWater(x, z) ? run + 1f : 0f; widest = Mathf.Max(widest, run); }
                if (widest < Mathf.Min(16f, half * 1.1f)) { Fail(Rule.Channel, $"channel only {widest:0} m at {z:0}"); return; }
            }
        }

        void CheckLandmark()
        {
            var mark = Mission.landmark;
            if (mark == null || !LandmarksOf[Mission.world - 1].Contains(mark.id)) { Fail(Rule.Landmark, $"landmark {mark?.id}"); return; }
            float half = Route.HalfWidth(mark.z);
            if (Crossing.Contains(mark.id))
            {
                if (mark.offset != 0f || half < 40f || half > 60f) Fail(Rule.Landmark, $"{mark.id} must be centred, width {half:0}");
                if (Mission.islands.Any(i => Mathf.Abs(i.z - mark.z) < i.radius + 40f)) Fail(Rule.Landmark, "an island blocks the arch");
            }
            else
            {
                if (Mathf.Abs(mark.offset) < 0.5f || Mathf.Abs(mark.offset) > 0.7f) Fail(Rule.Landmark, $"offset {mark.offset}");
                bool island = Mission.islands.Any(i => Mathf.Abs(i.z - mark.z) < 4f && Mathf.Abs(i.offset - mark.offset) < 0.05f && i.radius >= 22f);
                bool crowded = Mission.islands.Any(i => Vector3.Distance(Route.SpotPosition(i), Route.SpotPosition(mark)) < i.radius + 25f);
                if (OnIsland.Contains(mark.id) ? !island : crowded) Fail(Rule.Landmark, "landmark island");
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
                if (seen < 0f) Fail(Rule.Landmark, $"not visible from the air ({(run == Skilful ? "skilled" : "passive")})");
                else if (run == Skilful) LandmarkSeenFrom = seen;
            }
            LandmarkPassAltitude = AltitudeAt(Skilful, mark.z);
            if (Crossing.Contains(mark.id) && LandmarkPassAltitude > 40f) Fail(Rule.Landmark, $"the player passes at {LandmarkPassAltitude:0} m, above the arch");
        }

        static float AltitudeAt(PilotRun run, float z)
        {
            foreach (var s in run.samples) if (s.state.position.z >= z) return s.state.altitude;
            return 0f;
        }

        /// <summary>Within the portrait frame (half horizontal angle about 16 degrees) and not hidden by a hill.</summary>
        bool Visible(in GlideState s)
        {
            Vector3 eye = s.position + Vector3.up * 3f, goal = Route.SpotPosition(Mission.landmark, 25f);
            float yaw = Mathf.Atan2(goal.x - eye.x, goal.z - eye.z) * Mathf.Rad2Deg;
            if (Mathf.Abs(Mathf.DeltaAngle(s.yaw, yaw)) > 19f) return false; // the camera is wider now (62-80 degrees vertical)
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
            if (GuideDuration < min || GuideDuration > max) Fail(Rule.Duration, $"guide pilot {GuideDuration:0} s");
            if (Casual.duration < min || Casual.duration > max + 10f) Fail(Rule.Duration, $"casual player {Casual.duration:0} s");
            // A skilled player uses boost, so may be much faster.
            if (Skilful.duration < min * 0.6f || Passive.duration > max + 30f) Fail(Rule.Duration, $"skilled {Skilful.duration:0}, passive {Passive.duration:0} s");

            foreach (var (name, run) in new[] { ("skilled", Skilful), ("casual", Casual), ("floating", Floaty), ("passive", Passive), ("left", Left), ("right", Right), ("secret", SecretRun) })
                if (!run.finished || run.longestStuck > 2f) Fail(Rule.Lanes, $"{name} stuck {run.longestStuck:0.0} s");

            if (!SecretRun.secret) Fail(Rule.Secret, "not reachable");
            if (Passive.secret || Skilful.secret) Fail(Rule.Secret, "found without searching");
            if (CollectRun != null && CollectRun.kittens < m.kittens.Length) Fail(Rule.Kittens, $"only {CollectRun.kittens} kittens reachable");
            if (CollectRun != null && Passive.kittens >= m.kittens.Length) Fail(Rule.Kittens, "all collected without steering");
            if (TargetRun != null && TargetRun.bullseye < 0f) Fail(Rule.Target, "cannot land on the target");

            bool achievable = new[] { Skilful, Floaty, SkyRun, SecretRun, CollectRun, TargetRun }.Any(r => r != null && r.GoalMet(m));
            if (!achievable) Fail(Rule.Goal, $"{m.optionalGoal.type} {m.optionalGoal.count} not reached (skilled: fish {Skilful.fish}, combo {Skilful.maxCombo}, smooth {Skilful.smooth}, air {Mathf.Max(SkyRun.airTime, Floaty.airTime):0})");
            if (Passive.GoalMet(m)) Fail(Rule.Goal, $"{m.optionalGoal.type} {m.optionalGoal.count} reached without playing");
        }
    }
}
