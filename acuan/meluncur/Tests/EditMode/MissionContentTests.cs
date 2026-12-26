using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using NUnit.Framework;
using Acuan.Core;
using UnityEngine;

namespace Acuan.Tests
{
    /// <summary>
    /// Memastikan ke-30 misi bisa dimainkan. Semua simulasi dijalankan sekali di OneTimeSetUp (lihat MissionAudit),
    /// jadi menambah tes di sini hampir tidak menambah waktu.
    /// </summary>
    public sealed class MissionContentTests
    {
        MissionAudit[] audits;
        PilotRun[] mashers;
        GlideTuning tuning;

        [OneTimeSetUp] public void PlayEverythingOnce()
        {
            MissionCatalog.Reload();
            var missions = MissionCatalog.All.ToArray();
            tuning = ScriptableObject.CreateInstance<GlideTuning>();
            // Pemain tiruan tidak menghindar; keadilan rintangan diuji terpisah.
            tuning.lives = 9999;
            audits = new MissionAudit[missions.Length];
            mashers = new PilotRun[missions.Length];
            Parallel.For(0, missions.Length, i =>
            {
                audits[i] = new MissionAudit(missions[i], tuning);
                mashers[i] = new MissionSim(audits[i].Route, tuning, audits[i].Fish) { Style = PilotStyle.Masher }.Run();
            });
        }

        [OneTimeTearDown] public void Clean() => UnityEngine.Object.DestroyImmediate(tuning);

        void NoProblems(MissionAudit.Rule rule)
        {
            var found = audits.SelectMany(a => a.Problems).Where(p => p.rule == rule).Select(p => p.text).ToArray();
            Assert.IsEmpty(found, string.Join("\n", found));
        }

        IEnumerable<MissionAudit> World(int w) => audits.Where(a => a.Mission.world == w);

        [Test] public void EachWorldHasTenMissions_InTheIntendedMix()
        {
            Assert.AreEqual(WorldIds.Count * WorldIds.MissionsPerWorld, audits.Length);
            for (int w = 1; w <= WorldIds.Count; w++)
            {
                CollectionAssert.AreEqual(Enumerable.Range(1, WorldIds.MissionsPerWorld), World(w).Select(a => a.Mission.index), $"urutan dunia {w}");
                Assert.AreEqual(5, World(w).Count(a => a.Mission.type == "delivery"), $"delivery dunia {w}");
                Assert.AreEqual(2, World(w).Count(a => a.Mission.type == "landing"), $"landing dunia {w}");
                Assert.AreEqual(3, World(w).Count(a => a.Mission.type == "kittens"), $"kittens dunia {w}");
                Assert.GreaterOrEqual(World(w).Select(a => a.Mission.recipient).Distinct().Count(), 3, $"penerima dunia {w} kurang beragam");
                Assert.AreEqual(2, World(w).Select(a => a.Mission.landmark.id).Distinct().Count(), $"kedua landmark dunia {w} harus muncul");
                Assert.GreaterOrEqual(World(w).Select(a => a.Mission.optionalGoal.type).Distinct().Count(), 5, $"tantangan dunia {w} kurang beragam");
            }
        }

        [Test] public void SecretKittensAreAllDifferent_AndCoverEveryId() =>
            CollectionAssert.AreEquivalent(KittenIds.All, audits.Select(a => a.Mission.secret.id));

        [Test] public void TitlesAndSeedsAreUnique()
        {
            CollectionAssert.AllItemsAreUnique(audits.Select(a => a.Mission.titleId));
            CollectionAssert.AllItemsAreUnique(audits.Select(a => a.Mission.titleEn));
            CollectionAssert.AllItemsAreUnique(audits.Select(a => a.Mission.seed));
        }

