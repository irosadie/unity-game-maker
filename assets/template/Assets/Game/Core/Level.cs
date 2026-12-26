using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace __NS__.Core
{
    /// <summary>One level, one JSON file in Resources/Levels.</summary>
    [Serializable]
    public sealed class LevelDefinition
    {
        public string id;
        public int world = 1, index = 1, seed = 1;
        public string titleId, titleEn;
        public float length = 2000f, halfWidth = 14f, bend = 22f, bendLength = 280f, ripple = 4f, rippleLength = 170f;
    }

    public static class LevelCatalog
    {
        static List<LevelDefinition> all;
        public static IReadOnlyList<LevelDefinition> All => all ??= Resources.LoadAll<TextAsset>("Levels")
            .Select(a => JsonUtility.FromJson<LevelDefinition>(a.text)).OrderBy(l => l.world).ThenBy(l => l.index).ToList();
        public static LevelDefinition Get(string id) => All.FirstOrDefault(l => l.id == id);
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clear() => all = null;
    }

    /// <summary>Route shape built from level data. Deterministic: shared by physics, visuals, and tests.</summary>
    public sealed class Route
    {
        public readonly LevelDefinition Level;
        readonly float phase, phase2;
        public Route(LevelDefinition level) 
        {
            Level = level; var random = new System.Random(level.seed);
            phase = (float)random.NextDouble() * 6.283f; phase2 = (float)random.NextDouble() * 6.283f;
        }

        public float Length => Level.length;
        public float HalfWidth(float z) => Level.halfWidth;
        /// <summary>Straight at the start and end so the player is ready and the goal is visible.</summary>
        public float CenterX(float z)
        {
            float fade = Mathf.SmoothStep(0f, 1f, (z - 60f) / 200f) * Mathf.SmoothStep(0f, 1f, (Length - 60f - z) / 200f);
            return fade * (Level.bend * Mathf.Sin(z * Mathf.PI * 2f / Level.bendLength + phase) + Level.ripple * Mathf.Sin(z * Mathf.PI * 2f / Level.rippleLength + phase2));
        }
        public float TangentYaw(float z) => Mathf.Atan2(CenterX(z + 1f) - CenterX(z - 1f), 2f) * Mathf.Rad2Deg;
    }
}
