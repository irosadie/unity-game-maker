using Example.Domain.Localization;
using System;
using System.Collections.Generic;
using System.Linq;

namespace Example.Domain.Progress
{
    /// <summary>What a quest is about. A day has one of each, so that no two are done by the same thing.</summary>
    public enum QuestKind
    {
        /// <summary>Getting to the depot.</summary>
        Delivery,

        /// <summary>Driving well.</summary>
        Care,

        /// <summary>What there is to do on the way.</summary>
        Road
    }

    /// <summary>One of the orders of the day.</summary>
    public sealed class Quest
    {
        public Quest(string id, QuestKind kind, Metric metric, int target, int reward)
        {
            Id = id;
            Kind = kind;
            Metric = metric;
            Target = target;
            Reward = reward;
        }

        /// <summary>Saved with the progress made, so a new target needs a new id.</summary>
        public string Id { get; }
        public QuestKind Kind { get; }
        public string Description => Loc.T($"quest.{Id}");
        public Metric Metric { get; }
        public int Target { get; }
        public int Reward { get; }
    }

    /// <summary>A quest of today and how far the player is with it.</summary>
    public sealed class QuestProgress
    {
        public QuestProgress(Quest quest, int count = 0)
        {
            Quest = quest;
            Count = Math.Clamp(count, 0, quest.Target);
        }

        public Quest Quest { get; }
        public int Count { get; private set; }
        public bool Done => Count >= Quest.Target;

        /// <summary>Returns true when this finishes the quest. Its reward is paid once.</summary>
        public bool Add(int amount)
        {
            if (Done || amount <= 0) return false;
            Count = Math.Min(Quest.Target, Count + amount);
            return Done;
        }
    }

    public static class DailyQuests
    {
        public const int PerDay = 3;

        public static IReadOnlyList<Quest> Pool { get; } = new[]
        {
            new Quest("deliver", QuestKind.Delivery, Metric.Deliveries, 2, 60),
            new Quest("on_time", QuestKind.Delivery, Metric.OnTimeDeliveries, 2, 80),
            new Quest("parcels", QuestKind.Delivery, Metric.ParcelsDelivered, 150, 60),
            new Quest("rain", QuestKind.Delivery, Metric.RainDeliveries, 1, 50),
            new Quest("clean", QuestKind.Care, Metric.CleanDeliveries, 1, 60),
            new Quest("three_stars", QuestKind.Care, Metric.ThreeStarDeliveries, 1, 80),
            new Quest("red_lights_2", QuestKind.Care, Metric.RedLightStops, 2, 60),
            new Quest("coins_300", QuestKind.Road, Metric.CoinsPicked, 300, 50),
            new Quest("near_misses", QuestKind.Road, Metric.NearMisses, 3, 60),
            new Quest("turbo_5", QuestKind.Road, Metric.TurbosUsed, 5, 50)
        };

        public static Quest Find(string id) => Pool.FirstOrDefault(quest => quest.Id == id);

        /// <summary>One of each kind, the same for the whole of one day, whatever the device.</summary>
        /// <param name="day">The date as yyyy-MM-dd.</param>
        public static IReadOnlyList<Quest> For(string day)
        {
            var hash = 2166136261u; // FNV-1a.
            foreach (var letter in day) hash = unchecked((hash ^ letter) * 16777619u);

            var picked = new List<Quest>(PerDay);
            foreach (var kind in new[] { QuestKind.Delivery, QuestKind.Care, QuestKind.Road })
            {
                var choices = Pool.Where(quest => quest.Kind == kind).ToList();
                picked.Add(choices[(int)(hash % (uint)choices.Count)]);
                hash = unchecked(hash * 16777619u + 0x9e3779b9u);
            }
            return picked;
        }
    }
}
