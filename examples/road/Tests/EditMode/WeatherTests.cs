using System;
using Example.Domain.Delivery;
using Example.Domain.Weather;
using NUnit.Framework;

namespace Example.Tests.EditMode
{
    public sealed class WeatherTests
    {
        [Test]
        public void APickedWeatherIsThereAtOnce()
        {
            var model = new WeatherModel(WeatherChoice.Storm, new Random(1));

            Assert.That(model.Kind, Is.EqualTo(WeatherKind.Storm));
            Assert.That(model.Wetness, Is.EqualTo(1f));
            Assert.That(model.Flood, Is.EqualTo(1f));
            Assert.That(model.Grip, Is.InRange(0.5f, 0.6f));
            Assert.That(model.Pace, Is.LessThan(0.85f));
        }

        [Test]
        public void APickedWeatherStays()
        {
            var model = new WeatherModel(WeatherChoice.Fog, new Random(1));

            for (var i = 0; i < 600; i++) model.Tick(1f);

            Assert.That(model.Kind, Is.EqualTo(WeatherKind.Fog));
        }

        [Test]
        public void ADryDayLeavesDrivingAlone()
        {
            var model = new WeatherModel(WeatherChoice.Clear, new Random(1));

            Assert.That(model.Grip, Is.EqualTo(1f));
            Assert.That(model.Braking, Is.EqualTo(1f));
            Assert.That(model.FuelUse, Is.EqualTo(1f));
        }

        [Test]
        public void HeatCostsFuel()
        {
            Assert.That(new WeatherModel(WeatherChoice.Hot, new Random(1)).FuelUse, Is.GreaterThan(1.1f));
        }

        [Test]
        public void ChangingWeatherBringsRainOnAShortTripAndNeverAStormOutOfABlueSky()
        {
            for (var seed = 0; seed < 200; seed++)
            {
                var model = new WeatherModel(WeatherChoice.Auto, new Random(seed));
                var last = model.Kind;
                var changes = 0;
                model.Changed += () =>
                {
                    if (model.Kind == WeatherKind.Storm) Assert.That(last, Is.EqualTo(WeatherKind.Rain));
                    last = model.Kind;
                    changes++;
                };

                for (var i = 0; i < 180; i++) model.Tick(1f);

                Assert.That(changes, Is.InRange(3, 7), $"seed {seed}");
            }
        }

        [Test]
        public void TheRoadGetsWetGraduallyAndDriesMoreSlowly()
        {
            var model = new WeatherModel(WeatherChoice.Auto, new Random(1));
            while (model.Kind != WeatherKind.Rain) model.Tick(0.5f);
            Assert.That(model.Wetness, Is.LessThan(0.5f), "Just started.");
            for (var i = 0; i < 20; i++) model.Tick(0.5f);
            Assert.That(model.Wetness, Is.EqualTo(1f));

            while (model.Kind is WeatherKind.Rain or WeatherKind.Storm) model.Tick(0.5f);
            for (var i = 0; i < 20; i++) model.Tick(0.5f);
            Assert.That(model.Wetness, Is.GreaterThan(0.4f), "Still wet ten seconds after the rain.");
        }

        [Test]
        public void TheDepotForgivesBadWeatherButCargoSafetyDoesNotMove()
        {
            var session = new DeliverySession(new DeliveryMission("m", 10, 240, 420, 466));

            session.Excuse(30f);
            Assert.That(session.TargetAt, Is.EqualTo(470));

            session.Excuse(600f);
            Assert.That(session.TargetAt, Is.EqualTo(session.Mission.SafeUntil));
        }
    }
}
