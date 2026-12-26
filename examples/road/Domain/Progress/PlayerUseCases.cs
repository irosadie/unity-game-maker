using System;

namespace Example.Domain.Progress
{
    /// <summary>What the player does between runs: buying, choosing, naming. Saved at once.</summary>
    public sealed class PlayerUseCases
    {
        private readonly IProgressRepository _repository;

        public PlayerUseCases(IProgressRepository repository) =>
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));

        public PlayerProgress Load() => _repository.Load();

        /// <summary>The save as it is today, with today's quests.</summary>
        /// <param name="day">Today, as yyyy-MM-dd.</param>
        public PlayerProgress StartDay(string day)
        {
            var progress = _repository.Load();
            if (progress.QuestDay == day) return progress;
            progress.StartDay(day);
            progress.UnlockAchievements(); // Whatever was earned before it could be counted.
            _repository.Save(progress);
            return progress;
        }

        public Purchase Buy(string itemId)
        {
            var progress = _repository.Load();
            var result = progress.Buy(GarageCatalog.Find(itemId) ?? throw new ArgumentException("Unknown item.", nameof(itemId)));
            if (result != Purchase.Bought) return result;
            progress.UnlockAchievements();
            _repository.Save(progress);
            return result;
        }

        public void Equip(string itemId)
        {
            var progress = _repository.Load();
            if (progress.Equip(itemId)) _repository.Save(progress);
        }

        /// <summary>Returns false when there is no letter to show.</summary>
        public bool UseLetter()
        {
            var progress = _repository.Load();
            if (!progress.UseLetter()) return false;
            _repository.Save(progress);
            return true;
        }

        /// <summary>Starting over after running a light does not undo it.</summary>
        public void GiveUp(bool violated)
        {
            if (!violated) return;
            var progress = _repository.Load();
            if (progress.Value(Metric.CalmStreak) == 0) return;
            progress.SetCount(Metric.CalmStreak, 0);
            _repository.Save(progress);
        }

        public void Rename(string name)
        {
            var progress = _repository.Load();
            progress.Rename(name);
            _repository.Save(progress);
        }
    }
}
