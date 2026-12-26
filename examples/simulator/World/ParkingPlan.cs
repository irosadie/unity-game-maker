using System.Collections.Generic;
using UnityEngine;

namespace Example
{
    /// A parking manoeuvre made of straight pieces and constant-radius arcs that this car can really drive.
    /// Poses describe the middle of the rear axle on the ground plane.
    public sealed class ParkingPlan
    {
        public readonly struct Leg
        {
            public readonly float Length, Curvature;
            public readonly int Direction;
            public readonly string Hint, Voice;

            public Leg(float length, float curvature, int direction, string hint, string voice)
            {
                Voice = voice;
                Length = length;
                Curvature = curvature;
                Direction = direction;
                Hint = hint;
            }
        }

        const float Radius = 4.15f;
        readonly List<Leg> legs = new();
        readonly List<Pose> starts = new();
        public IReadOnlyList<Leg> Legs => legs;

        public static ParkingPlan For(ParkingBay bay, float wheelbase)
        {
            var plan = new ParkingPlan();
            float half = wheelbase / 2;
            Quaternion frame = Quaternion.Euler(0, bay.target.eulerAngles.y, 0);
            Vector3 start = Quaternion.Inverse(frame) * Flat(bay.start.position - bay.start.forward * half - bay.target.position);
            float goal = bay.reverse ? half : -half * Mathf.Cos(bay.target.eulerAngles.x * Mathf.Deg2Rad);
            plan.starts.Add(new Pose(Flat(bay.start.position - bay.start.forward * half), Quaternion.Euler(0, bay.start.eulerAngles.y, 0)));
            switch (bay.approach)
            {
                case ParkingApproach.Straight:
                    plan.Add(goal - start.z, 0, 1, "Drive straight ahead slowly until the whole car is in the bay", "step_forward");
                    break;
                case ParkingApproach.ReverseIn:
                    plan.Straight(-Radius - start.x, -1, ("Reverse straight until the door lines up with the bay", "step_reverse"), ("Drive straight past the bay", "step_pass"));
                    plan.Add(Radius * Mathf.PI / 2, 1 / Radius, -1, "Turn the wheel right, then reverse slowly", "step_right");
                    plan.Add(goal - (start.z + Radius), 0, -1, "Straighten the wheel and reverse until the car is in the bay", "step_straighten");
                    break;
                case ParkingApproach.ParallelLeft:
                    float angle = Mathf.Acos(1 + start.x / (2 * Radius));
                    // Stop towards the back of the bay so the nose swings clear of the car in front.
                    goal += Mathf.Clamp(bay.size.y / 2 - VehicleRig.HalfLength - .42f, 0, .8f);
                    float entry = goal - 2 * Radius * Mathf.Sin(angle);
                    plan.Straight(entry - start.z, -1, ("Reverse straight until the bumper lines up with the car in front", "step_bumper"), ("Move forward until level with the car in front", "step_alongside"));
                    plan.Add(Radius * angle, -1 / Radius, -1, "Turn the wheel left, then reverse slowly", "step_left");
                    plan.Add(Radius * angle, 1 / Radius, -1, "Counter-steer right while reversing slowly", "step_counter");
                    break;
            }
            return plan;
        }

        void Straight(float distance, int direction, (string text, string voice) hint, (string text, string voice) opposite)
        {
            if (Mathf.Abs(distance) < .05f) return;
            (string text, string voice) = distance > 0 ? hint : opposite;
            Add(Mathf.Abs(distance), 0, distance > 0 ? direction : -direction, text, voice);
        }

        void Add(float length, float curvature, int direction, string hint, string voice)
        {
            legs.Add(new Leg(length, curvature, direction, hint, voice));
            starts.Add(At(legs.Count - 1, length));
        }

        public Pose At(int leg, float distance)
        {
            Leg piece = legs[leg];
            Pose from = starts[leg];
            float travel = distance * piece.Direction;
            float yaw = from.rotation.eulerAngles.y * Mathf.Deg2Rad;
            float turn = piece.Curvature * travel;
            Vector3 offset = Mathf.Abs(piece.Curvature) < .0001f
                ? new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * travel
                : new Vector3(Mathf.Cos(yaw) - Mathf.Cos(yaw + turn), 0, Mathf.Sin(yaw + turn) - Mathf.Sin(yaw)) / piece.Curvature;
            return new Pose(from.position + offset, Quaternion.Euler(0, (yaw + turn) * Mathf.Rad2Deg, 0));
        }

