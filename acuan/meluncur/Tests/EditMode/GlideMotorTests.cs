using System.Collections.Generic;
using NUnit.Framework;
using Acuan.Core;
using UnityEngine;

namespace Acuan.Tests
{
    public sealed class GlideMotorTests
    {
        GlideTuning tuning;
        [SetUp] public void SetUp() => tuning = ScriptableObject.CreateInstance<GlideTuning>();
        [TearDown] public void TearDown() => Object.DestroyImmediate(tuning);

        static RouteProfile Drop(float height) => new RouteProfile(new MissionDefinition
        {
            id = "t", world = 1, seed = 1,
            segments = new[]
            {
                new SegmentDefinition { type = "calm", length = 80, halfWidth = 40 },
                new SegmentDefinition { type = "falls", drop = height, halfWidth = 60 },
                new SegmentDefinition { type = "lake", length = 3000, halfWidth = 90 }
            }
        });

        static void Run(GlideMotor m, float seconds, GlideInput input)
        {
            for (float t = 0; t < seconds; t += GlideMotor.StepSize) m.Step(input, GlideMotor.StepSize);
        }

        [Test] public void CanopyOpensAfterWaterfall_AndGlidesAtPrdRates()
        {
            var m = new GlideMotor(Drop(90), tuning);
            bool opened = false; m.CanopyOpened += () => opened = true;
            Run(m, 12f, default);
            Assert.IsTrue(opened);
            Assert.AreEqual(GlideMode.Glide, m.State.mode);
            float y = m.State.position.y;
            Run(m, 4f, default);
            Assert.AreEqual(1.2f, (y - m.State.position.y) / 4f, 0.25f, "laju turun");
            Assert.AreEqual(18f, m.State.speed, 1.2f, "kecepatan melayang");
        }

        [Test] public void SwoopGainsHeight_ButNeverMoreThanTheDiveCost()
        {
            var m = new GlideMotor(Drop(140), tuning);
            Run(m, 9f, default);
            float top = m.State.position.y;
            while (m.State.speed < 30f && m.State.Airborne) m.Step(new GlideInput { dive = true }, GlideMotor.StepSize);
            float low = m.State.position.y, high = low, bottom = low;
            for (float t = 0; t < 5f; t += GlideMotor.StepSize)
            {
                m.Step(default, GlideMotor.StepSize);
                if (m.State.position.y < bottom) { bottom = m.State.position.y; high = bottom; }
                high = Mathf.Max(high, m.State.position.y);
            }
            Assert.Greater(high - bottom, 12f, "ayunan terasa");
            Assert.Less(high, top, "energi tidak tercipta dari nol");
        }

        [Test] public void SteeringAssistKeepsAHandsOffPlayerOnTheRiver()
        {
            var problems = new System.Collections.Generic.List<string>();
            float sharpest = 0f;
            foreach (var mission in MissionCatalog.All)
            {
                var route = new RouteProfile(mission);
                var m = new GlideMotor(route, tuning);
                float worst = 0f, time = 0f;
                while (m.State.mode != GlideMode.Finished && time < 1500f)
                {
                    m.Step(default, GlideMotor.StepSize);
                    time += GlideMotor.StepSize;
                    float z = m.State.position.z;
                    worst = Mathf.Max(worst, Mathf.Abs(m.State.position.x - route.CenterX(z)) / Mathf.Max(1f, route.HalfWidth(z)));
                }
                for (float z = 0f; z < route.Length; z += 5f) sharpest = Mathf.Max(sharpest, Mathf.Abs(route.TangentYaw(z)));
                if (worst > 0.75f) problems.Add($"{mission.id}: melenceng {worst:0.00} dari setengah lebar");
            }
            Assert.IsEmpty(problems, string.Join("\n", problems));
            Assert.Greater(sharpest, 25f, "sungai harus benar-benar berkelok");
        }

        [Test] public void PassivePlayerAlwaysReachesTheEnd([Values(-1f, 0f, 1f)] float steer, [Values(false, true)] bool dive)
        {
            foreach (var mission in MissionCatalog.All)
            {
                var route = new RouteProfile(mission);
                var m = new GlideMotor(route, tuning);
                float time = 0f, lastZ = 0f, stuck = 0f;
                while (m.State.mode != GlideMode.Finished && time < 1500f)
                {
                    m.Step(new GlideInput { steer = steer, dive = dive }, GlideMotor.StepSize);
                    time += GlideMotor.StepSize;
                    if (m.State.position.z > lastZ + 0.5f) { lastZ = m.State.position.z; stuck = 0f; } else stuck += GlideMotor.StepSize;
                    Assert.Less(stuck, 3f, $"{mission.id} tersangkut di z={lastZ:0} (kemudi {steer}, tukik {dive})");
                    Assert.IsFalse(float.IsNaN(m.State.position.y));
                }
                Assert.AreEqual(GlideMode.Finished, m.State.mode, $"{mission.id} tidak sampai");
            }
        }

