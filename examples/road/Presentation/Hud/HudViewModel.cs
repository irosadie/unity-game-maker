using Example.Domain.Localization;
using System;
using System.Collections.Generic;
using Example.Domain.Delivery;
using Example.Domain.Progress;
using Example.Domain.Weather;
using Example.Presentation.Mvvm;
using Unity.Properties;
using UnityEngine;
using UnityEngine.UIElements;

namespace Example.Presentation.Hud
{
    /// <summary>Turns the delivery and vehicle state into text and numbers the HUD can show.</summary>
    [GeneratePropertyBag]
    public sealed partial class HudViewModel : ViewModel
    {
        private const float ArrivalHintMeters = 80f;
        private const float LostStarOpacity = 0.22f;
        private const float CountAfter = 0.5f;
        private const float CountSeconds = 1.4f;
        private const int SummaryLines = 4;

        private static readonly Color Calm = new(0.36f, 0.80f, 0.45f);
        private static readonly Color Warning = new(0.98f, 0.76f, 0.22f);
        private static readonly Color Danger = new(0.95f, 0.30f, 0.24f);

        // Banner backgrounds, dark enough for white text.
        private static readonly Color Alarm = new(0.70f, 0.10f, 0.08f, 0.92f);
        private static readonly Color Caution = new(0.62f, 0.38f, 0.02f, 0.92f);
        private static readonly Color Good = new(0.10f, 0.45f, 0.20f, 0.92f);

        private readonly DeliverySession _session;
        private readonly DriveTelemetry _telemetry;
        private readonly TurboTank _turbo;
        private readonly FuelTank _fuel;
        private readonly WeatherModel _weather;
        private readonly int _nextLevel; // Zero when this is the last one.
        private Ticket _ticket;
        private float _ticketSeconds;
        private StyleEnum<DisplayStyle> _driveDisplay = DisplayStyle.Flex;
        private StyleEnum<DisplayStyle> _ticketDisplay = DisplayStyle.None;
        private StyleEnum<DisplayStyle> _nextDisplay = DisplayStyle.None;
        private StyleEnum<DisplayStyle> _filmDisplay = DisplayStyle.None;
        private StyleEnum<DisplayStyle> _skipDisplay = DisplayStyle.None;
        private StyleFloat _subtitleOpacity = 0f;
        private string _speaker = string.Empty;
        private string _subtitle = string.Empty;
        private StyleFloat _blackout = 0f;
        private string _ticketTitle;
        private string _summaryText = string.Empty;
        private StyleEnum<DisplayStyle> _summaryDisplay = DisplayStyle.None;
        private string _ticketViolation;
        private string _ticketFine;
        private string _ticketCoins;
        private string _ticketTime;
        private string _ticketLost;
        private int _shownTarget = -1;
        private string _deadlineText;
        private string _weatherText;
        private Notice _shownNotice = Notice.None;
        private int _shownNoticeValue;
        private int _shownFuel = -1;
        private string _noticeText = string.Empty;
        private StyleColor _noticeColor;
        private StyleEnum<DisplayStyle> _noticeDisplay = DisplayStyle.None;
        private StyleLength _fuelWidth;
        private StyleColor _fuelColor;
        private int _shownMinute = -1;
        private int _shownParcels = -1;
        private int _shownSpeed = -1;
        private int _shownDistance = -1;
        private bool _dashboard;
        private int _shownCoins = -1;
        private string _clockText;
        private string _cargoText;
        private StyleLength _cargoWidth;
        private StyleColor _cargoColor;
        private string _speedText;
        private string _distanceText;
        private string _surfaceText;
        private string _coinText;
        private string _turboText;
        private StyleFloat _firstStar = 1f;
        private StyleFloat _secondStar = 1f;
        private StyleFloat _thirdStar = 1f;
        private string _resultTitle;
        private string _resultDetail;
        private string _rewardText;
        private StyleEnum<DisplayStyle> _resultDisplay = DisplayStyle.None;

        public HudViewModel(DeliverySession session, DriveTelemetry telemetry, TurboTank turbo, FuelTank fuel, WeatherModel weather, int nextLevel = 0, RouteMap map = null)
        {
            _nextLevel = nextLevel;
            _weather = weather ?? throw new ArgumentNullException(nameof(weather));
            _fuel = fuel ?? throw new ArgumentNullException(nameof(fuel));
            _session = session ?? throw new ArgumentNullException(nameof(session));
            _telemetry = telemetry ?? throw new ArgumentNullException(nameof(telemetry));
            _turbo = turbo ?? throw new ArgumentNullException(nameof(turbo));
            _session.Changed += RefreshSession;
            _telemetry.Changed += RefreshTelemetry;
            Map = map;
            _turbo.Changed += RefreshTurbo;
            _fuel.Changed += RefreshFuel;
            _weather.Changed += RefreshWeather;
            RefreshWeather();
            RefreshFuel();
            RefreshSession();
            RefreshTelemetry();
            RefreshTurbo();
        }

