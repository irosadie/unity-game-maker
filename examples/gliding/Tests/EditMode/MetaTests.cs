using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Example.Core;
using Example.Meta;
using UnityEngine;

namespace Example.Tests
{
    public sealed class MetaTests
    {
        sealed class FakeAds : IAdsService
        {
            public AdOutcome Outcome = AdOutcome.Completed; public string Token = "a"; public int Shown;
            public bool Available => true;
            public void ShowRewarded(string p, Action<AdOutcome, string> done) { Shown++; done(Outcome, Token); }
        }
        sealed class MemorySink : IAnalyticsSink
        {
            public readonly List<string> Lines = new List<string>();
            public void Write(string l) => Lines.Add(l);
            public void Flush() { }
            public void Clear() => Lines.Clear();
        }

        string dir; DateTime today; List<MissionDefinition> missions; MemorySink sink;

        [SetUp] public void SetUp()
        {
            dir = Path.Combine(Application.temporaryCachePath, "meta-test-" + Guid.NewGuid().ToString("N"));
            today = new DateTime(2026, 12, 25, 9, 0, 0); sink = new MemorySink();
            missions = new List<MissionDefinition>();
            for (int w = 1; w <= 3; w++) for (int i = 1; i <= 10; i++)
                missions.Add(new MissionDefinition { id = MetaService.MissionId(w, i), world = w, index = i, type = "delivery", baseReward = 30 + 30 * w });
        }
        [TearDown] public void TearDown() { if (Directory.Exists(dir)) Directory.Delete(dir, true); L.Use("id"); }

        MetaService Open(bool dev = false) => new MetaService(new SaveStore(dir), () => missions, () => today, sink, dev);
        static MissionResult Run(string id, bool goal = false, bool secret = false, int gems = 50, int combo = 0) =>
            new MissionResult { missionId = id, gemCollected = gems, maxCombo = combo, optionalDone = goal, secretFound = secret, splashes = 1, duration = 90f };
        string SavePath => Path.Combine(dir, "save.dat");

        // ---------- economy ----------
        [Test] public void UpgradeTotals_MatchPrd()
        {
            Assert.AreEqual(50, Economy.UpgradeCost(1));
            Assert.AreEqual(63, Economy.UpgradeCost(2));
            Assert.AreEqual(1663, Economy.TrackTotal(), 3);
            Assert.AreEqual(6650, Economy.TrackTotal() * Economy.UpgradeCount, 12);
        }

        [Test] public void Modifiers_CoverPrdRange()
        {
            var zero = Economy.Modifiers(new int[4]); var full = Economy.Modifiers(new[] { 10, 10, 10, 10 });
            Assert.AreEqual(0f, zero.cruiseBonus); Assert.AreEqual(2f, zero.magnetRadius);
            Assert.AreEqual(0.15f, full.cruiseBonus, 1e-5f); Assert.AreEqual(0.3f, full.sinkReduction, 1e-5f);
            Assert.AreEqual(0.10f, full.swoopBonus, 1e-5f); Assert.AreEqual(5f, full.magnetRadius, 1e-5f);
        }

        [Test] public void Reward_AddsComboUpToHalfOfCollectedGem()
        {
            var r = Economy.Reward(60, false, 50, 8);
            Assert.AreEqual(60, r.baseGem); Assert.AreEqual(10, r.comboBonus); Assert.AreEqual(120, r.total);
            Assert.AreEqual(25, Economy.Reward(60, false, 50, 999).comboBonus);
            Assert.Less(Economy.Reward(60, true, 50, 8).total, r.total);
        }

        [Test] public void FirstClearOfAllMissions_PaysAboutPrdTotal()
        {
            // Average play: 50/60/70 gems with combo 8 in worlds 1/2/3.
            int sum = missions.Sum(m => Economy.Reward(m.baseReward, false, 40 + 10 * m.world, 8).total);
            Assert.AreEqual(4800, sum, 300);
        }

        [Test] public void BuyUpgrade_SpendsOnce_EvenWhenTappedTwice()
        {
            var m = Open(); m.Data.gems = 1000;
            Assert.AreEqual(BuyResult.Ok, m.BuyUpgrade(Upgrade.Board, 0));
            Assert.AreEqual(BuyResult.NotAllowed, m.BuyUpgrade(Upgrade.Board, 0));
            Assert.AreEqual(950, m.Gem); Assert.AreEqual(1, m.Level(Upgrade.Board));
            m.Data.gems = 10;
            Assert.AreEqual(BuyResult.NotEnough, m.BuyUpgrade(Upgrade.Board, 1)); Assert.AreEqual(10, m.Gem);
            m.Data.upgrades[0] = 10; m.Data.gems = 99999;
            Assert.AreEqual(BuyResult.NotAllowed, m.BuyUpgrade(Upgrade.Board, 10));
        }

