using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Example.App;
using Example.Data.Progress;
using Example.Domain.Progress;
using Example.Domain.Delivery;
using Example.Domain.Localization;
using Example.Domain.Settings;
using Example.Domain.Weather;
using Example.Gameplay.Delivery;
using Example.Gameplay.Input;
using Example.Gameplay.Police;
using Example.Gameplay.Road;
using Example.Gameplay.Traffic;
using Example.Gameplay.Vehicle;
using Example.Presentation.Hud;
using Example.Gameplay.World;
using Example.Presentation.DrivingControls;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace Example.Tests.PlayMode
{
    /// <summary>Drives the real scene from kitchen to school with an automatic driver.</summary>
    public sealed class PrototypeDriveTests
    {
        private const float MaxGameSeconds = 560f;

        private VisualElement _hud;
        private VisualElement _menu;
        private VehicleController _vehicle;
        private RoadTrack _track;

        private static string SaveFolder => Path.Combine(Application.persistentDataPath, "save");
        private static string SaveFile => Path.Combine(SaveFolder, "progress.json");

        private string _saveBefore; // Tests buy and earn; the save on this machine is put back afterwards.

        [UnitySetUp]
        public IEnumerator LoadScene()
        {
            _saveBefore = File.Exists(SaveFile) ? File.ReadAllText(SaveFile) : null;
            PlayerPrefs.SetInt("settings.sound_on", 0); // Test runs make no sound.
            PlayerPrefs.SetInt("settings.language", (int)Language.Indonesian); // What the assertions read.
            // The default is changing weather, which no test should depend on by chance.
            PlayerPrefs.SetInt("settings.weather", (int)WeatherChoice.Clear);
            PlayerPrefs.SetInt("settings.level", 0);
            PlayerPrefs.SetInt("settings.dashboard_view", 0);
            yield return Load();
        }

        private IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync("Boot");
            yield return null;
            Assert.That(AudioListener.volume, Is.Zero, "Test runs make no sound.");
            _vehicle = Object.FindAnyObjectByType<VehicleController>();
            _track = Object.FindAnyObjectByType<RoadTrack>();
            Object.FindAnyObjectByType<TrafficLights>().RedChance = 1f; // No test depends on the luck of the lights.
            _hud = GameObject.Find("HUD").GetComponent<UIDocument>().rootVisualElement;
            _menu = GameObject.Find("Menu").GetComponent<UIDocument>().rootVisualElement;
        }

        [TearDown]
        public void RestoreTime()
        {
            Time.timeScale = 1f;
            PlayerPrefs.DeleteKey("settings.sound_on"); // Back to the default for playing in the editor.
            PlayerPrefs.DeleteKey("settings.dashboard_view");
            PlayerPrefs.DeleteKey("settings.language");
            if (_saveBefore != null) File.WriteAllText(SaveFile, _saveBefore);
            else File.Delete(SaveFile);
            File.Delete(SaveFile + ".bak");
        }

        [UnityTest]
        public IEnumerator NothingHappensBeforeTheStartButton()
        {
            yield return new WaitForSeconds(4f);
            Assert.That(_hud.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            Assert.That(Text("clock"), Is.EqualTo("07.30"));
            Assert.That(_vehicle.SpeedKmh, Is.LessThan(0.5f));
        }

        [UnityTest]
        public IEnumerator TheLanguageCanBeChangedInTheSettings()
        {
            Assert.That(_menu.Q<Button>("start-easy").text, Is.EqualTo("Main"));
            Click("start-settings");
            Click("language-english");
            yield return new WaitForSeconds(1f);
            _menu = GameObject.Find("Menu").GetComponent<UIDocument>().rootVisualElement;
            _hud = GameObject.Find("HUD").GetComponent<UIDocument>().rootVisualElement;

            Assert.That(_menu.Q<Button>("start-easy").text, Is.EqualTo("Play"));
            Assert.That(_menu.Q("settings").resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex), "Still where the choice was made.");
            Assert.That(_menu.Q<Button>("sound").text, Is.EqualTo("Sound: Off"));
            Assert.That(_menu.Query<TextElement>().ToList().Where(element => element.text.StartsWith("@")), Is.Empty);
            Assert.That(_hud.Query<TextElement>().ToList().Where(element => element.text.StartsWith("@")), Is.Empty);
        }

        [UnityTest]
        public IEnumerator ParkedVehicleLosesNothing()
        {
            RemoveTraffic();
            Click("start-simulator");
            yield return new WaitForSeconds(7f);
            Assert.That(Text("cargo"), Is.EqualTo("Ompreng 60/60"));
            Assert.That(Text("clock"), Is.EqualTo("07.31"));
            Assert.That(Text("surface"), Is.EqualTo("Aspal mulus"));
            Assert.That(_vehicle.SpeedKmh, Is.LessThan(0.5f));
        }

        [UnityTest]
        public IEnumerator PauseStopsTheClock()
        {
            Click("start-simulator");
            yield return new WaitForSeconds(0.5f);
            Click("pause");
            Assert.That(Time.timeScale, Is.Zero);
            var before = Text("clock");
            yield return new WaitForSecondsRealtime(3.5f);
            Assert.That(Text("clock"), Is.EqualTo(before));
            Click("resume");
            Assert.That(Time.timeScale, Is.EqualTo(1f));
        }

        [UnityTest]
        public IEnumerator TrafficWaitsBehindAParkedPlayer()
        {
            Click("start-simulator");
            var follower = Array.Find(Object.FindObjectsByType<TrafficVehicle>(FindObjectsSortMode.None), v => v.Forward);
            _vehicle.Teleport(_track.PoseAt(120f, _track.LaneOffset(true)));
            follower.Spawn(_track, 90f, true, 1f);
            yield return new WaitForSeconds(6f);
            Assert.That(follower.SpeedKmh, Is.LessThan(1f));
            Assert.That(follower.Distance, Is.InRange(100f, 118f));
            Assert.That(_vehicle.SpeedKmh, Is.LessThan(0.5f));
        }

        [UnityTest]
        public IEnumerator EasyModeGetsPastAnOncomingCarInsteadOfWaitingForever()
        {
            Click("start-simulator");
            var cars = Array.FindAll(Object.FindObjectsByType<TrafficVehicle>(FindObjectsSortMode.None), v => !v.Forward);
            TrafficVehicle oncoming = cars[0], queued = cars[1];
            // The player was overtaking and now faces a car in the other lane.
            // Past the first crossing, so no red light is involved.
            _vehicle.Teleport(_track.PoseAt(160f, _track.LaneOffset(false)));
            _vehicle.SetInput(new DrivingAssist(new AutoDriver(), _vehicle, _track) { Enabled = true });
            oncoming.Spawn(_track, 174f, false, 1f);
            queued.Spawn(_track, 182f, false, 1f);
            var closest = float.MaxValue;
            for (var started = Time.time; Time.time - started < 12f;)
            {
                yield return new WaitForFixedUpdate();
                closest = Mathf.Min(closest, queued.Distance - oncoming.Distance);
            }
            Assert.That(closest, Is.GreaterThan((oncoming.Length + queued.Length) / 2f - 0.5f), "The queue backs off together.");
            Assert.That(_track.FinishDistance - AutoDriver.Remaining(_vehicle, _track), Is.GreaterThan(180f), "The player drives on.");
        }

        [UnityTest]
        public IEnumerator EveryOtherCarHasSomebodyAtTheWheel()
        {
            yield return null;
            var cars = Object.FindObjectsByType<TrafficVehicle>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            Assert.That(cars, Is.Not.Empty);
            foreach (var car in cars)
            {
                var lods = car.GetComponentInChildren<LODGroup>(true).GetLODs();
                var driver = lods[0].renderers.SingleOrDefault(part => part.name == "Driver");
                Assert.That(driver, Is.Not.Null, $"{car.name} drives by itself.");
                Assert.That(lods[1].renderers, Has.Member(driver));
                var body = driver.GetComponent<MeshFilter>().sharedMesh.bounds;
                Assert.That(body.center.x, Is.EqualTo(0.36f).Within(0.08f), "On the right, behind the wheel.");
                Assert.That(body.max.y, Is.InRange(1.45f, 1.86f), "Head between the window sill and the roof.");
                Assert.That(body.max.z, Is.InRange(1.1f, 1.5f), "Hands on the wheel.");
                Assert.That(body.min.z, Is.GreaterThan(0.3f), "Back in the seat.");
            }
        }

        [UnityTest]
        public IEnumerator TheCameraButtonPutsThePlayerInTheDriversSeat()
        {
            RemoveTraffic();
            Click("start-simulator");
            var player = new AutoDriver { Throttle = 1f, Steer = 0f };
            _vehicle.SetInput(player);
            var body = _vehicle.GetComponentsInChildren<MeshRenderer>();
            var drawn = body.Select(part => part.shadowCastingMode).ToArray();
            Click("camera");
            yield return new WaitForSeconds(2.5f); // The start screen's circling ends first.
            var eye = Camera.main.transform;
            Assert.That(Vector3.Distance(eye.position, _vehicle.transform.TransformPoint(0.36f, 1.55f, 0.72f)), Is.LessThan(0.3f));
            Assert.That(body.All(part => part.shadowCastingMode == UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly), Is.True, "The body is not drawn from within.");
            var cab = _vehicle.transform.Find("Cockpit(Clone)");
            Assert.That(cab, Is.Not.Null);
            var rear = _vehicle.GetComponentInChildren<Camera>();
            Assert.That(rear && rear.targetTexture, Is.True, "Something looks back for the mirrors.");
            var looked = 0;
            for (var frame = 0; frame < 4; frame++, looked += rear.enabled ? 1 : 0) yield return null;
            Assert.That(looked, Is.EqualTo(2), "Every other frame.");
            foreach (var glass in new[] { "MirrorRight", "MirrorLeft", "MirrorCentre" })
                Assert.That(cab.Find(glass).GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_BaseMap"), Is.EqualTo(rear.targetTexture), glass);
            var wheel = cab.Find("SteeringWheel");
            var seat = _vehicle.transform.InverseTransformPoint(wheel.position);
            Assert.That(Vector3.Distance(seat, new Vector3(0.36f, 1.18f, 1.24f)), Is.LessThan(0.02f), "The wheel is in front of the driver.");
            // The model is built the way the truck faces, so at rest the wheel must not be turned or mirrored at all.
            Assert.That(Quaternion.Angle(wheel.rotation, _vehicle.transform.rotation), Is.LessThan(1f), "The wheel leans towards the driver.");
            var straight = wheel.localRotation;
            var needle = cab.Find("NeedleSpeed");
            var turned = needle.localRotation;
            player.Steer = 1f;
            player.Throttle = 0f;
            yield return new WaitForSeconds(0.5f);
            Assert.That(Quaternion.Angle(wheel.localRotation, straight), Is.GreaterThan(60f), "The wheel turns with the keys.");
            Assert.That(_vehicle.transform.InverseTransformDirection(wheel.up).x, Is.GreaterThan(0.5f), "Turned to the right, its top is on the right.");
            Assert.That(Quaternion.Angle(needle.localRotation, turned), Is.GreaterThan(0.5f), "The needle follows the speed.");

            player.Steer = 0f;
            Click("camera");
            yield return new WaitForSeconds(0.5f);
            Assert.That(cab.gameObject.activeSelf, Is.False);
            Assert.That(rear.enabled, Is.False, "Nothing is rendered for mirrors nobody sees.");
            Assert.That(body.Select(part => part.shadowCastingMode), Is.EqualTo(drawn), "The body is drawn as before: " + string.Join(", ", body.Select((part, i) => $"{part.name} {drawn[i]}>{part.shadowCastingMode}")));
            Assert.That(Vector3.Distance(eye.position, _vehicle.transform.position), Is.GreaterThan(4f), "Behind the truck again.");
        }

        [UnityTest]
        public IEnumerator HoldingASteerKeyAtSpeedTurnsWithoutSpinning([Values("weather-clear", "weather-storm")] string weather)
        {
            RemoveTraffic();
            Click(weather);
            Click("start-simulator");
            var player = new AutoDriver();
            _vehicle.SetInput(player);
            for (var started = Time.time; Time.time - started < 40f && _vehicle.SpeedKmh < 50f;)
            {
                player.Drive(_vehicle, _track, 80f, gentle: false);
                yield return new WaitForFixedUpdate();
            }
            Assert.That(_vehicle.SpeedKmh, Is.GreaterThanOrEqualTo(50f));
            player.Steer = 1f;
            player.Throttle = 0.3f;
            float hardest = 0f, soon = 0f;
            for (var started = Time.time; Time.time - started < 1.2f;)
            {
                yield return new WaitForFixedUpdate();
                var sideways = _vehicle.SpeedKmh / 3.6f * Mathf.Abs(_vehicle.Body.angularVelocity.y);
                hardest = Mathf.Max(hardest, sideways);
                if (Time.time - started < 0.3f) soon = hardest;
            }
            Debug.Log($"[drive] full lock at speed, {weather}: {soon:0.0} m/s2 sideways after 0.3 s, {hardest:0.0} at most");
            Assert.That(soon, Is.GreaterThan(3f), "It answers at once, not stiffly.");
            Assert.That(hardest, Is.InRange(4.5f, 10f), "It turns well, and no harder than the tyres can take.");
            Assert.That(Vector3.Dot(_vehicle.Body.linearVelocity.normalized, _vehicle.transform.forward), Is.GreaterThan(0.95f), "No spin.");
        }

        [UnityTest]
        public IEnumerator BeingReturnedToTheRoadLosesNothing()
        {
            RemoveTraffic();
            Click("start-simulator");
            _vehicle.SetInput(new AutoDriver { Throttle = 1f });

            // Drives across the land far from the road until the recovery kicks in.
            _vehicle.Body.position = _track.PoseAt(0f).position + Vector3.right * 45f + Vector3.up;
            _vehicle.Body.linearVelocity = Vector3.forward * 11f;
            yield return new WaitForSeconds(1.5f);
            Assert.That(_vehicle.Body.position.x, Is.GreaterThan(30f));

            yield return new WaitForSeconds(1.2f);
            Assert.That(Mathf.Abs(_vehicle.Body.position.x), Is.LessThan(4f));
            var before = Text("cargo");
            yield return new WaitForSeconds(1f);
            Assert.That(Text("cargo"), Is.EqualTo(before));
        }

        [UnityTest]
        public IEnumerator EasyModeStaysOnTheRoadWhateverThePlayerPresses()
        {
            RemoveTraffic();
            Click("start-simulator");
            var player = new AutoDriver { Throttle = 1f };
            _vehicle.SetInput(new DrivingAssist(player, _vehicle, _track) { Enabled = true });
            var cursor = new RoadCursor(_track);
            float left = 0f, right = 0f;
            for (var started = Time.time; Time.time - started < 11f;)
            {
                player.Steer = Time.time - started < 7f ? 1f : -1f;
                cursor.Update(_vehicle.Body.position);
                left = Mathf.Min(left, cursor.Offset);
                right = Mathf.Max(right, cursor.Offset);
                yield return new WaitForFixedUpdate();
            }
            Assert.That(right, Is.InRange(1.5f, _track.Width / 2f), "Holding right reaches the other side of the road.");
            Assert.That(left, Is.InRange(-_track.Width / 2f, -1.5f));
            Assert.That(Text("cargo"), Does.Match("Ompreng (5[789]|60)/60"));
        }

        [UnityTest]
        public IEnumerator EasyModeStopsAtARedLightByItself([Values("weather-clear", "weather-rain", "weather-storm")] string weather)
        {
            RemoveTraffic();
            Click(weather);
            Click("start-easy");
            var line = Object.FindAnyObjectByType<TrafficLights>().StopLine(0);
            var closest = float.MaxValue;
            var stopped = false;
            Time.timeScale = 3f;
            for (var started = Time.time; Time.time - started < 45f && !Text("notice").StartsWith("Tertib");)
            {
                var here = _track.FinishDistance - AutoDriver.Remaining(_vehicle, _track);
                if (here < line && _vehicle.SpeedKmh < 1f && Time.time - started > 3f)
                {
                    stopped = true;
                    closest = Mathf.Min(closest, line - here);
                }
                yield return new WaitForSeconds(0.25f);
            }
            Assert.That(stopped, Is.True, "The vehicle waits at the light.");
            Assert.That(closest, Is.InRange(1.5f, 9f), "Its nose is just behind the line.");
            Assert.That(Text("notice"), Does.StartWith("Tertib"));
        }

        [UnityTest]
        public IEnumerator RunningARedLightBringsThePoliceAndPullingOverSettlesIt()
        {
            var driver = new AutoDriver();
            var police = Object.FindAnyObjectByType<PoliceCar>(FindObjectsInactive.Include);
            yield return RunTheRedLightAndStop(driver, police);

            // The film: the truck pulls over by itself, the officer walks up, then the card counts down what it cost.
            var card = _hud.Q("ticket");
            var film = _hud.Q("film");
            var filmed = false;
            var rolled = false;
            var closest = float.MaxValue;
            for (var shown = Time.time; Time.time - shown < 45f && card.resolvedStyle.display == DisplayStyle.None;)
            {
                yield return null;
                filmed |= film.resolvedStyle.display == DisplayStyle.Flex;
                rolled |= filmed && _vehicle.SpeedKmh > 15f;
                if (police.Officer.transform.parent == null)
                    closest = Mathf.Min(closest, Vector3.Distance(police.Officer.transform.position, _vehicle.transform.position));
            }
            Assert.That(filmed && rolled, Is.True, "The truck is seen pulling over.");
            Assert.That(closest, Is.InRange(1f, 2.2f), "The officer comes to the window.");
            Assert.That(OffsetFromTheMiddle(), Is.LessThan(-2.3f), "Off the lane, on the shoulder.");
            Assert.That(card.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(police.Distance, Is.LessThan(AutoDriverDistance() - 4f), "The patrol car is parked behind.");
            Assert.That(_vehicle.SpeedKmh, Is.LessThan(1f));
            var clock = Text("clock");
            yield return new WaitForSeconds(3f);
            Assert.That(Text("clock"), Is.EqualTo(clock), "Reading the ticket takes no time.");
            Assert.That(Text("ticket-lost"), Is.EqualTo("Waktu terbuang 3 menit").Or.EqualTo("Waktu terbuang 4 menit"));

            ClickHud("ticket-continue");
            yield return new WaitForSeconds(1f);
            Assert.That(card.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            var from = _vehicle.Body.position;
            driver.Brake = 0f;
            driver.Throttle = 0.6f;
            yield return new WaitForSeconds(3f);
            Assert.That(Vector3.Distance(from, _vehicle.Body.position), Is.GreaterThan(5f), "Back on the way.");
        }

        [UnityTest]
        public IEnumerator TheWheelAndThePedalsOnScreenFollowTheKeyboard()
        {
            var controls = Object.FindAnyObjectByType<DrivingControlsView>(FindObjectsInactive.Include);
            controls.gameObject.SetActive(true);
            controls.Bind(null, SteeringMode.Wheel);
            var root = controls.GetComponent<UIDocument>().rootVisualElement;
            float Degrees() => root.Q("wheel-art").style.rotate.value.angle.value;
            bool Down(string pedal) => root.Q(pedal).ClassListContains("control--pressed");

            // The test runner has no window in front, where key presses normally have to go.
            var settings = InputSystem.settings;
            var (background, editor) = (settings.backgroundBehavior, settings.editorInputBehaviorInPlayMode);
            settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            var keyboard = InputSystem.AddDevice<Keyboard>();
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.RightArrow, Key.W));
                var onTheWay = 0;
                for (var pressed = Time.time; Time.time - pressed < 0.5f;)
                {
                    yield return null;
                    if (Degrees() > 5f && Degrees() < 85f) onTheWay++;
                }
                Assert.That(onTheWay, Is.GreaterThan(0), "It turns; it does not jump.");
                Assert.That(Degrees(), Is.EqualTo(90f).Within(1f));
                Assert.That(Down("gas") && !Down("brake"), Is.True);

                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.A, Key.S));
                yield return new WaitForSeconds(0.6f);
                Assert.That(Degrees(), Is.EqualTo(-90f).Within(1f));
                Assert.That(Down("brake") && !Down("gas"), Is.True);

                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return new WaitForSeconds(0.5f);
                Assert.That(Degrees(), Is.Zero.Within(1f));
                Assert.That(Down("brake") || Down("gas"), Is.False);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
                (settings.backgroundBehavior, settings.editorInputBehaviorInPlayMode) = (background, editor);
            }
        }

        [UnityTest]
        public IEnumerator TheFilmOfATicketCanBeSkipped()
        {
            var driver = new AutoDriver();
            var police = Object.FindAnyObjectByType<PoliceCar>(FindObjectsInactive.Include);
            yield return RunTheRedLightAndStop(driver, police);
            for (var waited = Time.time; Time.time - waited < 5f && _hud.Q("film").resolvedStyle.display == DisplayStyle.None;) yield return null;
            yield return new WaitForSeconds(0.5f);
            ClickHud("film-skip");
            var card = _hud.Q("ticket");
            for (var shown = Time.time; Time.time - shown < 3f && card.resolvedStyle.display == DisplayStyle.None;) yield return null;
            Assert.That(card.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(OffsetFromTheMiddle(), Is.LessThan(-2.3f), "Where the film would have left it.");

            ClickHud("ticket-continue");
            yield return new WaitForSeconds(1f);
            Assert.That(_hud.Q("film").resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
            Assert.That(police.Officer.transform.parent, Is.EqualTo(police.transform), "He is back in his car.");
        }

        [UnityTest]
        public IEnumerator TheGarageSellsPaintHornAndAnotherDriver()
        {
            var repository = new JsonProgressRepository(SaveFolder);
            var rich = new PlayerProgress();
            rich.AddCoins(5000);
            repository.Save(rich);
            yield return Load();

            Click("open-garage");
            yield return null;
            Click("buy-paint.red");
            Click("buy-paint.red"); // The first tap only asks.
            Click("garage-horn");
            Click("buy-horn.musical");
            Click("buy-horn.musical");
            Click("garage-driver");
            Click("buy-driver.sari");
            Click("buy-driver.sari");
            yield return null;

            var style = Object.FindAnyObjectByType<VehicleStyle>();
            var block = new MaterialPropertyBlock();
            var painted = Array.FindAll(style.GetComponentsInChildren<Renderer>(true), r => r.sharedMaterial && r.sharedMaterial.IsKeywordEnabled("_PAINT"));
            Assert.That(painted, Is.Not.Empty);
            foreach (var body in painted)
            {
                body.GetPropertyBlock(block);
                var colour = block.GetColor("_PaintColor");
                Assert.That(colour.r, Is.GreaterThan(colour.g * 2f), body.name);
            }
            Assert.That(style.HornId, Is.EqualTo("horn.musical"));
            var driver = Object.FindAnyObjectByType<DriverSeat>().Driver;
            Assert.That(driver.name, Does.StartWith("DriverSari"));
            Assert.That(driver.gameObject.activeInHierarchy, Is.True);
            // 5000 less paint, horn and driver, plus the prize for the first purchase.
            Assert.That(repository.Load().Coins, Is.EqualTo(5000 - 300 - 500 - 700 + 50));
            Assert.That(_menu.Q<Label>("garage-coins").text, Is.EqualTo("3550 koin"));
        }

        [UnityTest]
        public IEnumerator AnEmergencyLetterSavesTheFineAndTheTime()
        {
            var repository = new JsonProgressRepository(SaveFolder);
            var prepared = new PlayerProgress();
            prepared.RestoreLetters(3);
            repository.Save(prepared);
            yield return Load();

            var police = Object.FindAnyObjectByType<PoliceCar>(FindObjectsInactive.Include);
            yield return RunTheRedLightAndStop(new AutoDriver(), police, "Surat Tugas");
            var card = _hud.Q("ticket");
            for (var shown = Time.time; Time.time - shown < 45f && card.resolvedStyle.display == DisplayStyle.None;) yield return null;
            Assert.That(card.resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(Text("ticket-title"), Is.EqualTo("SURAT TUGAS DARURAT"));
            Assert.That(Text("ticket-fine"), Is.EqualTo("Tidak kena denda"));
            Assert.That(Text("ticket-lost"), Is.EqualTo("Waktu tidak terbuang. Sisa surat: 2"));
            ClickHud("ticket-continue");
            yield return new WaitForSeconds(1f);
            Assert.That(card.resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
        }

        private static T Private<T>(object owner, string field) =>
            (T)owner.GetType().GetField(field, BindingFlags.NonPublic | BindingFlags.Instance).GetValue(owner);

        [UnityTest]
        public IEnumerator AChaseBurnsNoFuelAndEndsWithThePlainFineAtTheSchool()
        {
            var repository = new JsonProgressRepository(SaveFolder);
            var prepared = new PlayerProgress();
            prepared.RestoreLetters(3);
            repository.Save(prepared);
            yield return Load();
            RemoveTraffic();
            Click("start-simulator");
            var driver = new AutoDriver { Throttle = 1f };
            _vehicle.SetInput(driver);
            var app = Object.FindAnyObjectByType<AppBootstrap>();
            var fuel = Private<FuelTank>(app, "_fuel");
            var session = Private<DeliverySession>(app, "_session");
            var chase = Private<PoliceChase>(Object.FindAnyObjectByType<RoadRules>(), "_chase");
            yield return new WaitForSeconds(2f);
            Assert.That(fuel.Level, Is.LessThan(0.55f));

            chase.Begin();
            yield return new WaitForFixedUpdate();
            var level = fuel.Level;
            yield return new WaitForSeconds(1.5f);
            Assert.That(fuel.Level, Is.EqualTo(level), "One thing at a time: nobody runs dry in a chase.");
            chase.Settle();

            // To the gate in short hops, which the truck's place on the road can follow.
            driver.Throttle = 0f;
            driver.Brake = 1f;
            for (var d = AutoDriverDistance(); d < _track.FinishDistance - 22f; d += 20f)
            {
                _vehicle.Teleport(_track.PoseAt(d, _track.LaneOffset(true)));
                yield return new WaitForFixedUpdate();
            }
            session.RegisterViolation();
            chase.Begin();
            var coins = session.Coins;
            _vehicle.Teleport(_track.PoseAt(_track.FinishDistance - 5f, _track.LaneOffset(true)));
            for (var waited = Time.time; Time.time - waited < 5f && _hud.Q("result").resolvedStyle.display == DisplayStyle.None;) yield return null;

            Assert.That(session.Status, Is.EqualTo(DeliveryStatus.Delivered));
            Assert.That(session.Coins, Is.EqualTo(Mathf.Max(0, coins - PoliceChase.Fine)));
            Assert.That(Text("result-detail"), Does.Contain("Polisi menyusul sampai sekolah"));
            var progress = new JsonProgressRepository(SaveFolder).Load();
            Assert.That(progress.Letters, Is.EqualTo(3), "No letter is spent when there is no time to save.");
            Assert.That(progress.Value(Metric.PulledOver), Is.Zero, "Nobody pulled over.");
        }

        [UnityTest]
        public IEnumerator StartingOverDoesNotUndoARedLight()
        {
            var repository = new JsonProgressRepository(SaveFolder);
            var prepared = new PlayerProgress();
            prepared.SetCount(Metric.CalmStreak, 3);
            repository.Save(prepared);
            yield return Load();
            Click("start-simulator");
            yield return new WaitForSeconds(0.5f);
            Click("pause");
            Click("restart");
            yield return new WaitForSecondsRealtime(1f);
            Assert.That(new JsonProgressRepository(SaveFolder).Load().Value(Metric.CalmStreak), Is.EqualTo(3), "Nothing was broken yet.");

            _menu = GameObject.Find("Menu").GetComponent<UIDocument>().rootVisualElement;
            Private<DeliverySession>(Object.FindAnyObjectByType<AppBootstrap>(), "_session").RegisterViolation();
            Click("pause");
            Click("restart");
            yield return new WaitForSecondsRealtime(1f);
            Assert.That(new JsonProgressRepository(SaveFolder).Load().Value(Metric.CalmStreak), Is.Zero);
        }

        private IEnumerator RunTheRedLightAndStop(AutoDriver driver, PoliceCar police, string settled = "Menepi")
        {
            RemoveTraffic();
            Click("start-simulator");
            _vehicle.SetInput(driver);
            Time.timeScale = 3f;
            for (var started = Time.time; Time.time - started < 30f && !police.Present;)
            {
                driver.Drive(_vehicle, _track, 40f, gentle: true);
                yield return new WaitForFixedUpdate();
            }
            Assert.That(police.Present, Is.True);
            yield return new WaitForSeconds(1f);
            Assert.That(Text("notice"), Does.StartWith("Dikejar polisi!"));

            var started2 = Time.time;
            while (Time.time - started2 < 8f && !Text("notice").StartsWith(settled))
            {
                driver.Halt(_vehicle, _track);
                yield return new WaitForFixedUpdate();
            }
            Assert.That(Text("notice"), Does.StartWith(settled));
            Assert.That(Text("cargo"), Does.Match("Ompreng (5[789]|60)/60"), "Pulling over spills nothing.");
            Assert.That(_hud.Q("result").resolvedStyle.display, Is.EqualTo(DisplayStyle.None));
        }

        private float OffsetFromTheMiddle()
        {
            var middle = _track.PoseAt(AutoDriverDistance());
            return Vector3.Dot(_vehicle.Body.position - middle.position, middle.right);
        }

        private float AutoDriverDistance() => _track.FinishDistance - AutoDriver.Remaining(_vehicle, _track);

        private static readonly string[] LevelIds = { "prototype_01", "level_02", "level_03", "level_04", "level_05" };

        private IEnumerator LoadLevel(int level)
        {
            var progress = new JsonProgressRepository(Path.Combine(Application.persistentDataPath, "save"));
            var saved = progress.Load();
            for (var i = 0; i < level; i++) saved.RecordStars(LevelIds[i], 1);
            progress.Save(saved);
            PlayerPrefs.SetInt("settings.level", level);
            yield return Load();
        }

        [UnityTest]
        public IEnumerator EveryLevelHasItsOwnMap()
        {
            var seen = new System.Collections.Generic.HashSet<string>();
            for (var level = 0; level < LevelIds.Length; level++)
            {
                yield return LoadLevel(level);
                var lights = Object.FindAnyObjectByType<TrafficLights>();
                Assert.That(_menu.Q<Button>("level-" + (level + 1)).text, Is.EqualTo((level + 1).ToString()));
                Assert.That(_menu.Q<Button>("level-" + (level + 1)).ClassListContains("choice--selected"), Is.True);
                var map = $"{_track.Length:0}/{lights.Count}/{Object.FindAnyObjectByType<SpeedBumps>().Distances.Count}";
                Assert.That(seen.Add(map), Is.True, $"Level {level + 1} looks like another one: {map}");
                Assert.That(lights.Count, Is.GreaterThan(0));
            }
        }

        [UnityTest]
        public IEnumerator HonkingMakesTheCarAheadPullOver()
        {
            Click("start-simulator");
            var car = Array.Find(Object.FindObjectsByType<TrafficVehicle>(FindObjectsSortMode.None), v => v.Forward);
            var traffic = Object.FindAnyObjectByType<TrafficSystem>();
            _vehicle.Teleport(_track.PoseAt(130f, _track.LaneOffset(true)));
            yield return new WaitForFixedUpdate();
            car.Spawn(_track, 150f, true, 0.7f);
            for (var started = Time.time; Time.time - started < 3f;)
            {
                traffic.Honk();
                yield return new WaitForFixedUpdate();
            }
            Assert.That(car.Offset, Is.LessThan(-_track.Width / 2f), "Two wheels on the verge.");
            Assert.That(car.SpeedKmh, Is.LessThan(16f));
            yield return new WaitForSeconds(9f);
            Assert.That(car.Offset, Is.EqualTo(_track.LaneOffset(true)).Within(0.2f), "Back on the road afterwards.");
        }

        [UnityTest]
        public IEnumerator TheRoadClimbsHillsAndTheMapShowsTheRoute()
        {
            RemoveTraffic();
            Click("start-simulator");
            // The first hill of level one: the land rises and the road with it.
            var crest = 500f;
            for (var distance = 500f; distance < 740f; distance += 5f)
                if (_track.PoseAt(distance).position.y > _track.PoseAt(crest).position.y) crest = distance;
            var height = _track.PoseAt(crest).position.y;
            Assert.That(height, Is.InRange(3f, 8f));
            var pose = _track.PoseAt(crest, _track.LaneOffset(true));
            pose.position += Vector3.up * 0.3f;
            _vehicle.Teleport(pose);
            yield return new WaitForSeconds(4f);
            Assert.That(_vehicle.Body.position.y, Is.InRange(height - 0.5f, height + 1.5f), "The truck stands on top, not under it.");
            Assert.That(_vehicle.SpeedKmh, Is.LessThan(1f), "Without a foot on a pedal it does not roll away.");
            var map = _hud.Q<MiniMap>("map").Map;
            Assert.That(map.RouteMeters, Is.EqualTo(_track.FinishDistance).Within(1f));
            Assert.That(map.PlayerMeters, Is.EqualTo(crest).Within(10f));
        }

        [UnityTest, Timeout(400000)]
        public IEnumerator EasyModeDeliversOnTheHarderLevels([Values(2, 3, 4)] int level)
        {
            yield return LoadLevel(level);
            Click("start-easy");
            yield return UntilResult(null);
            Assert.That(Text("result-title"), Does.StartWith("Terkirim"), Text("result-detail"));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator TheSecondLevelDeliversInTheClosedTruck()
        {
            yield return LoadLevel(1);

            var body = _vehicle.transform.Find("Body");
            Assert.That(body.Find("BoxTruck").gameObject.activeSelf, Is.True);
            Assert.That(body.Find("Pickup").gameObject.activeSelf, Is.False);
            Assert.That(body.Find("Cargo").gameObject.activeSelf, Is.False);
            Click("start-easy");
            yield return null;
            Assert.That(Text("cargo"), Is.EqualTo("Ompreng 80/80"));
            yield return UntilResult(null);
            Assert.That(Text("result-title"), Does.StartWith("Terkirim"), Text("result-detail"));
        }

        [UnityTest]
        public IEnumerator HoldingTheBrakeStopsAndOnlyANewPressBacksUp()
        {
            RemoveTraffic();
            Click("start-simulator");
            var driver = new AutoDriver { Throttle = 1f };
            _vehicle.SetInput(driver);
            yield return new WaitForSeconds(3f);
            driver.Throttle = 0f;
            driver.Brake = 0.5f;
            yield return new WaitForSeconds(5f);
            Assert.That(_vehicle.SpeedKmh, Is.LessThan(0.5f), "Still standing with the brake held.");

            driver.Brake = 0f;
            yield return new WaitForSeconds(0.2f);
            driver.Brake = 1f;
            yield return new WaitForSeconds(2f);
            Assert.That(Vector3.Dot(_vehicle.Body.linearVelocity, _vehicle.transform.forward), Is.LessThan(-1f), "Backing up.");
        }

        [UnityTest]
        public IEnumerator AnEmptyTankIsRefilledByTheTowTruck()
        {
            RemoveTraffic();
            Click("start-simulator");
            var driver = new AutoDriver { Throttle = 1f };
            _vehicle.SetInput(driver);
            yield return new WaitForSeconds(2f);
            var app = Object.FindAnyObjectByType<AppBootstrap>();
            var fuel = (FuelTank)typeof(AppBootstrap).GetField("_fuel", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(app);
            fuel.Drive(100000f, false, false);
            yield return new WaitForSeconds(0.5f);
            Assert.That(Text("notice"), Does.StartWith("Out of fuel"));
            yield return new WaitForSeconds(8f);
            Assert.That(fuel.Level, Is.InRange(0.4f, 0.5f));
            Assert.That(_vehicle.SpeedKmh, Is.GreaterThan(10f), "Back on the way.");
        }

        [UnityTest]
        public IEnumerator ASuddenlyTurningCarCrossesToTheOtherSideAndStops()
        {
            Click("start-simulator");
            var car = Array.Find(Object.FindObjectsByType<TrafficVehicle>(FindObjectsSortMode.None), v => v.Forward);
            car.Spawn(_track, 60f, true, 1f);
            yield return new WaitForSeconds(0.5f);
            // Nobody else around to be waited for; they come back far up the road.
            foreach (var other in Object.FindObjectsByType<TrafficVehicle>(FindObjectsSortMode.None))
                if (other != car) other.gameObject.SetActive(false);
            car.Turn(5.2f, sudden: true);
            var signal = car.transform.Find("SignalRight").gameObject;
            var leftLamp = car.transform.Find("SignalLeft").gameObject;
            foreach (Transform lamp in signal.transform) Assert.That(lamp.localPosition.x, Is.GreaterThan(0.3f), "The right lamps are on the right.");
            foreach (Transform lamp in leftLamp.transform) Assert.That(lamp.localPosition.x, Is.LessThan(-0.3f));
            var wrong = false;
            var blinked = false;
            for (var started = Time.time; Time.time - started < 12f;)
            {
                blinked |= signal.activeSelf;
                wrong |= leftLamp.activeSelf;
                yield return new WaitForFixedUpdate();
            }
            Assert.That(blinked, Is.True, "It signals right and goes right.");
            Assert.That(wrong, Is.False);
            Assert.That(car.Offset, Is.EqualTo(5.2f).Within(0.2f));
            Assert.That(car.SpeedKmh, Is.LessThan(1f));
        }

        [UnityTest]
        public IEnumerator AutomaticWeatherChangesDuringTheDrive()
        {
            RemoveTraffic();
            Click("weather-auto");
            Click("start-easy");
            yield return null; // The HUD binds on the next frame.
            var first = Text("weather");
            Time.timeScale = 4f;
            for (var started = Time.time; Time.time - started < 40f && Text("weather") == first;) yield return null;
            Debug.Log($"[drive] automatic weather: {first} then {Text("weather")}");
            Assert.That(Text("weather"), Is.Not.EqualTo(first));
        }

        [UnityTest]
        public IEnumerator AWetRoadMakesBrakingLonger()
        {
            RemoveTraffic();
            Click("start-simulator");
            var driver = new AutoDriver();
            _vehicle.SetInput(driver);
            var dry = 0f;
            foreach (var weather in new[] { "weather-clear", "weather-storm" })
            {
                Click(weather);
                _vehicle.Teleport(_track.PoseAt(20f, _track.LaneOffset(true)));
                driver.Brake = 0f;
                driver.Throttle = 1f;
                for (var started = Time.time; Time.time - started < 12f && _vehicle.SpeedKmh < 30f;)
                    yield return new WaitForFixedUpdate();
                driver.Throttle = 0f;
                driver.Brake = 1f;
                var from = _vehicle.Body.position;
                while (_vehicle.SpeedKmh > 1f) yield return new WaitForFixedUpdate();
                var meters = Vector3.Distance(from, _vehicle.Body.position);
                Debug.Log($"[drive] {weather}: stops from 30 km/h in {meters:0.0} m");
                if (dry == 0f) dry = meters;
                else Assert.That(meters, Is.GreaterThan(dry * 1.2f));
            }
        }

        [UnityTest]
        public IEnumerator RainBringsFloodWaterThatEasyModeSlowsDownFor()
        {
            RemoveTraffic();
            Click("weather-rain");
            Click("start-easy");
            var weather = Object.FindAnyObjectByType<WeatherSystem>();
            var spray = Object.FindAnyObjectByType<WaterSpray>();
            var thrown = 0;
            yield return null; // The HUD binds on the next frame.
            Assert.That(Text("weather"), Is.EqualTo("Cuaca: Hujan"));
            var inWater = 0f;
            var warned = false;
            Time.timeScale = 3f;
            for (var started = Time.time; Time.time - started < 30f;)
            {
                var here = _track.FinishDistance - AutoDriver.Remaining(_vehicle, _track);
                if (weather.MetersToWater(here, _track.LaneOffset(true)) <= 0f) inWater = Mathf.Max(inWater, _vehicle.SpeedKmh);
                warned |= Text("notice").StartsWith("Genangan");
                thrown = Mathf.Max(thrown, spray.Airborne);
                if (here > 90f) break;
                yield return new WaitForFixedUpdate();
            }
            Assert.That(inWater, Is.InRange(5f, 24f), "Through the water slowly.");
            Assert.That(thrown, Is.GreaterThan(200), "Water flies even at a crawl.");
            Assert.That(Text("cargo"), Is.EqualTo("Ompreng 60/60"));
            Assert.That(Shader.GetGlobalFloat("_Puddles"), Is.EqualTo(1f));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator NothingDrivesThroughAnythingWithThePoliceAbout()
        {
            Click("start-easy");
            var police = Object.FindAnyObjectByType<PoliceCar>(FindObjectsInactive.Include);
            var cars = Object.FindObjectsByType<TrafficVehicle>(FindObjectsSortMode.None);
            var worst = 0f;
            var worstPair = string.Empty;
            var next = 0f;
            var visits = 0;
            Time.timeScale = 3f;
            for (var started = Time.time; Time.time - started < 75f;)
            {
                yield return new WaitForFixedUpdate();
                var here = _track.FinishDistance - AutoDriver.Remaining(_vehicle, _track);
                // Again and again: follow, overtake, drive off.
                if (!police.Present)
                {
                    police.Appear(here - 11f, _track.LaneOffset(true), _vehicle.SpeedKmh);
                    next = Time.time + 8f;
                    visits++;
                }
                else if (Time.time > next)
                {
                    next = Time.time + 6f;
                    if (visits % 2 == 0) police.Leave();
                    else police.GiveUp();
                    visits++;
                }

                var bodies = cars.Where(c => c.gameObject.activeSelf).Select(c => c.GetComponent<BoxCollider>()).ToList();
                if (police.Present) bodies.Add(police.GetComponent<BoxCollider>());
                var npcs = bodies.Count;
                bodies.AddRange(_vehicle.GetComponentsInChildren<BoxCollider>().Where(c => !c.isTrigger));
                for (var i = 0; i < npcs; i++)
                for (var j = i + 1; j < bodies.Count; j++)
                {
                    var a = bodies[i];
                    var b = bodies[j];
                    if (!Physics.ComputePenetration(a, a.transform.position, a.transform.rotation, b, b.transform.position, b.transform.rotation, out _, out var depth)) continue;
                    // Physics settles a bump with the player over a step or two.
                    if (j >= npcs) depth -= 0.2f;
                    if (depth <= worst) continue;
                    worst = depth;
                    worstPair = $"{a.name} and {b.name} at {here:0} m";
                }
            }
            Debug.Log($"[drive] police visits {visits}, deepest overlap {worst:0.00} m {worstPair}");
            Assert.That(worst, Is.LessThan(0.1f), worstPair);
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator EasyModeStillArrivesInAStorm()
        {
            Click("weather-storm");
            Click("start-easy");
            yield return UntilResult(null);
            Assert.That(Text("result-title"), Does.StartWith("Terkirim"), Text("result-detail"));
            Assert.That(Text("deadline"), Is.Not.EqualTo("Target 07.16"), "The school allows for the storm.");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator EasyModeReachesTheSchoolWithoutTouchingAnything()
        {
            Click("start-easy");
            var turning = new HashSet<TrafficVehicle>();
            var turns = 0;
            var cars = Object.FindObjectsByType<TrafficVehicle>(FindObjectsSortMode.None);
            yield return UntilResult(() =>
            {
                foreach (var car in cars)
                {
                    if (car.Turning && turning.Add(car))
                    {
                        turns++;
                        Debug.Log($"[drive] turn {turns} by {car.name} at {car.Distance:0} m, {Text("distance")}, clock {Text("clock")}");
                    }
                    else if (!car.Turning) turning.Remove(car);
                }
            });
            Assert.That(turns, Is.InRange(3, 7), "Some drivers turn off, not too many, the sudden kind among them.");
            Assert.That(Text("result-title"), Does.StartWith("Terkirim"), Text("result-detail"));
            Assert.That(Text("result-title"), Does.Not.Contain("3 dari 3"), "Three stars must take some driving.");
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator CarefulDrivingEarnsThreeStars()
        {
            RemoveTraffic();
            Click("start-simulator");
            var driver = new AutoDriver();
            _vehicle.SetInput(driver);
            var lights = Object.FindAnyObjectByType<TrafficLights>();
            yield return UntilResult(() => driver.Drive(_vehicle, _track, Mathf.Min(CarefulSpeed(), RedLightSpeed(lights)), gentle: true));
            Assert.That(Text("result-title"), Is.EqualTo("Terkirim: 3 dari 3 bintang"), Text("result-detail"));
        }

        [UnityTest, Timeout(300000)]
        public IEnumerator RecklessDrivingWithoutACrashKeepsTheLoad()
        {
            RemoveTraffic();
            Click("start-simulator");
            LoadTheDie();
            var driver = new AutoDriver();
            _vehicle.SetInput(driver);
            var full = Text("cargo");
            // Flat out everywhere but over the speed bumps.
            yield return UntilResult(() => driver.Drive(_vehicle, _track, Mathf.Min(75f, BumpSpeed()), gentle: false));
            Assert.That(Text("result-title"), Does.StartWith("Terkirim"), Text("result-detail"));
            Assert.That(Text("cargo"), Is.EqualTo(full), "Potholes and rough roads spill nothing.");
        }

        // Every hard hit spills from here on, whatever chance would have said.
        private static void LoadTheDie()
        {
            var app = Array.Find(Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None), b => b.GetType().Name == "AppBootstrap");
            var session = (DeliverySession)app.GetType().GetField("_session", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(app);
            session.Cargo.Die = () => 6;
        }

        [UnityTest]
        public IEnumerator ASpeedBumpTakenFastShakesSomeTraysOff()
        {
            RemoveTraffic();
            Click("start-simulator");
            LoadTheDie();
            var bump = Object.FindAnyObjectByType<SpeedBumps>().Distances[0];
            var pose = _track.PoseAt(bump - 60f, _track.LaneOffset(true));
            pose.position += Vector3.up * 0.1f;
            _vehicle.Teleport(pose);
            var driver = new AutoDriver();
            _vehicle.SetInput(driver);
            var full = Text("cargo");
            for (var started = Time.time; Time.time - started < 9f;)
            {
                driver.Drive(_vehicle, _track, 50f, gentle: false);
                yield return new WaitForFixedUpdate();
            }
            Assert.That(Text("cargo"), Is.Not.EqualTo(full));
        }

        [UnityTest]
        public IEnumerator OnlyAHardCrashSpillsTheLoad()
        {
            RemoveTraffic();
            Click("start-simulator");
            LoadTheDie();
            var driver = new AutoDriver();
            _vehicle.SetInput(driver);
            yield return new WaitForSeconds(1f);
            var full = Text("cargo");
            var hardest = 0f;
            _vehicle.Crashed += kmh => hardest = Mathf.Max(hardest, kmh);

            yield return RunIntoAWall(driver, 18f);
            Assert.That(Text("cargo"), Is.EqualTo(full), "A tap on the bumper.");

            yield return RunIntoAWall(driver, 45f);
            Assert.That(Text("cargo"), Is.Not.EqualTo(full), $"Hardest hit {hardest:0} km/h.");
        }

        // Speeds up for real, so the tyres roll, then puts a wall in the way.
        private IEnumerator RunIntoAWall(AutoDriver driver, float kmh)
        {
            for (var started = Time.time; Time.time - started < 15f && _vehicle.SpeedKmh < kmh - 1f;)
            {
                driver.Drive(_vehicle, _track, kmh + 5f, gentle: false);
                yield return new WaitForFixedUpdate();
            }
            var body = _vehicle.Body;
            var wall = new GameObject("Wall", typeof(BoxCollider));
            wall.transform.SetPositionAndRotation(body.position + _vehicle.transform.forward * 6f + Vector3.up, _vehicle.transform.rotation);
            wall.GetComponent<BoxCollider>().size = new Vector3(6f, 3f, 0.5f);
            for (var started = Time.time; Time.time - started < 1.2f;)
            {
                driver.Drive(_vehicle, _track, kmh, gentle: false);
                yield return new WaitForFixedUpdate();
            }
            Object.Destroy(wall);
            for (var started = Time.time; Time.time - started < 2f;)
            {
                driver.Halt(_vehicle, _track);
                yield return new WaitForFixedUpdate();
            }
        }

        // Fast on good asphalt, slow on bad roads and over speed bumps.
        private float CarefulSpeed()
        {
            return Mathf.Min(Text("surface") == "Aspal mulus" ? 90f : 60f, BumpSpeed());
        }

        // Slows right down for each speed bump.
        private float BumpSpeed()
        {
            var speed = 999f;
            var here = _track.FinishDistance - AutoDriver.Remaining(_vehicle, _track);
            foreach (var bump in Object.FindAnyObjectByType<SpeedBumps>().Distances)
                if (bump - here > -4f) speed = Mathf.Min(speed, Mathf.Sqrt(16f + 2f * 1.5f * Mathf.Max(0f, bump - here - 3f)) * 3.6f);
            return speed;
        }

        private float RedLightSpeed(TrafficLights lights)
        {
            var front = _track.FinishDistance - AutoDriver.Remaining(_vehicle, _track) + 2.3f;
            return lights.TryGetStop(front, true, out var meters, out _) ? Mathf.Sqrt(2f * 1.8f * Mathf.Max(0f, meters - 2f)) * 3.6f : 999f;
        }

        private string Text(string name) => _hud.Q<Label>(name).text;

        private void Click(string button)
        {
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = _menu.Q<Button>(button);
            _menu.Q<Button>(button).SendEvent(submit);
        }

        private void ClickHud(string button)
        {
            using var submit = NavigationSubmitEvent.GetPooled();
            submit.target = _hud.Q<Button>(button);
            _hud.Q<Button>(button).SendEvent(submit);
        }

        private static void RemoveTraffic() => Object.FindAnyObjectByType<TrafficSystem>().gameObject.SetActive(false);

        private IEnumerator UntilResult(Action step)
        {
            Time.timeScale = 6f;
            var started = Time.time;
            var lastReport = string.Empty;
            while (_hud.Q("result").resolvedStyle.display == DisplayStyle.None && Time.time - started < MaxGameSeconds)
            {
                step?.Invoke();
                if (_hud.Q("ticket").resolvedStyle.display == DisplayStyle.Flex) ClickHud("ticket-continue");
                if (Text("surface") != lastReport)
                {
                    lastReport = Text("surface");
                    Debug.Log($"[drive] {Time.time - started:0}s {lastReport}: {Text("cargo")}, {Text("speed")} km/h, {Text("distance")}");
                }
                yield return new WaitForFixedUpdate();
            }

            yield return null;
            Debug.Log($"[drive] {Time.time - started:0}s {Text("result-title")} | {Text("result-detail")} | {Text("cargo")} | {Text("coins")} coins");
        }

        private sealed class AutoDriver : IDrivingInput
        {
            private RoadCursor _cursor;

            public float Steer { get; set; }
            public float Throttle { get; set; }
            public float Brake { get; set; }
            public bool TurboPressed => false;
            public bool HornHeld => false;

            /// <summary>Brakes to a stop, gently, staying in the lane.</summary>
            public void Halt(VehicleController vehicle, RoadTrack track)
            {
                Drive(vehicle, track, 0f, gentle: true);
                Throttle = 0f;
                Brake = 0.35f;
            }

            public static float Remaining(VehicleController vehicle, RoadTrack track)
            {
                // Coarse search over the whole road; only needs to be right within a meter.
                float best = 0f, nearest = float.MaxValue;
                for (var d = 0f; d < track.Length; d += 1f)
                {
                    var square = (track.PoseAt(d).position - vehicle.Body.position).sqrMagnitude;
                    if (square >= nearest) continue;
                    nearest = square;
                    best = d;
                }
                return track.FinishDistance - best;
            }

            public void Drive(VehicleController vehicle, RoadTrack track, float targetKmh, bool gentle)
            {
                _cursor ??= new RoadCursor(track);
                _cursor.Update(vehicle.Body.position);
                var target = track.PoseAt(_cursor.Distance + 6f + vehicle.SpeedKmh * 0.12f, track.LaneOffset(true)).position;
                var local = vehicle.transform.InverseTransformPoint(target);
                Steer = vehicle.SteerTowards(local);

                var remaining = track.FinishDistance - _cursor.Distance;
                targetKmh = Mathf.Min(targetKmh, track.SafeKmh(_cursor.Distance)); // Nobody takes a sharp bend flat out.
            var stoppingKmh = Mathf.Sqrt(2f * (gentle ? 1.6f : 6f) * Mathf.Max(0f, remaining)) * 3.6f;
                var error = Mathf.Min(targetKmh, stoppingKmh) - vehicle.SpeedKmh;
                if (remaining < 2f) error = -20f;
                Throttle = Mathf.Clamp01(error / (gentle ? 10f : 3f)) * (gentle ? 0.7f : 1f);
                Brake = error < -2f ? Mathf.Clamp(-error / 20f, 0.1f, gentle ? 0.35f : 1f) : 0f;
            }
        }
    }
}
