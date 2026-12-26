using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Example.Tests
{
    /// Checks the generated course itself: every lesson can be finished and every lane is really drivable.
    public sealed class CourseTests
    {
        const float Step = .01f;
        const int NotGround = ~(1 << 9);
        VehicleRig car;
        TrainingCourse course;
        SimulationMode simulationMode;

        [OneTimeSetUp]
        public void LoadCourse()
        {
            simulationMode = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            EditorSceneManager.OpenScene("Assets/Scenes/Example.unity");
            car = Object.FindAnyObjectByType<VehicleRig>();
            course = Object.FindAnyObjectByType<TrainingCourse>();
            course.SetStreetActive(false);
            car.Initialize();
            car.Assistance = Assistance.Learning;
            Physics.SyncTransforms();
        }

        [OneTimeTearDown]
        public void RestorePhysics() => Physics.simulationMode = simulationMode;

        [Test]
        public void EveryBayCanBeParkedByFollowingItsGuide([NUnit.Framework.Range(0, 7)] int index)
        {
            ParkingBay bay = course.parking[index];
            car.ResetAt(TrainingCourse.At(bay.start), Transmission.Automatic, true);
            var pilot = new ParkingPilot(ParkingPlan.For(bay, car.spec.wheelbase));
            float time = 0, held = 0, closest = float.MaxValue;
            string touched = null;
            for (; time < 90 && held < 1; time += Step)
            {
                car.Input = pilot.Drive(car, Step);
                car.StepPhysics(Step);
                Physics.Simulate(Step);
                touched ??= Touching(car.transform, 0);
                if (closest > .05f && Touching(car.transform, closest is float.MaxValue ? .3f : closest - .05f) != null)
                    closest = closest is float.MaxValue ? .3f : closest - .05f;
                held = pilot.Finished && car.Handbrake && car.SpeedKph < .65f && Inside(bay) ? held + Step : 0;
            }
            Vector3 rest = bay.target.InverseTransformPoint(car.transform.position);
            TestContext.WriteLine($"{bay.title}: {time:0} s, position {rest:F2}, closest distance < {(closest is float.MaxValue ? "notStarted ada" : closest.ToString("0.00"))}, leg {pilot.LegIndex}/{pilot.Plan.Legs.Count}");
            Assert.That(touched, Is.Null, "The demo touched something");
            Assert.That(held, Is.GreaterThanOrEqualTo(1), $"The car is not parked. Position {rest:F2}, heading {bay.target.InverseTransformDirection(car.transform.forward):F2}");
        }

        bool Inside(ParkingBay bay)
        {
            bool inside = bay.Aligned(car.transform.forward);
            for (int i = 0; i < 4; i++) inside &= bay.Contains(car.WheelPosition(i), .14f);
            return inside && bay.Contains(car.transform.position + car.transform.forward * VehicleRig.HalfLength, 0) &&
                   bay.Contains(car.transform.position - car.transform.forward * VehicleRig.HalfLength, 0);
        }

        string Touching(Transform at, float margin) => Touching(at.position, at.rotation, new Vector2(VehicleRig.HalfWidth, VehicleRig.HalfLength), margin);

        string Touching(Vector3 position, Quaternion rotation, Vector2 half, float margin)
        {
            Collider[] hits = Physics.OverlapBox(position + rotation * new Vector3(0, .72f, 0), new Vector3(half.x + margin, .3f, half.y + margin), rotation, NotGround, QueryTriggerInteraction.Ignore);
            Collider hit = hits.FirstOrDefault(c => !c.transform.IsChildOf(car.transform));
            return hit ? $"{hit.transform.parent?.name}/{hit.name}" : null;
        }

        [Test]
        public void EveryStartIsClearAndInTheLeftLane()
        {
            var starts = course.freeStarts.Append(course.intro).Append(course.basics).Concat(course.parking.Select(bay => bay.start));
            foreach (Transform start in starts) Assert.That(Touching(start, .2f), Is.Null, start.name);
            foreach (Transform point in course.parking.SelectMany(bay => new[] { bay.start, bay.target }).Append(course.basics).Append(course.intro))
            {
                Assert.That(Physics.Raycast(point.position + Vector3.up * 20, Vector3.down, out RaycastHit hit, 30, 1 << 9), point.name);
                Assert.That(hit.collider.GetComponent<RoadSurface>().surface, Is.EqualTo(Surface.Asphalt).Or.EqualTo(Surface.Concrete), point.name);
            }
            foreach (Transform start in course.freeStarts)
            {
                Assert.That(RoadMap.TryLane(start.position, start.forward, out float right), start.name);
                Assert.That(right, Is.InRange(-3.4f, -1), start.name);
            }
        }

        [Test]
        public void TrafficKeepsLeftAndItsRoadsAreFree()
        {
            foreach (TrafficAgent agent in course.traffic)
                FollowsLeftLane(agent.route.Append(agent.route[0]).ToList(), new Vector2(agent.halfWidth, agent.front), agent.name);
        }

        [Test]
        public void GuidedRouteKeepsLeftAndEndsAtItsGoal()
        {
            var guide = new RouteGuide();
            FollowsLeftLane(guide.Path, new Vector2(VehicleRig.HalfWidth, VehicleRig.HalfLength), "Guided route");
            var turns = new List<RouteTurn>();
            guide.Reset();
            foreach (Vector3 point in guide.Path)
            {
                if (!guide.Finished && (turns.Count == 0 || turns.Count <= guide.StepNumber)) turns.Add(guide.Turn);
                guide.Update(point);
                Assert.That(guide.OffRoute, Is.False);
            }
            Assert.That(guide.Finished);
            Assert.That(turns.Count, Is.EqualTo(guide.StepCount));
        }

        void FollowsLeftLane(IReadOnlyList<Vector3> path, Vector2 half, string name)
        {
            int measured = 0;
            for (int i = 1; i < path.Count; i++)
            {
                Vector3 leg = path[i] - path[i - 1];
                leg.y = 0;
                if (leg.magnitude < .01f) continue;
                Quaternion heading = Quaternion.LookRotation(leg);
                for (float at = 0; at < leg.magnitude; at += 1)
                {
                    Vector3 point = path[i - 1] + leg.normalized * at;
                    string hit = Touching(point, heading, half, .1f);
                    Assert.That(hit, Is.Null, $"{name} at {point:F1}");
                    if (!RoadMap.TryLane(point, leg.normalized, out float right)) continue;
                    measured++;
                    Assert.That(right, Is.InRange(-4.5f, -.9f), $"{name} at {point:F1}");
                }
            }
            Assert.That(measured, Is.GreaterThan(100), name);
        }

        [TestCase(-10, -9, -2.6f, true, TestName = "From the south, crossing the line in the left lane")]
        [TestCase(10, 9, 2.6f, true, TestName = "From the north, crossing the line in the left lane")]
        [TestCase(-9, -10, -2.6f, false, TestName = "Reversing off the line is not a violation")]
        [TestCase(-10, -9, 2.6f, false, TestName = "Leaving the junction in the opposite lane is not a violation")]
        public void RedLight(float before, float after, float lane, bool expected) =>
            Assert.That(course.junction.CrossedRed(before, after, lane, SignalColor.Red), Is.EqualTo(expected));

        [Test]
        public void TurnSignalCancelsAfterTheTurn()
        {
            car.ResetAt(TrainingCourse.At(course.physicsDry), Transmission.Automatic, true);
            car.ToggleHandbrake();
            car.ToggleSignal(1);
            car.Body.linearVelocity = car.transform.forward * 3;
            Drive(1.6f, new DriverInput(.75f, .1f, 0, 0));
            Assert.That(car.Signal, Is.EqualTo(1), "The signal must stay on during the turn");
            Drive(1.2f, new DriverInput(0, .1f, 0, 0));
            Assert.That(car.Signal, Is.Zero);
        }

        void Drive(float seconds, DriverInput input)
        {
            for (float t = 0; t < seconds; t += Step)
            {
                car.Input = input;
                car.StepPhysics(Step);
                Physics.Simulate(Step);
            }
        }

        [Test]
        public void SpeedLimitsMatchTheZones()
        {
            Assert.That(course.freeStarts.Select(start => TrainingCourse.SpeedLimit(course.Zone(start.position))), Is.EqualTo(new[] { 50, 30, 80, 30 }));
        }

        [Test]
        public void EverySpokenLineHasARecording()
        {
            string code = string.Concat(Directory.GetFiles("Assets/Driving", "*.cs", SearchOption.AllDirectories)
                .Where(path => !path.Contains("/Tests/")).Select(File.ReadAllText));
            var keys = System.Text.RegularExpressions.Regex.Matches(code, "Say\\(\"([a-z_0-9]+)\",|\"(nav_[a-z]+|step_[a-z]+|stall_[a-z]+)\"")
                .Select(match => match.Groups[1].Success ? match.Groups[1].Value : match.Groups[2].Value)
                .Concat(System.Enum.GetNames(typeof(IntroTask)).Select(name => "intro_" + name.ToLowerInvariant()))
                .Concat(new[] { "intro_gears_auto", "intro_prepare_auto", "speed_30", "speed_50", "speed_80" })
                .Concat(Enumerable.Range(0, 8).Select(i => "park_" + i)).Distinct().Where(key => key != "tilt").ToArray();
            Assert.That(keys.Length, Is.GreaterThan(50));
            Assert.That(keys.Where(key => !Resources.Load<AudioClip>("Coach/" + key)), Is.Empty);
        }
    }
}
