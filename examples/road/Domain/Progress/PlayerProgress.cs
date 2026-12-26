using System;
using System.Collections.Generic;
using System.Linq;

namespace Example.Domain.Progress
{
    /// <summary>One time on a level's table.</summary>
    public readonly struct TimeRecord
    {
        public TimeRecord(string missionId, string name, float seconds, int stars)
        {
            MissionId = missionId;
            Name = name;
            Seconds = seconds;
            Stars = stars;
        }

        public string MissionId { get; }
        public string Name { get; }
        public float Seconds { get; }
        public int Stars { get; }
    }

    public enum Purchase
    {
        Bought,
        AlreadyOwned,
        TooExpensive
    }

    /// <summary>Everything about the player that survives a restart, except the settings.</summary>
    public sealed class PlayerProgress
    {
        public const string GuestName = "Guest";
        public const int NameLength = 14;
        public const int RecordsPerLevel = 5;

        private readonly Dictionary<string, int> _bestStars = new();
        private readonly Dictionary<Metric, int> _counts = new();
        private readonly HashSet<string> _achievements = new();
        private readonly HashSet<string> _owned = new();
        private readonly Dictionary<GarageSlot, string> _equipped = new();
        private readonly List<TimeRecord> _records = new();
        private List<QuestProgress> _quests = new();

        public IReadOnlyDictionary<string, int> BestStars => _bestStars;
        public IReadOnlyDictionary<Metric, int> Counts => _counts;
        public IReadOnlyCollection<string> UnlockedAchievements => _achievements;
        public IReadOnlyCollection<string> Owned => _owned;
        public IReadOnlyDictionary<GarageSlot, string> Equipped => _equipped;

        /// <summary>Every level's table, fastest first within a level.</summary>
        public IReadOnlyList<TimeRecord> Records => _records;

        public int Coins { get; private set; }

        /// <summary>Uses left on emergency letters.</summary>
        public int Letters { get; private set; }

        public string Name { get; private set; } = GuestName;

        /// <summary>The day the quests are for, as yyyy-MM-dd.</summary>
        public string QuestDay { get; private set; } = string.Empty;

        public IReadOnlyList<QuestProgress> Quests => _quests;

        /// <summary>The first level is open; each next one after the level before it was delivered.</summary>
        public bool IsUnlocked(IReadOnlyList<string> missionIds, int level) =>
            level == 0 || level > 0 && level < missionIds.Count && _bestStars.ContainsKey(missionIds[level - 1]);

