using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Example.Data.Progress;
using Example.Domain.Delivery;
using Example.Domain.Progress;
using Example.Presentation.Garage;
using Example.Presentation.Goals;
using Example.Presentation.Ranking;
using NUnit.Framework;

namespace Example.Tests.EditMode
{
    public sealed class GarageAndGoalsTests
    {
        private const string Today = "2026-12-24";

        private string _dir;
        private JsonProgressRepository _repository;
        private PlayerUseCases _player;

        [SetUp]
        public void SetUp()
        {
            _dir = Path.Combine(Path.GetTempPath(), "ao-" + Guid.NewGuid());
            _repository = new JsonProgressRepository(_dir);
            _player = new PlayerUseCases(_repository);
        }

        [TearDown]
        public void TearDown()
        {
            if (Directory.Exists(_dir)) Directory.Delete(_dir, true);
        }

        private static DeliveryMission Mission() => new("m1", 60, 360, 420, 510);

        private void GiveCoins(int coins)
        {
            var progress = _repository.Load();
            progress.AddCoins(coins);
            _repository.Save(progress);
        }

        private RunSummary Finish(DeliverySession session, float seconds = 60f)
        {
            session.Arrive();
            return new SaveDeliveryResultUseCase(_repository).Execute(session, seconds, Today, 30f);
        }

        [Test]
        public void APerfectFirstRunUnlocksOnlyTwoAchievementsAndPaysThemOnce()
        {
            var summary = Finish(new DeliverySession(Mission()));
            Assert.That(summary.Achievements.Select(a => a.Id), Is.EquivalentTo(new[] { "first_delivery", "three_stars" }));

            var paid = _repository.Load().Coins;
            var again = Finish(new DeliverySession(Mission()));
            Assert.That(again.Achievements.Select(a => a.Id), Has.No.Member("first_delivery"));
            Assert.That(_repository.Load().Coins - paid, Is.LessThan(75 + 250), "Only the run and its quests.");
            Assert.That(_repository.Load().Value(Metric.Deliveries), Is.EqualTo(2));
        }

        [Test]
        public void EveryAchievementAsksForSomethingOfItsOwn()
        {
            Assert.That(Achievements.All.Select(a => a.Id), Is.Unique);
            Assert.That(Achievements.All.Select(a => (a.Metric, a.Target)), Is.Unique);
            Assert.That(Achievements.All.Count, Is.EqualTo(20));
        }

        [Test]
        public void EveryDayHasOneQuestOfEachKind()
        {
            var seen = new HashSet<string>();
            for (var day = new DateTime(2027, 1, 1); day.Year == 2027; day = day.AddDays(1))
            {
                var quests = DailyQuests.For(day.ToString("yyyy-MM-dd"));
                Assert.That(quests.Select(q => q.Kind), Is.EquivalentTo(new[] { QuestKind.Delivery, QuestKind.Care, QuestKind.Road }), day.ToString("yyyy-MM-dd"));
                Assert.That(quests.Select(q => q.Metric), Is.Unique);
                seen.UnionWith(quests.Select(q => q.Id));
            }
            Assert.That(seen, Is.EquivalentTo(DailyQuests.Pool.Select(q => q.Id)), "Each of them comes up some day.");
        }

        [Test]
        public void OnlyRunningALightEndsTheCalmStreak()
        {
            int Streak() => _repository.Load().Value(Metric.CalmStreak);

            Finish(new DeliverySession(Mission()));
            Finish(new DeliverySession(Mission()));
            Assert.That(Streak(), Is.EqualTo(2));

            var spilled = new DeliverySession(Mission(), die: () => 6);
            for (var i = 0; i < 3; i++) spilled.Crash(1f);
            Assert.That(spilled.Status, Is.EqualTo(DeliveryStatus.Failed));
            new SaveDeliveryResultUseCase(_repository).Execute(spilled, 40f, Today, 30f);
            Assert.That(Streak(), Is.EqualTo(2), "Dropped cargo is no offence.");

            _player.GiveUp(false);
            Assert.That(Streak(), Is.EqualTo(2));
            _player.GiveUp(true);
            Assert.That(Streak(), Is.Zero, "Starting over does not undo a red light.");
            Assert.That(_repository.Load().Value(Metric.BestCalmStreak), Is.EqualTo(2));
        }