        /// <summary>For the small map; null when there is none.</summary>
        public RouteMap Map { get; }

        public event Action RetryRequested;
        public event Action NextLevelRequested;
        public event Action FilmSkipped;

        /// <summary>The driver has read the ticket.</summary>
        public event Action TicketDismissed;

        [CreateProperty] public StyleEnum<DisplayStyle> DriveDisplay { get => _driveDisplay; private set => Set(ref _driveDisplay, value); }
        [CreateProperty] public StyleEnum<DisplayStyle> TicketDisplay { get => _ticketDisplay; private set => Set(ref _ticketDisplay, value); }
        [CreateProperty] public StyleEnum<DisplayStyle> NextDisplay { get => _nextDisplay; private set => Set(ref _nextDisplay, value); }

        /// <summary>The black bars of a film.</summary>
        [CreateProperty] public StyleEnum<DisplayStyle> FilmDisplay { get => _filmDisplay; private set => Set(ref _filmDisplay, value); }
        [CreateProperty] public StyleEnum<DisplayStyle> SkipDisplay { get => _skipDisplay; private set => Set(ref _skipDisplay, value); }
        [CreateProperty] public StyleFloat SubtitleOpacity { get => _subtitleOpacity; private set => Set(ref _subtitleOpacity, value); }
        [CreateProperty] public string Speaker { get => _speaker; private set => Set(ref _speaker, value); }
        [CreateProperty] public string Subtitle { get => _subtitle; private set => Set(ref _subtitle, value); }

        /// <summary>Covers the jump into and out of a scene.</summary>
        [CreateProperty] public StyleFloat Blackout { get => _blackout; private set => Set(ref _blackout, value); }
        [CreateProperty] public string TicketViolation { get => _ticketViolation; private set => Set(ref _ticketViolation, value); }
        [CreateProperty] public string TicketFine { get => _ticketFine; private set => Set(ref _ticketFine, value); }
        [CreateProperty] public string TicketCoins { get => _ticketCoins; private set => Set(ref _ticketCoins, value); }
        [CreateProperty] public string TicketTime { get => _ticketTime; private set => Set(ref _ticketTime, value); }
        [CreateProperty] public string TicketLost { get => _ticketLost; private set => Set(ref _ticketLost, value); }
        public bool ShowingTicket => _ticketDisplay.value == DisplayStyle.Flex;

        [CreateProperty] public string DeadlineText { get => _deadlineText; private set => Set(ref _deadlineText, value); }
        [CreateProperty] public string WeatherText { get => _weatherText; private set => Set(ref _weatherText, value); }
        [CreateProperty] public string ClockText { get => _clockText; private set => Set(ref _clockText, value); }
        [CreateProperty] public string CargoText { get => _cargoText; private set => Set(ref _cargoText, value); }
        [CreateProperty] public StyleLength CargoWidth { get => _cargoWidth; private set => Set(ref _cargoWidth, value); }
        [CreateProperty] public StyleColor CargoColor { get => _cargoColor; private set => Set(ref _cargoColor, value); }
        [CreateProperty] public string SpeedText { get => _speedText; private set => Set(ref _speedText, value); }
        [CreateProperty] public string DistanceText { get => _distanceText; private set => Set(ref _distanceText, value); }
        [CreateProperty] public string SurfaceText { get => _surfaceText; private set => Set(ref _surfaceText, value); }
        [CreateProperty] public string CoinText { get => _coinText; private set => Set(ref _coinText, value); }
        [CreateProperty] public string TurboText { get => _turboText; private set => Set(ref _turboText, value); }


        /// <summary>Stars fade as soon as they can no longer be earned.</summary>
        [CreateProperty] public StyleFloat FirstStar { get => _firstStar; private set => Set(ref _firstStar, value); }
        [CreateProperty] public StyleFloat SecondStar { get => _secondStar; private set => Set(ref _secondStar, value); }
        [CreateProperty] public StyleFloat ThirdStar { get => _thirdStar; private set => Set(ref _thirdStar, value); }

