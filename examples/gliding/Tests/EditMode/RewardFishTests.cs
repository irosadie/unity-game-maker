using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Example.Core;
using UnityEngine;

namespace Example.Tests
{
    public class RewardFishTests
    {
        static (RouteProfile route, GlideTuning tuning, CourseField course, List<RewardPoint> fish) Build()
        {
            var route = new RouteProfile(MissionCatalog.All[0]);
            var tuning = ScriptableObject.CreateInstance<GlideTuning>();
            var course = CoursePlanner.Plan(route, tuning, FishPlanner.Plan(route, tuning));
            return (route, tuning, course, RewardFish.Plan(route, tuning, course));
        }

        [Test]
        public void EveryRampAndPortalCarriesManyFish()
        {
            var (route, _, course, fish) = Build();
            for (int i = 0; i < course.Items.Count; i++)
            {
                var item = course.Items[i];
                if (item.kind != CourseKind.Ramp && item.kind != CourseKind.Ring) continue;
                if (item.position.z > route.Length - route.FinishZone - 90f) continue;
                var mine = fish.Where(f => f.item == i).ToList();
                Assert.That(mine.Count, Is.GreaterThanOrEqualTo(9), $"{item.kind} z={item.position.z}");
                // Above a jump ramp the arrangement really rises into the air.
                if (item.kind == CourseKind.Ramp)
                    Assert.That(mine.Max(f => f.position.y - item.position.y), Is.GreaterThan(5f));
            }
            foreach (var f in fish) Assert.That(f.position.y, Is.GreaterThan(route.SurfaceHeight(f.position.x, f.position.z) + 0.5f));
        }

        [Test]
        public void SmallHopStillCountsOnTheRamp()
        {
            var (route, tuning, course, _) = Build();
            var ramp = course.Items.Find(i => i.kind == CourseKind.Ramp);
            var motor = new GlideMotor(route, tuning) { Course = new CourseField(new[] { ramp }) };
            int entered = 0;
            motor.Ramped += _ => entered++;
            motor.Place(ramp.position + Vector3.up * 1.8f - Quaternion.Euler(0f, ramp.yaw, 0f) * Vector3.forward * 4f, ramp.yaw, 40f);
            Assert.That(motor.State.Airborne, Is.True);
            for (int step = 0; step < 60; step++) motor.Step(default, GlideMotor.StepSize);
            Assert.That(entered, Is.EqualTo(1));
        }

        [Test]
        public void JumpingFromTheRampFliesThroughItsArc()
        {
            var (route, tuning, course, fish) = Build();
            int index = course.Items.FindIndex(i => i.kind == CourseKind.Ramp);
            var ramp = course.Items[index];
            var arc = fish.Where(f => f.item == index).Select(f => f.position).ToList();

            var motor = new GlideMotor(route, tuning) { Course = new CourseField(new[] { ramp }) };
            motor.Place(ramp.position - Quaternion.Euler(0f, ramp.yaw, 0f) * Vector3.forward * 6f, ramp.yaw, 25f);
            var near = new bool[arc.Count];
            for (int step = 0; step < 360; step++)
            {
                motor.Step(default, GlideMotor.StepSize);
                for (int i = 0; i < arc.Count; i++)
                    near[i] |= Vector3.Distance(motor.State.position + Vector3.up * 1.1f, arc[i]) < 2.9f;
            }
            Assert.That(near.Count(n => n), Is.GreaterThanOrEqualTo(arc.Count * 8 / 10));
        }
    }
}