        // ---------- missions ----------
        [Test] public void CompleteMission_IsIdempotentPerResult_AndPersists()
        {
            var m = Open(); var r = Run("w1_m01", goal: true); r.buddiesFound = new[] { "marmalade" };
            Assert.IsTrue(m.FirstRun);
            var a = m.CompleteMission(r); var b = m.CompleteMission(r);
            Assert.AreEqual(a.rewardId, b.rewardId); Assert.AreEqual(a.total, m.Gem);
            Assert.AreEqual(2, a.newBadges); Assert.AreEqual("w1_m02", a.nextMissionId);
            var again = Open();
            Assert.AreEqual(a.total, again.Gem); Assert.IsFalse(again.FirstRun); CollectionAssert.AreEqual(new[] { "marmalade" }, again.BuddiesOwned);
        }

        [Test] public void Badges_AreMergedAcrossAttempts()
        {
            var m = Open();
            m.CompleteMission(Run("w1_m01", goal: true));
            var s = m.CompleteMission(Run("w1_m01", secret: true));
            Assert.AreEqual(1, s.newBadges); Assert.AreEqual(3, s.badges); Assert.Less(s.baseGem, 60);
            Assert.AreEqual(0, m.CompleteMission(Run("w1_m01")).newBadges); Assert.AreEqual(3, m.TotalBadges);
        }

        [Test] public void MissionsUnlockInOrder()
        {
            var m = Open();
            Assert.IsTrue(m.LockOf(1, 1).Open);
            var l = m.LockOf(1, 2); Assert.AreEqual(LockKind.PreviousMission, l.kind); Assert.AreEqual(1, l.mission);
            m.CompleteMission(Run("w1_m01")); Assert.IsTrue(m.LockOf(1, 2).Open);
        }

        [Test] public void NextWorldOpensAtFifteenBadges()
        {
            var m = Open(); RewardSummary s = default;
            for (int i = 1; i <= 10; i++) s = m.CompleteMission(Run(MetaService.MissionId(1, i), goal: i <= 4));
            Assert.AreEqual(14, m.WorldBadges(1)); Assert.IsFalse(m.WorldUnlocked(2)); Assert.IsFalse(s.worldUnlocked);
            Assert.AreEqual(LockKind.WorldBadges, m.LockOf(2, 1).kind); Assert.AreEqual(14, m.LockOf(2, 1).have); Assert.AreEqual(LockKind.PreviousWorld, m.LockOf(3, 1).kind);
            Assert.AreEqual("w1_m01", s.nextMissionId, "suggests a mission whose badges are incomplete");
            s = m.CompleteMission(Run("w1_m05", secret: true));
            Assert.IsTrue(s.worldUnlocked); Assert.IsTrue(m.LockOf(2, 1).Open); Assert.IsFalse(m.LockOf(2, 2).Open); Assert.IsFalse(m.LockOf(3, 1).Open);
            Assert.IsFalse(m.CompleteMission(Run("w1_m06", secret: true)).worldUnlocked, "announced only once");
        }

        [Test] public void MissingMission_DoesNotBlockTheNext()
        {
            missions.RemoveAll(x => x.id == "w1_m02"); var m = Open(); m.CompleteMission(Run("w1_m01"));
            Assert.AreEqual(LockKind.ComingSoon, m.LockOf(1, 2).kind); Assert.IsTrue(m.LockOf(1, 3).Open);
        }

        // ---------- saves ----------
        [Test] public void CorruptSave_FallsBackToBackup()
        {
            var m = Open(); m.Data.gems = 500; m.BuyUpgrade(Upgrade.Magnet, 0); m.BuyUpgrade(Upgrade.Magnet, 1);
            string text = File.ReadAllText(SavePath);
            File.WriteAllText(SavePath, text.Substring(0, text.Length / 2));
            var again = Open(); Assert.AreEqual(1, again.Level(Upgrade.Magnet)); Assert.AreEqual(450, again.Gem);
            again.BuyUpgrade(Upgrade.Magnet, 1); Assert.AreEqual(2, Open().Level(Upgrade.Magnet));
        }

        [Test] public void TamperedByte_IsDetected()
        {
            var m = Open(); m.CompleteMission(Run("w1_m01"));
            string text = File.ReadAllText(SavePath); Assert.IsNotNull(SaveStore.Parse(text));
            Assert.IsNull(SaveStore.Parse(text.Replace("\"gems\":", "\"gems\":9")));
        }

