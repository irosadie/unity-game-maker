using System;
using System.Collections.Generic;
using Acuan.Core;

namespace Acuan.Meta
{
    /// <summary>Surat Harian: satu misi yang sudah terbuka dengan satu permintaan khusus. Hanya bergantung pada tanggal lokal.</summary>
    public static class DailyLetter
    {
        static readonly GoalDefinition[] Wishes =
        {
            new GoalDefinition { type = "fish", count = 25 },
            new GoalDefinition { type = "smooth_landing", count = 2 },
            new GoalDefinition { type = "no_splash", count = 1 },
            new GoalDefinition { type = "combo", count = 4 },
            new GoalDefinition { type = "air_time", count = 25 }
        };

        public static int DayKey(DateTime d) => d.Year * 10000 + d.Month * 100 + d.Day;

        public static GoalDefinition Wish(int day) => Wishes[(int)(Hash(day, 7) % (uint)Wishes.Length)];

        public static string Pick(int day, IReadOnlyList<string> unlocked) =>
            unlocked.Count == 0 ? "" : unlocked[(int)(Hash(day, 3) % (uint)unlocked.Count)];

        public static bool WishDone(GoalDefinition wish, MissionResult r)
        {
            switch (wish.type)
            {
                case "fish": return r.fishCollected >= wish.count;
                case "smooth_landing": return r.smoothLandings >= wish.count;
                case "no_splash": return r.splashes == 0;
                case "combo": return r.maxCombo >= wish.count;
                case "air_time": return r.airTime >= wish.count;
                default: return false;
            }
        }

        static uint Hash(int day, uint salt)
        {
            uint h = (uint)day * 2654435761u + salt * 40503u;
            h ^= h >> 15; h *= 2246822519u; h ^= h >> 13; h *= 3266489917u; return h ^ (h >> 16);
        }
    }
}
