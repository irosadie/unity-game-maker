using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Example.Tests
{
    /// Plays whole lessons from start to finish through the same inputs a learner uses.
    public sealed class JourneyTests
    {
        readonly Dictionary<string, object> saved = new();
        InputSettings.BackgroundBehavior background;
#if UNITY_EDITOR
        InputSettings.EditorInputBehaviorInPlayMode editorMode;
#endif
        DriveSession session;
        VehicleRig car;
        DriverControls controls;

        [UnitySetUp]
        public IEnumerator Load()
        {
            foreach (string key in SessionFlowTests.SettingsKeys) saved[key] = PlayerPrefs.HasKey(key) ? PlayerPrefs.GetInt(key) : null;
            background = InputSystem.settings.backgroundBehavior;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
#if UNITY_EDITOR
            editorMode = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
#endif
            yield return SceneManager.LoadSceneAsync("Example");
            yield return null;
            session = Object.FindAnyObjectByType<DriveSession>();
            controls = Object.FindAnyObjectByType<DriverControls>();
            car = session.car;
            session.SelectedAssistance = Assistance.Learning;
        }

        [TearDown]
        public void Restore()
        {
            Time.timeScale = 1;
            foreach (var pair in saved)
                if (pair.Value is int value) PlayerPrefs.SetInt(pair.Key, value);
                else PlayerPrefs.DeleteKey(pair.Key);
            PlayerPrefs.Save();
            InputSystem.settings.backgroundBehavior = background;
#if UNITY_EDITOR
            InputSystem.settings.editorInputBehaviorInPlayMode = editorMode;
#endif
        }

        static IEnumerator Until(System.Func<bool> done, float limit, string what, System.Action tick = null)
        {
            float start = Time.realtimeSinceStartup;
            while (!done())
            {
                Assert.That(Time.realtimeSinceStartup - start, Is.LessThan(limit), what);
                tick?.Invoke();
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator ManualIntroductionLeadsIntoTheFirstDrive()
        {
            SessionFlowTests.Click("Manual");
            SessionFlowTests.Click("Intro");
            SessionFlowTests.Click("Start lesson   →");
            var keyboard = InputSystem.AddDevice<Keyboard>();
            keyboard.MakeCurrent();
            void Hold(params Key[] keys) => InputSystem.QueueStateEvent(keyboard, new KeyboardState(keys));
            IEnumerator Next(IntroTask task) => Until(() => session.CurrentActivity == Activity.Introduction && session.Intro.Task == task, 6, "Heading to " + task);
            IEnumerator Tap(params Key[] keys)
            {
                Hold(keys);
                yield return null;
                yield return null;
            }
            try
            {
                Hold(Key.A);
                yield return new WaitForSecondsRealtime(.6f);
                Hold(Key.D);
                yield return Next(IntroTask.Gas);
                Hold(Key.W);
                yield return Next(IntroTask.Brake);
                Hold(Key.S);
                yield return Next(IntroTask.Clutch);
                // A gear asked for too early is refused with an explanation.
                yield return Tap(Key.LeftShift, Key.Digit1);
                Assert.That(car.Selection, Is.EqualTo(Selector.Neutral));
                Hold(Key.LeftShift);
                yield return new WaitForSecondsRealtime(.4f);
                SessionFlowTests.Capture(session, "clutch");
                Hold();
                yield return Next(IntroTask.Gears);
                Hold(Key.LeftShift);
                yield return new WaitForSecondsRealtime(.4f);
                foreach (Key gear in new[] { Key.Digit1, Key.Digit2, Key.N })
                {
                    yield return Tap(Key.LeftShift, gear);
                    yield return Tap(Key.LeftShift);
                }
                Hold(Key.LeftShift, Key.R);
                yield return Next(IntroTask.Handbrake);
                yield return Tap();
                yield return Tap(Key.Space);
                yield return new WaitForSecondsRealtime(.4f);
                yield return Tap();
                yield return Tap(Key.Space);
                yield return Next(IntroTask.Mirrors);
                yield return Tap();
                for (int i = 0; i < 3; i++) session.CheckMirror(i);
                yield return Next(IntroTask.Signals);
                yield return Tap(Key.Q);
                yield return new WaitForSecondsRealtime(.4f);
                yield return Tap(Key.E);
                yield return Next(IntroTask.Panel);
                yield return Tap();
                session.CheckPanel();
                yield return Next(IntroTask.Prepare);
                Assert.That(session.Seatbelt, Is.False);
                yield return Tap(Key.B);
                yield return Tap(Key.I);
                yield return Until(() => session.CurrentActivity == Activity.Basics, 6, "Continue to the basics lesson");
                Assert.That(session.Seatbelt && car.EngineRunning, "Belt and engine stay ready after the introduction");

                Hold(Key.LeftShift);
                yield return new WaitForSecondsRealtime(.4f);
                yield return Tap(Key.LeftShift, Key.Digit1);
                Assert.That(car.Selection, Is.EqualTo(Selector.First));
                yield return Tap(Key.LeftShift, Key.W, Key.Space);
                Hold(Key.W, Key.LeftShift);
                yield return new WaitForSecondsRealtime(.35f);
                Hold(Key.W);
                yield return new WaitForSecondsRealtime(1.6f);
                Hold();
                float gate = session.course.basicsGate.position.z;
                yield return Until(() => car.transform.position.z > gate - 4 - car.ForwardSpeed * car.ForwardSpeed / 9, 25, "The manual car must drive to the line");
                Hold(Key.S, Key.LeftShift);
                yield return Until(() => session.IsComplete, 8, "Stopping on the line completes the lesson");
                Assert.That(session.Report[Fault.Stall], Is.Zero);
                for (int i = 0; i < 4; i++) yield return null;
                SessionFlowTests.Capture(session, "report");
                var trace = Object.FindAnyObjectByType<HudDrawing>();
Assert.That(trace.canvasRenderer.GetMesh().vertexCount, Is.GreaterThan(80), "The car's trail is drawn in the report");
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard);
            }
        }

        [UnityTest]
        public IEnumerator DemonstrationParksAndHandsOver()
        {
            SessionFlowTests.Click("Parking");
            session.ParkingIndex = 5;
            session.ParkingStyle = ParkingMode.Demonstration;
            SessionFlowTests.Click("Start lesson   →");
            yield return null;
            Assert.That(session.Demonstrating);
            Time.timeScale = 4;
            yield return Until(() => session.Pilot.LegIndex > 1, 25, "The demo starts moving");
            SessionFlowTests.Capture(session, "demo");
            yield return Until(() => !session.Demonstrating, 40, "The demo finished");
            yield return null;
            Assert.That(session.CurrentActivity, Is.EqualTo(Activity.Parking));
            Assert.That(session.ContactCount, Is.Zero);
            Assert.That(session.IsComplete, Is.False);
            Assert.That(Vector3.Distance(car.transform.position, session.Bay.start.position), Is.LessThan(.3f));
            session.driveCamera.SetView(CameraView.Overhead);
            for (int i = 0; i < 90; i++) yield return null;
            SessionFlowTests.Capture(session, "up");
        }

        [UnityTest]
        public IEnumerator StreetLifeFlowsWithoutCollisions()
        {
            SessionFlowTests.Click("Free drive");
            session.Density = 2;
            session.GuidedRoute = false;
            SessionFlowTests.Click("Start lesson   →");
            yield return null;
            // Clear of every lane, so only traffic and pedestrians are measured.
            car.ResetAt(TrainingCourse.At(session.course.intro), Transmission.Automatic, false);
            TrafficAgent[] agents = TrafficAgent.Active.ToArray();
            Assert.That(agents.Length, Is.EqualTo(12));
            CrosswalkWalker[] walkers = CrosswalkWalker.Active.ToArray();
            var colliders = agents.Select(agent => agent.GetComponent<Collider>()).Concat(walkers.Select(walker => walker.GetComponent<Collider>())).ToArray();
            var last = agents.Select(agent => agent.Position).ToArray();
            var waited = new float[agents.Length];
            var travelled = new float[agents.Length];
            var crossed = new bool[walkers.Length];
            float worst = 0;
            Time.timeScale = 8;
            for (float end = Time.time + 160; Time.time < end;)
            {
                yield return null;
                for (int i = 0; i < agents.Length; i++)
                {
                    travelled[i] += Vector3.Distance(last[i], agents[i].Position);
                    last[i] = agents[i].Position;
                    waited[i] = agents[i].Speed < .2f ? waited[i] + Time.deltaTime : 0;
                    worst = Mathf.Max(worst, waited[i]);
                }
                for (int i = 0; i < walkers.Length; i++) crossed[i] |= Vector3.Distance(walkers[i].transform.position, walkers[i].end) < 1;
                for (int a = 0; a < colliders.Length; a++)
                for (int b = a + 1; b < colliders.Length; b++)
                {
                    if ((colliders[a].transform.position - colliders[b].transform.position).sqrMagnitude > 36) continue;
                    bool overlap = Physics.ComputePenetration(colliders[a], colliders[a].transform.position, colliders[a].transform.rotation,
                        colliders[b], colliders[b].transform.position, colliders[b].transform.rotation, out _, out float depth) && depth > .05f;
                    Assert.That(overlap, Is.False, $"{colliders[a].name} {colliders[a].transform.position:F1} and {colliders[b].name} {colliders[b].transform.position:F1} after {Time.time:0} s");
                }
            }
            TestContext.WriteLine($"Shortest distance {travelled.Min():0} m, farthest {travelled.Max():0} m, longest wait {worst:0} s");
            Assert.That(worst, Is.LessThan(60), "Traffic is jammed");
            Assert.That(travelled.Min(), Is.GreaterThan(300));
            Assert.That(crossed, Is.All.True, "Every pedestrian reaches the other side");
        }

        [UnityTest]
        public IEnumerator GuidedRouteCanBeDrivenWithoutFaults()
        {
            SessionFlowTests.Click("Auto");
            SessionFlowTests.Click("Free drive");
            session.Density = 1;
            session.GuidedRoute = true;
            SessionFlowTests.Click("Start lesson   →");
            yield return null;
            Assert.That(session.RouteEnabled);
            controls.SetPedal(1, 1);
            yield return Until(() => car.Input.Brake > .5f, 2, "Brake pressed");
            controls.Select(Selector.Drive);
            controls.Press(DriveAction.Handbrake);
            Assert.That(car.Selection, Is.EqualTo(Selector.Drive));
            Time.timeScale = 5;
            int at = 0;
            float started = Time.time, shot = 0;
            string[] names = { "route-city", "route-village", "route-highway" };
            int taken = 0;
            yield return Until(() => session.IsComplete, 75, "The guided route must finish", () =>
            {
                Follow(ref at);
                shot += Time.deltaTime;
                int zone = session.course.Zone(car.transform.position);
                if (taken < 3 && zone == taken && shot > 7 && car.SpeedKph > 20)
                {
                    if (taken == 1) session.driveCamera.SetView(CameraView.Chase);
                    SessionFlowTests.Capture(session, names[taken++]);
                    session.driveCamera.SetView(CameraView.Cockpit);
                    shot = 0;
                }
                Assert.That(session.HasCrashed, Is.False, $"Crashed at {car.transform.position:F1}");
            });
            for (int i = 0; i < 4; i++) yield return null;
            SessionFlowTests.Capture(session, "report-route");
            DrivingReport report = session.Report;
            TestContext.WriteLine($"{report.Metres:0} m in {Time.time - started:0} s; " + string.Join(", ", System.Enum.GetValues(typeof(Fault)).Cast<Fault>().Select(f => $"{f} {report[f]}")));
            foreach (Fault fault in System.Enum.GetValues(typeof(Fault))) Assert.That(report[fault], Is.Zero, fault.ToString());
            Assert.That(report.Metres, Is.InRange(600, 900));
        }

        /// A careful driver: follows the guide line, signals, stops for red and keeps a gap.
        void Follow(ref int at)
        {
            IReadOnlyList<Vector3> path = session.Route.Path;
            Vector3 position = car.transform.position;
            while (at < path.Count - 1 && Flat(path[at + 1] - position).sqrMagnitude < Flat(path[at] - position).sqrMagnitude) at++;
            float speed = car.ForwardSpeed;
            Vector3 aim = car.transform.InverseTransformPoint(path[Mathf.Min(path.Count - 1, at + 3 + Mathf.RoundToInt(speed * .35f))]);
            float curvature = 2 * aim.x / Mathf.Max(4, aim.x * aim.x + aim.z * aim.z);
            float cap = Mathf.Lerp(car.spec.maxSteeringDegrees, 10, Mathf.InverseLerp(12, 96, car.SpeedKph));
            controls.SetWheel(Mathf.Atan(car.spec.wheelbase * curvature) * Mathf.Rad2Deg / cap, true);

            float goal = Mathf.Min(session.SpeedLimit - 6, 52) / 3.6f;
            for (int ahead = 0; ahead < 24 && at + ahead + 3 < path.Count; ahead++)
            {
                float bend = Vector3.Angle(path[at + ahead + 1] - path[at + ahead], path[at + ahead + 3] - path[at + ahead + 2]);
                if (bend > 6) goal = Mathf.Min(goal, Mathf.Sqrt(4.2f * 4.2f + 2 * 1.8f * ahead * 1.5f));
                // Slow down before a lower limit, not after it.
                goal = Mathf.Min(goal, Mathf.Sqrt(Mathf.Pow((TrainingCourse.SpeedLimit(session.course.Zone(path[at + ahead])) - 5) / 3.6f, 2) + 2 * 1.8f * ahead * 1.5f));
            }
            float stop = -position.z - session.course.junction.stopLine - VehicleRig.HalfLength;
            if (Mathf.Abs(position.x) < 5 && stop > -.2f && session.course.junction.ColorFor(true) != SignalColor.Green && (stop > speed * speed / 7 || speed < 1))
                goal = Mathf.Min(goal, Mathf.Sqrt(2 * 2 * Mathf.Max(0, stop - 1)));
            foreach (TrafficAgent other in TrafficAgent.Active)
            {
                Vector3 local = car.transform.InverseTransformPoint(other.Position);
                if (local.z > 0 && local.z < 40 && Mathf.Abs(local.x) < 1.9f)
                    goal = Mathf.Min(goal, Mathf.Sqrt(2 * 2.2f * Mathf.Max(0, local.z - other.front - VehicleRig.HalfLength - 3)) + Mathf.Max(0, Vector3.Dot(other.Forward, car.transform.forward)) * other.Speed * .8f);
            }
            // Wait at the mouth of a T-junction until the main road is free.
            foreach (Vector3 node in new[] { new Vector3(0, 0, 112), new Vector3(0, 0, -112) })
            {
                float before = Vector3.Dot(Flat(node - position), car.transform.forward) - 8.2f;
                if (Mathf.Abs(Vector3.Dot(node - position, car.transform.right)) > 6 || before < -.5f || before > 30) continue;
                if (TrafficAgent.Active.Any(other => Flat(other.Position - node).magnitude < 27 && Vector3.Dot(other.Forward, Flat(node - other.Position)) > -6 && Mathf.Abs(Vector3.Dot(other.Forward, car.transform.forward)) < .5f))
                    goal = Mathf.Min(goal, Mathf.Sqrt(2 * 2 * Mathf.Max(0, before)));
            }
            if (session.Route.Turn == RouteTurn.Right && session.Route.Distance < 34 && car.Signal == 0) controls.Press(DriveAction.RightSignal);
            float error = goal - speed;
            controls.SetPedal(2, Mathf.Clamp01(error * .35f));
            controls.SetPedal(1, goal < .1f ? .5f : Mathf.Clamp01(-error * .32f));
        }

        static Vector3 Flat(Vector3 v) => new(v.x, 0, v.z);
    }
}
