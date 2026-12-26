using System;
using UnityEngine;

namespace Example.Core
{
    /// <summary>
    /// Pure motion simulation with no dependency on the scene. Water and air use the same quantities
    /// (speed, path angle, heading), so the transition is always smooth.
    /// </summary>
    public sealed class GlideMotor
    {
        public const float StepSize = 1f / 120f;
        const float SilentLanding = 0.35f;

        readonly IRouteSurface route;
        readonly GlideTuning t;
        GlideState s;
        bool wasDiving;
        float predictTimer, jumpTimer;

        public event Action<Vector3, float> Launched;
        public event Action CanopyOpened;
        public event Action DiveStarted;
        public event Action<float> SwoopStarted;
        public event Action<LandingKind, bool, float> Landed;
        public event Action Finished;
        public event Action Boosted;
        /// <summary>Passed through a turbo portal or rode a jump ramp; the value is the object's index in CourseField.</summary>
        public event Action<int> Ringed, Ramped;
        /// <summary>Hit a hard obstacle: one life lost.</summary>
        public event Action<Vector3> Crashed;
        /// <summary>Caught on a soft obstacle: only slows down.</summary>
        public event Action<Vector3> Slowed;
        /// <summary>Out of lives.</summary>
        public event Action Failed;
        /// <summary>Smashes an obstacle during boost.</summary>
        public event Action<Vector3> Smashed;

        CourseField course;
        bool[] used;
        float shield;

        public CourseField Course
        {
            get => course;
            set { course = value; used = value == null ? null : new bool[value.Items.Count]; }
        }
        public bool Used(int i) => used != null && used[i];

        public GlideMotor(IRouteSurface route, GlideTuning tuning)
        {
            this.route = route;
            t = tuning;
            Reset();
        }

        public ref readonly GlideState State => ref s;

        public void Reset(float startZ = 6f)
        {
            float x = route.CenterX(startZ);
            s = new GlideState
            {
                position = new Vector3(x, route.SurfaceHeight(x, startZ), startZ),
                yaw = route.TangentYaw(startZ),
                speed = t.surfCruise,
                mode = GlideMode.Surf,
                overWater = true,
                energy = t.startEnergy,
                lives = t.lives
            };
            wasDiving = false; jumpTimer = 0f; shield = 0f;
            if (used != null) Array.Clear(used, 0, used.Length);
        }

        /// <summary>Places the player at a point, surfing on the water or already paragliding when high up.</summary>
        public void Place(Vector3 position, float yaw, float speed)
        {
            Reset(position.z);
            s.position = position; s.yaw = yaw; s.speed = speed;
            float ground = route.SurfaceHeight(position.x, position.z);
            if (position.y > ground + 0.8f) { s.mode = GlideMode.Glide; s.canopy = 1f; }
            else s.position.y = ground;
        }

        public void AddEnergy(float amount) => s.energy = Mathf.Clamp01(s.energy + amount);

        /// <summary>Boost button: spends all the energy.</summary>
        public bool TryBoost()
        {
            if (s.mode == GlideMode.Finished || s.energy < t.boostMinEnergy) return false;
            StartBoost(s.energy * t.boostSeconds);
            s.energy = 0f;
            return true;
        }

        void StartBoost(float seconds)
        {
            s.boost = Mathf.Max(s.boost, seconds);
            s.stun = 0f;
            Boosted?.Invoke();
        }

        public void Step(in GlideInput input, float dt)
        {
            if (s.mode == GlideMode.Finished) { StepFinished(dt); return; }

            s.stun = Mathf.Max(0f, s.stun - dt);
            bool controllable = s.stun <= 0f;
            bool finishing = s.position.z > route.Length - route.FinishZone;
            float steer = controllable && !finishing ? Mathf.Clamp(input.steer, -1f, 1f) : 0f;
            s.diving = controllable && !finishing && input.dive;
            Steer(steer, dt, finishing);
            s.boost = finishing ? 0f : Mathf.Max(0f, s.boost - dt);
            shield = Mathf.Max(0f, shield - dt);
            Vector3 before = s.position;
            s.modeTime += dt;

            if (s.Airborne) StepAir(dt, finishing); else StepSurf(dt, finishing);

            wasDiving = s.diving;
            if (course != null && !finishing) Collide(before);
            float ground = route.SurfaceHeight(s.position.x, s.position.z);
            s.altitude = Mathf.Max(0f, s.position.y - ground);
            s.overWater = route.IsWater(s.position.x, s.position.z);

            if (!s.Airborne && s.position.z >= route.Length)
            {
                SetMode(GlideMode.Finished);
                Finished?.Invoke();
            }
        }

