using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Example.Domain.Progress;
using UnityEngine;

namespace Example.Data.Progress
{
    /// <summary>
    /// Versioned JSON save with a backup. A crash at any point during a save leaves either
    /// the main file or the backup readable.
    /// </summary>
    public sealed class JsonProgressRepository : IProgressRepository
    {
        // Fields that older saves lack simply read as empty, so adding one needs no new version.
        private const int CurrentVersion = 1;

        private readonly string _path;
        private string BackupPath => _path + ".bak";
        private string TempPath => _path + ".tmp";
        private string CorruptPath => _path + ".corrupt";

        public JsonProgressRepository(string directory)
        {
            Directory.CreateDirectory(directory);
            _path = Path.Combine(directory, "progress.json");
        }

        public PlayerProgress Load()
        {
            if (TryRead(_path, out var progress)) return progress;

            if (File.Exists(_path))
            {
                // Keep the unreadable file for support, and stop it from replacing a good backup.
                File.Copy(_path, CorruptPath, true);
                File.Delete(_path);
            }

            return TryRead(BackupPath, out progress) ? progress : new PlayerProgress();
        }

        public void Save(PlayerProgress progress)
        {
            File.WriteAllText(TempPath, JsonUtility.ToJson(ToDto(progress)));
            if (File.Exists(_path))
            {
                File.Copy(_path, BackupPath, true);
                File.Delete(_path);
            }
            File.Move(TempPath, _path);
        }

        private static ProgressDto ToDto(PlayerProgress progress) => new()
        {
            version = CurrentVersion,
            coins = progress.Coins,
            name = progress.Name,
            letters = progress.Letters,
            missions = progress.BestStars.Select(pair => new MissionDto { id = pair.Key, stars = pair.Value }).ToList(),
            counts = progress.Counts.Select(pair => new CountDto { id = pair.Key.ToString(), value = pair.Value }).ToList(),
            achievements = progress.UnlockedAchievements.ToList(),
            owned = progress.Owned.ToList(),
            equipped = progress.Equipped.Values.ToList(),
            questDay = progress.QuestDay,
            quests = progress.Quests.Select(quest => new CountDto { id = quest.Quest.Id, value = quest.Count }).ToList(),
            records = progress.Records.Select(record => new RecordDto
            {
                mission = record.MissionId,
                name = record.Name,
                seconds = record.Seconds,
                stars = record.Stars
            }).ToList()
        };

        // Anything the game no longer knows about is left out rather than breaking the whole save.
        private static PlayerProgress FromDto(ProgressDto dto)
        {
            var progress = new PlayerProgress();
            foreach (var mission in dto.missions) progress.RecordStars(mission.id, mission.stars);
            progress.AddCoins(dto.coins);
            progress.Rename(dto.name);
            // Saves from before anything was counted: a delivered level was at least one delivery.
            if (dto.counts.Count == 0 && dto.missions.Count > 0)
            {
                progress.SetCount(Metric.Deliveries, dto.missions.Count);
                progress.SetCount(Metric.ThreeStarDeliveries, dto.missions.Count(mission => mission.stars == 3));
            }
            progress.RestoreLetters(dto.letters);
            foreach (var count in dto.counts)
                if (Enum.TryParse(count.id, out Metric metric)) progress.SetCount(metric, count.value);
            foreach (var id in dto.achievements) progress.RestoreAchievement(id);
            foreach (var id in dto.owned.Where(id => GarageCatalog.Find(id) != null)) progress.RestoreItem(id);
            foreach (var id in dto.equipped) progress.Equip(id);
            progress.RestoreQuests(dto.questDay, dto.quests
                .Where(quest => DailyQuests.Find(quest.id) != null)
                .Select(quest => new QuestProgress(DailyQuests.Find(quest.id), quest.value)));
            foreach (var record in dto.records)
                progress.AddRecord(new TimeRecord(record.mission, record.name, record.seconds, record.stars));
            return progress;
        }

        private static bool TryRead(string path, out PlayerProgress progress)
        {
            progress = null;
            if (!File.Exists(path)) return false;
            try
            {
                var dto = JsonUtility.FromJson<ProgressDto>(File.ReadAllText(path));
                // Add migrations here when CurrentVersion increases.
                if (dto == null || dto.version != CurrentVersion) return false;

                progress = FromDto(dto);
                return true;
            }
            catch (ArgumentException e) // Invalid JSON or values that break domain rules.
            {
                Debug.LogWarning($"Unreadable save '{Path.GetFileName(path)}': {e.Message}");
                return false;
            }
        }

        [Serializable]
        private sealed class ProgressDto
        {
            public int version;
            public int coins; // Missing in the oldest saves, which then read as 0.
            public string name;
            public int letters;
            public List<MissionDto> missions = new();
            public List<CountDto> counts = new();
            public List<string> achievements = new();
            public List<string> owned = new();
            public List<string> equipped = new();
            public string questDay;
            public List<CountDto> quests = new();
            public List<RecordDto> records = new();
        }

        [Serializable]
        private sealed class MissionDto
        {
            public string id;
            public int stars;
        }

        [Serializable]
        private sealed class CountDto
        {
            public string id;
            public int value;
        }

        [Serializable]
        private sealed class RecordDto
        {
            public string mission;
            public string name;
            public float seconds;
            public int stars;
        }
    }
}
