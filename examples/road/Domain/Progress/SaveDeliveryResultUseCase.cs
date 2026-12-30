using System;
using System.Collections.Generic;
using Example.Domain.Delivery;

namespace Example.Domain.Progress
{
    /// <summary>What a finished run added, for showing it to the player.</summary>
    public sealed class RunSummary
    {
        public RunSummary(IReadOnlyList<Achievement> achievements, IReadOnlyList<Quest> quests, int place, float seconds)
        {
            Achievements = achievements;
            Quests = quests;
            Place = place;
            Seconds = seconds;
        }

        public IReadOnlyList<Achievement> Achievements { get; }

        /// <summary>Quests of the day finished by this run.</summary>
        public IReadOnlyList<Quest> Quests { get; }

        /// <summary>Place on the level's table of times, or zero.</summary>
        public int Place { get; }
        public float Seconds { get; }
    }

    public sealed class SaveDeliveryResultUseCase
    {
        private const int LastMinutes = 3; // Game minutes left until the depot expects the cargo: twenty real seconds.
        private const float FastOnRoughSeconds = 10f;

        private readonly IProgressRepository _repository;

        public SaveDeliveryResultUseCase(IProgressRepository repository) =>
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));

        /// <summary>Call when a run is over, delivered or not.</summary>
        /// <param name="seconds">Real time the run took.</param>
        /// <param name="day">Today, as yyyy-MM-dd.</param>
        /// <param name="fastestPossible">A shorter time than this cannot have been driven and is not recorded.</param>
        public RunSummary Execute(DeliverySession session, float seconds, string day, float fastestPossible = 0f)
        {
            if (session.Status == DeliveryStatus.EnRoute) throw new InvalidOperationException("The run is not over.");

            var progress = _repository.Load();
            progress.StartDay(day);
            var gains = Gains(session, progress);

            var finished = new List<Quest>();
            foreach (var pair in gains) progress.Count(pair.Key, pair.Value);
            foreach (var quest in progress.Quests)
            {
                if (!gains.TryGetValue(quest.Quest.Metric, out var amount) || !quest.Add(amount)) continue;
                progress.AddCoins(quest.Quest.Reward);
                finished.Add(quest.Quest);
            }

            var place = 0;
            if (session.Status == DeliveryStatus.Delivered)
            {
                progress.RecordStars(session.Mission.Id, session.Stars);
                progress.AddCoins(session.Reward);
                if (seconds >= fastestPossible)
                    place = progress.AddRecord(new TimeRecord(session.Mission.Id, progress.Name, seconds, session.Stars));
            }

            var achievements = progress.UnlockAchievements();
            _repository.Save(progress);
            return new RunSummary(achievements, finished, place, seconds);
        }

        private static Dictionary<Metric, int> Gains(DeliverySession session, PlayerProgress progress)
        {
            var tally = session.Tally;
            var gains = new Dictionary<Metric, int>
            {
                [Metric.RedLightStops] = tally.RedLightStops,
                [Metric.NearMisses] = tally.NearMisses,
                [Metric.Escapes] = tally.Escapes,
                [Metric.PulledOver] = tally.PulledOver,
                [Metric.CoinsPicked] = tally.CoinsPicked,
                [Metric.TurbosUsed] = tally.TurbosUsed
            };
            progress.SetCount(Metric.BestCoinsInRun, Math.Max(progress.Value(Metric.BestCoinsInRun), tally.CoinsPicked));

            var delivered = session.Status == DeliveryStatus.Delivered;
            // Only running a light ends it: food that was spilled or late is no offence.
            var streak = session.HasViolation ? 0 : progress.Value(Metric.CalmStreak) + (delivered ? 1 : 0);
            progress.SetCount(Metric.CalmStreak, streak);
            progress.SetCount(Metric.BestCalmStreak, Math.Max(progress.Value(Metric.BestCalmStreak), streak));
            if (!delivered) return gains;

            var clean = session.Cargo.IntactParcels == session.Cargo.TotalParcels;
            gains[Metric.Deliveries] = 1;
            gains[Metric.ParcelsDelivered] = session.Cargo.IntactParcels;
            gains[Metric.CleanDeliveries] = clean ? 1 : 0;
            var minutesLeft = session.TargetAt - session.Now;
            gains[Metric.OnTimeDeliveries] = minutesLeft >= 0d ? 1 : 0;
            gains[Metric.ThreeStarDeliveries] = session.Stars == 3 ? 1 : 0;
            gains[Metric.RainDeliveries] = tally.DroveInRain ? 1 : 0;
            gains[Metric.RoughCleanDeliveries] = clean && tally.FastOnRoughSeconds >= FastOnRoughSeconds ? 1 : 0;
            gains[Metric.StormCleanDeliveries] = clean && tally.DroveInStorm ? 1 : 0;
            gains[Metric.LastMinuteDeliveries] = minutesLeft >= 0d && minutesLeft <= LastMinutes ? 1 : 0;
            return gains;
        }
    }
}
