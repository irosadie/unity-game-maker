using System.Collections.Generic;
using NUnit.Framework;
using __NS__.Core;
using UnityEngine;

namespace __NS__.Tests
{
    /// <summary>Each formula is compared with a small-step simulation or a geometric property, never with itself.</summary>
    public class FormulasTests
    {
        [Test]
        public void SmoothingIsTheSameAtEveryFrameRate()
        {
            float After(int fps) { float v = 0f; for (int i = 0; i < fps; i++) v = Formulas.Damp(v, 1f, 3f, 1f / fps); return v; }
            Assert.That(After(30), Is.EqualTo(After(120)).Within(1e-4f));
        }

        [Test]
        public void JumpMatchesASteppedFlight()
        {
            const float g = 14f, dt = 1f / 2000f; float v = Formulas.JumpSpeed(3f, g), y = 0f, vy = v, top = 0f, time = 0f;
            while (y > -2f) { y += vy * dt - g * dt * dt / 2f; vy -= g * dt; top = Mathf.Max(top, y); time += dt; }
            Assert.That(top, Is.EqualTo(3f).Within(0.01f)); Assert.That(time, Is.EqualTo(Formulas.AirTime(v, g, 2f)).Within(0.01f));
            Assert.That(Formulas.AirTime(v, g, -4f), Is.Zero, "The landing spot is above the jump's peak.");
        }

        [Test]
        public void BrakingSpeedStopsAtTheLine()
        {
            const float a = 6f, dt = 0.001f; float left = 30f, speed = Formulas.SafeSpeed(left, a);
            Assert.That(Formulas.StoppingDistance(speed, a), Is.EqualTo(30f).Within(1e-3f));
            while (speed > 0f) { left -= speed * dt; speed -= a * dt; }
            Assert.That(left, Is.EqualTo(0f).Within(0.05f));
        }

        [Test]
        public void FrontWheelsShareOneTurningCentre()
        {
            const float wheelbase = 2.45f, track = 1.39f;
            foreach (float steer in new[] { 34f, 8f, -20f })
            {
                var (left, right) = Formulas.Ackermann(steer, wheelbase, track);
                float fromLeft = wheelbase / Mathf.Tan(left * Mathf.Deg2Rad) - track / 2f, fromRight = wheelbase / Mathf.Tan(right * Mathf.Deg2Rad) + track / 2f;
                Assert.That(fromLeft, Is.EqualTo(fromRight).Within(0.01f));
                Assert.That(Mathf.Abs(steer > 0f ? right : left), Is.GreaterThan(Mathf.Abs(steer > 0f ? left : right)), "The inner wheel is sharper.");
            }
        }

        [Test]
        public void ArcsCloseIntoACircle([Values(1, -1)] int side)
        {
            var pose = new Pose(Vector3.zero, Quaternion.Euler(0f, 30f, 0f));
            for (int i = 0; i < 8; i++) pose = Formulas.Along(pose, side / 5f, 2f * Mathf.PI * 5f / 8f);
            Assert.That(pose.position.magnitude, Is.LessThan(0.01f));
            Assert.That(Formulas.Along(Pose.identity, 1e-6f, 10f).position.z, Is.EqualTo(10f).Within(1e-3f), "Nearly straight arc.");
        }

        [Test]
        public void RoundedCornersKeepTheirRadius([Values(40f, 90f, 130f)] float bend)
        {
            Vector3 away = Quaternion.Euler(0f, bend, 0f) * Vector3.forward;
            var line = Formulas.Rounded(new[] { Vector3.back * 60f, Vector3.zero, away * 60f }, 8f, 0.5f);
            float tightest = float.MaxValue;
            for (int i = 2; i < line.Count - 2; i++) // radius of the circle through three points = abc / 4 area
            {
                float a = Vector3.Distance(line[i - 1], line[i]), b = Vector3.Distance(line[i], line[i + 1]), c = Vector3.Distance(line[i - 1], line[i + 1]);
                float area = Vector3.Cross(line[i] - line[i - 1], line[i + 1] - line[i - 1]).magnitude / 2f;
                if (area > 1e-4f) tightest = Mathf.Min(tightest, a * b * c / (4f * area));
            }
            Assert.That(tightest, Is.EqualTo(8f).Within(0.1f));
        }