        [Test] public void BothFilesBroken_StartsFreshWithoutThrowing()
        {
            var m = Open(); m.BeginSession(); m.BeginSession();
            File.WriteAllText(SavePath, "corrupt"); File.WriteAllText(SavePath + ".bak", "");
            Assert.AreEqual(0, Open().Data.sessions); Assert.IsTrue(File.Exists(SavePath + ".corrupt"));
        }

        [Test] public void InterruptedSwap_UsesFinishedTempFile()
        {
            var m = Open(); m.Data.gems = 77; m.BeginSession();
            File.Move(SavePath, SavePath + ".tmp");
            Assert.AreEqual(77, Open().Gem);
        }

        [Test] public void Version1Save_MigratesBadgeCounts()
        {
            Directory.CreateDirectory(dir);
            File.WriteAllText(SavePath, "{\"gems\":320,\"missions\":[{\"id\":\"w1_m01\",\"badges\":2},{\"id\":\"w1_m02\",\"badges\":3}],\"upgrades\":[2,1]}");
            var m = Open();
            Assert.AreEqual(SaveData.CurrentVersion, m.Data.version); Assert.AreEqual(320, m.Gem); Assert.AreEqual(5, m.TotalBadges);
            Assert.IsTrue(m.LockOf(1, 3).Open); Assert.AreEqual(2, m.Level(Upgrade.Board)); Assert.AreEqual(0, m.Level(Upgrade.Magnet));
            Assert.AreEqual("orange", m.Loadout.fur); Assert.IsTrue(m.HapticsOn);
        }

        // ---------- costumes, letters, ads, store ----------
        [Test] public void Cosmetics_BuyEquipAndEarn()
        {
            var m = Open(); var straw = Cosmetics.Find(Slot.Canopy, "strawberry"); var cap = Cosmetics.Find(Slot.Hat, "courier_cap");
            Assert.AreEqual(BuyResult.NotEnough, m.BuyCosmetic(straw)); Assert.IsFalse(m.Equip(straw));
            m.Data.gems = 200; Assert.AreEqual(BuyResult.Ok, m.BuyCosmetic(straw)); Assert.AreEqual(BuyResult.NotAllowed, m.BuyCosmetic(straw));
            Assert.AreEqual(50, m.Gem); Assert.AreEqual("strawberry", Open().Loadout.canopy);
            Assert.IsFalse(m.Owns(cap)); m.CompleteMission(Run("w1_m01", true, true)); m.CompleteMission(Run("w1_m02", true, true));
            Assert.IsTrue(m.Owns(cap)); Assert.IsTrue(m.Equip(cap));
        }

        [Test] public void Catalogue_KeysAreUnique_AndPacksPointToRealItems()
        {
            Assert.AreEqual(26, Cosmetics.All.Length); Assert.AreEqual(26, Cosmetics.All.Select(i => i.Key).Distinct().Count());
            foreach (var p in Products.All) foreach (string k in p.items) Assert.IsNotNull(Cosmetics.Find(k), k);
        }

        [Test] public void DailyLetter_IsStableDuringTheDay_AndPaysOnce()
        {
            var m = Open(); var a = m.Daily; Assert.AreEqual("w1_m01", a.missionId);
            for (int i = 1; i <= 6; i++) m.CompleteMission(new MissionResult { missionId = MetaService.MissionId(1, i), splashes = 1 });
            Assert.AreEqual(a.missionId, m.Daily.missionId);
            var perfect = new MissionResult { missionId = a.missionId, gemCollected = 99, smoothLandings = 9, maxCombo = 9, airTime = 99f };
            var again = new MissionResult { missionId = a.missionId, gemCollected = 99, smoothLandings = 9, maxCombo = 9, airTime = 99f };
            m.CompleteMission(perfect); Assert.AreEqual(Economy.DailyBonus, m.LastExtras.dailyBonus);
            m.CompleteMission(again); Assert.AreEqual(0, m.LastExtras.dailyBonus);
            today = today.AddDays(-3); Assert.IsTrue(m.Daily.done, "turning the clock back does not reopen the letter");
            today = today.AddDays(4); Assert.IsFalse(m.Daily.done);
            Assert.AreEqual(m.Daily.missionId, DailyLetter.Pick(DailyLetter.DayKey(today), missions.Where(x => m.LockOf(x).Open).Select(x => x.id).ToList()));
        }

