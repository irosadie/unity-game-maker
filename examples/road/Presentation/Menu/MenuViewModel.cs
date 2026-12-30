using Example.Domain.Localization;
using System;
using System.Collections.Generic;
using Example.Domain.Delivery;
using Example.Domain.Settings;
using Example.Domain.Weather;
using Example.Presentation.Mvvm;
using Unity.Properties;
using UnityEngine.UIElements;

namespace Example.Presentation.Menu
{
    public enum GamePhase
    {
        Ready,
        Driving,
        Paused,
        Finished
    }

    /// <summary>A panel opened on top of the start or pause screen.</summary>
    public enum MenuPanel
    {
        None,
        Settings,
        Garage,
        Goals,
        Ranking,
        News
    }

    /// <summary>Start and pause screens, the settings on them, and which panel is open.</summary>
    [GeneratePropertyBag]
    public sealed partial class MenuViewModel : ViewModel
    {
        private readonly GameSettings _settings;
        private readonly ISettingsRepository _repository;
        private MenuPanel _panel;
        private string _walletText;
        private StyleEnum<DisplayStyle> _garageDisplay;
        private StyleEnum<DisplayStyle> _goalsDisplay;
        private StyleEnum<DisplayStyle> _rankingDisplay;
        private StyleEnum<DisplayStyle> _newsDisplay;
        private StyleEnum<DisplayStyle> _settingsDisplay;
        private StyleEnum<DisplayStyle> _modeDisplay;
        private StyleEnum<DisplayStyle> _languageDisplay;
        private string _steeringHint;
        private string _weatherHint;
        private StyleEnum<DisplayStyle> _startDisplay;
        private StyleEnum<DisplayStyle> _pauseDisplay;
        private StyleEnum<DisplayStyle> _pauseButtonDisplay;
        private string _modeText;
        private string _soundText;

        private readonly int _unlockedLevels;
        private readonly IReadOnlyList<DeliveryMission> _levels;

        /// <param name="levels">Every level in order; the default is one level with the first mission.</param>
        public MenuViewModel(GameSettings settings, ISettingsRepository repository, int coins, bool touchControls,
            IReadOnlyList<DeliveryMission> levels = null, int level = 0, int unlockedLevels = 1)
        {
            _levels = levels ?? new[] { new DeliveryMission("level_01", 60, 360, 420, 510) };
            Level = Math.Clamp(level, 0, _levels.Count - 1);
            _unlockedLevels = unlockedLevels;
            var mission = _levels[Level];
            var vehicle = Loc.T(mission.Vehicle == VehicleKind.BoxTruck ? "vehicle.box" : "vehicle.pickup");
            LevelTitleText = Loc.T("menu.level", Level + 1, Loc.Or($"place.{mission.Id}", mission.Place));
            StartText = Loc.T("menu.brief", mission.ParcelCount, vehicle, mission.Depot, Loc.Clock(mission.TargetAt));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            SetCoins(coins);
            SteeringDisplay = Visible(touchControls);
            Show(GamePhase.Ready);
            RefreshSettings();
        }

        public event Action<GamePhase> PhaseChanged;
        public event Action SettingsChanged;
        public event Action LanguageChanged;
        public event Action RestartRequested;

        /// <summary>Another level was picked; the road has to be set up again for it.</summary>
        public event Action LevelChanged;

        /// <summary>The level on the road now, counted from zero.</summary>
        public int Level { get; }
        public bool IsUnlocked(int level) => level < _unlockedLevels;

        [CreateProperty] public string StartText { get; }
        [CreateProperty] public string LevelTitleText { get; }

        public int LevelCount => _levels.Count;

        /// <summary>What the button for a level says. Locked ones are shown dimmed.</summary>
        public string LevelLabel(int level) => (level + 1).ToString();

        public GamePhase Phase { get; private set; }
        public SteeringMode Steering => _settings.Steering;
        public WeatherChoice Weather => _settings.Weather;

        [CreateProperty] public string WalletText { get => _walletText; private set => Set(ref _walletText, value); }
        [CreateProperty] public StyleEnum<DisplayStyle> GarageDisplay { get => _garageDisplay; private set => Set(ref _garageDisplay, value); }
        [CreateProperty] public StyleEnum<DisplayStyle> GoalsDisplay { get => _goalsDisplay; private set => Set(ref _goalsDisplay, value); }
        [CreateProperty] public StyleEnum<DisplayStyle> RankingDisplay { get => _rankingDisplay; private set => Set(ref _rankingDisplay, value); }

