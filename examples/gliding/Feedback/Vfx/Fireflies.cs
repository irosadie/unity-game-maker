using Example.Core;
using UnityEngine;

namespace Example.Feedback
{
    /// <summary>Guide fireflies: flow from near the player towards the path, and stay until the guidance is over.</summary>
    public sealed class Fireflies
    {
        const int Count = 16;
        readonly ParticleSystem system; readonly ParticleSystem.Particle[] dots = new ParticleSystem.Particle[Count];
        IRouteSurface route; float show, clock; bool active; Vector3 aim;

        public Fireflies(Transform host)
        {
            var go = new GameObject("Fireflies"); go.transform.SetParent(host, false);
            system = go.AddComponent<ParticleSystem>(); system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main; main.playOnAwake = false; main.maxParticles = Count; main.simulationSpace = ParticleSystemSimulationSpace.World; main.startSpeed = 0f; main.gravityModifier = 0f;
            var emission = system.emission; emission.enabled = false; var shape = system.shape; shape.enabled = false;
            var sheet = system.textureSheetAnimation; sheet.enabled = true; sheet.numTilesX = 4; sheet.numTilesY = 4; sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f); sheet.startFrame = new ParticleSystem.MinMaxCurve(14.5f / 16f);
            var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Fx.Load("Add"); Fx.Quiet(r); r.maxParticleSize = 1f;
            go.SetActive(false);
        }

        public void Bind(IRouteSurface surface) { route = surface; Reset(); }
        public void Set(bool on) => active = on;
        public void Reset() { active = false; show = 0f; system.gameObject.SetActive(false); }

        public void Tick(float dt, in GlideState s)
        {
            show = Mathf.MoveTowards(show, active ? 1f : 0f, dt * 1.6f);
            bool on = show > 0f && route != null;
            if (system.gameObject.activeSelf != on) { system.gameObject.SetActive(on); if (on) aim = s.Forward; }
            if (!on) return;
            clock += dt;
            float z = s.position.z + 40f;
            Vector3 to = new Vector3(route.CenterX(z) - s.position.x, 0f, z - s.position.z).normalized;
            aim = Vector3.Slerp(aim, to, 1f - Mathf.Exp(-dt * 3f)).normalized;
            Vector3 side = new Vector3(aim.z, 0f, -aim.x), start = s.position + s.Forward * 3.2f + Vector3.up * 1.7f;
            for (int i = 0; i < Count; i++)
            {
                // Each firefly travels a 3 -> 22 m track that bends from the facing direction to the path direction.
                float u = Mathf.Repeat(clock * 0.42f + i / (float)Count, 1f), k = i * 2.399f;
                Vector3 p = start + Vector3.Lerp(s.Forward, aim, Mathf.SmoothStep(0f, 1f, u * 1.8f)) * (u * 19f);
                float wide = 0.35f + u * 0.9f;
                p += side * (Mathf.Sin(clock * 2.1f + k) * wide) + Vector3.up * (Mathf.Cos(clock * 1.7f + k * 1.3f) * wide * 0.6f);
                p.y = Mathf.Max(p.y, route.SurfaceHeight(p.x, p.z) + 0.6f);
                float glow = Mathf.Sin(u * Mathf.PI) * show * (0.75f + 0.25f * Mathf.Sin(clock * 6f + k));
                dots[i].position = p; dots[i].startSize = 0.55f + 0.35f * u; dots[i].startLifetime = 10f; dots[i].remainingLifetime = 9f; dots[i].randomSeed = (uint)i + 1;
                dots[i].startColor = new Color(1f, 0.90f, 0.42f, Mathf.Clamp01(glow));
            }
            system.SetParticles(dots, Count);
        }
    }
}
