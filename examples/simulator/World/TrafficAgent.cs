using System.Collections.Generic;
using UnityEngine;

namespace Example
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class TrafficAgent : MonoBehaviour
    {
        public static readonly List<TrafficAgent> Active = new();
        public Vector3[] route;
        public TrafficJunction junction;
        public float cruise = 9;
        public float front = 1.8f;
        public float halfWidth = .9f;
        Rigidbody body;
        int next;
        float speed, yielding;
        Vector3 forward;
        public float Speed => speed;
        public Vector3 Forward => forward;
        public Vector3 Position => body.position;

        void OnEnable()
        {
            body = GetComponent<Rigidbody>();
            if (route == null || route.Length < 2) return;
            Active.Add(this);
            next = 1;
            speed = yielding = 0;
            forward = Flat(route[1] - route[0]).normalized;
            transform.SetPositionAndRotation(route[0], Quaternion.LookRotation(forward));
            body.position = route[0];
            body.rotation = transform.rotation;
        }

        void OnDisable() => Active.Remove(this);

        void FixedUpdate()
        {
            if (route == null || route.Length < 2) return;
            float dt = Time.fixedDeltaTime;
            Vector3 position = body.position;
            // Skip waypoints that are already alongside, then steer at the next one.
            for (int guard = 0; guard < 4; guard++)
            {
                Vector3 leg = Flat(route[next] - route[(next + route.Length - 1) % route.Length]).normalized;
                if (Vector3.Dot(Flat(route[next] - position), leg) > .25f + speed * dt) break;
                next = (next + 1) % route.Length;
            }
            Vector3 toward = Flat(route[next] - position);
            if (toward.sqrMagnitude < .0001f) return;
            forward = Vector3.RotateTowards(forward, toward.normalized, dt * Mathf.Max(.4f, speed * .45f), 0).normalized;

            float desired = CornerSpeed(position);
            desired = Mathf.Min(desired, SignalSpeed(position));
            desired = Mathf.Min(desired, YieldSpeed(position, dt));
            desired = Mathf.Min(desired, ObstacleSpeed(position));
            speed = Mathf.MoveTowards(speed, desired, (desired < speed ? 6.2f : 2.1f) * dt);
            body.MoveRotation(Quaternion.LookRotation(forward));
            body.MovePosition(position + forward * (speed * dt));
        }

        float CornerSpeed(Vector3 position)
        {
            float limit = position.z < -98 ? cruise * 1.6f : cruise;
            // Look along the route for as far as it takes to slow down.
            float ahead = Flat(route[next] - position).magnitude;
            Vector3 heading = forward;
            int index = next;
            float reach = 6 + speed * speed / 5;
            while (ahead < reach)
            {
                Vector3 leg = Flat(route[(index + 1) % route.Length] - route[index]);
                float bend = Vector3.Angle(heading, leg);
                if (bend > 7) limit = Mathf.Min(limit, Mathf.Sqrt(4.3f * 4.3f + 2 * 2.6f * ahead));
                heading = leg;
                ahead += leg.magnitude;
                index = (index + 1) % route.Length;
            }
            return limit;
        }

        float SignalSpeed(Vector3 position)
        {
            if (!junction) return float.MaxValue;
            bool northSouth = Mathf.Abs(forward.z) > Mathf.Abs(forward.x);
            float across = northSouth ? position.x : position.z;
            if (Mathf.Abs(across) > 5.4f) return float.MaxValue;
            float before = -(northSouth ? position.z * Mathf.Sign(forward.z) : position.x * Mathf.Sign(forward.x)) - junction.stopLine - front;
            if (before is < -.25f or > 60) return float.MaxValue;
            SignalColor color = junction.ColorFor(northSouth);
            // Carry on through amber when stopping would need hard braking.
            if (color == SignalColor.Green || color == SignalColor.Amber && before < speed * speed / 7) return float.MaxValue;
            return StoppingSpeed(before - .45f);
        }

        float YieldSpeed(Vector3 position, float dt)
        {
            bool northSouth = Mathf.Abs(forward.z) > Mathf.Abs(forward.x);
            Vector3 node = northSouth ? new Vector3(0, 0, RoadMap.EdgeZ * Mathf.Sign(forward.z)) : new Vector3(RoadMap.EdgeX * Mathf.Sign(forward.x), 0, 0);
            if (Mathf.Abs(northSouth ? position.x : position.z) > 5.4f) return float.MaxValue;
            float before = Vector3.Dot(node - position, forward) - 6.6f - front;
            if (before is < -.4f or > 26)
            {
                yielding = 0;
                return float.MaxValue;
            }
            bool busy = false;
            foreach (TrafficAgent other in Active)
                if (other != this) busy |= Conflicts(other.Position, other.Forward * other.speed, node, northSouth);
            if (junction && junction.player)
                busy |= Conflicts(junction.player.transform.position, junction.player.Body.linearVelocity, node, northSouth);
            yielding = busy && speed < .3f ? yielding + dt : busy ? yielding : 0;
            // Nobody waits forever for a car that is parked at the mouth of the junction.
            return busy && yielding < 9 ? StoppingSpeed(before) : float.MaxValue;
        }

        static bool Conflicts(Vector3 position, Vector3 velocity, Vector3 node, bool stemNorthSouth)
        {
            Vector3 offset = Flat(position - node);
            float acrossMain = stemNorthSouth ? offset.z : offset.x;
            float alongMain = stemNorthSouth ? offset.x : offset.z;
            if (Mathf.Abs(acrossMain) > 5.5f || Mathf.Abs(alongMain) > 24) return false;
            float approach = -Mathf.Sign(alongMain) * (stemNorthSouth ? velocity.x : velocity.z);
            return approach > .5f || Mathf.Abs(alongMain) < 6;
        }

        float ObstacleSpeed(Vector3 position)
        {
            float limit = float.MaxValue;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            foreach (TrafficAgent other in Active)
                if (other != this) Consider(other.Position, other.front, other.halfWidth, other.Forward, other.speed);
            if (junction && junction.player)
            {
                VehicleRig player = junction.player;
                Consider(player.transform.position, VehicleRig.HalfLength, .86f, player.transform.forward, Mathf.Abs(player.ForwardSpeed));
            }
            foreach (CrosswalkWalker walker in CrosswalkWalker.Active)
                if (walker.junction) Consider(walker.transform.position, .5f, walker.Walking ? 1.1f : .3f, walker.transform.forward, 0);
            return limit;

            void Consider(Vector3 point, float length, float width, Vector3 facing, float pace)
            {
                Vector3 offset = Flat(point - position);
                float along = Vector3.Dot(offset, forward);
                if (along <= 0 || along > 42) return;
                float aligned = Mathf.Abs(Vector3.Dot(facing, forward));
                float reach = Mathf.Lerp(width, length, aligned);
                float side = Mathf.Lerp(length, width, aligned);
                if (Mathf.Abs(Vector3.Dot(offset, right)) > halfWidth + side + .30f) return;
                float gap = along - front - reach - 1.7f;
                float moving = Mathf.Max(0, Vector3.Dot(facing, forward)) * pace;
                limit = Mathf.Min(limit, Mathf.Sqrt(moving * moving + 2 * 3.6f * Mathf.Max(0, gap)));
                if (gap < 0) limit = 0;
            }
        }

        static float StoppingSpeed(float distance) => Mathf.Sqrt(2 * 3.1f * Mathf.Max(0, distance));
        static Vector3 Flat(Vector3 v) => new(v.x, 0, v.z);
    }
}