        [Test] public void IdsAndTextsAreValid() => NoProblems(MissionAudit.Rule.Text);
        [Test] public void LengthsAndFallsLeaveRoomForACalmEnding() => NoProblems(MissionAudit.Rule.Structure);
        [Test] public void WaterHasNoKinksOrWalls() => NoProblems(MissionAudit.Rule.Surface);
        [Test] public void RiverCentreIsWater_AndIslandsLeaveAChannel() => NoProblems(MissionAudit.Rule.Channel);
        [Test] public void LandmarksAreSeenFromTheAir() => NoProblems(MissionAudit.Rule.Landmark);
        [Test] public void DurationsFitTheWindow() => NoProblems(MissionAudit.Rule.Duration);
        [Test] public void EveryLaneAndStyleReachesTheEnd()
        {
            NoProblems(MissionAudit.Rule.Lanes);
            foreach (var run in mashers) Assert.IsTrue(run.finished && run.longestStuck < 2f, $"{run.mission} pemencet acak tersangkut (selesai {run.finished}, macet {run.longestStuck:0.0} dtk, {run.duration:0} dtk)");
        }
        [Test] public void KittensAreReachable_ButNeedSteering() => NoProblems(MissionAudit.Rule.Kittens);
        [Test] public void SecretsAreReachable_ButOffTheMainLine() => NoProblems(MissionAudit.Rule.Secret);
        [Test] public void LandingTargetsCanBeHit() => NoProblems(MissionAudit.Rule.Target);
        [Test] public void OptionalGoalsAreAchievable_ButNotAutomatic() => NoProblems(MissionAudit.Rule.Goal);

        [Test] public void ADodgingPlayerSurvivesEveryMission()
        {
            var fair = ScriptableObject.CreateInstance<GlideTuning>();
            var hits = new int[audits.Length];
            Parallel.For(0, audits.Length, i =>
            {
                var a = audits[i];
                var motor = new GlideMotor(a.Route, fair) { Course = a.Course };
                var pilot = new RoutePilot(a.Route) { Lane = z => 0.42f * Mathf.Sin(z * 0.012f), Course = a.Course };
                for (int step = 0; step < 200000 && motor.State.mode != GlideMode.Finished; step++)
                    motor.Step(pilot.Decide(motor.State), GlideMotor.StepSize);
                hits[i] = fair.lives - motor.State.lives;
            });
            UnityEngine.Object.DestroyImmediate(fair);
            var bad = audits.Select((a, i) => $"{a.Mission.id}: {hits[i]} tabrakan").Where((_, i) => hits[i] > 3).ToArray();
            TestContext.WriteLine($"rata-rata tabrakan {hits.Average():0.0}, terbanyak {hits.Max()}");
            Assert.IsEmpty(bad, string.Join("\n", bad));
        }

        [TestCase(1, 383)] [TestCase(2, 286)] [TestCase(3, 435)]
        public void AverageRewardMatchesTheEconomy(int world, float expected) =>
            Assert.AreEqual(expected, World(world).Average(a => (float)a.Casual.Reward(a.Mission)), expected * 0.15f);

        [Test] public void AirTimeMatchesEachWorld()
        {
            float one = World(1).Average(a => a.Casual.AirRatio), two = World(2).Average(a => a.Casual.AirRatio), three = World(3).Average(a => a.Casual.AirRatio);
            Assert.That(one, Is.InRange(0.35f, 0.65f), "dunia 1");
            Assert.That(two, Is.InRange(0.55f, 0.8f), "dunia 2 sebagian besar di udara");
            Assert.That(three, Is.InRange(0.25f, 0.56f), "dunia 3 lebih banyak ombak");
        }

        [Test] public void SplashIsRareForSkill_ButPossible()
        {
            float skilful = audits.Sum(a => a.Skilful.splash) / (float)audits.Sum(a => a.Skilful.Landings);
            Assert.Less(skilful, 0.1f);
            Assert.Greater(mashers.Sum(r => r.splash), 5, "Byur harus pernah terjadi");
        }

        [Test] public void SwellsAndSwoopsFeelLively()
        {
            Assert.Greater(audits.Average(a => a.Skilful.maxSpeed), 24f);
            Assert.Greater(World(3).Sum(a => a.Skilful.hops) / World(3).Sum(a => a.Skilful.duration) * 60f, 3f, "lompatan > 1 dtk per menit di dunia 3");
            Assert.Greater(audits.SelectMany(a => a.Skilful.swoopGains).Count(g => g > 12f), 30, "ayunan besar");
        }
    }
}
