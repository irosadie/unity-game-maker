using System;
using UnityEngine;

namespace Example.Gameplay.World
{
    /// <summary>Which parts of the map are village, rice field or garden.</summary>
    internal sealed class LandUse
    {
        private const float BlendMeters = 14f;

        private readonly RoadField _field;
        private readonly Stretch[] _villages;
        private readonly Stretch[] _gardens;

        public LandUse(RoadField field, Stretch[] villages, Stretch[] gardens)
        {
            _field = field;
            _villages = villages;
            _gardens = gardens;
        }

        public float Village(float x, float z) =>
            Weight(_villages, _field.Along(x, z)) * Mathf.InverseLerp(62f, 48f, _field.Distance(x, z));

        /// <summary>Dry land with trees: coconut, banana and shade trees.</summary>
        public float Garden(float x, float z)
        {
            var groves = Mathf.InverseLerp(0.72f, 0.80f, Mathf.PerlinNoise(x * 0.013f + 31f, z * 0.013f + 77f)) * Mathf.InverseLerp(24f, 40f, _field.Distance(x, z));
            return Mathf.Max(groves, Weight(_gardens, _field.Along(x, z)) * Mathf.InverseLerp(80f, 60f, _field.Distance(x, z)));
        }

        public float Paddy(float x, float z) => 1f - Mathf.Max(Village(x, z), Garden(x, z));

        private static float Weight(Stretch[] stretches, float along)
        {
            var result = 0f;
            foreach (var s in stretches)
                result = Mathf.Max(result, Mathf.Min(Mathf.InverseLerp(s.from - BlendMeters, s.from, along), Mathf.InverseLerp(s.to + BlendMeters, s.to, along)));
            return result;
        }
    }

    /// <summary>Part of the road, in meters from the start.</summary>
    [Serializable]
    public struct Stretch
    {
        public float from;
        public float to;
    }
}