        [Test]
        public void EvenlySpacedPointsStayOnTheLine()
        {
            List<Vector3> points = Formulas.Evenly(new[] { Vector3.zero, Vector3.forward * 7.3f, Vector3.forward * 20f }, 1.5f);
            for (int i = 1; i < points.Count - 1; i++) Assert.That(points[i].z - points[i - 1].z, Is.EqualTo(1.5f).Within(1e-3f));
            Assert.That(points[points.Count - 1].z, Is.EqualTo(20f));
        }

        [Test]
        public void FollowerReturnsToTheLineWithoutWeaving([Values(1, -1)] int direction)
        {
            // The car starts 1 m beside the line and angled; the line is the z axis.
            float side = 1f, heading = 0.1f, worst = 0f; const float step = 0.01f;
            for (float s = 0f; s < 6f; s += step)
            {
                heading += Formulas.FollowCurvature(0f, side, heading, direction, 5f) * step * direction;
                side += Mathf.Sin(heading) * step * direction; worst = Mathf.Min(worst, side);
            }
            Assert.That(Mathf.Abs(side), Is.LessThan(0.1f)); Assert.That(worst, Is.GreaterThan(-0.05f), "Does not cross the line.");
        }

        [Test]
        public void FullLockAsksTheSameSidewaysPullAtAnySpeed()
        {
            const float wheelbase = 2.6f;
            foreach (float speed in new[] { 10f, 17f, 25f })
            {
                float steer = Formulas.SteerLimit(wheelbase, speed, 8.5f, 32f);
                Assert.That(speed * Formulas.TurnRate(wheelbase, speed, steer), Is.EqualTo(8.5f).Within(0.01f));
            }
            Assert.That(Formulas.SteerLimit(wheelbase, 3f, 8.5f, 32f), Is.EqualTo(32f), "Slow: full steering is allowed.");
        }

        [Test]
        public void TurnRateMatchesAVehicleRolledInSmallSteps()
        {
            // Bicycle model: the front axle moves along its wheel, the rear axle along the body.
            const float wheelbase = 2.6f, speed = 8f, dt = 0.0005f; Vector3 rear = Vector3.zero, front = Vector3.forward * wheelbase;
            for (float t = 0f; t < 0.5f; t += dt)
            {
                Vector3 heading = (front - rear).normalized; float frontSpeed = speed / Mathf.Cos(15f * Mathf.Deg2Rad);
                front += Quaternion.Euler(0f, 15f, 0f) * heading * (frontSpeed * dt); rear += heading * (speed * dt);
            }
            float turned = Vector3.SignedAngle(Vector3.forward, front - rear, Vector3.up) * Mathf.Deg2Rad;
            Assert.That(turned, Is.EqualTo(Formulas.TurnRate(wheelbase, speed, 15f) * 0.5f).Within(0.01f));
        }

        [Test]
        public void AimedArcPassesThroughThePoint([Values(-3f, 2f, 6f)] float x)
        {
            var point = new Vector3(x, 0f, 9f); float curvature = Formulas.AimCurvature(point), nearest = float.MaxValue;
            for (float s = 0f; s < 20f; s += 0.01f) nearest = Mathf.Min(nearest, Vector3.Distance(Formulas.Along(Pose.identity, curvature, s).position, point));
            Assert.That(nearest, Is.LessThan(0.02f));
        }

        [Test]
        public void HillIsSmoothAtItsFeetAndNoSteeperThanPromised()
        {
            const float height = 6f, length = 120f; float steepest = 0f;
            for (float z = 0f; z < length; z += 0.1f) steepest = Mathf.Max(steepest, (Formulas.Hill((z + 0.1f) / length, height) - Formulas.Hill(z / length, height)) / 0.1f);
            Assert.That(steepest, Is.EqualTo(Mathf.PI * height / length).Within(0.001f));
            Assert.That(Formulas.Hill(0.001f, height), Is.LessThan(0.001f)); Assert.That(Formulas.Hill(0.5f, height), Is.EqualTo(height).Within(1e-4f));
        }

        [Test]
        public void StableHashIsTheKnownFnvValueAndSpreadsDays()
        {
            Assert.That(Formulas.StableHash("a"), Is.EqualTo(0xE40C292Cu), "Standard 32-bit FNV-1a value.");
            var count = new int[4];
            for (var day = new System.DateTime(2026, 1, 1); day.Year < 2028; day = day.AddDays(1)) count[Formulas.StableHash(day.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture)) % 4]++;
            foreach (int c in count) Assert.That(c, Is.InRange(120, 245), "730 days split over 4 missions.");
        }