        void Collide(Vector3 before)
        {
            var items = course.Items;
            for (int i = course.FirstAt(before.z - 8f); i < items.Count && items[i].position.z < s.position.z + 8f; i++)
            {
                if (used[i] || !items[i].Touches(before, s.position)) continue;
                var item = items[i];
                if (item.kind == CourseKind.Ring) { used[i] = true; StartBoost(t.ringSeconds); Ringed?.Invoke(i); }
                else if (item.kind == CourseKind.Ramp)
                {
                    // Small hops on waves (common during turbo) still count; the hitbox height is what limits them.
                    used[i] = true; Jump(); Ramped?.Invoke(i);
                }
                else if (s.boost > 0f) { used[i] = true; AddEnergy(t.smashEnergy); Smashed?.Invoke(item.position); }
                else if (shield <= 0f)
                {
                    used[i] = true;
                    if (item.Solid) Bump(item.position);
                    else
                    {
                        shield = 0.4f;
                        s.speed = Mathf.Max(t.minSpeed, s.speed * t.softKeep);
                        Slowed?.Invoke(item.position);
                    }
                    if (s.mode == GlideMode.Finished) return;
                }
            }
        }

        /// <summary>Jump ramp: launches up while adding speed.</summary>
        void Jump()
        {
            float horizontal = Mathf.Max(s.speed * 1.1f, t.surfCruise * 1.3f);
            jumpTimer = 0f;
            Leave(s.position + Vector3.up * 1.2f, s.Forward, horizontal, t.rampLift);
        }

        void Bump(Vector3 at)
        {
            shield = 2f;
            s.lives = Mathf.Max(0, s.lives - 1);
            s.speed = t.minSpeed + 3f;
            s.stun = t.crashStun;
            if (s.Airborne) s.pitch = -15f;
            Crashed?.Invoke(at);
            if (s.lives > 0) return;
            s.stun = 99f;
            SetMode(GlideMode.Finished);
            Failed?.Invoke();
        }

        void Steer(float steer, float dt, bool finishing)
        {
            float z = s.position.z;
            float half = Mathf.Max(4f, route.HalfWidth(z));
            float offset = s.position.x - route.CenterX(z);
            float tangent = route.TangentYaw(z);

            // Return wind: weakens outward steering and bends gently back into the corridor.
            float edge = Mathf.InverseLerp(half * 0.8f, half * 1.2f, Mathf.Abs(offset));
            float homeYaw = tangent - Mathf.Sign(offset) * Mathf.Lerp(0f, 40f, edge);
            float heading = Mathf.DeltaAngle(tangent, s.yaw);
            float over = Mathf.InverseLerp(35f, 55f, Mathf.Abs(heading)); // in bends, more skew than this means going against the current
            float assist = Mathf.Max(edge, over);

            if (finishing)
            {
                float aim = Mathf.Atan2(route.CenterX(route.Length) - s.position.x, Mathf.Max(12f, route.Length + 8f - z)) * Mathf.Rad2Deg;
                homeYaw = Mathf.Clamp(aim, -55f, 55f);
                assist = 1f;
            }

            s.steer = Mathf.Lerp(s.steer, steer, 1f - Mathf.Exp(-t.steerResponse * dt));
            // Turn assist: the heading rotates with the bend too, the player only picks a lane.
            float follow = Mathf.DeltaAngle(route.TangentYaw(z - 1f), route.TangentYaw(z + 3f)) / 4f * s.speed * Mathf.Cos(s.pitch * Mathf.Deg2Rad);
            float turn = s.steer * t.turnRate * (1f - assist);
            float correction = Mathf.DeltaAngle(s.yaw, homeYaw);
            turn += Mathf.Clamp(correction * 2.5f, -t.turnRate, t.turnRate) * assist;
            if (Mathf.Abs(steer) < 0.05f && assist < 0.05f)
                turn += Mathf.Clamp(Mathf.DeltaAngle(s.yaw, tangent) * 2.5f, -t.alignRate * 2f, t.alignRate * 2f) * (1f - Mathf.Abs(s.steer));
            s.yaw += (turn + follow) * dt;
            s.bank = Mathf.Lerp(s.bank, Mathf.Clamp((turn + follow) / t.turnRate, -1f, 1f) * t.maxBank, 1f - Mathf.Exp(-6f * dt));
            s.position.x -= Mathf.Sign(offset) * edge * 5f * dt;
        }

