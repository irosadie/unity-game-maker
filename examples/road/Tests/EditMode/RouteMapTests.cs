using Example.Domain.Delivery;
using NUnit.Framework;

namespace Example.Tests.EditMode
{
    public sealed class RouteMapTests
    {
        private static RouteMap Route() => new(new[] { new MapPoint(0f, 0f), new MapPoint(0f, 100f), new MapPoint(100f, 100f) }, 200f, new[] { 50f });

        [Test]
        public void APlaceOnTheRouteLiesBetweenThePointsAroundIt()
        {
            var point = Route().At(150f);
            Assert.That(point.X, Is.EqualTo(50f));
            Assert.That(point.Y, Is.EqualTo(100f));
        }

        [Test]
        public void OnlyWhatCanBeSeenIsReportedAsAChange()
        {
            var map = Route();
            var changes = 0;
            map.Changed += () => changes++;
            map.Move(1f);
            map.SetLight(0, false);
            Assert.That(changes, Is.Zero);
            map.Move(10f, 0f);
            map.SetLight(0, true);
            Assert.That(changes, Is.EqualTo(2));
            Assert.That(map.PoliceMeters, Is.Zero);
            Assert.That(map.Stopping(0), Is.True);
        }
    }
}
