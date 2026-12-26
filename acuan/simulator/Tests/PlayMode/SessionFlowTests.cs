using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEngine.Rendering;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Acuan.Tests
{
    public sealed class SessionFlowTests
    {
        internal static readonly string[] SettingsKeys = { "rk.transmission", "rk.assist", "rk.steering", "rk.fourFingers", "rk.coachMute" };
        readonly Dictionary<string, int?> settingsBeforeTest = new();
        InputSettings.BackgroundBehavior backgroundMode;
#if UNITY_EDITOR
        InputSettings.EditorInputBehaviorInPlayMode editorMode;
#endif

        [SetUp]
        public void RouteSyntheticInputToGame()
        {
            foreach (string key in SettingsKeys)
                settingsBeforeTest[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) : null;
            backgroundMode = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            editorMode = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
        }

        [TearDown]
        public void RestoreInputRouting()
        {
            foreach (var pair in settingsBeforeTest)
            {
                if (pair.Value.HasValue) PlayerPrefs.SetInt(pair.Key, pair.Value.Value);
                else PlayerPrefs.DeleteKey(pair.Key);
            }
            settingsBeforeTest.Clear();
            PlayerPrefs.Save();
            InputSystem.settings.backgroundBehavior = backgroundMode;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = editorMode;
#endif
        }

        [UnityTest]
        public IEnumerator MenuToMaticDrivingThenParkingReport()
        {
            yield return SceneManager.LoadSceneAsync("Acuan");
            var session = Object.FindAnyObjectByType<DriveSession>();
            Assert.That(session.IsMenu, Is.True);
            yield return null;
            Capture(session, "menu");
            Click("Matic");
            Click("Jalan bebas");
            Click("Mulai latihan   →");
            yield return null;

            Assert.That(session.CurrentActivity, Is.EqualTo(Activity.FreeDrive));
            Assert.That(session.car.Transmission, Is.EqualTo(Transmission.Automatic));
            Assert.That(session.driveCamera.View, Is.EqualTo(CameraView.Cockpit));
            Assert.That(session.course.junction.gameObject.activeInHierarchy);
            for (int i = 0; i < 4; i++) yield return null;
            Capture(session, "dashboard");

            var keyboard = InputSystem.AddDevice<Keyboard>();
            keyboard.MakeCurrent();
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.S));
                yield return new WaitForSecondsRealtime(.42f);
                Assert.That(session.car.Input.Brake, Is.GreaterThan(.25f), $"Synthetic keyboard brake, key: {keyboard.sKey.isPressed}, current: {Keyboard.current == keyboard}");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.S, Key.Digit1, Key.Space));
                yield return null;
                yield return null;
                Assert.That(session.car.Selection, Is.EqualTo(Selector.Drive));
                Assert.That(session.car.Handbrake, Is.False);
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                yield return new WaitForSecondsRealtime(1.7f);
                Assert.That(session.car.ForwardSpeed, Is.GreaterThan(.26f));
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
            }

            Click("Kamera");
            Assert.That(session.driveCamera.View, Is.EqualTo(CameraView.Chase));
            Click("Kamera");
            Assert.That(session.driveCamera.View, Is.EqualTo(CameraView.Overhead));
            Click("Jeda");
            Assert.That(session.IsPaused);
            Click("Menu utama");
            Click("Parkir");
            Click("Mulai latihan   →");
            yield return null;

            Assert.That(session.CurrentActivity, Is.EqualTo(Activity.Parking));
            Assert.That(session.course.junction.gameObject.activeInHierarchy, Is.False);
            session.car.ResetAt(TrainingCourse.At(session.Bay.target), Transmission.Automatic, true);
            yield return new WaitForSecondsRealtime(2.2f);
            Assert.That(session.IsComplete, Is.True);
            Assert.That(session.ContactCount, Is.Zero);
            Click("Menu utama");
            Assert.That(Time.timeScale, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator ManualIntroReactsToSteeringAndCanSkipToBasics()
        {
            yield return SceneManager.LoadSceneAsync("Acuan");
            var session = Object.FindAnyObjectByType<DriveSession>();
            Click("Manual");
            Click("Pengenalan");
            Click("Mulai latihan   →");
            Assert.That(session.Intro.Task, Is.EqualTo(IntroTask.Steering));
            for (int i = 0; i < 4; i++) yield return null;
            Capture(session, "intro");
            var keyboard = InputSystem.AddDevice<Keyboard>();
            keyboard.MakeCurrent();
            try
            {
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.A));
                yield return new WaitForSecondsRealtime(.59f);
                Assert.That(session.car.Input.Steer, Is.LessThan(-.69f), $"Synthetic keyboard left, key: {keyboard.aKey.isPressed}, current: {Keyboard.current == keyboard}");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.D));
                yield return new WaitForSecondsRealtime(1.14f);
                Assert.That(session.Intro.Task, Is.EqualTo(IntroTask.Gas));
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
            }

            Click("Langsung latihan");
            Assert.That(session.CurrentActivity, Is.EqualTo(Activity.Basics));
            Assert.That(session.car.EngineRunning, Is.False);
        }

        [UnityTest]
        public IEnumerator TouchBrakeAndSelectorCanBeHeldTogether()
        {
            yield return SceneManager.LoadSceneAsync("Acuan");
            var session = Object.FindAnyObjectByType<DriveSession>();
            Click("Matic");
            Click("Jalan bebas");
            Click("Kontrol layar");
            Click("Mulai latihan   →");
            for (int i = 0; i < 4; i++) yield return null;

            Vector2 brake = GesturePoint("Rem layar", new Vector2(.50f, .51f));
            Vector2 drive = GesturePoint("P R N D L", new Vector2(.50f, .30f));
            var touchscreen = InputSystem.AddDevice<Touchscreen>();
            try
            {
                Touch(touchscreen, 1, brake, UnityEngine.InputSystem.TouchPhase.Began);
                yield return new WaitForSecondsRealtime(.21f);
                Assert.That(session.car.Input.Brake, Is.GreaterThan(.25f));
                Touch(touchscreen, 2, drive, UnityEngine.InputSystem.TouchPhase.Began);
                yield return null;
                Touch(touchscreen, 2, drive, UnityEngine.InputSystem.TouchPhase.Ended);
                yield return null;
                yield return null;
                Assert.That(session.car.Selection, Is.EqualTo(Selector.Drive));
                Assert.That(session.car.Input.Brake, Is.GreaterThan(.25f));
                Touch(touchscreen, 1, brake, UnityEngine.InputSystem.TouchPhase.Ended);
                yield return new WaitForSecondsRealtime(.15f);
                Assert.That(session.car.Input.Brake, Is.LessThan(.05f));
                Capture(session, "touch");
            }
            finally
            {
                InputSystem.RemoveDevice(touchscreen);
            }
        }

        static Vector2 GesturePoint(string gestureName, Vector2 uv)
        {
            HudGesture gesture = Object.FindObjectsByType<HudGesture>(FindObjectsSortMode.None)
                .FirstOrDefault(gesture => gesture.name == gestureName && gesture.isActiveAndEnabled);
            Assert.That(gesture, Is.Not.Null, gestureName);
            var rect = (RectTransform)gesture.transform;
            Vector2 local = rect.rect.min + Vector2.Scale(uv, rect.rect.size);
            return RectTransformUtility.WorldToScreenPoint(null, rect.TransformPoint(local));
        }

        static void Touch(Touchscreen device, int id, Vector2 position, UnityEngine.InputSystem.TouchPhase phase)
        {
            InputSystem.QueueStateEvent(device, new TouchState { touchId = id, position = position, phase = phase });
        }

        internal static void Capture(DriveSession session, string name)
        {
            if (!System.Array.Exists(System.Environment.GetCommandLineArgs(), arg => arg == "-rk-captures") ||
                SystemInfo.graphicsDeviceType == GraphicsDeviceType.Null) return;

            // The capture runs before this frame's LateUpdate, so bring the view up to date first.
            session.driveCamera.SendMessage("LateUpdate");
            session.car.SendMessage("LateUpdate");
            Object.FindAnyObjectByType<DriveHud>().SendMessage("LateUpdate");
            Camera camera = session.driveCamera.GetComponent<Camera>();
            Canvas canvas = Object.FindAnyObjectByType<Canvas>();
            RenderTexture current = RenderTexture.active;
            RenderTexture target = RenderTexture.GetTemporary(1600, 900, 24);
            var request = new RenderPipeline.StandardRequest { destination = target };
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = camera;
            canvas.planeDistance = .20f;
            camera.targetTexture = target;
            Canvas.ForceUpdateCanvases();
            if (RenderPipeline.SupportsRenderRequest(camera, request))
                RenderPipeline.SubmitRenderRequest(camera, request);
            else
                camera.Render();

            RenderTexture.active = target;
            var image = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);
            image.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
            image.Apply();
            Directory.CreateDirectory("Logs/Captures");
            File.WriteAllBytes("Logs/Captures/" + name + ".png", image.EncodeToPNG());
            Object.Destroy(image);
            camera.targetTexture = null;
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            RenderTexture.active = current;
            RenderTexture.ReleaseTemporary(target);
        }

        internal static void Click(string exactName)
        {
            Button match = Object.FindObjectsByType<Button>(FindObjectsSortMode.None)
                .FirstOrDefault(button => button.name == exactName && button.isActiveAndEnabled);
            Assert.That(match, Is.Not.Null, exactName);
            match.onClick.Invoke();
        }
    }
}