        float SlopeAhead(float x, float z, Vector3 dir)
        {
            const float d = 0.35f;
            return (route.SurfaceHeight(x + dir.x * d, z + dir.z * d) - route.SurfaceHeight(x - dir.x * d, z - dir.z * d)) / (2f * d);
        }

        void StepSurf(float dt, bool finishing)
        {
            Vector3 dir = s.Forward;
            Vector3 p = s.position;
            p.y = route.SurfaceHeight(p.x, p.z);
            float slope = Mathf.Clamp(SlopeAhead(p.x, p.z, dir), -1.5f, 1.2f);
            float angle = Mathf.Atan(slope);
            s.surfaceSlope = angle * Mathf.Rad2Deg;
            s.pitch = s.surfaceSlope;
            s.airTime = 0f;
            s.canopy = Mathf.MoveTowards(s.canopy, 0f, dt / 0.3f);

            float cruise = t.surfCruise;
            if (finishing) cruise = Mathf.Lerp(6f, cruise, Mathf.Clamp01((route.Length - p.z) / route.FinishZone));
            if (s.boost > 0f) cruise = t.boostSpeed;
            float press = s.diving ? t.pressGravity : 1f;
            // Pressing only adds speed downhill; uphill it merely keeps the board stuck to the water.
            float accel = -t.gravity * Mathf.Sin(angle) * (angle < 0f ? press : 1f) * t.slopePull;
            accel += s.speed < cruise ? (cruise - s.speed) * (s.boost > 0f ? 4f : 1.1f) : -(s.speed - cruise) * (finishing ? 0.9f : t.surfDrag);
            if (!route.IsWater(p.x, p.z)) accel -= Mathf.Max(0f, s.speed - 8f) * 0.8f;
            // Leftover boost speed bleeds off slowly, it is not cut abruptly.
            float top = s.boost > 0f ? t.boostSpeed : Mathf.Max(t.surfMax, s.speed - 14f * dt);
            s.speed = Mathf.Clamp(s.speed + accel * dt, t.minSpeed, top);

            if (s.diving) jumpTimer = 0f;
            else if (wasDiving) jumpTimer = t.jumpBuffer;
            else jumpTimer -= dt;
            if (jumpTimer > 0f && !finishing && NearCrest(p, dir))
            {
                jumpTimer = 0f;
                Leave(p, dir, s.speed * Mathf.Cos(angle), Mathf.Max(0f, s.speed * Mathf.Sin(angle)) + t.jumpBoost * Mathf.Clamp(s.speed / 20f, 0.6f, 1.25f));
                return;
            }

            float horizontal = s.speed * Mathf.Cos(angle);
            Vector3 next = p + dir * (horizontal * dt);
            next.y = route.SurfaceHeight(next.x, next.z);
            float vyNow = s.speed * Mathf.Sin(angle);
            float vyNext = SlopeAhead(next.x, next.z, dir) * horizontal;
            float vyFree = vyNow - t.gravity * press * 1.15f * dt;
            if (!finishing && vyNext < vyFree - 0.02f)
            {
                Leave(p + dir * (horizontal * dt) + Vector3.up * (vyFree * dt), dir, horizontal, vyFree);
                return;
            }
            s.position = next;
        }

