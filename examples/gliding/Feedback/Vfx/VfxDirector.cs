using Example.Core;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Example.Feedback
{
    /// <summary>Manages all player effects. Objects are created once at boot and reused in every mission.</summary>
    public sealed class VfxDirector
    {
        static readonly Color32 White = new Color32(255, 255, 255, 255), Foam = new Color32(238, 248, 255, 185), Gold = new Color32(255, 214, 110, 255), WarmDust = new Color32(255, 232, 178, 210);
        static readonly Color32[] PetalColors = { new Color32(255, 173, 196, 255), new Color32(255, 214, 224, 255), new Color32(255, 246, 240, 255), new Color32(255, 200, 120, 255) };
        static readonly Color32[] LeafColors = { new Color32(126, 176, 82, 255), new Color32(168, 200, 98, 255), new Color32(96, 148, 84, 255), new Color32(206, 190, 104, 255) };

        readonly GameObject root;
        readonly WakeMesh wake; readonly SurfaceDecals decals; readonly WaterSheets sheets; readonly ParticleKit kit;
        readonly AirTrails trails; readonly LensOverlay lens; readonly Fireflies fireflies;

        IGlideReadout readout; ICharacterView view; IRouteSurface route; Camera camera;
        TrailStyle style; bool reduced, finished, inFalls; float opening;
        float spray, windRate, petalRate, dripRate, rippleClock, celebrate, shakeDelay;
        Vector3 previous;

        public VfxDirector(Transform host)
        {
            root = new GameObject("Effects"); root.transform.SetParent(host, false);
            var t = root.transform;
            wake = new WakeMesh(t); decals = new SurfaceDecals(t); sheets = new WaterSheets(t); kit = new ParticleKit(t);
            trails = new AirTrails(t); lens = new LensOverlay(t); fireflies = new Fireflies(t);
        }

        public void SetOptions(bool reducedMotion, string trail)
        {
            reduced = reducedMotion; lens.Reduced = reducedMotion;
            style = Fx.Style(trail); wake.SetStyle(style);
        }

        public void Bind(IGlideReadout source, ICharacterView character, IRouteSurface surface, Camera cam, string trail)
        {
            readout = source; view = character; route = surface; camera = cam;
            wake.Bind(surface); decals.Bind(surface); fireflies.Bind(surface);
            style = Fx.Style(trail); wake.SetStyle(style);
            ResetAll(); previous = source.State.position;
            opening = 1.2f;
        }

        public void Unbind() { ResetAll(); readout = null; view = null; route = null; camera = null; }

        void ResetAll()
        {
            wake.Reset(); decals.Reset(); sheets.Reset(); kit.Reset(); trails.Reset(); lens.Reset(); fireflies.Reset();
            finished = false; spray = windRate = petalRate = dripRate = rippleClock = celebrate = 0f; shakeDelay = -1f;
        }

        public void Dispose() { wake.Dispose(); decals.Dispose(); sheets.Dispose(); lens.Dispose(); }

        // ---------- every frame ----------
        public void Tick(float dt, in GlideState s)
        {
            if (route == null || dt <= 0f) return;
            // Position jump (fast-forward): drop the old trail so no ribbon stretches across.
            if ((s.position - previous).sqrMagnitude > 64f) ResetAll();
            previous = s.position;
            bool surfing = !s.Airborne && s.overWater;

            wake.Tick(dt, s, surfing);
            if (surfing) Spray(dt, s); else if (!s.Airborne && s.speed > 6f) GroundPuffs(dt, s);
            if (s.Airborne) Drip(dt, s);
            Wind(dt, s);
            Cosmetic(dt, s, surfing);
            trails.Tick(dt, s, view, style);
            decals.Tick(dt, s);
            sheets.Tick(dt);
            fireflies.Tick(dt, s);
            float dive = s.mode == GlideMode.Dive ? Mathf.InverseLerp(14f, 28f, s.speed) * 0.75f + 0.25f : 0f;
            lens.Tick(dt, dive, camera, s.position + s.Velocity * 2f);
            LensMoments(dt, s);

            if (finished) Celebrate(dt, s);
            if (shakeDelay > 0f && (shakeDelay -= dt) <= 0f) ShakeOff(s);
        }

        /// <summary>The lens only gets wet at certain moments: mission start and going over a waterfall (hard splashes are in Landed).</summary>
        void LensMoments(float dt, in GlideState s)
        {
            if (opening > 0f && (opening -= dt) <= 0f) lens.Splash(0.7f);
            float z = s.position.z;
            bool overFalls = s.altitude < 14f && route.WaterHeight(z) - route.WaterHeight(z + 9f) > 8f;
            if (overFalls && !inFalls) lens.Splash(0.6f);
            inFalls = overFalls;
        }

        /// <summary>Spray from the sides of the board: always there at speed, wider on the outside of a turn.</summary>
        void Spray(float dt, in GlideState s)
        {
            float speed = Mathf.InverseLerp(9f, 26f, s.speed), turn = s.steer * Mathf.InverseLerp(6f, 18f, s.speed), hard = Mathf.Abs(turn);
            spray += dt * (speed * speed * 85f + speed * 22f + hard * 95f);
            Vector3 f = s.Forward, r = new Vector3(f.z, 0f, -f.x), carry = f * (s.speed * 0.62f);
            int guard = 0;
            while (spray > 1f && guard++ < 8)
            {
                spray -= 1f;
                bool carve = Random.value < hard * 1.3f / (hard * 1.3f + speed + 0.05f);
                float side = carve ? -Mathf.Sign(turn) : Random.value < 0.5f ? -1f : 1f, power = carve ? 0.55f + hard * 0.6f : 0.35f + speed * 0.55f;
                Vector3 at = s.position + f * (carve ? Random.Range(-1.1f, 0.1f) : Random.Range(-0.6f, 0.75f)) + r * (side * Random.Range(0.36f, 0.52f)) + Vector3.up * 0.06f;
                Vector3 v = carry + r * (side * Random.Range(1.6f, 4.4f) * power) + Vector3.up * (Random.Range(1.6f, 4.6f) * power);
                if (Random.value < 0.68f) ParticleKit.Emit(kit.Drops, at, v, Random.Range(0.045f, 0.125f), Random.Range(0.40f, 0.75f), White);
                else ParticleKit.Emit(kit.Mist, at, v * 0.72f, Random.Range(0.30f, 0.62f) * (0.7f + power * 0.6f), Random.Range(0.28f, 0.50f), new Color32(238, 248, 255, (byte)(105 + 70 * power)), Random.Range(0f, 360f));
            }
        }

        void Drip(float dt, in GlideState s)
        {
            if (s.airTime > 1.4f) return;
            dripRate += dt * Mathf.Lerp(70f, 6f, s.airTime / 1.1f);
            while (dripRate > 1f)
            {
                dripRate -= 1f;
                Vector3 at = s.position + s.Forward * Random.Range(-1f, 0.6f) + Vector3.Cross(Vector3.up, s.Forward) * Random.Range(-0.35f, 0.35f);
                ParticleKit.Emit(kit.Drops, at, s.Velocity * 0.75f + Random.insideUnitSphere * 0.7f, Random.Range(0.05f, 0.11f), Random.Range(0.6f, 1.0f), White);
            }
        }

        void Wind(float dt, in GlideState s)
        {
            if (reduced || camera == null) return;
            float fast = Mathf.InverseLerp(20f, 31f, s.speed) * (s.Airborne ? 1f : 0.35f) + (s.mode == GlideMode.Dive ? 0.35f : 0f);
            if (fast <= 0.02f) { windRate = 0f; return; }
            windRate += dt * fast * 46f;
            Vector3 dir = s.Velocity.normalized, side = Vector3.Cross(Vector3.up, dir).normalized, up = Vector3.Cross(dir, side);
            while (windRate > 1f)
            {
                windRate -= 1f;
                float a = Random.Range(0f, Mathf.PI * 2f), r = Random.Range(2.6f, 6.5f);
                Vector3 at = s.position + dir * Random.Range(6f, 22f) + (side * Mathf.Cos(a) + up * (Mathf.Sin(a) * 1.25f + 0.25f)) * r + Vector3.up * 1.5f;
                if (at.y < route.SurfaceHeight(at.x, at.z) + 0.4f) continue;
                ParticleKit.Emit(kit.Wind, at, -dir * 2.2f, Random.Range(0.035f, 0.07f), Random.Range(0.35f, 0.6f), new Color32(235, 246, 255, (byte)(70 + 90 * Mathf.Clamp01(fast))));
            }
        }

        void Cosmetic(float dt, in GlideState s, bool surfing)
        {
            if (style == TrailStyle.Foam || style == TrailStyle.Rainbow || s.mode == GlideMode.Finished) return;
            bool petals = style == TrailStyle.Petals;
            petalRate += dt * (petals ? 24f : 26f) * Mathf.InverseLerp(3f, 16f, s.speed);
            while (petalRate > 1f)
            {
                petalRate -= 1f;
                Vector3 at, v;
                if (surfing && wake.Sample(0f, 0.22f, out at)) v = Vector3.up * Random.Range(0.9f, 2.6f) + s.Forward * (s.speed * Random.Range(0.70f, 0.92f)) + Random.insideUnitSphere * 0.6f;
                else { at = s.position - s.Forward * Random.Range(0.4f, 1.0f) + Random.insideUnitSphere * 0.45f + Vector3.up * 0.2f; v = s.Velocity * Random.Range(0.68f, 0.9f) + Random.insideUnitSphere * 0.9f; }
                if (petals) ParticleKit.Emit(kit.Petals, at, v, Random.Range(0.16f, 0.27f), Random.Range(1.3f, 2.2f), PetalColors[Random.Range(0, 3)]);
                else if (Random.value < 0.6f) ParticleKit.Emit(kit.Stars, at, v, Random.Range(0.20f, 0.40f), Random.Range(0.8f, 1.4f), Random.value < 0.7f ? Gold : new Color32(255, 244, 205, 255), Random.Range(-40f, 40f));
                else ParticleKit.Emit(kit.Sparks, at, v, Random.Range(0.4f, 0.75f), Random.Range(0.35f, 0.7f), Gold);
            }
        }

        // ---------- events ----------
        public void Launched(Vector3 p, in GlideState s, float speed)
        {
            float k = Mathf.InverseLerp(8f, 26f, speed);
            bool water = route.IsWater(p.x, p.z);
            Vector3 f = s.Forward, r = new Vector3(f.z, 0f, -f.x);
            if (!water) { Leaves(p, f, 12, 1f); return; }
            Vector3 at = p - f * 0.7f; at.y = route.WaterHeight(at.z);
            sheets.Play(WaterSheets.Kind.Curtain, at, s.yaw, 0.95f + 0.25f * k, Mathf.Lerp(4.2f, 7.4f, k), Mathf.Lerp(0.62f, 0.85f, k), f * (speed * 0.42f));
            decals.Ring(at, 0.6f, 3.4f + 2.5f * k, 1.1f, 0.6f);
            int n = (int)Mathf.Lerp(26f, 64f, k);
            for (int i = 0; i < n; i++)
            {
                float side = Random.Range(-1f, 1f);
                Vector3 v = f * (speed * Random.Range(0.45f, 0.85f)) + r * (side * Random.Range(1f, 3.4f)) + Vector3.up * Random.Range(1.6f, 6.4f) * Mathf.Lerp(0.7f, 1f, k);
                ParticleKit.Emit(kit.Drops, at + r * (side * 0.6f) - f * Random.Range(0f, 0.8f), v, Random.Range(0.05f, 0.16f), Random.Range(0.6f, 1.15f), White);
            }
            for (int i = 0; i < 9; i++)
                ParticleKit.Emit(kit.Mist, at + r * Random.Range(-0.8f, 0.8f), f * (speed * 0.4f) + r * Random.Range(-1.6f, 1.6f) + Vector3.up * Random.Range(0.8f, 3f), Random.Range(0.6f, 1.1f), Random.Range(0.45f, 0.8f), Foam, Random.Range(0f, 360f));
        }

        public void Canopy()
        {
            var s = readout.State; Vector3 c = s.position + Vector3.up * 4.4f, right = Vector3.Cross(Vector3.up, s.Forward);
            for (int i = 0; i < 34; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f);
                Vector3 d = right * (Mathf.Cos(a) * 2.6f) + Vector3.up * (Mathf.Sin(a) * 0.7f) + s.Forward * Random.Range(-0.6f, 0.6f);
                Vector3 v = s.Velocity * 0.86f + d * Random.Range(0.7f, 1.7f);
                if (i % 4 == 0) ParticleKit.Emit(kit.Sparks, c + d, v, Random.Range(0.35f, 0.7f), Random.Range(0.35f, 0.7f), White);
                else ParticleKit.Emit(kit.Dust, c + d, v, Random.Range(0.14f, 0.34f), Random.Range(0.6f, 1.2f), WarmDust);
            }
            if (!reduced) ParticleKit.Emit(kit.Rings, c, s.Velocity, 6f, 0.34f, new Color32(255, 240, 205, 34));
        }

        public void Dive()
        {
            if (reduced) return;
            var s = readout.State;
            windRate += 7f;
            ParticleKit.Emit(kit.Rings, s.position + Vector3.up * 2f, s.Velocity * 0.7f, 3.5f, 0.35f, new Color32(230, 244, 255, 50));
        }

        public void Swoop() => trails.Kick();

        public void Landed(in LandingEvent e)
        {
            Vector3 f = e.forward, r = new Vector3(f.z, 0f, -f.x), p = e.position;
            if (!e.onWater) { Leaves(p, f, e.kind == LandingKind.Smooth ? 16 : 30, e.kind == LandingKind.Splash ? 1.5f : 1f); return; }
            float yaw = Mathf.Atan2(f.x, f.z) * Mathf.Rad2Deg, k = Mathf.InverseLerp(8f, 28f, e.speed);
            p.y = route.WaterHeight(p.z);
            switch (e.kind)
            {
                case LandingKind.Smooth:
                    // Two symmetrical foam wings and long ripples.
                    wake.Burst(1f);
                    sheets.Play(WaterSheets.Kind.Wings, p + f * 0.3f, yaw, 1.15f + 0.25f * k, Mathf.Lerp(5.4f, 7.4f, k), 1.1f, f * (e.speed * 0.98f));
                    decals.Ring(p + f * 1.5f, 1.0f, 9f, 2.0f, 0.9f, yaw, 1.9f, 0.026f);
                    decals.Ring(p + f * 3f, 0.6f, 15f, 3.2f, 0.6f, yaw, 1.7f, 0.018f);
                    Fan(p, f, r, e.speed, 34, 3.8f, 3.2f, 0.86f, 6);
                    break;
                case LandingKind.Okay:
                    wake.Burst(0.6f);
                    sheets.Play(WaterSheets.Kind.Wings, p, yaw, 1f, Mathf.Lerp(4.2f, 6.2f, k), 0.85f, f * (e.speed * 0.6f));
                    decals.Ring(p + f, 0.8f, 7f, 1.6f, 0.8f);
                    Fan(p, f, r, e.speed, 52, 4.2f, 4.6f, 0.6f, 16);
                    break;
                default:
                    wake.Burst(0.8f);
                    sheets.Play(WaterSheets.Kind.Crown, p + f * 0.8f, yaw, 1.2f, 8.4f, 1.25f, f * (e.speed * 0.46f));
                    decals.Ring(p + f, 1.2f, 10f, 2.0f, 1f, 0f, 1f, 0.075f); decals.Ring(p + f, 0.6f, 6f, 2.4f, 0.8f);
                    Crown(p + f * 0.8f, f * (e.speed * 0.48f));
                    lens.Splash(1f); shakeDelay = 0.85f;
                    break;
            }
        }

        /// <summary>Droplets to both sides symmetrically.</summary>
        void Fan(Vector3 p, Vector3 f, Vector3 r, float speed, int drops, float wide, float high, float carry, int mist)
        {
            for (int i = 0; i < drops; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f, q = Random.value;
                Vector3 v = f * (speed * carry * Random.Range(0.75f, 1.05f)) + r * (side * Mathf.Lerp(0.9f, 1.5f, q) * wide) + Vector3.up * (Random.Range(0.35f, 1.1f) * high);
                ParticleKit.Emit(kit.Drops, p + r * (side * 0.45f) + f * Random.Range(-1f, 1f), v, Random.Range(0.05f, 0.15f), Random.Range(0.45f, 0.9f), White);
            }
            for (int i = 0; i < mist; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                ParticleKit.Emit(kit.Mist, p + r * (side * 0.55f) + f * Random.Range(-0.9f, 0.9f), f * (speed * carry * 0.8f) + r * (side * wide * Random.Range(0.4f, 0.9f)) + Vector3.up * (high * Random.Range(0.15f, 0.5f)),
                    Random.Range(0.5f, 1.0f), Random.Range(0.4f, 0.75f), Foam, Random.Range(0f, 360f));
            }
        }

        void Crown(Vector3 p, Vector3 carry)
        {
            for (int i = 0; i < 95; i++)
            {
                float a = i / 95f * Mathf.PI * 2f + Random.Range(-0.05f, 0.05f), q = Random.value; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                ParticleKit.Emit(kit.Drops, p + d * 0.9f, carry + d * Mathf.Lerp(1.6f, 5.4f, q) + Vector3.up * Mathf.Lerp(9.4f, 4f, q) * Random.Range(0.65f, 1.05f), Random.Range(0.07f, 0.24f), Random.Range(0.8f, 1.45f), White);
            }
            for (int i = 0; i < 22; i++)
            {
                float a = Random.Range(0f, Mathf.PI * 2f); var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                ParticleKit.Emit(kit.Mist, p + d * Random.Range(0.4f, 1.1f), carry + d * Random.Range(1f, 3.4f) + Vector3.up * Random.Range(0.8f, 4.6f), Random.Range(0.8f, 1.6f), Random.Range(0.5f, 1.0f), Foam, Random.Range(0f, 360f));
            }
        }

        /// <summary>The Hero shakes its fur: droplets spin outwards from the body.</summary>
        void ShakeOff(in GlideState s)
        {
            for (int i = 0; i < 44; i++)
            {
                float a = i * 0.52f; var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                ParticleKit.Emit(kit.Drops, s.position + Vector3.up * Random.Range(0.6f, 1.7f) + d * 0.35f, s.Velocity * 0.95f + d * Random.Range(2.4f, 4.6f) + Vector3.up * Random.Range(0.4f, 2.6f), Random.Range(0.04f, 0.10f), Random.Range(0.35f, 0.65f), White);
            }
        }

        void GroundPuffs(float dt, in GlideState s)
        {
            spray += dt * Mathf.Lerp(8f, 26f, Mathf.InverseLerp(6f, 22f, s.speed));
            while (spray > 1f) { spray -= 1f; Leaves(s.position - s.Forward * 0.8f, s.Forward, 1, 0.7f); }
        }

        void Leaves(Vector3 p, Vector3 f, int n, float power)
        {
            for (int i = 0; i < n; i++)
            {
                Vector3 v = f * Random.Range(1f, 6f) + new Vector3(Random.Range(-3f, 3f), Random.Range(1.4f, 4.6f), Random.Range(-2f, 2f)) * power;
                ParticleKit.Emit(kit.Leaves, p + new Vector3(Random.Range(-0.6f, 0.6f), 0.1f, Random.Range(-0.6f, 0.6f)), v, Random.Range(0.16f, 0.32f), Random.Range(0.7f, 1.3f), LeafColors[Random.Range(0, LeafColors.Length)]);
                if (i % 5 == 0) ParticleKit.Emit(kit.Mist, p, v * 0.4f, Random.Range(0.4f, 0.8f), Random.Range(0.4f, 0.7f), new Color32(222, 208, 170, 110), Random.Range(0f, 360f));
            }
        }

        public void Fish(Vector3 p, int streak)
        {
            var s = readout?.State ?? default; Vector3 carry = s.Velocity * 0.62f;
            ParticleKit.Emit(kit.Rings, p, carry, 1.15f + 0.05f * Mathf.Min(streak, 10), 0.28f, new Color32(255, 222, 130, 170));
            ParticleKit.Emit(kit.Sparks, p, carry, 1.3f, 0.28f, White);
            int n = 5 + Mathf.Min(streak / 3, 4);
            for (int i = 0; i < n; i++)
            {
                Vector3 d = Random.onUnitSphere;
                ParticleKit.Emit(kit.Sparks, p + d * 0.25f, carry + d * Random.Range(1.6f, 3.8f), Random.Range(0.28f, 0.60f), Random.Range(0.30f, 0.60f), i % 2 == 0 ? Gold : new Color32(255, 246, 214, 255));
            }
        }

        public void Kitten(Vector3 p, bool secret)
        {
            var s = readout?.State ?? default; Vector3 carry = s.Velocity * 0.5f; p += Vector3.up * 0.5f;
            ParticleKit.Emit(kit.Rings, p, carry, 4.2f, 0.6f, new Color32(255, 214, 160, 170)); ParticleKit.Emit(kit.Rings, p, carry, 2.6f, 0.45f, new Color32(255, 246, 220, 150));
            for (int i = 0; i < 26; i++)
            {
                Vector3 d = Random.onUnitSphere; d.y = Mathf.Abs(d.y);
                if (i % 2 == 0) ParticleKit.Emit(kit.Petals, p + d * 0.4f, carry + d * Random.Range(1.6f, 4.2f), Random.Range(0.18f, 0.30f), Random.Range(1.0f, 1.8f), PetalColors[i % 4]);
                else ParticleKit.Emit(kit.Stars, p + d * 0.4f, carry + d * Random.Range(2f, 4.6f), Random.Range(0.20f, 0.36f) * (secret ? 1.25f : 1f), Random.Range(0.7f, 1.2f), Gold, Random.Range(-50f, 50f));
            }
        }

        public void Combo(int combo)
        {
            if (readout == null) return;
            var s = readout.State; int n = Mathf.Min(3 + combo, 10);
            for (int i = 0; i < n; i++)
            {
                float a = i * Mathf.PI * 2f / n; Vector3 d = Vector3.Cross(Vector3.up, s.Forward) * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a);
                ParticleKit.Emit(kit.Sparks, s.position + Vector3.up * 1.2f + d * 0.8f, s.Velocity * 0.95f + d * 1.8f, 0.42f, 0.5f, Gold);
            }
        }

        public void Guide(int level) => fireflies.Set(level > 0);

        public void Finished(in GlideState s)
        {
            finished = true; celebrate = 0f; rippleClock = 0f; fireflies.Set(false);
            Vector3 p = s.position + s.Forward * 3f;
            for (int i = 0; i < 84; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                Vector3 r = Vector3.Cross(Vector3.up, s.Forward);
                ParticleKit.Emit(kit.Petals, p + r * (side * 2.4f), -r * (side * Random.Range(0.2f, 2.2f)) + s.Forward * Random.Range(-0.6f, 2f) + Vector3.up * Random.Range(3.4f, 7f), Random.Range(0.22f, 0.38f), Random.Range(2.4f, 4f), PetalColors[i % 4]);
            }
        }

        /// <summary>Petals drift down around the Hero and the receiver, small ripples at the board.</summary>
        void Celebrate(float dt, in GlideState s)
        {
            celebrate += dt; rippleClock -= dt;
            if (rippleClock <= 0f && s.overWater) { rippleClock = 1.5f; decals.Ring(s.position, 0.9f, 4.4f, 2.6f, 0.38f, 0f, 1f, 0.03f); }
            petalRate += dt * Mathf.Lerp(52f, 12f, celebrate / 6f);
            while (petalRate > 1f)
            {
                petalRate -= 1f;
                Vector3 at = s.position + s.Forward * 2.5f + new Vector3(Random.Range(-4.5f, 5.5f), Random.Range(3.2f, 5.6f), Random.Range(-4.5f, 5f));
                ParticleKit.Emit(kit.Petals, at, new Vector3(Random.Range(-0.5f, 0.5f), -0.5f, Random.Range(-0.4f, 0.4f)), Random.Range(0.20f, 0.35f), Random.Range(3f, 4.6f), PetalColors[Random.Range(0, 4)]);
            }
        }
    }
}
