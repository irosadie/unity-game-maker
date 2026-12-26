using System.Collections.Generic;
using Example.Domain.Delivery;
using Example.Domain.Weather;
using Example.Presentation.Hud;
using NUnit.Framework;
using UnityEngine.UIElements;

namespace Example.Tests.EditMode
{
    public sealed class HudViewModelTests
    {
        private static DeliverySession NewSession() => new(new DeliveryMission("m1", 60, 360, 420, 510), die: () => 6);

        private static WeatherModel Clear() => new(WeatherChoice.Clear, new System.Random(1));

        [Test]
        public void FormatsInitialState()
        {
            using var vm = new HudViewModel(NewSession(), new DriveTelemetry(), new TurboTank(), new FuelTank(), Clear());
            Assert.That(vm.ClockText, Is.EqualTo("07.00"));
            Assert.That(vm.DeadlineText, Is.EqualTo("Target 08.30"));
            Assert.That(vm.CargoText, Is.EqualTo("Ompreng 60/60"));
            Assert.That(vm.CargoWidth.value.value, Is.EqualTo(100f));
            Assert.That(vm.ThirdStar.value, Is.EqualTo(1f));
        }

        [Test]
        public void NotifiesOnlyWhatChanged()
        {
            var session = NewSession();
            using var vm = new HudViewModel(session, new DriveTelemetry(), new TurboTank(), new FuelTank(), Clear());
            var changed = new List<string>();
            vm.propertyChanged += (_, e) => changed.Add(e.propertyName.ToString());

            session.Tick(0.02f);
            Assert.That(changed, Is.Empty);

            session.Tick(6.7f);
            Assert.That(changed, Is.EqualTo(new[] { nameof(HudViewModel.ClockText) }));
        }

        [Test]
        public void ShowsDrivingInformation()
        {
            var telemetry = new DriveTelemetry();
            using var vm = new HudViewModel(NewSession(), telemetry, new TurboTank(), new FuelTank(), Clear());

            telemetry.Report(41.6f, 432f, 864f, "Ground");
            Assert.That(vm.SpeedText, Is.EqualTo("42"));
            Assert.That(vm.DistanceText, Is.EqualTo("Sekolah 440 m"));
            Assert.That(vm.SurfaceText, Is.EqualTo("Ground"));

            telemetry.Report(10f, 40f, 864f, "Aspal");
            Assert.That(vm.DistanceText, Is.EqualTo("Berhenti di depan sekolah"));
        }

        [Test]
        public void PlaysTheFilmWithSubtitlesUntilTheTicket()
        {
            using var vm = new HudViewModel(NewSession(), new DriveTelemetry(), new TurboTank(), new FuelTank(), Clear());
            var skipped = 0;
            vm.FilmSkipped += () => skipped++;
            vm.SkipFilm();
            Assert.That(skipped, Is.Zero, "Nothing to skip while driving.");

            vm.SetFilm(true);
            Assert.That(vm.FilmDisplay.value, Is.EqualTo(DisplayStyle.Flex));
            vm.Say(TicketLine.Greeting, fled: false);
            Assert.That(vm.Speaker, Is.EqualTo("Polisi"));
            Assert.That(vm.Subtitle, Does.Contain("lampu merah"));
            Assert.That(vm.SubtitleOpacity.value, Is.EqualTo(1f));
            vm.Say(TicketLine.Excuse, fled: true);
            Assert.That(vm.Speaker, Is.EqualTo("Sopir"));
            Assert.That(vm.Subtitle, Does.Contain("panik"));
            vm.Say(TicketLine.None, fled: false);
            Assert.That(vm.SubtitleOpacity.value, Is.Zero);
            vm.SkipFilm();
            Assert.That(skipped, Is.EqualTo(1));

            vm.ShowTicket(default);
            Assert.That(vm.SkipDisplay.value, Is.EqualTo(DisplayStyle.None), "The card has its own button.");
            vm.SetFilm(false);
            Assert.That(vm.FilmDisplay.value, Is.EqualTo(DisplayStyle.None));
        }

