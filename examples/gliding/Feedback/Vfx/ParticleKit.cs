using UnityEngine;

namespace Example.Feedback
{
    /// <summary>Shared particle pool. Everything is emitted through Emit from code, without allocations.</summary>
    public sealed class ParticleKit
    {
        public readonly ParticleSystem Drops, Mist, Petals, Leaves, Stars, Sparks, Rings, Dust, Wind;
        readonly ParticleSystem[] all;
        readonly Transform root;

        public ParticleKit(Transform host)
        {
            root = new GameObject("Particles").transform; root.SetParent(host, false);
            Material alpha = Fx.Load("Alpha"), add = Fx.Load("Add");
            Drops = Make("Droplets", alpha, 340, 4, 4, 1.35f, new Color(0.93f, 0.985f, 1f, 1f));
            Shape(Drops, 1f, 0.30f, 0f, 0.8f);
            Mist = Make("Foam mist", alpha, 170, 1, 3, 0.30f, new Color(1f, 1f, 1f, 0.8f));
            Shape(Mist, 0.55f, 1.6f, 0.06f, 0.25f); Drag(Mist, 1.6f);
            Petals = Make("Petals", alpha, 280, 8, 9, 0.10f, Color.white); Shape(Petals, 1f, 1f, 0.05f, 0.75f); Flutter(Petals, 0.55f); Drag(Petals, 1.1f);
            Leaves = Make("Leaves", alpha, 60, 10, 11, 0.75f, Color.white); Shape(Leaves, 1f, 0.9f, 0f, 0.7f); Flutter(Leaves, 0.5f); Drag(Leaves, 1.4f);
            Stars = Make("Stars", alpha, 110, 13, 13, 0.12f, Color.white); Shape(Stars, 0.6f, 0f, 0.10f, 0.6f); Drag(Stars, 1.8f);
            Sparks = Make("Glint", add, 130, 7, 7, 0f, Color.white); Shape(Sparks, 1f, 0f, 0.12f, 0.35f); Drag(Sparks, 2.6f);
            Rings = Make("Ring", add, 16, 6, 6, 0f, Color.white); Shape(Rings, 0.18f, 1f, 0.02f, 0.25f);
            Dust = Make("Light dust", add, 120, 0, 0, -0.01f, Color.white); Shape(Dust, 0.8f, 0.3f, 0.15f, 0.45f); Drag(Dust, 2.2f);
            Wind = Make("Wind lines", add, 60, 12, 12, 0f, Color.white); Shape(Wind, 1f, 1f, 0.3f, 0.6f); Stretch(Wind, 1f, 1.6f);
            all = new[] { Drops, Mist, Petals, Leaves, Stars, Sparks, Rings, Dust, Wind };
        }

        ParticleSystem Make(string name, Material material, int max, int firstCell, int lastCell, float gravity, Color color)
        {
            var go = new GameObject(name); go.transform.SetParent(root, false);
            var p = go.AddComponent<ParticleSystem>();
            p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = p.main;
            main.playOnAwake = false; main.loop = true; main.maxParticles = max; main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.gravityModifier = gravity; main.startColor = color; main.startSpeed = 0f; main.scalingMode = ParticleSystemScalingMode.Local;
            var emission = p.emission; emission.enabled = false;
            var shape = p.shape; shape.enabled = false;
            var sheet = p.textureSheetAnimation; sheet.enabled = true; sheet.numTilesX = 4; sheet.numTilesY = 4;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f);
            sheet.startFrame = firstCell == lastCell ? new ParticleSystem.MinMaxCurve((firstCell + 0.5f) / 16f) : new ParticleSystem.MinMaxCurve((firstCell + 0.02f) / 16f, (lastCell + 0.98f) / 16f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = material; r.maxParticleSize = 1.2f; Fx.Quiet(r);
            p.Play();
            return p;
        }

        /// <summary>Size from a to b; alpha rises over `fadeIn` then fades from `fadeOut` (fractions of the lifetime).</summary>
        static void Shape(ParticleSystem p, float a, float b, float fadeIn, float fadeOut)
        {
            var size = p.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, a, 0f, (b - a) * 2f), new Keyframe(1f, b, 0f, 0f)));
            var color = p.colorOverLifetime; color.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(fadeIn > 0f ? 0f : 1f, 0f), new GradientAlphaKey(1f, Mathf.Max(0.001f, fadeIn)), new GradientAlphaKey(1f, fadeOut), new GradientAlphaKey(0f, 1f) });
            color.color = g;
        }

        static void Stretch(ParticleSystem p, float length, float velocity)
        {
            var r = p.GetComponent<ParticleSystemRenderer>(); r.renderMode = ParticleSystemRenderMode.Stretch; r.lengthScale = length; r.velocityScale = velocity;
        }

        static void Drag(ParticleSystem p, float drag)
        {
            var l = p.limitVelocityOverLifetime; l.enabled = true; l.limit = 999f; l.dampen = 0f; l.drag = drag; l.multiplyDragByParticleSize = false; l.multiplyDragByParticleVelocity = false;
        }

        /// <summary>Petals and leaves: spin on three axes and flutter.</summary>
        static void Flutter(ParticleSystem p, float strength)
        {
            var main = p.main; main.startRotation3D = true;
            var full = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f); main.startRotationX = full; main.startRotationY = full; main.startRotationZ = full;
            var spin = p.rotationOverLifetime; spin.enabled = true; spin.separateAxes = true;
            spin.x = new ParticleSystem.MinMaxCurve(-3.5f, 3.5f); spin.y = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f); spin.z = new ParticleSystem.MinMaxCurve(-2f, 2f);
            var noise = p.noise; noise.enabled = true; noise.strength = strength; noise.frequency = 1.1f; noise.scrollSpeed = 0.4f; noise.quality = ParticleSystemNoiseQuality.Low;
            p.GetComponent<ParticleSystemRenderer>().alignment = ParticleSystemRenderSpace.World;
        }

        public static void Emit(ParticleSystem p, Vector3 position, Vector3 velocity, float size, float life, Color32 color)
        {
            var e = new ParticleSystem.EmitParams { position = position, velocity = velocity, startSize = size, startLifetime = life, startColor = color };
            p.Emit(e, 1);
        }

        public static void Emit(ParticleSystem p, Vector3 position, Vector3 velocity, float size, float life, Color32 color, float rotation)
        {
            var e = new ParticleSystem.EmitParams { position = position, velocity = velocity, startSize = size, startLifetime = life, startColor = color, rotation = rotation };
            p.Emit(e, 1);
        }

        public void Reset() { foreach (var p in all) p.Clear(); }
    }
}