        [Test]
        public void DaringOnlyCountsWhenItWorksOut()
        {
            int Value(Metric metric) => _repository.Load().Value(metric);

            var tame = new DeliverySession(Mission());
            tame.Tally.FastOnRoughSeconds = 4f;
            tame.Tally.DroveInRain = true;
            Finish(tame);
            Assert.That(Value(Metric.RoughCleanDeliveries), Is.Zero);
            Assert.That(Value(Metric.StormCleanDeliveries), Is.Zero, "Rain is not a storm.");
            Assert.That(Value(Metric.LastMinuteDeliveries), Is.Zero, "Far too early.");

            var daring = new DeliverySession(Mission());
            daring.Tally.FastOnRoughSeconds = 12f;
            daring.Tally.DroveInStorm = true;
            while (daring.TargetAt - daring.Now > 2d) daring.Tick(1f);
            Finish(daring);
            Assert.That(Value(Metric.RoughCleanDeliveries), Is.EqualTo(1));
            Assert.That(Value(Metric.StormCleanDeliveries), Is.EqualTo(1));
            Assert.That(Value(Metric.LastMinuteDeliveries), Is.EqualTo(1));

            var late = new DeliverySession(Mission());
            while (late.Now <= late.TargetAt) late.Tick(1f);
            Finish(late);
            Assert.That(Value(Metric.LastMinuteDeliveries), Is.EqualTo(1), "Too late is not just in time.");
        }

        [Test]
        public void QuestsStayForADayAndPayWhenDone()
        {
            var first = _player.StartDay(Today).Quests.Select(q => q.Quest.Id).ToList();
            Assert.That(first, Has.Count.EqualTo(DailyQuests.PerDay).And.Unique);
            Assert.That(_player.StartDay(Today).Quests.Select(q => q.Quest.Id), Is.EqualTo(first));
            Assert.That(DailyQuests.For(Today).Select(q => q.Id), Is.EqualTo(first));

            var progress = _repository.Load();
            var quest = progress.Quests[0];
            Assert.That(quest.Add(quest.Quest.Target), Is.True);
            Assert.That(quest.Add(1), Is.False, "Paid once.");
        }

        [Test]
        public void CountsFromAFailedRunStillCount()
        {
            var session = new DeliverySession(Mission(), die: () => 6);
            session.Tally.RedLightStops = 2;
            session.Crash(1f);
            session.Crash(1f);
            session.Crash(1f);
            Assert.That(session.Status, Is.EqualTo(DeliveryStatus.Failed));

            new SaveDeliveryResultUseCase(_repository).Execute(session, 40f, Today, 30f);
            var progress = _repository.Load();
            Assert.That(progress.Value(Metric.RedLightStops), Is.EqualTo(2));
            Assert.That(progress.Value(Metric.Deliveries), Is.Zero);
            Assert.That(progress.Records, Is.Empty);
        }

        [Test]
        public void FastestTimesAreKeptPerLevelAndImpossibleOnesRefused()
        {
            _player.Rename("  Tiny Little Brother  ");
            foreach (var seconds in new[] { 90f, 70f, 80f, 60f, 100f, 65f }) Finish(new DeliverySession(Mission()), seconds);
            Assert.That(Finish(new DeliverySession(Mission()), 5f).Place, Is.Zero, "Nobody drives it in five seconds.");

            var records = _repository.Load().RecordsFor("m1").ToList();
            Assert.That(records.Select(r => r.Seconds), Is.EqualTo(new[] { 60f, 65f, 70f, 80f, 90f }));
            Assert.That(records[0].Name, Is.EqualTo("Tiny Little Br"));
        }

