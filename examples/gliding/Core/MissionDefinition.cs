using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Example.Core
{
    /// <summary>One mission. Stored as JSON in Resources/Missions, one file per mission.</summary>
    [Serializable]
    public sealed class MissionDefinition
    {
        public string id;                 // "w1_m03"
        public int world;                 // 1..3
        public int index;                 // 1..10
        /// <summary>delivery | landing | kittens</summary>
        public string type;
        public string titleId, titleEn;
        public string briefId, briefEn;
        /// <summary>Id of the NPC at the end of the path, see NpcIds.</summary>
        public string recipient;
        public int seed;
        public int baseReward;
        public SegmentDefinition[] segments = Array.Empty<SegmentDefinition>();
        public SpotDefinition[] islands = Array.Empty<SpotDefinition>();
        public SpotDefinition[] thermals = Array.Empty<SpotDefinition>();
        public SpotDefinition[] kittens = Array.Empty<SpotDefinition>();
        /// <summary>The secret kitten, for the third paw print.</summary>
        public SpotDefinition secret;
        public SpotDefinition landmark;
        /// <summary>Only for type "landing".</summary>
        public SpotDefinition target;
        public GoalDefinition optionalGoal;
    }

    [Serializable]
    public sealed class SegmentDefinition
    {
        /// <summary>calm | river | falls | lake</summary>
        public string type;
        public float length = 100f;
        /// <summary>Half width of the water, metres.</summary>
        public float halfWidth = 20f;
        /// <summary>Shift of the centre line to the right along the segment, metres.</summary>
        public float bend;
        /// <summary>Wave height from trough to crest, metres.</summary>
        public float swell;
        public float wavelength = 50f;
        /// <summary>Water height drop along the segment. For "falls" this is the waterfall height.</summary>
        public float drop;
    }

    /// <summary>A point on the path. offset: -1 = left edge, 0 = centre, +1 = right edge.</summary>
    [Serializable]
    public sealed class SpotDefinition
    {
        public string id;
        public float z;
        public float offset;
        public float radius;
        /// <summary>Island: height. Updraft: strength m/s. Others: height above the water.</summary>
        public float height;
        public bool Exists => z > 0f;
    }

    [Serializable]
    public sealed class GoalDefinition
    {
        /// <summary>smooth_landing | fish | all_kittens | bullseye | combo | air_time</summary>
        public string type;
        public float count;
    }

    public static class WorldIds
    {
        public const int MorningRiver = 1, CloudLake = 2, SunsetBay = 3;
        public const int Count = 3, MissionsPerWorld = 10, PawsToUnlock = 15;
    }

    public static class NpcIds
    {
        public const string Otter = "otter", Tapir = "tapir", Turtle = "turtle", Hornbill = "hornbill", Monkey = "proboscis", Dolphin = "dolphin";
        public static readonly string[] All = { Otter, Tapir, Turtle, Hornbill, Monkey, Dolphin };
    }

    /// <summary>Kitten id. Every mission hides one; the Characters module decides how it looks.</summary>
    public static class KittenIds
    {
        public static readonly string[] All =
        {
            "marmalade", "grey", "stripes", "snow", "coffee", "sesame", "ginger", "cloudy", "honey", "charcoal",
            "milk", "caramel", "ash", "rice", "turmeric", "clove", "cloud", "spots", "jasmine", "meatball",
            "sunset", "sand", "salt", "pepper", "coconut", "wave", "coral", "tempeh", "squid", "moon"
        };
    }

    public static class MissionCatalog
    {
        static List<MissionDefinition> all;
        public static IReadOnlyList<MissionDefinition> All => all ??= Resources.LoadAll<TextAsset>("Missions")
            .Select(a => MissionStretch.Apply(JsonUtility.FromJson<MissionDefinition>(a.text)))
            .OrderBy(m => m.world).ThenBy(m => m.index).ToList();
        public static MissionDefinition Get(string id) => All.FirstOrDefault(m => m.id == id);
        public static MissionDefinition Next(string id)
        {
            for (int i = 0; i < All.Count - 1; i++) if (All[i].id == id) return All[i + 1];
            return null;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Reload() => all = null;
    }
}
