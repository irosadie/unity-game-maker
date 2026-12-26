using Example.Gameplay.Road;
using NUnit.Framework;

namespace Example.Tests.EditMode
{
    public sealed class FootprintTests
    {
        [Test]
        public void CarsInNeighbouringLanesPassEachOther()
        {
            var left = new Footprint(50f, -2f, 4.2f);
            var right = new Footprint(50f, 2f, 4.2f);
            Assert.That(left.Overlaps(right), Is.False);
            Assert.That(left.InLineWith(right), Is.False);
        }

        [Test]
        public void ACarTurnedAcrossTheRoadTakesMoreOfIt()
        {
            var passing = new Footprint(50f, -2f, 4.2f);
            Assert.That(passing.InLineWith(new Footprint(56f, 0.4f, 4.2f)), Is.False);
            Assert.That(passing.InLineWith(new Footprint(56f, 0.4f, 4.2f, 38f)), Is.True);
        }

        [Test]
        public void OnlyMovingCloserIsBlocked()
        {
            var other = new Footprint(60f, -2f, 4.2f);
            var here = new Footprint(57f, -2f, 4.2f); // Already touching.
            Assert.That(new Footprint(57.2f, -2f, 4.2f).PushesInto(other, here), Is.True);
            Assert.That(new Footprint(56.8f, -2f, 4.2f).PushesInto(other, here), Is.False);
        }
    }
}
