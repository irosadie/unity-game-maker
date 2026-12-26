using UnityEngine;

namespace __NS__.Core
{
    public struct ControlInput { public float steer; public bool hold; }

    public struct PlayerState
    {
        public Vector3 position;
        public float yaw, bank, speed, steer, energy, boost;
        public int lives;
        public bool finished;
        public Vector3 Forward => Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
    }

    /// <summary>
    /// Pure motion simulation: no GameObject, fixed step. That makes it testable, predictable, and playable by the autopilot.
    /// </summary>
    public sealed class Motor
    {
        public const float StepSize = 1f / 120f;
        readonly Route route;
        readonly Tuning t;
        public PlayerState State;
        public event System.Action Boosted, Finished;

        public Motor(Route route, Tuning tuning)
        {
            this.route = route; t = tuning;
            State = new PlayerState { position = new Vector3(route.CenterX(0f), 0f, 0f), speed = t.cruise, energy = t.startEnergy, lives = t.lives };
        }

        public bool TryBoost()
        {
            if (State.energy < t.boostMinEnergy || State.boost > 0f || State.finished) return false;
            State.boost = State.energy * t.boostSeconds; Boosted?.Invoke(); return true;
        }

        public void Step(ControlInput input, float dt)
        {
            if (State.finished) return;
            var s = State;
            float target = s.boost > 0f ? t.boostSpeed : input.hold ? t.fast : t.cruise;
            s.speed = Mathf.Lerp(s.speed, target, 1f - Mathf.Exp(-t.accelerate * dt));
            if (s.boost > 0f) { s.boost -= dt; s.energy = Mathf.Max(0f, s.energy - dt / t.boostSeconds); }
            s.steer = Mathf.Lerp(s.steer, input.steer, 1f - Mathf.Exp(-t.steerResponse * dt));

            // Turn assist: the route's own bend is steered automatically, the player only picks a lane.
            // Route bend is computed per meter of z, so multiply by the speed along z, not the full speed.
            float z = s.position.z;
            float follow = Mathf.DeltaAngle(route.TangentYaw(z - 1f), route.TangentYaw(z + 3f)) / 4f * s.speed * s.Forward.z;
            float turn = s.steer * t.turnRate;
            if (Mathf.Abs(input.steer) < 0.05f)
                turn += Mathf.Clamp(Mathf.DeltaAngle(s.yaw, route.TangentYaw(z)) * 2.5f, -t.alignRate, t.alignRate);
            s.yaw += (turn + follow) * dt;
            // Cannot turn back.
            float off = Mathf.DeltaAngle(route.TangentYaw(z), s.yaw);
            if (Mathf.Abs(off) > 50f) s.yaw = route.TangentYaw(z) + Mathf.Sign(off) * 50f;
            s.bank = Mathf.Lerp(s.bank, -Mathf.Clamp((turn + follow) * 0.5f, -40f, 40f), 1f - Mathf.Exp(-6f * dt));

            s.position += s.Forward * s.speed * dt;
            float edge = route.HalfWidth(s.position.z) - 1f, centre = route.CenterX(s.position.z);
            s.position.x = Mathf.Clamp(s.position.x, centre - edge, centre + edge);
            if (s.position.z >= route.Length) { s.finished = true; State = s; Finished?.Invoke(); return; }
            State = s;
        }
    }

    /// <summary>Automatic player for tests, screenshots, and video.</summary>
    public sealed class Autopilot
    {
        readonly Route route;
        public System.Func<float, float> Lane = z => 0.4f * Mathf.Sin(z * 0.012f);
        public Autopilot(Route route) { this.route = route; }
        public ControlInput Decide(in PlayerState s)
        {
            float reach = Mathf.Max(10f, s.speed * 0.6f), z = s.position.z + reach;
            float goal = Lane(z) * route.HalfWidth(z), here = s.position.x - route.CenterX(s.position.z);
            float want = route.TangentYaw(s.position.z) + Mathf.Atan2(goal - here, reach) * Mathf.Rad2Deg;
            return new ControlInput { steer = Mathf.Clamp(Mathf.DeltaAngle(s.yaw, want) / 20f, -1f, 1f), hold = Mathf.Repeat(s.position.z, 160f) < 90f };
        }
    }
}
