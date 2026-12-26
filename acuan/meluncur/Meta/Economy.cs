using System;
using Acuan.Core;

namespace Acuan.Meta
{
    public enum Upgrade { Board, Canopy, Swoop, Magnet }

    /// <summary>Angka ekonomi PRD bagian 12. Tanpa keadaan, supaya mudah diuji.</summary>
    public static class Economy
    {
        public const int UpgradeCount = 4, MaxLevel = 10;
        /// <summary>Hadiah pokok saat mengulang misi yang sudah pernah selesai.</summary>
        public const float ReplayBase = 0.4f;
        public const int DailyBonus = 50;
        public const int AdsPerDay = 6;

        /// <summary>Biaya naik ke level n (1..10): 50 x 1,25^(n-1).</summary>
        public static int UpgradeCost(int level) =>
            level < 1 || level > MaxLevel ? 0 : (int)Math.Round(50.0 * Math.Pow(1.25, level - 1), MidpointRounding.AwayFromZero);

        public static int TrackTotal() { int sum = 0; for (int n = 1; n <= MaxLevel; n++) sum += UpgradeCost(n); return sum; }

        public static GlideModifiers Modifiers(int[] levels) => new GlideModifiers
        {
            cruiseBonus = 0.15f * T(levels, Upgrade.Board),
            sinkReduction = 0.3f * T(levels, Upgrade.Canopy),
            swoopBonus = 0.10f * T(levels, Upgrade.Swoop),
            magnetRadius = 2f + 3f * T(levels, Upgrade.Magnet)
        };

        static float T(int[] levels, Upgrade u) => levels[(int)u] / (float)MaxLevel;

        /// <summary>Rata-rata dunia 120/160/200 = pokok 60/90/120 + ikan di jalur + kombo.</summary>
        public static int DefaultBase(int world) => world <= 1 ? 60 : world == 2 ? 90 : 120;

        public static RewardSummary Reward(int missionBase, bool replay, int fish, int maxCombo)
        {
            var r = new RewardSummary
            {
                baseFish = replay ? (int)Math.Round(missionBase * ReplayBase) : missionBase,
                collectedFish = Math.Max(0, fish)
            };
            r.comboBonus = (int)Math.Round(r.collectedFish * (double)ComboTracker.Bonus(Math.Max(0, maxCombo)), MidpointRounding.AwayFromZero);
            r.total = r.baseFish + r.collectedFish + r.comboBonus;
            return r;
        }

        public static int PawBits(MissionResult r) => 1 | (r.optionalDone ? 2 : 0) | (r.secretFound ? 4 : 0);
    }
}
