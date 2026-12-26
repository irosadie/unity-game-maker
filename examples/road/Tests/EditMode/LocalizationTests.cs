using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Example.Domain.Delivery;
using Example.Domain.Localization;
using Example.Domain.Progress;
using Example.Domain.Weather;
using Example.Presentation.Hud;
using NUnit.Framework;
using UnityEngine;

namespace Example.Tests.EditMode
{
    public sealed class LocalizationTests
    {
        [TearDown]
        public void BackToIndonesian() => Loc.Language = Language.Indonesian;

        private static string Holes(string text) => string.Join(",", Regex.Matches(text, @"\{\d\}").Select(m => m.Value).Distinct().OrderBy(v => v));

        [Test]
        public void EveryEntryHasBothLanguagesWithTheSameHoles()
        {
            foreach (var entry in Strings.Table)
            {
                Assert.That(entry.Value.En, Is.Not.Empty, entry.Key);
                Assert.That(entry.Value.Id, Is.Not.Empty, entry.Key);
                Assert.That(Holes(entry.Value.En), Is.EqualTo(Holes(entry.Value.Id)), entry.Key);
            }
        }

        [Test]
        public void EveryLayoutAndCatalogueHasItsWords()
        {
            var keys = Directory.GetFiles(Path.Combine(Application.dataPath, "_Project/UI"), "*.uxml", SearchOption.AllDirectories)
                .SelectMany(file => Regex.Matches(File.ReadAllText(file), "(?:text|label)=\"@([^\"]+)\"").Select(m => m.Groups[1].Value))
                .Concat(Achievements.All.SelectMany(a => new[] { $"achievement.{a.Id}.name", $"achievement.{a.Id}.text" }))
                .Concat(DailyQuests.Pool.Select(q => $"quest.{q.Id}"))
                .Concat(GarageCatalog.Items.SelectMany(i => new[] { $"item.{i.Id}.name", $"item.{i.Id}.text" }))
                .ToList();

            Assert.That(keys, Has.Count.GreaterThan(100));
            Assert.That(keys.Where(key => !Strings.Table.ContainsKey(key)), Is.Empty);
        }

        [Test]
        public void TheSameScreenReadsInEitherLanguage()
        {
            HudViewModel Hud() => new(new DeliverySession(new DeliveryMission("m1", 60, 360, 420, 510), die: () => 6),
                new DriveTelemetry(), new TurboTank(), new FuelTank(), new WeatherModel(WeatherChoice.Clear, new System.Random(1)));

            Loc.Language = Language.English;
            using (var hud = Hud())
            {
                Assert.That(hud.ClockText, Is.EqualTo("07:00"));
                Assert.That(hud.CargoText, Is.EqualTo("Trays 60/60"));
                Assert.That(hud.WeatherText, Is.EqualTo("Weather: Clear"));
            }
            Assert.That(Achievements.All[0].Name, Is.EqualTo("First Day"));

            Loc.Language = Language.Indonesian;
            using (var hud = Hud()) Assert.That(hud.CargoText, Is.EqualTo("Ompreng 60/60"));
            Assert.That(Achievements.All[0].Name, Is.EqualTo("Hari Pertama"));
        }
    }
}
