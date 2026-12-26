using Example.Domain.Delivery;
using NUnit.Framework;

namespace Example.Tests.EditMode
{
    public sealed class TurboTankTests
    {
        [Test]
        public void OneChargeGivesOneBoost()
        {
            var tank = new TurboTank(1);
            Assert.That(tank.TryUse(), Is.True);
            Assert.That(tank.Active, Is.True);
            Assert.That(tank.TryUse(), Is.False);

            tank.Tick(TurboTank.Seconds + 0.01f);
            Assert.That(tank.Active, Is.False);
            Assert.That(tank.TryUse(), Is.False);
        }

        [Test]
        public void HoldsALimitedNumberOfCharges()
        {
            var tank = new TurboTank();
            for (var i = 0; i < 10; i++) tank.Add();
            Assert.That(tank.Charges, Is.EqualTo(TurboTank.MaxCharges));
        }
    }
}
