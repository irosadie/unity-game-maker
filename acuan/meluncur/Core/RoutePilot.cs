using System;
using System.Collections.Generic;
using UnityEngine;

namespace Acuan.Core
{
    /// <summary>Pemain otomatis. Dipakai untuk menaruh jejak ikan yang pasti terjangkau, tes, dan perekaman.</summary>
    public sealed class RoutePilot
    {
        readonly RouteProfile route;
        /// <summary>Lajur yang dituju: z -> offset (-1..1).</summary>
        public Func<float, float> Lane = _ => 0f;
        /// <summary>false = hanya mengemudi, tidak pernah menukik (pemain pasif).</summary>
        public bool UseDive = true;
        /// <summary>Bila diisi, pilot menghindari rintangan.</summary>
        public CourseField Course;
        bool diving;

        public RoutePilot(RouteProfile route) { this.route = route; }

        public GlideInput Decide(in GlideState s)
        {
            float look = Mathf.Max(16f, s.speed * 1.3f);
            float z = s.position.z + look;
            // Semua bidikan dihitung melintang terhadap sungai; kelokannya ditangani bantuan belok.
            float here = s.position.x - route.CenterX(s.position.z);
            float goal = Mathf.Clamp(Lane(z), -0.9f, 0.9f) * route.HalfWidth(z);
            goal = AroundIslands(goal, s.position.z, z);
            float reach = look;
            goal = AroundObstacles(goal, here, s.position, ref reach);
            float want = route.TangentYaw(s.position.z) + Mathf.Atan2(goal - here, reach) * Mathf.Rad2Deg;
            float steer = Mathf.Clamp(Mathf.DeltaAngle(s.yaw, want) / 18f, -1f, 1f);

            if (!UseDive) diving = false;
            else if (!s.Airborne)
            {
                // Tahan di turunan, lepas tepat sebelum puncak ombak berikutnya.
                float ahead = s.position.z + s.speed * 0.1f;
                float slope = (route.WaterHeight(ahead + 0.5f) - route.WaterHeight(ahead - 0.5f));
                if (slope < -0.02f) diving = true;
                else if (s.surfaceSlope > 1f && slope < 0.03f) diving = false;
            }
            else if (s.mode != GlideMode.Launch)
            {
                if (diving) diving = s.speed < 37f && s.altitude > 6f + (s.speed - 18f) * 0.8f;
                else diving = s.altitude > 17f && s.speed < 19f && s.modeTime > 0.9f && route.Updraft(s.position) < 0.5f;
            }
            else diving = false;
            return new GlideInput { steer = steer, dive = diving };
        }

        /// <summary>Bila garis ke tujuan menabrak rintangan keras, bidik sisinya.</summary>
        float AroundObstacles(float goal, float here, Vector3 from, ref float reach)
        {
            if (Course == null) return goal;
            for (int i = Course.FirstAt(from.z + 2f); i < Course.Items.Count && Course.Items[i].position.z < from.z + reach * 1.4f; i++)
            {
                var o = Course.Items[i];
                if (!o.Solid || Mathf.Abs(o.position.y - from.y - 1f) > o.halfHeight + 4f) continue;
                float ahead = o.position.z - from.z;
                float there = Mathf.Lerp(here, goal, ahead / reach);
                float middle = o.position.x - route.CenterX(o.position.z);
                float clear = o.halfWidth + 2.5f;
                if (Mathf.Abs(there - middle) >= clear) continue;
                reach = Mathf.Max(8f, ahead);
                return middle + (there >= middle ? clear : -clear);
            }
            return goal;
        }

        /// <summary>Menggeser lajur ke sisi pulau yang terdekat supaya jejak ikan tidak menabrak daratan.</summary>
        float AroundIslands(float goal, float from, float to)
        {
            foreach (var isl in route.Mission.islands)
            {
                if (isl.z + isl.radius < from || isl.z - isl.radius > to) continue;
                float half = route.HalfWidth(isl.z);
                float middle = isl.offset * half, clear = isl.radius + 4f;
                if (Mathf.Abs(goal - middle) >= clear) continue;
                float side = goal >= middle ? 1f : -1f;
                if (Mathf.Abs(middle + side * clear) > half * 0.88f) side = -side;
                goal = middle + side * clear;
            }
            return goal;
        }

        public struct Sample { public GlideState state; public float time; }

        public static List<Sample> Simulate(RouteProfile route, GlideTuning tuning, RoutePilot pilot, float every = 0.05f, float maxTime = 1500f)
        {
            var motor = new GlideMotor(route, tuning);
            var samples = new List<Sample>();
            float time = 0f, next = 0f;
            while (time < maxTime && motor.State.mode != GlideMode.Finished)
            {
                if (time >= next) { samples.Add(new Sample { state = motor.State, time = time }); next += every; }
                motor.Step(pilot.Decide(motor.State), GlideMotor.StepSize);
                time += GlideMotor.StepSize;
            }
            samples.Add(new Sample { state = motor.State, time = time });
            return samples;
        }
    }

    /// <summary>Menaruh ikan pada lintasan pilot, berkelompok berirama, di dua lajur saat jalur melebar.</summary>
    public static class FishPlanner
    {
        public static List<Vector3> Plan(RouteProfile route, GlideTuning tuning)
        {
            var fish = new List<Vector3>();
            var rng = new System.Random(route.Mission.seed + 17);
            float phase = (float)rng.NextDouble() * 6f;
            for (int lane = 0; lane < 2; lane++)
            {
                int side = lane;
                var pilot = new RoutePilot(route)
                {
                    Lane = z => side == 0
                        ? ThroughThermals(route.Mission, z, 0.42f * Mathf.Sin(z * 0.012f + phase))
                        : -0.62f * Mathf.Sin(z * 0.012f + phase) + 0.2f * Mathf.Sin(z * 0.031f)
                };
                Vector3 last = Vector3.negativeInfinity;
                int inGroup = 0; float gapUntil = 40f;
                foreach (var sample in RoutePilot.Simulate(route, tuning, pilot, 0.02f))
                {
                    var p = sample.state.position;
                    if (p.z < gapUntil || p.z > route.Length - 60f) continue;
                    bool wide = route.HalfWidth(p.z) > 34f;
                    if (side == 1 && !wide) continue;
                    float spacing = Mathf.Max(4f, sample.state.speed * 0.26f);
                    if ((p - last).sqrMagnitude < spacing * spacing) continue;
                    fish.Add(p + Vector3.up * 1.1f);
                    last = p;
                    if (++inGroup >= 7) { inGroup = 0; gapUntil = p.z + 45f + 35f * (float)rng.NextDouble(); }
                }
            }
            return fish;
        }

        /// <summary>Lajur utama menuntun pemain masuk ke angin naik.</summary>
        static float ThroughThermals(MissionDefinition mission, float z, float lane)
        {
            foreach (var th in mission.thermals)
                lane = Mathf.Lerp(lane, th.offset, Mathf.SmoothStep(1f, 0f, (Mathf.Abs(z - th.z) - th.radius * 0.6f) / 60f));
            return lane;
        }
    }
}
