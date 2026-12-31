using UnityEngine;

namespace Example.Scenery
{
    /// <summary>The numbers behind scenery.md: noise, grid step, sunbeam brightness, how much of the screen a beam covers, when a colour glows.</summary>
    public static class SceneryMath
    {
        /// <summary>Layers of Perlin noise, -1..1. Each layer is `lacunarity` times finer and `gain` times lower.</summary>
        public static float Fbm(float x, float y, int octaves, float lacunarity = 2f, float gain = 0.5f)
        {
            float sum = 0f, height = 1f, total = 0f;
            for (int i = 0; i < octaves; i++) { sum += (Mathf.PerlinNoise(x, y) * 2f - 1f) * height; total += height; height *= gain; x = x * lacunarity + 17.3f; y = y * lacunarity + 5.1f; }
            return Mathf.Clamp(sum / total, -1f, 1f);
        }

        /// <summary>Sharp crests instead of round hills: for rock. -1..1.</summary>
        public static float Ridged(float x, float y, int octaves) => 1f - 2f * Mathf.Abs(Fbm(x, y, octaves));

        /// <summary>Flat ledges and steep faces, the layers of a sea cliff: heights gather every `step` metres.</summary>
        public static float Terrace(float height, float step) { float s = height / step, floor = Mathf.Floor(s); return (floor + Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.95f, s - floor))) * step; }

        /// <summary>Largest grid step that still draws the finest layer: four cells per wave.</summary>
        public static float GridStep(float wavelength, int octaves, float lacunarity = 2f) => wavelength / Mathf.Pow(lacunarity, octaves - 1) / 4f;

        /// <summary>Dust in the air scatters mostly forward (Henyey-Greenstein, 1 when looking straight at the sun).</summary>
        public static float Forward(float cosToSun, float g) => Mathf.Pow((1f - g) * (1f - g) / (1f + g * g - 2f * g * cosToSun), 1.5f);

        /// <summary>Part of the screen that a beam seen from the side covers. 1 = the whole screen drawn once more.</summary>
        public static float Coverage(float length, float width, float distance, float fovY, float aspect)
        {
            float half = Mathf.Tan(fovY * 0.5f * Mathf.Deg2Rad);
            return length * width / (4f * distance * distance * half * half * aspect);
        }

        /// <summary>Part of a colour that URP 17 bloom takes, from its brightest channel (linear) and the volume's threshold (gamma).</summary>
        public static float Bloom(float brightest, float threshold)
        {
            float t = Mathf.GammaToLinearSpace(threshold), knee = t * 0.5f, soft = Mathf.Clamp(brightest - t + knee, 0f, 2f * knee);
            return Mathf.Max(brightest - t, soft * soft / (4f * knee + 1e-4f)) / Mathf.Max(brightest, 1e-4f);
        }

        /// <summary>Speed of a wave on deep water, m/s.</summary>
        public static float WaveSpeed(float wavelength) => Mathf.Sqrt(9.81f * wavelength / (2f * Mathf.PI));
    }
}