        [Test]
        public void ShowsResultOnlyWhenFinished()
        {
            var session = NewSession();
            using var vm = new HudViewModel(session, new DriveTelemetry(), new TurboTank(), new FuelTank(), Clear());
            Assert.That(vm.ResultDisplay.value, Is.EqualTo(DisplayStyle.None));

            session.Arrive();
            Assert.That(vm.ResultDisplay.value, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(vm.ResultTitle, Is.EqualTo("Terkirim: 3 dari 3 bintang"));
        }

        [Test]
        public void ExplainsHowToEarnTheMissingStars()
        {
            var session = NewSession();
            using var vm = new HudViewModel(session, new DriveTelemetry(), new TurboTank(), new FuelTank(), Clear());
            session.Tick((session.Mission.TargetAt - session.Mission.DepartAt + 5) * 7f);
            session.Arrive();
            Assert.That(vm.ResultTitle, Is.EqualTo("Terkirim: 1 dari 3 bintang"));
            Assert.That(vm.ResultDetail, Does.Contain("Salip mobil lambat"));
        }

        [Test]
        public void TellsAboutTheFineAtTheSchoolGate()
        {
            var session = NewSession();
            using var vm = new HudViewModel(session, new DriveTelemetry(), new TurboTank(), new FuelTank(), Clear());
            session.RegisterViolation();
            session.Tally.FineOnArrival = PoliceChase.Fine;
            session.Arrive();
            Assert.That(vm.ResultTitle, Is.EqualTo("Terkirim: 2 dari 3 bintang"));
            Assert.That(vm.ResultDetail, Does.Contain("Polisi menyusul sampai sekolah, denda 25 koin"));
        }

        [Test]
        public void ExplainsWhyDeliveryFailed()
        {
            var late = NewSession();
            using var lateVm = new HudViewModel(late, new DriveTelemetry(), new TurboTank(), new FuelTank(), Clear());
            late.Tick(1201f);
            Assert.That(lateVm.ResultDetail, Does.StartWith("Lewat batas aman"));

            var spilled = NewSession();
            using var spilledVm = new HudViewModel(spilled, new DriveTelemetry(), new TurboTank(), new FuelTank(), Clear());
            spilled.Crash(1f);
            spilled.Crash(1f);
            Assert.That(spilledVm.ResultDetail, Does.StartWith("Terlalu banyak yang tumpah"));
        }

        [Test]
        public void StarsFadeWhenTheyCanNoLongerBeEarned()
        {
            var session = NewSession();
            using var vm = new HudViewModel(session, new DriveTelemetry(), new TurboTank(), new FuelTank(), Clear());
            session.Tick(601f); // Past the target time.
            Assert.That(vm.FirstStar.value, Is.EqualTo(1f));
            Assert.That(vm.SecondStar.value, Is.LessThan(0.5f));
            Assert.That(vm.ThirdStar.value, Is.LessThan(0.5f));
        }

        [Test]
        public void ShowsFuelAndWarnings()
        {
            var telemetry = new DriveTelemetry();
            var fuel = new FuelTank(0.5f);
            using var vm = new HudViewModel(NewSession(), telemetry, new TurboTank(), fuel, Clear());
            Assert.That(vm.FuelWidth.value.value, Is.EqualTo(50f));
            Assert.That(vm.NoticeDisplay.value, Is.EqualTo(DisplayStyle.None));

            telemetry.Announce(Notice.Chased, 25);
            Assert.That(vm.NoticeText, Does.Contain("Menepi atau kabur"));
            Assert.That(vm.NoticeDisplay.value, Is.EqualTo(DisplayStyle.Flex));
            telemetry.Announce(Notice.None);
            Assert.That(vm.NoticeDisplay.value, Is.EqualTo(DisplayStyle.None));
        }

        [Test]
        public void StopsListeningAfterDispose()
        {
            var session = NewSession();
            var vm = new HudViewModel(session, new DriveTelemetry(), new TurboTank(), new FuelTank(), Clear());
            vm.Dispose();
            session.Tick(60f);
            Assert.That(vm.ClockText, Is.EqualTo("07.00"));
        }
    }
}