        [CreateProperty] public string ResultTitle { get => _resultTitle; private set => Set(ref _resultTitle, value); }
        [CreateProperty] public string ResultDetail { get => _resultDetail; private set => Set(ref _resultDetail, value); }
        [CreateProperty] public string RewardText { get => _rewardText; private set => Set(ref _rewardText, value); }
        [CreateProperty] public StyleEnum<DisplayStyle> ResultDisplay { get => _resultDisplay; private set => Set(ref _resultDisplay, value); }

        [CreateProperty] public StyleLength FuelWidth { get => _fuelWidth; private set => Set(ref _fuelWidth, value); }
        [CreateProperty] public StyleColor FuelColor { get => _fuelColor; private set => Set(ref _fuelColor, value); }

        /// <summary>Seen from the driver's seat: the cab shows speed and fuel itself, and the map must leave the wheel free.</summary>
        public bool Dashboard
        {
            get => _dashboard;
            set
            {
                if (_dashboard == value) return;
                _dashboard = value;
                DashboardChanged?.Invoke(value);
            }
        }

        public event Action<bool> DashboardChanged;

        /// <summary>The banner under the clock: red lights, police, fuel.</summary>
        [CreateProperty] public string NoticeText { get => _noticeText; private set => Set(ref _noticeText, value); }
        [CreateProperty] public StyleColor NoticeColor { get => _noticeColor; private set => Set(ref _noticeColor, value); }
        [CreateProperty] public StyleEnum<DisplayStyle> NoticeDisplay { get => _noticeDisplay; private set => Set(ref _noticeDisplay, value); }

        [CreateProperty] public string TicketTitle { get => _ticketTitle; private set => Set(ref _ticketTitle, value); }

        /// <summary>What the run added besides coins: achievements, orders of the day, a record time.</summary>
        [CreateProperty] public string SummaryText { get => _summaryText; private set => Set(ref _summaryText, value); }
        [CreateProperty] public StyleEnum<DisplayStyle> SummaryDisplay { get => _summaryDisplay; private set => Set(ref _summaryDisplay, value); }

