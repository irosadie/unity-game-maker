using Example.Domain.Localization;
using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using Example.Data.Missions;
using Example.Data.Progress;
using Example.Data.Settings;
using Example.Domain.Delivery;
using Example.Domain.Progress;
using Example.Domain.Settings;
using Example.Domain.Weather;
using Example.Gameplay.Delivery;
using Example.Gameplay.Input;
using Example.Gameplay.Levels;
using Example.Gameplay.Pickups;
using Example.Gameplay.Police;
using Example.Gameplay.Road;
using Example.Gameplay.Traffic;
using Example.Gameplay.Vehicle;
using Example.Gameplay.World;
using Example.Presentation.DrivingControls;
using Example.Presentation.Garage;
using Example.Presentation.Goals;
using Example.Presentation.Hud;
using Example.Presentation.Menu;
using Example.Presentation.News;
using Example.Presentation.Ranking;
using Example.Presentation.Splash;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Example.App
{
    /// <summary>Composition root: the one place where concrete classes are created and connected.</summary>
    // First of all, so that the map can be built for the chosen level.
    [DefaultExecutionOrder(-300)]
    public sealed class AppBootstrap : MonoBehaviour
    {
        private const int StartingTurbo = 1;
        private const float StartMeters = 14f; // In front of the warehouse.
        private const float FadeSeconds = 0.35f;

        // What the upgrades from the garage do.
        private const float BigTankBurn = 0.7f;
        private const float LongTurboSeconds = 4f;
        private const float BumperProtection = 1.6f;
        private const float RainTyreAid = 0.6f;

        // A retry goes straight back to the road instead of the start screen.
        private static bool s_startAgain;
        private static bool s_openSettings;

        // The conversation is worth seeing once; after that only the pulling over and the ticket.
        private static bool s_heardTalk;
        private static bool s_heardLetterTalk;

        [Tooltip("In level order.")]
        [SerializeField] private MissionDefinition[] missions;
        [Tooltip("One for each mission, in the same order.")]
        [SerializeField] private LevelLayout[] layouts;
        [SerializeField] private VehicleBodies vehicleBodies;
        [SerializeField] private VehicleStyle vehicleStyle;
        [SerializeField] private DeliveryAudio deliveryAudio;
        [SerializeField] private RoadRules roadRules;
        [SerializeField] private TicketScene ticketScene;
        [SerializeField] private VehicleController vehicle;
        [SerializeField] private RoadTrack track;
        [SerializeField] private TrafficLights trafficLights;
        [SerializeField] private TrafficSystem traffic;
        [SerializeField] private SpeedBumps speedBumps;
        [SerializeField] private FloodWater floodWater;
        [SerializeField] private Landscape landscape;
        [SerializeField] private PickupTrail pickups;
        [SerializeField] private WeatherSystem weather;
        [SerializeField] private FollowCamera followCamera;
        [SerializeField] private DeliveryRunner deliveryRunner;
        [SerializeField] private HudView hudView;
        [SerializeField] private MenuView menuView;
        [SerializeField] private SplashView splashView;
        [Tooltip("Inactive in the scene. Turned on only for touch devices.")]
        [SerializeField] private DrivingControlsView touchControls;

        private Core.Platform.IPlatformServices _platform;
        private GameSettings _settings;
        private DrivingInput _input;
        private MenuKeys _keys;
        private DrivingAssist _assist;
        private DeliverySession _session;
        private TurboTank _turbo;
        private FuelTank _fuel;
        private WeatherModel _weather;
        private DriveTelemetry _telemetry;
        private RouteMap _map;
        private SaveDeliveryResultUseCase _saveResult;
        private HudViewModel _hud;
        private MenuViewModel _menu;
        private bool _started;
        private bool _inScene;
        private bool _dismissed;
        private bool _skipped;
        private PlayerProgress _saved;
        private DeliveryMission[] _levels;
        private int _unlocked;
        private int _current;
        private PlayerPrefsSettingsRepository _settingsRepository;
        private JsonProgressRepository _progress;
        private PlayerUseCases _player;
        private GarageViewModel _garage;
        private GoalsViewModel _goals;
        private RankingViewModel _ranking;
        private NewsViewModel _news;
        private OnlineHost _online;

        // Times driven offline or before signing in are sent once per start of the app.
        private static bool s_sentTimes;
        private static bool s_splashShown;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics() => s_startAgain = s_heardTalk = s_heardLetterTalk = s_sentTimes = s_splashShown = s_openSettings = false;

        // Picks the level and hands its layout to everything that builds the map, before any of them wakes up.
        private void Awake()
        {
            if (s_splashShown && splashView != null) splashView.HideImmediate();
            if (layouts.Length != missions.Length) throw new InvalidOperationException("Every mission needs a level layout.");
            _progress = new JsonProgressRepository(Path.Combine(Application.persistentDataPath, "save"));
            _settingsRepository = new PlayerPrefsSettingsRepository();
            _settings = _settingsRepository.Load();
            Loc.Language = _settings.Language; // Before anything writes a word on a screen.
            _player = new PlayerUseCases(_progress);
            _saved = _player.StartDay(Today());
            _levels = missions.Select(definition => definition.ToDomain()).ToArray();
            var ids = _levels.Select(level => level.Id).ToArray();
            _unlocked = Enumerable.Range(0, _levels.Length).Count(level => _saved.IsUnlocked(ids, level));
            _current = Mathf.Clamp(_settings.Level, 0, _unlocked - 1);
            _settings.Level = _current;

            var layout = layouts[_current];
            track.Use(layout);
            trafficLights.Use(layout);
            speedBumps.Use(layout);
            floodWater.Use(layout);
            landscape.Use(layout);
            pickups.Use(layout);
            traffic.Use(layout);
        }

        private void Start()
        {
            _platform = PlatformFactory.Create();
            Application.targetFrameRate = _platform.TargetFrameRate;

            var progress = _progress;
            _saveResult = new SaveDeliveryResultUseCase(progress);
            var settings = _settingsRepository;

            _input = new DrivingInput();
            _weather = new WeatherModel(_settings.Weather, new System.Random());
            weather.Show(_weather);
            _assist = new DrivingAssist(_input, vehicle, track, trafficLights, weather, speedBumps.Distances);
            vehicle.SetInput(_assist);
            vehicle.ControlsEnabled = false;
            var start = track.PoseAt(StartMeters, track.LaneOffset(true));
            start.position += Vector3.up * 0.05f;
            vehicle.Teleport(start);

            var saved = _saved;
            var levels = _levels;
            var unlocked = _unlocked;
            var current = _current;
            var mission = levels[current];
            weather.SetTimeOfDay(mission.DepartAt);
            var boxed = mission.Vehicle == VehicleKind.BoxTruck;
            vehicleBodies.Show(boxed);
            followCamera.Tall = boxed;

            _session = new DeliverySession(mission, vehicle.Config.SuspensionQuality);
            _session.Changed += OnSessionChanged;
            _turbo = new TurboTank(StartingTurbo);
            _fuel = new FuelTank();
            _telemetry = new DriveTelemetry();
            _telemetry.Report(0f, track.FinishDistance, track.FinishDistance, track.SurfaceAt(0f).DisplayName);

            _hud = new HudViewModel(_session, _telemetry, _turbo, _fuel, _weather, current + 1 < levels.Length ? current + 2 : 0, _map = BuildMap(layouts[current]));
            _hud.RetryRequested += Restart;
            _hud.NextLevelRequested += PlayNextLevel;
            _hud.TicketDismissed += () => _dismissed = true;
            _hud.FilmSkipped += () => _skipped = true;
            roadRules.Ticketed += OnTicketed;
            hudView.Bind(_hud);

            roadRules.ShowLetter = _player.UseLetter;
            roadRules.LettersLeft = () => _player.Load().Letters;
            _garage = new GarageViewModel(_player);
            _goals = new GoalsViewModel(_player, Today);
            _online = OnlineHost.For(_platform);
            _ranking = new RankingViewModel(_player, levels, current, _online.Service);
            _news = new NewsViewModel(_online.Service);
            if (!s_sentTimes && _online.Service.Account != null)
            {
                s_sentTimes = true;
                OnlineHost.Run(_online.Service.SubmitAsync(saved.BestRuns(), saved.Name));
            }
            _garage.LoadoutChanged += OnLoadoutChanged;
            _garage.HornPicked += deliveryAudio.PreviewHorn;

            _menu = new MenuViewModel(_settings, settings, saved.Coins, _platform.UsesTouchControls, levels, current, unlocked);
            _menu.PanelOpened += OnPanelOpened;
            _menu.LevelChanged += ShowLevel;
            _menu.PhaseChanged += OnPhaseChanged;
            _menu.LanguageChanged += () =>
            {
                s_openSettings = true; // Back where the choice was made, now in that language.
                ShowLevel();
            };
            _menu.SettingsChanged += ApplySettings;
            _menu.RestartRequested += () =>
            {
                _player.GiveUp(_session.Status == DeliveryStatus.EnRoute && _session.HasViolation);
                Restart();
            };
            menuView.Bind(_menu, _garage, _goals, _ranking, _news);
            ApplyLoadout();
            _keys = new MenuKeys();
            _keys.Confirm += OnConfirmKey;
            _keys.Back += OnBackKey;
            _keys.Simulator += () => { if (!SplashBlocking) _menu.SimulatorKey(); };
            _keys.Restart += () => { if (!SplashBlocking) _menu.RestartKey(); };
            _keys.View += () => { if (!SplashBlocking) _menu.ToggleView(); };
            vehicle.gameObject.AddComponent<CockpitView>().Setup(followCamera, () => _fuel.Level, () => _weather.Rain);

            ApplySettings();
            followCamera.Showcase = !s_startAgain;
            hudView.gameObject.SetActive(true);
            hudView.Visible = false;
            if (!s_splashShown && splashView != null)
            {
                s_splashShown = true;
                splashView.Begin();
            }
            if (s_startAgain) _menu.StartAgain();
            else if (s_openSettings) _menu.OpenSettings();
            s_openSettings = false;
            s_startAgain = false;
        }

        // The way to the depot seen from above, for the small map.
        private RouteMap BuildMap(LevelLayout layout)
        {
            const float spacing = 10f;
            var steps = Mathf.CeilToInt(track.FinishDistance / spacing);
            var road = new MapPoint[steps + 1];
            for (var i = 0; i <= steps; i++)
            {
                var position = track.FlatPoseAt(track.FinishDistance * i / steps).position;
                road[i] = new MapPoint(position.x, position.z);
            }
            var map = new RouteMap(road, track.FinishDistance, layout.Lights);
            map.Move(StartMeters);
            return map;
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            _hud?.Dispose();
            _menu?.Dispose();
            _garage?.Dispose();
            _goals?.Dispose();
            _ranking?.Dispose();
            _news?.Dispose();
            _input?.Dispose();
            _keys?.Dispose();
            if (_session != null) _session.Changed -= OnSessionChanged;
        }

        // Phone calls and the task switcher pause the game on Android and iOS.
        private void OnApplicationPause(bool paused)
        {
            if (paused) _menu?.Pause();
        }

        private static void Restart()
        {
            s_startAgain = true;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        // The start screen again, with the other vehicle on it.
        private static void ShowLevel()
        {
            s_startAgain = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void PlayNextLevel()
        {
            _settings.Level++;
            new PlayerPrefsSettingsRepository().Save(_settings);
            ShowLevel();
        }

        private void Update()
        {
            _hud?.Advance(Time.deltaTime);
            if (_input != null && touchControls.gameObject.activeSelf) touchControls.Follow(_input.Steer, _input.Throttle, _input.Brake);
        }

        private bool SplashBlocking => splashView != null && splashView.IsBlocking;

        private void OnBackKey()
        {
            if (SplashBlocking) splashView.Skip();
            else _menu.Back();
        }

        // Enter or Space also gets through a ticket: first to the card, then back on the road.
        private void OnConfirmKey()
        {
            if (SplashBlocking) splashView.Skip();
            else if (!_inScene || _menu.Phase != GamePhase.Driving) _menu.Confirm();
            else if (_hud.ShowingTicket) _hud.DismissTicket();
            else _hud.SkipFilm();
        }

        private static string Today() => DateTime.Now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        // What was chosen and bought in the garage.
        private void ApplyLoadout()
        {
            var progress = _player.Load();
            vehicleStyle.Use(progress.EquippedIn(GarageSlot.Paint), progress.EquippedIn(GarageSlot.Driver), progress.EquippedIn(GarageSlot.Horn));
            _fuel.Burn = progress.Owns(GarageCatalog.BigTank) ? BigTankBurn : 1f;
            _turbo.Duration = progress.Owns(GarageCatalog.LongTurbo) ? LongTurboSeconds : TurboTank.Seconds;
            _session.Cargo.Protection = progress.Owns(GarageCatalog.Bumper) ? BumperProtection : 1f;
            vehicle.WetGripAid = progress.Owns(GarageCatalog.RainTyres) ? RainTyreAid : 0f;
        }

        private void OnLoadoutChanged()
        {
            ApplyLoadout();
            _menu.SetCoins(_garage.Coins);
            _goals.Refresh();
        }

        private void OnPanelOpened(MenuPanel panel)
        {
            if (panel == MenuPanel.Garage) _garage.Show(GarageSlot.Paint);
            else if (panel == MenuPanel.Goals) _goals.Refresh();
            else if (panel == MenuPanel.Ranking) _ranking.Refresh();
            else if (panel == MenuPanel.News) OnlineHost.Run(_news.Open());
        }

        private void OnTicketed(Ticket ticket) => StartCoroutine(PlayTicket(ticket));

        // Waits are in game time, so pausing holds the scene where it is.
        private IEnumerator PlayTicket(Ticket ticket)
        {
            _inScene = true;
            _dismissed = _skipped = false;
            deliveryRunner.Hold();
            SetTouchControls(false);
            _hud.SetBlackout(true);
            yield return new WaitForSeconds(FadeSeconds);
            _hud.SetDriving(false);
            _hud.SetFilm(true);
            Action<TicketLine> say = line => _hud.Say(line, ticket.Fled, ticket.Excused);
            ticketScene.Said += say;
            ticketScene.Begin(deliveryRunner.Distance, whole: ticket.Excused ? !s_heardLetterTalk : !s_heardTalk, excused: ticket.Excused);
            if (ticket.Excused) s_heardLetterTalk = true;
            else s_heardTalk = true;
            _hud.SetBlackout(false);

            while (!ticketScene.Arrived && !_skipped) yield return null;
            if (!ticketScene.Arrived)
            {
                _hud.SetBlackout(true);
                yield return new WaitForSeconds(FadeSeconds);
                ticketScene.Skip();
                _hud.SetBlackout(false);
                while (!ticketScene.Arrived) yield return null;
            }
            _hud.ShowTicket(ticket);
            while (!_dismissed) yield return null;

            _hud.SetBlackout(true);
            yield return new WaitForSeconds(FadeSeconds);
            ticketScene.Said -= say;
            ticketScene.Clear();
            _hud.SetFilm(false);
            roadRules.TicketClosed();
            deliveryRunner.Release();
            _hud.SetDriving(true);
            _hud.SetBlackout(false);
            _inScene = false;
            SetTouchControls(_menu.Phase == GamePhase.Driving && _platform.UsesTouchControls);
        }

        private void ApplySettings()
        {
            _assist.Enabled = _settings.EasyDriving;
            if (_weather.Choice != _settings.Weather) _weather.Select(_settings.Weather);
            AudioListener.volume = _settings.SoundOn ? 1f : 0f;
            followCamera.DashboardView = _settings.DashboardView;
            _hud.Dashboard = _settings.DashboardView;
        }

        private void OnPhaseChanged(GamePhase phase)
        {
            if (phase != GamePhase.Ready && splashView != null) splashView.HideImmediate();
            Time.timeScale = phase == GamePhase.Paused ? 0f : 1f;
            weather.Running = phase == GamePhase.Driving || phase == GamePhase.Finished;
            AudioListener.pause = phase == GamePhase.Paused;
            SetTouchControls(phase == GamePhase.Driving && !_inScene && _platform.UsesTouchControls);
            if (phase != GamePhase.Driving || _started) return;
            _started = true;

            followCamera.Showcase = false;
            hudView.Visible = true;
            vehicle.ControlsEnabled = true;
            deliveryRunner.Begin(_session, _turbo, _telemetry, _fuel, _assist, _platform.Haptics, _map, speedBumps.Distances);
        }

        private void SetTouchControls(bool visible)
        {
            if (touchControls.gameObject.activeSelf == visible) return;
            touchControls.gameObject.SetActive(visible);
            if (visible) touchControls.Bind(_hud, _settings.Steering);
        }

        private void OnSessionChanged()
        {
            if (_session.Status == DeliveryStatus.EnRoute) return;
            _session.Changed -= OnSessionChanged;
            var fastest = (track.FinishDistance - StartMeters) / (vehicle.Config.TopSpeedKmh * 1.2f / 3.6f);
            _hud.ShowSummary(_saveResult.Execute(_session, _session.RealSeconds, Today(), fastest));
            var progress = _player.Load();
            var mission = _session.Mission.Id;
            OnlineHost.Run(_online.Service.SubmitAsync(progress.BestRuns().Where(run => run.MissionId == mission), progress.Name));
            _menu.Finish();
        }
    }
}
