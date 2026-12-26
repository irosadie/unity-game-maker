using UnityEngine;

namespace Example.Characters
{
    /// <summary>Damped spring with an exact solution, gives the same result at 30 and 120 fps.</summary>
    public struct Spring
    {
        public float x, v;

        /// <param name="hz">Oscillation frequency.</param>
        /// <param name="damping">1 = no bounce, 0.3 = bounces a few times.</param>
        public float Step(float target, float hz, float damping, float dt)
        {
            if (dt <= 0f) return x;
            float w = hz * 2f * Mathf.PI, z = Mathf.Min(damping, 0.999f);
            float wd = w * Mathf.Sqrt(1f - z * z), decay = Mathf.Exp(-z * w * dt);
            float d = x - target, c = Mathf.Cos(wd * dt), s = Mathf.Sin(wd * dt);
            float b = (v + z * w * d) / wd;
            float next = decay * (d * c + b * s);
            v = decay * (v * c - (z * w * b + wd * d) * s);
            x = target + next;
            return x;
        }

        public void Set(float value) { x = value; v = 0f; }
    }

    static class Ease
    {
        public static float Follow(float rate, float dt) => 1f - Mathf.Exp(-rate * dt);
        public static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3f - 2f * t); }
        /// <summary>0 at both ends, 1 in the middle.</summary>
        public static float Hump(float t) => Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI);
        /// <summary>Rises to 1 within a, holds, then falls at the end.</summary>
        public static float Window(float t, float length, float a, float b) => Smooth(t / a) * Smooth((length - t) / b);
    }
}