        [Test]
        public void FootprintStopsVehiclesFromEnteringEachOtherButLetsThemOut()
        {
            Footprint At(float along, float across, float yaw = 0f) => new Footprint(along, across, 4.2f, 1.75f, yaw);
            Assert.That(At(0f, 0f).GapTo(At(10f, 0f)), Is.EqualTo(5.8f).Within(1e-4f));
            Assert.That(At(0f, -2f).SharesLane(At(10f, 2f)), Is.False); Assert.That(At(0f, -2f).SharesLane(At(10f, 1f, 38f)), Is.True, "An angled vehicle takes up the next lane.");
            Assert.That(At(6.5f, 0f).PushesInto(At(10f, 0f), At(5.5f, 0f)), Is.True);
            Assert.That(At(6.5f, 0f).PushesInto(At(10f, 0f), At(7f, 0f)), Is.False, "Backing out is always allowed.");
        }

        [Test]
        public void FieldOfViewConvertsBothWays()
        {
            float aspect = 20f / 9f, wide = Formulas.HorizontalFov(69f, aspect);
            Assert.That(wide, Is.EqualTo(113.6f).Within(0.1f)); Assert.That(Formulas.VerticalFov(wide, aspect), Is.EqualTo(69f).Within(0.01f));
            Assert.That(Formulas.FramingDistance(2f, 90f), Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void InputCurveHasADeadZoneAndFullTravel()
        {
            Assert.That(Formulas.Curve(1f, 1.5f, 50f, 1.34f), Is.Zero);
            Assert.That(Formulas.Curve(-50f, 1.5f, 50f, 1.34f), Is.EqualTo(-1f));
        }

        [Test]
        public void BikeRidesTheCircleItsTyresAllow([Values(2f, 6f, 14f)] float speed)
        {
            const float dt = 0.001f, sideways = 6.6f, tightest = 2.1f; float rate = Formulas.BikeTurnRate(speed, sideways, tightest), yaw = 0f, right = 0f; var p = Vector2.zero;
            while (yaw < Mathf.PI) { yaw += rate * dt; p += new Vector2(Mathf.Sin(yaw), Mathf.Cos(yaw)) * speed * dt; right = Mathf.Max(right, p.x); }
            Assert.That(right / 2f, Is.EqualTo(Mathf.Max(tightest, speed * speed / sideways)).Within(0.02f * right));
            // Correct lean: gravity and centrifugal force combined point straight along the bike's body.
            float lean = Formulas.LeanDegrees(speed, rate) * Mathf.Deg2Rad; Assert.That(9.81f * Mathf.Sin(lean), Is.EqualTo(speed * rate * Mathf.Cos(lean)).Within(1e-3f));
            Assert.That(Formulas.BikeTurnRate(0f, sideways, tightest), Is.Zero);
        }

        [Test]
        public void FollowingCarStopsWithoutTouchingAndKeepsItsGap()
        {
            const float dt = 0.02f; float gap = 60f, speed = 11f, least = gap;
            for (int i = 0; i < 3000; i++) { speed = Mathf.Max(0f, speed + Formulas.FollowAcceleration(speed, 11f, gap, 0f) * dt); gap -= speed * dt; least = Mathf.Min(least, gap); }
            Assert.That(least, Is.GreaterThan(1.2f)); Assert.That(speed, Is.LessThan(0.05f));
            gap = 30f; speed = 0f;
            for (int i = 0; i < 9000; i++) { speed = Mathf.Max(0f, speed + Formulas.FollowAcceleration(speed, 11f, gap, 7f) * dt); gap += (7f - speed) * dt; }
            Assert.That(speed, Is.EqualTo(7f).Within(0.05f)); Assert.That(gap, Is.EqualTo((1.5f + 7f * 1.15f) / Mathf.Sqrt(1f - Mathf.Pow(7f / 11f, 4f))).Within(0.1f));
        }

        [Test]
        public void RoadPassesItsStopsWithoutKnots()
        {
            var stops = new[] { Vector3.zero, new Vector3(4f, 0f, 0f), new Vector3(60f, 5f, 30f), new Vector3(66f, 5f, 34f), new Vector3(20f, 9f, 90f) }; var line = Formulas.Through(stops, 40);
            foreach (var s in stops) { float best = 99f; foreach (var p in line) best = Mathf.Min(best, Vector3.Distance(p, s)); Assert.That(best, Is.LessThan(0.01f)); }
            for (int i = 2; i < line.Count; i++) Assert.That(Vector3.Angle(line[i] - line[i - 1], line[i - 1] - line[i - 2]), Is.LessThan(25f), "A loop or a kink.");
        }
    }
}
