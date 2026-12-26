using Example.Domain.Delivery;
using NUnit.Framework;

namespace Example.Tests.EditMode
{
    public sealed class RoadRulesDomainTests
    {
        [Test]
        public void RoughRoadsAndTurboBurnMoreFuel()
        {
            FuelTank smooth = new(1f), rough = new(1f), turbo = new(1f);
            smooth.Drive(350f, false, false);
            rough.Drive(350f, true, false);
            turbo.Drive(350f, false, true);
            Assert.That(smooth.Level, Is.EqualTo(0.9f).Within(0.001f));
            Assert.That(rough.Level, Is.LessThan(smooth.Level));
            Assert.That(turbo.Level, Is.LessThan(rough.Level));
        }

        [Test]
        public void TankRunsDryAndACanRefillsPartOfIt()
        {
            var tank = new FuelTank(0.1f);
            Assert.That(tank.Low, Is.True);
            tank.Drive(10000f, false, false);
            Assert.That(tank.Empty, Is.True);
            tank.Add(FuelTank.CanAmount);
            Assert.That(tank.Level, Is.EqualTo(FuelTank.CanAmount));
            tank.Add(5f);
            Assert.That(tank.Level, Is.EqualTo(1f));
        }

        [Test]
        public void ALightThatStaysGreenDoesNotChangeItsMind()
        {
            var light = new LightCycle();
            light.Trigger(false);
            light.Trigger(true);
            light.Tick(LightCycle.YellowSeconds);
            Assert.That(light.Color, Is.EqualTo(LightColor.Green));
        }

        [Test]
        public void LightTurnsRedOnceAfterSomeoneComesNear()
        {
            var light = new LightCycle();
            light.Tick(100f);
            Assert.That(light.Color, Is.EqualTo(LightColor.Green));

            light.Trigger();
            Assert.That(light.Color, Is.EqualTo(LightColor.Yellow));
            light.Tick(LightCycle.YellowSeconds);
            Assert.That(light.Color, Is.EqualTo(LightColor.Red));
            light.Tick(LightCycle.RedSeconds);
            Assert.That(light.Color, Is.EqualTo(LightColor.Green));
            light.Trigger();
            Assert.That(light.Color, Is.EqualTo(LightColor.Green));
        }

        [Test]
        public void RedWaitsForADriverWhoIsStillBraking()
        {
            var light = new LightCycle();
            light.Trigger();
            light.Tick(LightCycle.YellowSeconds);
            light.Tick(LightCycle.RedSeconds, awaited: true);
            Assert.That(light.Color, Is.EqualTo(LightColor.Red), "Still braking towards it.");
            light.Tick(LightCycle.HeldSeconds - 0.1f);
            Assert.That(light.Color, Is.EqualTo(LightColor.Red));
            light.Tick(0.2f);
            Assert.That(light.Color, Is.EqualTo(LightColor.Green));

            var slow = new LightCycle();
            slow.Trigger();
            slow.Tick(LightCycle.YellowSeconds);
            slow.Tick(LightCycle.LongestRedSeconds, awaited: true);
            Assert.That(slow.Color, Is.EqualTo(LightColor.Green), "It does not wait for ever.");
        }

        [Test]
        public void PullingOverIsFined()
        {
            var chase = new PoliceChase();
            chase.Begin();
            Assert.That(chase.Tick(0.5f, 40f, false, true), Is.EqualTo(ChaseOutcome.None));
            Assert.That(chase.Tick(1.1f, 0f, false, true), Is.EqualTo(ChaseOutcome.Fined));
            Assert.That(chase.Active, Is.False);
        }

        [Test]
        public void TurboAtSpeedGetsAwayAndCreepingIsCaught()
        {
            var chase = new PoliceChase();
            chase.Begin();
            Assert.That(chase.Tick(0.5f, 101f, true, false), Is.EqualTo(ChaseOutcome.Escaped));

            chase.Begin();
            Assert.That(chase.Tick(5f, 40f, false, false), Is.EqualTo(ChaseOutcome.None), "Time to decide.");
            Assert.That(chase.Tick(3.1f, 40f, false, false), Is.EqualTo(ChaseOutcome.Caught));
        }

        [TestCase(5, 3, ChaseOutcome.Escaped)]
        [TestCase(4, 4, ChaseOutcome.Escaped)]
        [TestCase(2, 6, ChaseOutcome.Caught)]
        public void InBetweenTheDiceDecide(int driver, int police, ChaseOutcome outcome)
        {
            var throws = new System.Collections.Generic.Queue<int>(new[] { driver, police });
            var chase = new PoliceChase(throws.Dequeue);
            chase.Begin();
            // Fast, but without the turbo.
            Assert.That(chase.Tick(8.1f, 110f, false, false), Is.EqualTo(outcome));
            Assert.That(chase.Active, Is.False);
        }

        [Test]
        public void SomebodyStillBrakingIsNotRunning()
        {
            var chase = new PoliceChase();
            chase.Begin();
            Assert.That(chase.Tick(12f, 50f, false, true), Is.EqualTo(ChaseOutcome.None), "Still on the way to the side.");
            Assert.That(chase.Tick(9f, 30f, false, true), Is.EqualTo(ChaseOutcome.Fined));
        }

        [Test]
        public void FinesAndDelaysCostCoinsAndTime()
        {
            var session = new DeliverySession(new DeliveryMission("m1", 60, 360, 420, 510));
            session.AddCoins(10);
            session.AddCoins(-PoliceChase.Fine);
            Assert.That(session.Coins, Is.Zero);
            var before = session.Now;
            session.Delay(40f);
            Assert.That(session.Now - before, Is.EqualTo(6d).Within(0.001));
        }

        [Test]
        public void TheMostUrgentNoticeIsTheOneShown()
        {
            Assert.That(NoticeBoard.Choose(new RoadSituation()), Is.EqualTo(Notice.None));

            var road = new RoadSituation { FuelLow = true, TooFastForBend = true, BumpAhead = true, WaterAhead = true };
            Assert.That(NoticeBoard.Choose(road), Is.EqualTo(Notice.FloodAhead));

            road.LightAhead = true;
            road.Message = Notice.NearMiss;
            Assert.That(NoticeBoard.Choose(road), Is.EqualTo(Notice.NearMiss), "Standing at the light there is time for news.");

            road.Moving = true;
            Assert.That(NoticeBoard.Choose(road), Is.EqualTo(Notice.RedLightAhead), "News must not hide a red light.");

            road.OutOfFuel = true;
            Assert.That(NoticeBoard.Choose(road), Is.EqualTo(Notice.OutOfFuel));

            road.Chased = true;
            Assert.That(NoticeBoard.Choose(road), Is.EqualTo(Notice.Chased));
        }
    }
}