        public void Trace(int leg, List<Vector3> points, float step = .3f)
        {
            int count = Mathf.Max(1, Mathf.CeilToInt(legs[leg].Length / step));
            for (int i = 0; i <= count; i++) points.Add(At(leg, legs[leg].Length * i / count).position);
        }

        public static Vector3 Flat(Vector3 value) => new(value.x, 0, value.z);
    }

    /// Follows a plan. It reports progress for a learner, or drives the car itself for the demonstration.
    public sealed class ParkingPilot
    {
        readonly ParkingPlan plan;
        float progress, integral, pause;
        bool settled;
        public int LegIndex { get; private set; }
        public bool Finished => LegIndex >= plan.Legs.Count;
        public float Remaining => Finished ? 0 : plan.Legs[LegIndex].Length - progress;
        public string Hint => Finished ? "Stop, then pull the handbrake" : plan.Legs[LegIndex].Hint;
        public string Voice => Finished ? "step_stop" : plan.Legs[LegIndex].Voice;
        public ParkingPlan Plan => plan;

        public ParkingPilot(ParkingPlan plan) => this.plan = plan;

        static Vector3 RearAxle(VehicleRig car) =>
            ParkingPlan.Flat(car.transform.position - car.transform.forward * (car.spec.wheelbase / 2));

        Pose Project(VehicleRig car, Vector3 axle)
        {
            ParkingPlan.Leg leg = plan.Legs[LegIndex];
            Pose pose = plan.At(LegIndex, progress);
            for (int i = 0; i < 3; i++)
            {
                progress = Mathf.Clamp(progress + Vector3.Dot(axle - pose.position, pose.forward) * leg.Direction, 0, leg.Length);
                pose = plan.At(LegIndex, progress);
            }
            return pose;
        }

        /// Tracks a car driven by the learner and moves on to the next step when a leg is nearly complete.
        public void Observe(VehicleRig car)
        {
            if (Finished) return;
            Project(car, RearAxle(car));
            if (Remaining > .42f) return;
            LegIndex++;
            progress = 0;
        }

        public DriverInput Drive(VehicleRig car, float dt)
        {
            if (Finished)
            {
                if (car.SpeedKph < .3f && !car.Handbrake) car.ToggleHandbrake();
                if (car.Handbrake && car.Selection != Selector.Park) car.Shift(Selector.Park);
                return new DriverInput(0, 0, .8f, 0);
            }

            ParkingPlan.Leg leg = plan.Legs[LegIndex];
            Vector3 axle = RearAxle(car);
            Pose aim = Project(car, axle);
            float feed = Mathf.Atan(car.spec.wheelbase * leg.Curvature) * Mathf.Rad2Deg;
            float wanted = feed;
            if (settled)
            {
                float side = Vector3.Dot(axle - aim.position, aim.right);
                float yaw = Mathf.DeltaAngle(aim.rotation.eulerAngles.y, car.transform.eulerAngles.y) * Mathf.Deg2Rad;
                float curvature = leg.Curvature - .85f * side - 1.7f * leg.Direction * yaw;
                wanted = Mathf.Atan(car.spec.wheelbase * curvature) * Mathf.Rad2Deg;
            }
            float steer = wanted / car.spec.maxSteeringDegrees;

            Selector gear = leg.Direction > 0 ? Selector.Drive : Selector.Reverse;
            if (car.Selection != gear)
            {
                var hold = new DriverInput(steer, 0, .8f, 0);
                car.Input = hold;
                if (Mathf.Abs(car.ForwardSpeed) < .08f) car.Shift(gear);
                return hold;
            }
            if (!settled)
            {
                // Turn the wheel while standing still so every step of the lesson is easy to read.
                pause += dt;
                settled = Mathf.Abs(car.RoadWheelAngle - feed) < 1.2f && pause > .9f;
                if (settled && car.Handbrake) car.ToggleHandbrake();
                return new DriverInput(steer, 0, .8f, 0);
            }

            float speed = car.ForwardSpeed * leg.Direction;
            if (Remaining < .05f)
            {
                if (Mathf.Abs(speed) < .06f)
                {
                    LegIndex++;
                    progress = integral = pause = 0;
                    settled = false;
                }
                return new DriverInput(steer, 0, .75f, 0);
            }
            float goal = Mathf.Min(.85f, Mathf.Sqrt(.5f * Remaining) + .05f);
            float error = goal - speed;
            integral = Mathf.Clamp(integral + error * dt * .55f, -.5f, .6f);
            float pedal = error * .5f + integral;
            return new DriverInput(steer, Mathf.Clamp(pedal, 0, .7f), Mathf.Clamp(-pedal, 0, .7f), 0);
        }
    }
}