        [Test] public void MotionIsContinuous_AcrossWaterAndAir()
        {
            foreach (var mission in MissionCatalog.All)
            {
                var route = new RouteProfile(mission);
                List<RoutePilot.Sample> run = RoutePilot.Simulate(route, tuning, new RoutePilot(route), GlideMotor.StepSize);
                for (int i = 1; i < run.Count; i++)
                    Assert.Less((run[i].state.position - run[i - 1].state.position).magnitude, 0.6f, $"{mission.id} melompat di z={run[i].state.position.z:0}");
            }
        }

        [Test] public void FishAreAboveTheSurface()
        {
            foreach (var mission in MissionCatalog.All)
            {
                var route = new RouteProfile(mission);
                var fish = FishPlanner.Plan(route, tuning);
                Assert.Greater(fish.Count, 20, mission.id);
                foreach (var f in fish) Assert.Greater(f.y, route.SurfaceHeight(f.x, f.z) + 0.5f, mission.id);
            }
        }
    }

    public sealed class GestureReaderTests
    {
        const float Dt = 1f / 60f;
        [Test] public void HoldingStillDives()
        {
            var g = new GestureReader(); GlideInput i = default;
            for (int n = 0; n < 12; n++) i = g.Update(true, new Vector2(0.5f, 0.3f), Dt);
            Assert.IsTrue(i.dive); Assert.AreEqual(0f, i.steer);
            Assert.IsFalse(g.Update(false, default, Dt).dive);
        }
        [Test] public void QuickSideDragSteersWithoutDiving()
        {
            var g = new GestureReader(); GlideInput i = default;
            for (int n = 0; n < 20; n++) i = g.Update(true, new Vector2(0.5f + Mathf.Min(0.15f, n * 0.03f), 0.3f), Dt);
            Assert.IsFalse(i.dive); Assert.Greater(i.steer, 0.5f);
        }
        [Test] public void PullingDownWhileSteeringDives()
        {
            var g = new GestureReader(); GlideInput i = default;
            for (int n = 0; n < 6; n++) i = g.Update(true, new Vector2(0.5f + n * 0.03f, 0.3f), Dt);
            for (int n = 0; n < 6; n++) i = g.Update(true, new Vector2(0.65f, 0.3f - n * 0.03f), Dt);
            Assert.IsTrue(i.dive); Assert.Greater(i.steer, 0.5f);
        }
        [Test] public void TapToHoldLatches()
        {
            var g = new GestureReader { TapToHold = true };
            g.Update(true, new Vector2(0.5f, 0.3f), Dt); 
            Assert.IsTrue(g.Update(false, default, Dt).dive);
            g.Update(true, new Vector2(0.5f, 0.3f), Dt);
            Assert.IsFalse(g.Update(false, default, Dt).dive);
        }
    }

    public sealed class ComboTests
    {
        [Test] public void SplashHalvesButKeepsMax()
        {
            var c = new ComboTracker();
            for (int i = 0; i < 6; i++) c.AddLanding(LandingKind.Smooth);
            c.AddLanding(LandingKind.Splash);
            Assert.AreEqual(3, c.Value); Assert.AreEqual(6, c.Max);
            Assert.AreEqual(0.5f, ComboTracker.Bonus(100));
        }

        [Test]
        public void MarkerBallHitsOnItsLineButNotBesideOrBelow()
        {
            var item = new CourseItem { kind = CourseKind.MarkerBall, position = new Vector3(0f, 10f, 0f), halfWidth = 1.4f, halfHeight = 1.3f, halfDepth = 1.4f };
            Vector3 path = item.position + Vector3.up * 0.5f;
            Assert.That(item.Solid, Is.True);
            Assert.That(item.Reaches(path), Is.True);
            Assert.That(item.Reaches(path + Vector3.right * 3f), Is.False);
            Assert.That(item.Reaches(item.position + Vector3.down * 4f), Is.False);
        }
    }
}