        bool NearCrest(Vector3 p, Vector3 dir)
        {
            float d = Mathf.Max(1.5f, s.speed * t.jumpWindow);
            float back = SlopeAhead(p.x - dir.x * d, p.z - dir.z * d, dir);
            float ahead = SlopeAhead(p.x + dir.x * d, p.z + dir.z * d, dir);
            return back > 0.015f && ahead < back - 0.03f && ahead < 0.05f;
        }

        void Leave(Vector3 p, Vector3 dir, float horizontal, float vy)
        {
            p.y = Mathf.Max(p.y, route.SurfaceHeight(p.x, p.z) + 0.001f);
            s.position = p;
            s.speed = Mathf.Sqrt(horizontal * horizontal + vy * vy);
            s.pitch = Mathf.Atan2(vy, horizontal) * Mathf.Rad2Deg;
            s.airTime = 0f;
            predictTimer = 0f;
            SetMode(GlideMode.Launch);
            if (PredictAirTime(out _) > SilentLanding) Launched?.Invoke(p, s.speed);
        }

        /// <summary>Estimated remaining air time on a ballistic path, capped at 2.2 seconds, and the fall distance.</summary>
        float PredictAirTime(out float drop)
        {
            const float d = 0.05f, limit = 2.2f;
            Vector3 v = s.Velocity, p = s.position;
            float time = 0f;
            while (time < limit)
            {
                time += d;
                p += v * d;
                v.y -= t.gravity * d;
                if (p.y <= route.SurfaceHeight(p.x, p.z)) break;
            }
            drop = s.position.y - p.y;
            return time;
        }

        void StepAir(float dt, bool finishing)
        {
            s.airTime += dt;
            if (s.mode == GlideMode.Launch) StepBallistic(dt); else StepCanopy(dt, finishing);
            if (s.boost > 0f) s.speed = Mathf.MoveTowards(s.speed, t.boostSpeed, 45f * dt);

            s.position += s.Velocity * dt;
            if (s.canopy > 0f && !finishing)
            {
                float above = s.position.y - route.WaterHeight(s.position.z);
                float lift = route.Updraft(s.position) * s.canopy * (s.diving ? 0.35f : 1f);
                s.position.y += lift * Mathf.InverseLerp(t.ceiling, t.ceiling * 0.75f, above) * dt;
            }

            float ground = route.SurfaceHeight(s.position.x, s.position.z);
            if (s.position.y <= ground) Land(ground);
        }

        void StepBallistic(float dt)
        {
            Vector3 v = s.Velocity;
            v.y -= t.gravity * (s.diving ? 1.6f : 1f) * dt;
            SetVelocity(v);
            predictTimer -= dt;
            if (predictTimer > 0f || s.stun > 0f) return;
            predictTimer = 0.08f;
            if (s.airTime < 0.12f) return;
            float total = s.airTime + PredictAirTime(out float drop);
            if (total > t.canopyLongAirTime || (total > t.canopyMinAirTime && drop > t.canopyMinDrop))
            {
                SetMode(GlideMode.Glide);
                CanopyOpened?.Invoke();
            }
        }

        void SetVelocity(Vector3 v)
        {
            float h = Mathf.Sqrt(v.x * v.x + v.z * v.z);
            s.speed = Mathf.Max(t.minSpeed, v.magnitude);
            s.pitch = Mathf.Atan2(v.y, Mathf.Max(0.01f, h)) * Mathf.Rad2Deg;
        }

