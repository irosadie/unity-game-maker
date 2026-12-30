using System;
using Example.Domain.Delivery;
using NUnit.Framework;

namespace Example.Tests.EditMode
{
    public sealed class DeliverySessionTests
    {
        // Cooked 06:00, leaves 07:00, target 08:30, safe until 10:00.
        // The die is loaded: every hard hit spills.
        private static DeliverySession NewSession(float suspension = 1f, int die = 6) =>
            new(new DeliveryMission("m1", 100, 360, 420, 510), suspension, () => die);

        // Loses the given number of parcels out of 100.
        // The lightest crash that spills takes 10 parcels of 100, divided by the suspension quality.
        private static DeliverySession Spilled(int parcels)
        {
            var s = NewSession(10f / parcels);
            s.Crash(CargoCondition.SpillSeverity);
            return s;
        }

        [Test]
        public void OneRealMinuteIsNineGameMinutes()
        {
            var s = NewSession();
            s.Tick(60f);
            Assert.That(s.Now, Is.EqualTo(429).Within(0.001));
        }

        [TestCase(5, ExpectedResult = 3)]
        [TestCase(6, ExpectedResult = 2)]
        [TestCase(15, ExpectedResult = 2)]
        [TestCase(16, ExpectedResult = 1)]
        [TestCase(30, ExpectedResult = 1)]
        public int StarsFollowIntactParcels(int lost)
        {
            var s = Spilled(lost);
            s.Arrive();
            return s.Stars;
        }

        [Test]
        public void FailsBelowSeventyPercent()
        {
            var s = Spilled(31);
            Assert.That(s.Status, Is.EqualTo(DeliveryStatus.Failed));
            s.Arrive();
            Assert.That(s.Status, Is.EqualTo(DeliveryStatus.Failed));
            Assert.That(s.Stars, Is.Zero);
        }

        [Test]
        public void MissingTargetCostsStars()
        {
            var s = NewSession();
            s.Tick(601f); // 10 real minutes is exactly on target.
            s.Arrive();
            Assert.That(s.Stars, Is.EqualTo(1));
        }

        [Test]
        public void PassingSafetyLimitFails()
        {
            var s = NewSession();
            s.Tick(1201f); // 20 real minutes is exactly at the limit.
            Assert.That(s.Status, Is.EqualTo(DeliveryStatus.Failed));
        }

        [Test]
        public void ViolationRemovesThirdStar()
        {
            var s = NewSession();
            s.RegisterViolation();
            s.Arrive();
            Assert.That(s.Stars, Is.EqualTo(2));
        }

        [Test]
        public void OnlyHardCrashesSpillAndSuspensionReducesLoss()
        {
            var bumped = NewSession();
            bumped.Crash(CargoCondition.SpillSeverity - 0.01f);
            Assert.That(bumped.Cargo.IntactParcels, Is.EqualTo(100));

            var stiff = NewSession();
            var soft = NewSession(2f);
            stiff.Crash(1f);
            soft.Crash(1f);
            Assert.That(stiff.Cargo.IntactParcels, Is.EqualTo(75));
            Assert.That(soft.Cargo.IntactParcels, Is.EqualTo(88));
        }

        [TestCase(1, ExpectedResult = 100)]
        [TestCase(3, ExpectedResult = 100)]
        [TestCase(4, ExpectedResult = 85)]
        [TestCase(6, ExpectedResult = 85)]
        public int AHardHitSpillsOnAFourOrMore(int die)
        {
            var s = NewSession(die: die);
            s.Crash(0.6f); // Spills in proportion: six tenths of a quarter.
            return s.Cargo.IntactParcels;
        }

        [Test]
        public void RejectsTargetAfterSafetyLimit() =>
            Assert.Throws<ArgumentException>(() => new DeliveryMission("m1", 60, 360, 420, 601));

        [Test]
        public void OneCrashDoesNotEndTheDelivery()
        {
            var s = NewSession();
            s.Crash(5f);
            Assert.That(s.Status, Is.EqualTo(DeliveryStatus.EnRoute));
            Assert.That(s.Cargo.IntactParcels, Is.InRange(70, 95));
        }

        [Test]
        public void RewardIsCoinsPlusStars()
        {
            var s = NewSession();
            s.CollectCoin();
            s.CollectCoin();
            Assert.That(s.Reward, Is.Zero);
            s.Arrive();
            Assert.That(s.Reward, Is.EqualTo(2 + 3 * 25));
            s.CollectCoin();
            Assert.That(s.Coins, Is.EqualTo(2));
        }
    }
}
