using Example.Domain.Localization;
using System;
using System.Collections.Generic;
using System.Linq;
using Example.Domain.Progress;
using Example.Presentation.Mvvm;
using Unity.Properties;

namespace Example.Presentation.Goals
{
    /// <summary>A quest of the day or an achievement, as shown.</summary>
    public sealed class GoalRow
    {
        public GoalRow(string name, string description, string progress, int reward, bool done)
        {
            Name = name;
            Description = description;
            Progress = progress;
            Reward = reward;
            Done = done;
        }

        public string Name { get; }
        public string Description { get; }

        /// <summary>How far, such as "3/10", or that it is done.</summary>
        public string Progress { get; }
        public int Reward { get; }
        public bool Done { get; }
    }

    /// <summary>Today's orders and the achievements.</summary>
    [GeneratePropertyBag]
    public sealed partial class GoalsViewModel : ViewModel
    {
        private readonly PlayerUseCases _player;
        private readonly Func<string> _today;
        private string _achievementsTitle;
        private string _buttonText;

        /// <param name="today">The date as yyyy-MM-dd.</param>
        public GoalsViewModel(PlayerUseCases player, Func<string> today)
        {
            _player = player ?? throw new ArgumentNullException(nameof(player));
            _today = today ?? throw new ArgumentNullException(nameof(today));
            Refresh();
        }

        public event Action Changed;

        public IReadOnlyList<GoalRow> Quests { get; private set; }

        /// <summary>Unfinished ones first, the nearest to done on top.</summary>
        public IReadOnlyList<GoalRow> Achievements { get; private set; }

        [CreateProperty] public string AchievementsTitle { get => _achievementsTitle; private set => Set(ref _achievementsTitle, value); }

        /// <summary>For the button that opens this screen.</summary>
        [CreateProperty] public string ButtonText { get => _buttonText; private set => Set(ref _buttonText, value); }

        public void Refresh()
        {
            var progress = _player.StartDay(_today());
            Quests = progress.Quests.Select(quest => new GoalRow(quest.Quest.Description, string.Empty,
                quest.Done ? Loc.T("goals.done") : $"{quest.Count}/{quest.Quest.Target}", quest.Quest.Reward, quest.Done)).ToList();

            Achievements = Domain.Progress.Achievements.All
                .Select(achievement =>
                {
                    var done = progress.HasAchievement(achievement.Id);
                    var count = Math.Min(progress.Value(achievement.Metric), achievement.Target);
                    var row = new GoalRow(achievement.Name, achievement.Description, done ? Loc.T("goals.done") : $"{count}/{achievement.Target}", achievement.Reward, done);
                    return (row, share: (float)count / achievement.Target);
                })
                .OrderBy(entry => entry.row.Done)
                .ThenByDescending(entry => entry.share)
                .Select(entry => entry.row)
                .ToList();

            AchievementsTitle = Loc.T("goals.achievements", Achievements.Count(row => row.Done), Achievements.Count);
            ButtonText = Loc.T("goals.button", Quests.Count(row => row.Done), Quests.Count);
            Changed?.Invoke();
        }
    }
}
