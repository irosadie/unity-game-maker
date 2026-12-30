using Example.Domain.Localization;
using System.Collections.Generic;

namespace Example.Domain.Progress
{
    /// <summary>A goal that is reached once and pays coins.</summary>
    public sealed class Achievement
    {
        public Achievement(string id, Metric metric, int target, int reward)
        {
            Id = id;
            Metric = metric;
            Target = target;
            Reward = reward;
        }

        /// <summary>Saved, so it must not change.</summary>
        public string Id { get; }
        public string Name => Loc.T($"achievement.{Id}.name");
        public string Description => Loc.T($"achievement.{Id}.text");
        public Metric Metric { get; }
        public int Target { get; }
        public int Reward { get; }
    }

    /// <summary>
    /// Every one asks for something of its own, so that a single good run does not open half the list: a few in the
    /// first runs, most within fifteen, the last ones for whoever keeps playing. A target may be raised later;
    /// what somebody already has stays theirs.
    /// </summary>
    public static class Achievements
    {
        public static IReadOnlyList<Achievement> All { get; } = new[]
        {
            // The first few runs.
            new Achievement("first_delivery", Metric.Deliveries, 1, 50),
            new Achievement("first_buy", Metric.ItemsBought, 1, 50),
            new Achievement("three_stars", Metric.ThreeStarDeliveries, 1, 100),
            new Achievement("pulled_over", Metric.PulledOver, 1, 50),

            // Skill and daring.
            new Achievement("clean", Metric.CleanDeliveries, 3, 100),
            new Achievement("on_time", Metric.OnTimeDeliveries, 5, 100),
            new Achievement("near_misses", Metric.NearMisses, 15, 100),
            new Achievement("red_lights", Metric.RedLightStops, 10, 100),
            new Achievement("coin_sweep", Metric.BestCoinsInRun, 350, 150),
            new Achievement("rough_road", Metric.RoughCleanDeliveries, 1, 100),
            new Achievement("rain", Metric.StormCleanDeliveries, 1, 150),
            new Achievement("last_minute", Metric.LastMinuteDeliveries, 1, 100),
            new Achievement("calm_streak", Metric.BestCalmStreak, 5, 200),

            // For whoever keeps playing.
            new Achievement("all_levels", Metric.LevelsDelivered, 5, 300),
            new Achievement("ten_deliveries", Metric.Deliveries, 10, 150),
            new Achievement("all_paints", Metric.PaintsBought, 4, 300),
            new Achievement("parcels", Metric.ParcelsDelivered, 2000, 300),
            new Achievement("all_upgrades", Metric.UpgradesBought, 4, 500),
            new Achievement("all_stars", Metric.TotalStars, 15, 500),
            new Achievement("fifty_deliveries", Metric.Deliveries, 50, 500)
        };
    }
}