        void StepCanopy(float dt, bool finishing)
        {
            s.canopy = Mathf.MoveTowards(s.canopy, 1f, dt / t.canopyDeployTime);
            float excess = s.speed - t.glideSpeed;
            float glidePitch = -Mathf.Asin(Mathf.Clamp01(t.glideSink / Mathf.Max(6f, s.speed))) * Mathf.Rad2Deg;
            float target;
            if (finishing)
            {
                float run = Mathf.Max(8f, route.Length - route.FinishZone * 0.35f - s.position.z);
                target = -Mathf.Clamp(Mathf.Atan2(s.position.y - route.WaterHeight(s.position.z), run) * Mathf.Rad2Deg, 6f, 60f);
            }
            else if (s.diving) target = -t.diveAngle;
            else if (s.boost > 0f) target = -6f;
            else if (excess > 0.6f) target = Mathf.Min(t.climbAngle, excess * 4.5f);
            else target = glidePitch + Mathf.Min(0f, excess) * 2.2f;

            // Air cushion near the water: a low glide can always land softly.
            float height = s.position.y - route.SurfaceHeight(s.position.x, s.position.z);
            if (!s.diving && height < 5f && target < -7f) target = -7f;
            if (s.boost > 0f && !s.diving && height < 4f) target = 0f;

            s.pitch = Mathf.MoveTowards(s.pitch, target, t.pitchRate * s.canopy * dt * Mathf.Clamp(Mathf.Abs(target - s.pitch) / 18f, 0.12f, 1f));

            float sin = Mathf.Sin(s.pitch * Mathf.Deg2Rad);
            float accel;
            if (sin >= 0f) accel = -t.gravity * sin / t.swoopEfficiency;
            else accel = -t.gravity * sin - t.gravity * (t.glideSink / t.glideSpeed) * (s.speed / t.glideSpeed);
            float fastest = s.boost > 0f ? t.boostSpeed : Mathf.Max(t.diveMaxSpeed, s.speed - 14f * dt);
            s.speed = Mathf.Clamp(s.speed + accel * dt, 7f, fastest);

            if (s.diving)
            {
                if (s.mode != GlideMode.Dive) { SetMode(GlideMode.Dive); DiveStarted?.Invoke(); }
            }
            else if (excess > 2.5f && s.pitch > 0f)
            {
                if (s.mode != GlideMode.Swoop) { SetMode(GlideMode.Swoop); SwoopStarted?.Invoke(s.speed); }
            }
            else if (s.mode == GlideMode.Dive ? s.pitch > -10f : excess < 1f && s.mode != GlideMode.Glide) SetMode(GlideMode.Glide);
        }

        void Land(float ground)
        {
            Vector3 dir = s.Forward;
            float slope = Mathf.Clamp(SlopeAhead(s.position.x, s.position.z, dir), -1.5f, 1.2f);
            float impact = Mathf.Max(0f, Mathf.Atan(slope) * Mathf.Rad2Deg - s.pitch);
            var kind = impact < t.smoothAngle ? LandingKind.Smooth : impact <= t.splashAngle ? LandingKind.Okay : LandingKind.Splash;
            bool silent = s.airTime < SilentLanding;
            float before = s.speed;
            if (!silent)
            {
                float keep = kind == LandingKind.Smooth ? t.smoothKeep : kind == LandingKind.Okay ? t.okayKeep : t.splashKeep;
                if (s.boost > 0f) keep = 1f;
                s.speed = Mathf.Clamp(s.speed * keep, t.minSpeed, s.boost > 0f ? t.boostSpeed : t.surfMax);
                if (kind == LandingKind.Splash && s.boost <= 0f) s.stun = t.splashStun;
                if (kind == LandingKind.Smooth) AddEnergy(t.landingEnergy);
            }
            else s.speed = Mathf.Clamp(s.speed, t.minSpeed, t.surfMax);
            s.position.y = ground;
            SetMode(GlideMode.Surf);
            if (!silent) Landed?.Invoke(kind, route.IsWater(s.position.x, s.position.z), before);
        }

        void StepFinished(float dt)
        {
            s.modeTime += dt;
            s.speed = Mathf.MoveTowards(s.speed, 0f, 5f * dt);
            s.canopy = Mathf.MoveTowards(s.canopy, 0f, dt / 0.3f);
            s.bank = Mathf.MoveTowards(s.bank, 0f, 60f * dt);
            s.steer = 0f;
            s.pitch = 0f;
            s.position += s.Forward * (s.speed * dt);
            // Failed in the air: fall first, do not snap onto the water.
            s.position.y = Mathf.MoveTowards(s.position.y, route.SurfaceHeight(s.position.x, s.position.z), 22f * dt);
        }

        void SetMode(GlideMode mode) { s.mode = mode; s.modeTime = 0f; }
    }
}