        [Test] public void DoubleReward_PaysOncePerReward_AndPerToken()
        {
            var ads = new FakeAds(); var m = Open(); m.Ads = ads; m.BeginSession();
            var s = m.CompleteMission(Run("w1_m01")); int got = -1;
            m.DoubleReward(s.rewardId, n => got = n); Assert.AreEqual(0, got, "never in the first session"); Assert.AreEqual(0, ads.Shown);
            m.BeginSession(); s = m.CompleteMission(Run("w1_m02")); int before = m.Gem;
            ads.Outcome = AdOutcome.Cancelled; m.DoubleReward(s.rewardId, n => got = n); Assert.AreEqual(before, m.Gem);
            ads.Outcome = AdOutcome.Completed; m.DoubleReward(s.rewardId, n => got = n); m.DoubleReward(s.rewardId, n => got = n);
            Assert.AreEqual(before + s.total, m.Gem);
            s = m.CompleteMission(Run("w1_m03")); before = m.Gem; m.DoubleReward(s.rewardId, n => got = n); Assert.AreEqual(before, m.Gem, "an old token is refused");
        }

        [Test] public void Ads_StopAfterSixPerDay()
        {
            var ads = new FakeAds(); var m = Open(); m.Ads = ads; m.BeginSession(); m.BeginSession();
            for (int i = 0; i < 9; i++) { ads.Token = "t" + i; var s = m.CompleteMission(Run("w1_m01")); m.DoubleReward(s.rewardId, _ => { }); }
            Assert.AreEqual(6, ads.Shown); Assert.IsFalse(m.CanOfferAd);
            today = today.AddDays(1); Assert.IsTrue(m.CanOfferAd);
        }

        [Test] public void Purchases_GrantOnce_AndSimulatedOnesNeverReachRelease()
        {
            var m = Open(true); var r = new PurchaseReceipt { productId = "example.support_us", transactionId = "SIM-1", simulated = true };
            Assert.IsTrue(m.Grant(r)); Assert.IsFalse(m.Grant(r)); Assert.IsTrue(m.Supporter);
            var s = m.CompleteMission(Run("w1_m01")); Assert.AreEqual(m.LastExtras.supporterBonus * 2, s.total); Assert.AreEqual("", m.Data.doubleId);
            Assert.IsFalse(Open(false).Supporter);
        }

        [Test] public void DefaultServices_AreUnavailable()
        {
            var m = Open(); Assert.IsFalse(m.Ads.Available); Assert.IsFalse(m.Store.Available); m.BeginSession(); m.BeginSession(); Assert.IsFalse(m.CanOfferAd);
        }

        // ---------- privacy ----------
        [Test] public void Analytics_SilentUntilConsent_AndClearedWhenDenied()
        {
            var m = Open(); Assert.IsFalse(m.NeedsConsent);
            m.Track("mission_start", ("mission", "w1_m01")); m.CompleteMission(Run("w1_m01")); Assert.AreEqual(0, sink.Lines.Count);
            Assert.IsTrue(m.NeedsConsent); m.SetConsent(true); Assert.IsFalse(m.NeedsConsent);
            m.Track("mission_start", ("mission", "w1_m01"));
            StringAssert.Contains("\"attempt\":2", sink.Lines[0]);
            m.SetConsent(false); Assert.AreEqual(0, sink.Lines.Count); m.Track("x"); Assert.AreEqual(0, sink.Lines.Count);
        }

        [Test] public void AnalyticsQueue_StaysUnderCap_AndKeepsNewest()
        {
            Directory.CreateDirectory(dir); var q = new FileAnalyticsQueue(dir, 8192);
            for (int i = 0; i < 2000; i++) q.Write("{\"n\":" + i + "}");
            q.Flush();
            Assert.LessOrEqual(new FileInfo(q.FilePath).Length, 8192); StringAssert.Contains("1999", File.ReadAllLines(q.FilePath).Last());
        }

        [Test] public void Erase_RemovesProgress()
        {
            var m = Open(); m.CompleteMission(Run("w1_m01")); m.SetConsent(true); m.Track("x"); m.EraseEverything();
            Assert.IsTrue(m.FirstRun); Assert.AreEqual(0, sink.Lines.Count); Assert.AreEqual(0, Open().Gem);
        }

        [Test] public void Settings_AreClampedAndSaved()
        {
            var m = Open(); m.Set(s => { s.steer = 9f; s.music = -1f; s.reducedMotion = true; }); m = Open();
            Assert.AreEqual(2f, m.SteerSensitivity); Assert.AreEqual(0f, m.MusicVolume); Assert.IsTrue(m.ReducedMotion);
        }

        [Test] public void Numbers_FollowLanguage()
        {
            L.Use("id"); Assert.AreEqual("1.234", L.Num(1234)); Assert.AreEqual("4,5", L.Num(4.5f));
            L.Use("en"); Assert.AreEqual("1,234", L.Num(1234)); Assert.AreEqual("4.5", L.Num(4.5f));
        }
    }
}