        public void AddCoins(int amount)
        {
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount));
            Coins = (int)Math.Min(int.MaxValue, (long)Coins + amount);
        }

        /// <summary>Keeps the best result only. Returns true if it improved.</summary>
        public bool RecordStars(string missionId, int stars)
        {
            if (string.IsNullOrWhiteSpace(missionId)) throw new ArgumentException("Mission id is required.", nameof(missionId));
            if (stars < 0 || stars > 3) throw new ArgumentOutOfRangeException(nameof(stars));
            if (stars == 0 || (_bestStars.TryGetValue(missionId, out var best) && best >= stars)) return false;
            _bestStars[missionId] = stars;
            return true;
        }

        public void Rename(string name)
        {
            var trimmed = (name ?? string.Empty).Trim();
            if (trimmed.Length > NameLength) trimmed = trimmed.Substring(0, NameLength).TrimEnd();
            Name = trimmed.Length == 0 ? GuestName : trimmed;
        }

        public int Value(Metric metric) => metric switch
        {
            Metric.TotalStars => _bestStars.Values.Sum(),
            Metric.LevelsDelivered => _bestStars.Count,
            Metric.ItemsBought => _owned.Count + (Letters > 0 ? 1 : 0),
            Metric.PaintsBought => _owned.Count(id => GarageCatalog.Find(id)?.Slot == GarageSlot.Paint),
            Metric.UpgradesBought => _owned.Count(id => GarageCatalog.Find(id)?.Slot == GarageSlot.Upgrade),
            _ => _counts.TryGetValue(metric, out var count) ? count : 0
        };

        public void SetCount(Metric metric, int value) => _counts[metric] = Math.Max(0, value);

        public void Count(Metric metric, int amount)
        {
            if (amount > 0) SetCount(metric, (int)Math.Min(int.MaxValue, (long)Value(metric) + amount));
        }

        /// <summary>Unlocks and pays every achievement that is now reached. Returns the new ones.</summary>
        public IReadOnlyList<Achievement> UnlockAchievements()
        {
            var unlocked = new List<Achievement>();
            foreach (var achievement in Achievements.All)
            {
                if (Value(achievement.Metric) < achievement.Target || !_achievements.Add(achievement.Id)) continue;
                AddCoins(achievement.Reward);
                unlocked.Add(achievement);
            }
            return unlocked;
        }

        public bool HasAchievement(string id) => _achievements.Contains(id);

        /// <summary>Puts back an achievement from a save, without paying it again.</summary>
        public void RestoreAchievement(string id) => _achievements.Add(id);

        /// <summary>A new day brings new quests; on the same day they stay as they were.</summary>
        public void StartDay(string day)
        {
            if (day == QuestDay && _quests.Count == DailyQuests.PerDay) return;
            QuestDay = day;
            _quests = DailyQuests.For(day).Select(quest => new QuestProgress(quest)).ToList();
        }

        public void RestoreQuests(string day, IEnumerable<QuestProgress> quests)
        {
            QuestDay = day ?? string.Empty;
            _quests = quests.ToList();
        }

        public bool Owns(string itemId) => _owned.Contains(itemId) || GarageCatalog.Find(itemId) is { Price: 0 };

        public string EquippedIn(GarageSlot slot) =>
            _equipped.TryGetValue(slot, out var id) && Owns(id) ? id : GarageCatalog.Default(slot);

        public Purchase Buy(GarageItem item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            var letter = item.Slot == GarageSlot.Letter;
            if (letter ? Letters + GarageCatalog.LetterUses > GarageCatalog.MostLetters : Owns(item.Id)) return Purchase.AlreadyOwned;
            if (Coins < item.Price) return Purchase.TooExpensive;

            Coins -= item.Price;
            if (letter) Letters += GarageCatalog.LetterUses;
            else
            {
                _owned.Add(item.Id);
                Equip(item.Id); // Bought to be used.
            }
            return Purchase.Bought;
        }

        public bool Equip(string itemId)
        {
            var item = GarageCatalog.Find(itemId);
            // Upgrades are all on at once, and letters are used up.
            if (item == null || !Owns(itemId) || item.Slot is GarageSlot.Upgrade or GarageSlot.Letter) return false;
            _equipped[item.Slot] = itemId;
            return true;
        }

        public void RestoreItem(string itemId) => _owned.Add(itemId);
        public void RestoreLetters(int uses) => Letters = Math.Clamp(uses, 0, GarageCatalog.MostLetters);

        public bool UseLetter()
        {
            if (Letters == 0) return false;
            Letters--;
            return true;
        }

        /// <summary>Returns the place on the level's table, counted from one, or zero if it did not make it.</summary>
        public int AddRecord(TimeRecord record)
        {
            if (string.IsNullOrWhiteSpace(record.MissionId) || !(record.Seconds > 0f)) return 0;

            var level = _records.Where(other => other.MissionId == record.MissionId).ToList();
            var place = level.Count(other => other.Seconds <= record.Seconds);
            if (place >= RecordsPerLevel) return 0;

            level.Insert(place, record);
            _records.RemoveAll(other => other.MissionId == record.MissionId);
            _records.AddRange(level.Take(RecordsPerLevel));
            return place + 1;
        }

        /// <summary>The fastest run of every level that has one.</summary>
        public IEnumerable<TimeRecord> BestRuns() => _records.GroupBy(record => record.MissionId).Select(level => level.First());

        public IEnumerable<TimeRecord> RecordsFor(string missionId) => _records.Where(record => record.MissionId == missionId);
    }
}