        [CreateProperty] public StyleEnum<DisplayStyle> NewsDisplay { get => _newsDisplay; private set => Set(ref _newsDisplay, value); }

        public MenuPanel Panel => _panel;

        /// <summary>Set while a text field has the keyboard, so that letters are not taken as commands.</summary>
        public bool Typing { get; set; }

        /// <summary>A panel was opened, so that what it shows can be brought up to date.</summary>
        public event Action<MenuPanel> PanelOpened;

        public void SetCoins(int coins) => WalletText = Loc.T("menu.wallet", coins);
        [CreateProperty] public StyleEnum<DisplayStyle> StartDisplay { get => _startDisplay; private set => Set(ref _startDisplay, value); }
        [CreateProperty] public StyleEnum<DisplayStyle> PauseDisplay { get => _pauseDisplay; private set => Set(ref _pauseDisplay, value); }
        [CreateProperty] public StyleEnum<DisplayStyle> PauseButtonDisplay { get => _pauseButtonDisplay; private set => Set(ref _pauseButtonDisplay, value); }
        [CreateProperty] public string ModeText { get => _modeText; private set => Set(ref _modeText, value); }
        [CreateProperty] public string SoundText { get => _soundText; private set => Set(ref _soundText, value); }
        [CreateProperty] public StyleEnum<DisplayStyle> SettingsDisplay { get => _settingsDisplay; private set => Set(ref _settingsDisplay, value); }

        /// <summary>The mode is chosen with the start buttons, so it is only offered while paused.</summary>
        [CreateProperty] public StyleEnum<DisplayStyle> ModeDisplay { get => _modeDisplay; private set => Set(ref _modeDisplay, value); }

        /// <summary>Changing it sets the screens up again, so not in the middle of a run.</summary>
        [CreateProperty] public StyleEnum<DisplayStyle> LanguageDisplay { get => _languageDisplay; private set => Set(ref _languageDisplay, value); }

        /// <summary>Hidden where there is a keyboard instead of a touch screen.</summary>
        [CreateProperty] public StyleEnum<DisplayStyle> SteeringDisplay { get; }
        [CreateProperty] public string SteeringHint { get => _steeringHint; private set => Set(ref _steeringHint, value); }

        [CreateProperty] public string WeatherHint { get => _weatherHint; private set => Set(ref _weatherHint, value); }

        public void StartEasy() => Start(true);
        public void StartSimulator() => Start(false);

        /// <summary>Skips the start screen, for a retry with the same settings.</summary>
        public void StartAgain() => Start(_settings.EasyDriving);

        public void Pause()
        {
            if (Phase == GamePhase.Driving) ChangeTo(GamePhase.Paused);
        }

        public void Resume()
        {
            if (Phase == GamePhase.Paused) ChangeTo(GamePhase.Driving);
        }

        public void Finish() => ChangeTo(GamePhase.Finished);
        public void Restart() => RestartRequested?.Invoke();

        /// <summary>The Enter key: does what the main button on the screen does.</summary>
        public void Confirm()
        {
            if (Typing) return;
            if (_panel != MenuPanel.None) ClosePanel();
            else if (Phase == GamePhase.Ready) StartEasy();
            else if (Phase == GamePhase.Paused) Resume();
            else if (Phase == GamePhase.Finished) Restart();
        }

        /// <summary>The Escape key, or Android's back button.</summary>
        public void Back()
        {
            if (Typing) return;
            if (_panel != MenuPanel.None) ClosePanel();
            else if (Phase == GamePhase.Driving) Pause();
            else if (Phase == GamePhase.Paused) Resume();
        }

        public void SimulatorKey()
        {
            if (_panel == MenuPanel.None) StartSimulator();
        }

        public void RestartKey()
        {
            if (_panel == MenuPanel.None && (Phase == GamePhase.Paused || Phase == GamePhase.Finished)) Restart();
        }

        public void ToggleMode()
        {
            _settings.EasyDriving = !_settings.EasyDriving;
            Apply();
        }

        /// <summary>The camera button: from behind the truck, or from the driver's seat.</summary>
        public void ToggleView()
        {
            if (Typing) return;
            _settings.DashboardView = !_settings.DashboardView;
            Apply();
        }