        [Test]
        public void BuyingTakesCoinsAndPutsTheThingOn()
        {
            GiveCoins(1000);
            Assert.That(_player.Buy(GarageCatalog.RedPaint), Is.EqualTo(Purchase.Bought));
            Assert.That(_player.Buy(GarageCatalog.RedPaint), Is.EqualTo(Purchase.AlreadyOwned));
            Assert.That(_player.Buy(GarageCatalog.Bumper), Is.EqualTo(Purchase.TooExpensive));

            var progress = new JsonProgressRepository(_dir).Load();
            Assert.That(progress.EquippedIn(GarageSlot.Paint), Is.EqualTo(GarageCatalog.RedPaint));
            Assert.That(progress.EquippedIn(GarageSlot.Horn), Is.EqualTo(GarageCatalog.StandardHorn));
            Assert.That(progress.HasAchievement("first_buy"), Is.True);
            Assert.That(progress.Coins, Is.EqualTo(1000 - 300 + 50));

            _player.Equip(GarageCatalog.WhitePaint);
            Assert.That(_repository.Load().EquippedIn(GarageSlot.Paint), Is.EqualTo(GarageCatalog.WhitePaint));
        }

        [Test]
        public void LettersComeInThreesAndRunOut()
        {
            GiveCoins(400);
            Assert.That(_player.UseLetter(), Is.False);
            Assert.That(_player.Buy(GarageCatalog.Letter), Is.EqualTo(Purchase.Bought));
            for (var i = 0; i < GarageCatalog.LetterUses; i++) Assert.That(_player.UseLetter(), Is.True);
            Assert.That(_player.UseLetter(), Is.False);
        }

        [Test]
        public void ASaveFromBeforeTheGarageStillLoads()
        {
            Directory.CreateDirectory(_dir);
            File.WriteAllText(Path.Combine(_dir, "progress.json"), "{\"version\":1,\"coins\":2898,\"missions\":[{\"id\":\"m1\",\"stars\":3}]}");

            var progress = _repository.Load();
            Assert.That(progress.Coins, Is.EqualTo(2898));
            Assert.That(progress.BestStars["m1"], Is.EqualTo(3));
            Assert.That(progress.Name, Is.EqualTo(PlayerProgress.GuestName));
            Assert.That(progress.EquippedIn(GarageSlot.Driver), Is.EqualTo(GarageCatalog.SeniorDriver));

            // What was delivered then still earns its achievements, once.
            var today = _player.StartDay(Today);
            Assert.That(today.HasAchievement("first_delivery") && today.HasAchievement("three_stars"), Is.True);
            Assert.That(_player.StartDay(Today).Coins, Is.EqualTo(2898 + 50 + 100));
        }

        [Test]
        public void TheGarageAsksTwiceBeforeSpending()
        {
            GiveCoins(600);
            var garage = new GarageViewModel(_player);
            var changed = 0;
            garage.LoadoutChanged += () => changed++;

            garage.Show(GarageSlot.Horn);
            garage.Pick(GarageCatalog.MusicalHorn);
            Assert.That(_repository.Load().Coins, Is.EqualTo(600), "The first tap only asks.");
            garage.Pick(GarageCatalog.MusicalHorn);
            Assert.That(_repository.Load().Owns(GarageCatalog.MusicalHorn), Is.True);
            Assert.That(garage.Rows.Single(r => r.Id == GarageCatalog.MusicalHorn).Selected, Is.True);
            Assert.That(changed, Is.EqualTo(1));

            garage.Show(GarageSlot.Upgrade);
            garage.Pick(GarageCatalog.Bumper);
            Assert.That(garage.Message, Does.StartWith("Koin belum cukup"));
        }

        [Test]
        public void GoalsAndRankingShowWhatWasDone()
        {
            var mission = Mission();
            var goals = new GoalsViewModel(_player, () => Today);
            var ranking = new RankingViewModel(_player, new[] { mission }, 0);
            Assert.That(ranking.Rows, Is.Empty);

            Finish(new DeliverySession(mission), 75f);
            goals.Refresh();
            ranking.Refresh();

            Assert.That(goals.Quests, Has.Count.EqualTo(3));
            Assert.That(goals.AchievementsTitle, Does.Not.StartWith("Prestasi 0/"));
            Assert.That(goals.Achievements.Last().Done, Is.True, "Finished ones go to the bottom.");
            Assert.That(ranking.Rows.Single().Time, Is.EqualTo("1:15"));
            Assert.That(ranking.StarsText, Is.EqualTo("Total bintang 3 dari 3"));
        }
    }
}
