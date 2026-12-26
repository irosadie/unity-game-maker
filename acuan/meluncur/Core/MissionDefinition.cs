using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Acuan.Core
{
    /// <summary>Satu misi. Disimpan sebagai JSON di Resources/Missions, satu file per misi.</summary>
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
        /// <summary>Id NPC di ujung jalur, lihat NpcIds.</summary>
        public string recipient;
        public int seed;
        public int baseReward;
        public SegmentDefinition[] segments = Array.Empty<SegmentDefinition>();
        public SpotDefinition[] islands = Array.Empty<SpotDefinition>();
        public SpotDefinition[] thermals = Array.Empty<SpotDefinition>();
        public SpotDefinition[] kittens = Array.Empty<SpotDefinition>();
        /// <summary>Anak kucing rahasia, untuk jejak kaki ketiga.</summary>
        public SpotDefinition secret;
        public SpotDefinition landmark;
        /// <summary>Hanya untuk type "landing".</summary>
        public SpotDefinition target;
        public GoalDefinition optionalGoal;
    }

    [Serializable]
    public sealed class SegmentDefinition
    {
        /// <summary>calm | river | falls | lake</summary>
        public string type;
        public float length = 100f;
        /// <summary>Setengah lebar air, meter.</summary>
        public float halfWidth = 20f;
        /// <summary>Pergeseran garis tengah ke kanan sepanjang segmen, meter.</summary>
        public float bend;
        /// <summary>Tinggi ombak dari lembah ke puncak, meter.</summary>
        public float swell;
        public float wavelength = 50f;
        /// <summary>Penurunan tinggi air sepanjang segmen. Untuk "falls" ini tinggi air terjun.</summary>
        public float drop;
    }

    /// <summary>Titik di jalur. offset: -1 = tepi kiri, 0 = tengah, +1 = tepi kanan.</summary>
    [Serializable]
    public sealed class SpotDefinition
    {
        public string id;
        public float z;
        public float offset;
        public float radius;
        /// <summary>Pulau: tinggi. Angin naik: kekuatan m/dtk. Lainnya: tinggi di atas air.</summary>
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
        public const int SungaiPagi = 1, DanauAwan = 2, TelukSenja = 3;
        public const int Count = 3, MissionsPerWorld = 10, PawsToUnlock = 15;
    }

    public static class NpcIds
    {
        public const string Otter = "berang", Tapir = "tapir", Turtle = "penyu", Hornbill = "enggang", Monkey = "bekantan", Dolphin = "lumba";
        public static readonly string[] All = { Otter, Tapir, Turtle, Hornbill, Monkey, Dolphin };
    }

    /// <summary>Id anak kucing. Setiap misi menyembunyikan satu; tampilannya ditentukan modul Characters.</summary>
    public static class KittenIds
    {
        public static readonly string[] All =
        {
            "oyen", "abu", "belang", "salju", "kopi", "wijen", "jahe", "mendung", "madu", "arang",
            "susu", "karamel", "kelabu", "nasi", "kunyit", "cengkeh", "awan", "bintik", "melati", "bakso",
            "senja", "pasir", "garam", "lada", "kelapa", "ombak", "koral", "tempe", "cumi", "bulan"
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