        public void ShowSummary(RunSummary summary)
        {
            var lines = new List<string>();
            if (summary.Place > 0)
            {
                var seconds = (int)Math.Round(summary.Seconds);
                lines.Add(Loc.T("summary.place", $"{seconds / 60}:{seconds % 60:00}", summary.Place));
            }
            foreach (var quest in summary.Quests) lines.Add(Loc.T("summary.quest", quest.Description, quest.Reward));
            foreach (var achievement in summary.Achievements) lines.Add(Loc.T("summary.achievement", achievement.Name, achievement.Reward));
            // The card has a fixed size; a first run can unlock many at once.
            if (lines.Count > SummaryLines)
            {
                var more = lines.Count - SummaryLines + 1;
                lines.RemoveRange(SummaryLines - 1, more);
                lines.Add(Loc.T("summary.more", more));
            }
            SummaryText = string.Join("\n", lines);
            SummaryDisplay = lines.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void Retry() => RetryRequested?.Invoke();
        public void NextLevel() => NextLevelRequested?.Invoke();

        public void SetBlackout(bool dark) => Blackout = dark ? 1f : 0f;

        /// <summary>Puts the driving instruments away for a scene, or back.</summary>
        public void SetDriving(bool driving)
        {
            DriveDisplay = driving ? DisplayStyle.Flex : DisplayStyle.None;
            NoticeDisplay = DisplayStyle.None;
            // Whatever the banner says next counts as new.
            _shownNotice = Notice.None;
            _shownNoticeValue = 0;
        }

        /// <summary>Puts the black bars up, or takes them away.</summary>
        public void SetFilm(bool playing)
        {
            FilmDisplay = playing ? DisplayStyle.Flex : DisplayStyle.None;
            SkipDisplay = FilmDisplay;
            SubtitleOpacity = 0f;
        }

        public void SkipFilm()
        {
            if (_skipDisplay.value == DisplayStyle.Flex) FilmSkipped?.Invoke();
        }

        /// <summary>Subtitles for the talk at the window.</summary>
        /// <param name="fled">Whether the driver had to be caught.</param>
        /// <param name="excused">Whether the driver has an emergency letter to show.</param>
        public void Say(TicketLine line, bool fled, bool excused = false)
        {
            // The words stay while they fade out.
            SubtitleOpacity = line == TicketLine.None ? 0f : 1f;
            if (line == TicketLine.None) return;
            Speaker = Loc.T(line == TicketLine.Excuse ? "talk.driver" : "talk.police");
            if (excused && line == TicketLine.Excuse) Subtitle = Loc.T("talk.letter");
            else if (excused && line == TicketLine.Verdict) Subtitle = Loc.T("talk.letter_ok");
            else Subtitle = (line, fled) switch
            {
                (TicketLine.Greeting, _) => Loc.T(fled ? "talk.greeting_fled" : "talk.greeting", Loc.T(TimeOfDay)),
                (TicketLine.Excuse, _) => Loc.T(fled ? "talk.excuse_fled" : "talk.excuse"),
                _ => Loc.T(fled ? "talk.verdict_fled" : "talk.verdict")
            };
        }

        private string TimeOfDay => _session.Now < 11 * 60 ? "talk.morning" : _session.Now < 15 * 60 ? "talk.noon" : "talk.afternoon";

        public void ShowTicket(Ticket ticket)
        {
            SkipDisplay = DisplayStyle.None;
            SubtitleOpacity = 0f;
            _ticket = ticket;
            _ticketSeconds = 0f;
            TicketViolation = Loc.T(ticket.Fled ? "ticket.fled" : "ticket.ran_light");
            TicketTitle = Loc.T(ticket.Excused ? "ticket.letter_title" : "ticket.title");
            TicketFine = ticket.Excused ? Loc.T("ticket.no_fine") : Loc.T("ticket.fine", ticket.Fine);
            TicketLost = ticket.Excused ? Loc.T("ticket.no_time_lost", ticket.LettersLeft) : Loc.T("ticket.lost", ticket.MinutesLost);
            CountTicket(0f);
            TicketDisplay = DisplayStyle.Flex;
        }

        /// <summary>Counts the coins and the time down where the driver can watch them go.</summary>
        public void Advance(float seconds)
        {
            if (!ShowingTicket) return;
            _ticketSeconds += seconds;
            CountTicket(Mathf.Clamp01((_ticketSeconds - CountAfter) / CountSeconds));
        }

        public void DismissTicket()
        {
            if (!ShowingTicket) return;
            TicketDisplay = DisplayStyle.None;
            TicketDismissed?.Invoke();
        }

        private void CountTicket(float share)
        {
            TicketCoins = Mathf.RoundToInt(Mathf.Lerp(_ticket.CoinsBefore, _ticket.CoinsAfter, share)).ToString();
            var left = Mathf.RoundToInt(Mathf.Lerp(_ticket.MinutesLeftBefore, _ticket.MinutesLeftAfter, share));
            TicketTime = left >= 0 ? Loc.T("ticket.left", left) : Loc.T("ticket.late", -left);
        }

        public override void Dispose()
        {
            _session.Changed -= RefreshSession;
            _telemetry.Changed -= RefreshTelemetry;
            _turbo.Changed -= RefreshTurbo;
            _fuel.Changed -= RefreshFuel;
            _weather.Changed -= RefreshWeather;
        }

        // Session and telemetry change every physics step, so strings are rebuilt only when their value changes.
        private void RefreshSession()
        {
            var minute = (int)_session.Now;
            if (minute != _shownMinute)
            {
                _shownMinute = minute;
                ClockText = Loc.Clock(minute);
            }

            if (_session.TargetAt != _shownTarget)
            {
                _shownTarget = _session.TargetAt;
                DeadlineText = Loc.T("hud.target", Loc.Clock(_shownTarget));
            }

            var parcels = _session.Cargo.IntactParcels;
            if (parcels != _shownParcels)
            {
                _shownParcels = parcels;
                CargoText = Loc.T("hud.parcels", parcels, _session.Cargo.TotalParcels);
                CargoWidth = Percent(_session.Cargo.IntactRatio);
                CargoColor = _session.Cargo.IntactRatio >= 0.95f ? Calm : _session.Cargo.IntactRatio >= 0.85f ? Warning : Danger;
            }

            if (_session.Coins != _shownCoins)
            {
                _shownCoins = _session.Coins;
                CoinText = _shownCoins.ToString();
            }

            var stars = _session.Status == DeliveryStatus.Failed ? 0 : _session.StarsNow;
            FirstStar = stars >= 1 ? 1f : LostStarOpacity;
            SecondStar = stars >= 2 ? 1f : LostStarOpacity;
            ThirdStar = stars >= 3 ? 1f : LostStarOpacity;

            if (_session.Status != DeliveryStatus.EnRoute) ShowResult();
        }

        private void RefreshTelemetry()
        {
            var speed = (int)Math.Round(_telemetry.SpeedKmh);
            if (speed != _shownSpeed)
            {
                _shownSpeed = speed;
                SpeedText = speed.ToString();
            }

            var distance = (int)Math.Ceiling(_telemetry.RemainingMeters / 10f) * 10;
            if (distance != _shownDistance)
            {
                _shownDistance = distance;
                DistanceText = distance <= ArrivalHintMeters ? Loc.T("hud.park") : Loc.T("hud.depot", distance);
            }

            SurfaceText = Loc.Or($"surface.{_telemetry.SurfaceName}", _telemetry.SurfaceName);
            RefreshNotice();
        }

        private void RefreshNotice()
        {
            var notice = _telemetry.Notice;
            var value = _telemetry.NoticeValue;
            if (notice == _shownNotice && value == _shownNoticeValue) return;
            _shownNotice = notice;
            _shownNoticeValue = value;

            var (text, color) = notice switch
            {
                Notice.RedLightAhead => (Loc.T("notice.red_light"), Alarm),
                Notice.Courtesy => (Loc.T("notice.courtesy"), Good),
                Notice.Chased => (Loc.T("notice.chased"), Alarm),
                Notice.Fined => (Loc.T("notice.fined", PoliceChase.Fine), Caution),
                Notice.Caught => (Loc.T("notice.caught", PoliceChase.CaughtFine), Alarm),
                Notice.Escaped => (Loc.T("notice.escaped"), Good),
                Notice.Excused => (Loc.T("notice.excused"), Good),
                Notice.NearMiss => (Loc.T("notice.near_miss"), Good),
                Notice.FuelLow => (Loc.T("notice.fuel_low"), Caution),
                Notice.OutOfFuel => (Loc.T("notice.out_of_fuel"), Alarm),
                Notice.Towed => (Loc.T("notice.towed"), Caution),
                Notice.FloodAhead => (Loc.T("notice.flood"), Caution),
                Notice.BendAhead => (Loc.T("notice.bend"), Caution),
                Notice.BumpAhead => (Loc.T("notice.bump"), Caution),
                Notice.Spilled => (Loc.T("notice.spilled", value), Alarm),
                Notice.Shaken => (Loc.T("notice.shaken"), Caution),
                Notice.TurnedClear => (Loc.T("notice.turned_clear"), Good),
                Notice.TurnedHot => (Loc.T("notice.turned_hot"), Caution),
                Notice.TurnedRain => (Loc.T("notice.turned_rain"), Caution),
                Notice.TurnedStorm => (Loc.T("notice.turned_storm"), Alarm),
                Notice.TurnedFog => (Loc.T("notice.turned_fog"), Caution),
                _ => (string.Empty, Caution)
            };
            NoticeText = text;
            NoticeColor = color;
            NoticeDisplay = text.Length > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        private void RefreshFuel()
        {
            var fuel = (int)Math.Ceiling(_fuel.Level * 100f);
            if (fuel == _shownFuel) return;
            _shownFuel = fuel;
            FuelWidth = Percent(_fuel.Level);
            FuelColor = _fuel.Low ? Danger : _fuel.Level < 0.4f ? Warning : Calm;
        }

        private void RefreshWeather() => WeatherText = Loc.T($"weather.{_weather.Kind.ToString().ToLowerInvariant()}");

        private void RefreshTurbo() => TurboText = _turbo.Charges.ToString();

        private void ShowResult()
        {
            var parcels = Loc.T("result.parcels", _session.Cargo.IntactParcels, _session.Cargo.TotalParcels);
            if (_session.Status == DeliveryStatus.Delivered)
            {
                ResultTitle = Loc.T("result.delivered", _session.Stars);
                ResultDetail = Loc.T("result.arrived", parcels, Loc.Clock((int)_session.Now)) + NextStarHint();
                var unlocked = _session.Mission.Vehicle == VehicleKind.OpenPickup ? "result.unlocked_truck" : "result.unlocked";
                RewardText = _nextLevel > 0 ? Loc.T(unlocked, _session.Reward, _nextLevel) : Loc.T("result.coins", _session.Reward);
                NextDisplay = _nextLevel > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            }
            else
            {
                ResultTitle = Loc.T("result.failed");
                ResultDetail = _session.Now > _session.Mission.SafeUntil ? Loc.T("result.too_late") : Loc.T("result.spilled", parcels);
                RewardText = Loc.T("result.try_again");
            }
            ResultDisplay = DisplayStyle.Flex;
        }

        private string NextStarHint()
        {
            if (_session.Stars == 3) return string.Empty;
            if (_session.Tally.FineOnArrival > 0) return "\n" + Loc.T("result.gate_fine", _session.Tally.FineOnArrival);
            if (_session.Now > _session.TargetAt) return "\n" + Loc.T("result.hint_time", Loc.Clock(_session.TargetAt));
            return "\n" + Loc.T(_session.HasViolation ? "result.hint_light" : "result.hint_bumps");
        }

        private static StyleLength Percent(float ratio) => new(Length.Percent(ratio * 100f));

    }
}