        public void OpenSettings() => OpenPanel(MenuPanel.Settings);
        public void CloseSettings() => ClosePanel();

        /// <summary>Panels open from the start screen; the settings also from the pause menu.</summary>
        public void OpenPanel(MenuPanel panel)
        {
            if (Phase != GamePhase.Ready && !(Phase == GamePhase.Paused && panel == MenuPanel.Settings)) return;
            _panel = panel;
            Refresh();
            PanelOpened?.Invoke(panel);
        }

        public void ClosePanel()
        {
            if (_panel == MenuPanel.None) return;
            _panel = MenuPanel.None;
            Typing = false;
            Refresh();
        }

        public void SelectSteering(SteeringMode steering)
        {
            _settings.Steering = steering;
            Apply();
        }

        public void SelectWeather(WeatherChoice weather)
        {
            _settings.Weather = weather;
            Apply();
        }

        public void SelectLevel(int level)
        {
            if (Phase != GamePhase.Ready || level == Level || !IsUnlocked(level)) return;
            _settings.Level = level;
            _repository.Save(_settings);
            LevelChanged?.Invoke();
        }

        /// <summary>Every screen is written again in the new language; only offered before a run.</summary>
        public void SelectLanguage(Language language)
        {
            if (Phase != GamePhase.Ready || language == _settings.Language) return;
            _settings.Language = language;
            _repository.Save(_settings);
            Loc.Language = language;
            LanguageChanged?.Invoke();
        }

        public void ToggleSound()
        {
            _settings.SoundOn = !_settings.SoundOn;
            Apply();
        }

        private void Start(bool easy)
        {
            if (Phase != GamePhase.Ready) return;
            _settings.EasyDriving = easy;
            Apply();
            ChangeTo(GamePhase.Driving);
        }

        private void Apply()
        {
            _repository.Save(_settings);
            RefreshSettings();
            SettingsChanged?.Invoke();
        }

        private void RefreshSettings()
        {
            ModeText = _settings.EasyDriving ? Loc.T("settings.mode_easy") : Loc.T("settings.mode_simulator");
            SoundText = _settings.SoundOn ? Loc.T("settings.sound_on") : Loc.T("settings.sound_off");
            SteeringHint = _settings.Steering switch
            {
                SteeringMode.Wheel => Loc.T("hint.steer_wheel"),
                SteeringMode.Tilt => Loc.T("hint.steer_tilt"),
                SteeringMode.Touch => Loc.T("hint.steer_touch"),
                _ => Loc.T("hint.steer_buttons")
            };
            WeatherHint = _settings.Weather switch
            {
                WeatherChoice.Clear => Loc.T("hint.weather_clear"),
                WeatherChoice.Hot => Loc.T("hint.weather_hot"),
                WeatherChoice.Rain => Loc.T("hint.weather_rain"),
                WeatherChoice.Storm => Loc.T("hint.weather_storm"),
                WeatherChoice.Fog => Loc.T("hint.weather_fog"),
                _ => Loc.T("hint.weather_auto")
            };
        }

        private void ChangeTo(GamePhase phase)
        {
            Show(phase);
            PhaseChanged?.Invoke(phase);
        }

        private void Show(GamePhase phase)
        {
            Phase = phase;
            _panel = MenuPanel.None;
            Refresh();
        }

        private void Refresh()
        {
            StartDisplay = Visible(Phase == GamePhase.Ready && _panel == MenuPanel.None);
            PauseDisplay = Visible(Phase == GamePhase.Paused && _panel == MenuPanel.None);
            PauseButtonDisplay = Visible(Phase == GamePhase.Driving);
            SettingsDisplay = Visible(_panel == MenuPanel.Settings);
            GarageDisplay = Visible(_panel == MenuPanel.Garage);
            GoalsDisplay = Visible(_panel == MenuPanel.Goals);
            RankingDisplay = Visible(_panel == MenuPanel.Ranking);
            NewsDisplay = Visible(_panel == MenuPanel.News);
            ModeDisplay = Visible(Phase == GamePhase.Paused);
            LanguageDisplay = Visible(Phase == GamePhase.Ready);
        }

        private static DisplayStyle Visible(bool visible) => visible ? DisplayStyle.Flex : DisplayStyle.None;
    }
}
