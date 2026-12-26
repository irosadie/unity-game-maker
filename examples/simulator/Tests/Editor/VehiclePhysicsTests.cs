using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Example.Tests
{
    public sealed class VehiclePhysicsTests
    {
        const float Step = .01f;
        VehicleRig car;
        TrainingCourse course;
        SimulationMode simulationMode;

        [OneTimeSetUp]
        public void LoadCourse()
        {
            simulationMode = Physics.simulationMode;
            Physics.simulationMode = SimulationMode.Script;
            EditorSceneManager.OpenScene("Assets/Scenes/Example.unity");
            car = Object.FindAnyObjectByType<VehicleRig>();
            course = Object.FindAnyObjectByType<TrainingCourse>();
            course.SetStreetActive(false);
            car.Initialize();
            car.Assistance = Assistance.Realistic;
        }

        [OneTimeTearDown]
        public void RestorePhysics() => Physics.simulationMode = simulationMode;

        [Test]
        public void RapidClutchReleaseStallsFirstGear()
        {
            ManualLaunch(Selector.First, .20f);
            Assert.That(car.EngineRunning, Is.False, $"RPM {car.EngineRpm:0}, speed {car.SpeedKph:0.00}");
        }

        [Test]
        public void SlowClutchReleaseLetsManualCreep()
        {
            ManualLaunch(Selector.First, 3);
            Assert.That(car.EngineRunning, Is.True);
            Assert.That(car.SpeedKph, Is.InRange(5f, 7f));
        }

        [Test]
        public void ThirdGearCannotLaunchAtIdle()
        {
            ManualLaunch(Selector.Third, 1);
            Assert.That(car.EngineRunning, Is.False, $"RPM {car.EngineRpm:0}, speed {car.SpeedKph:0.00}");
        }

        [Test]
        public void BrakingToAStopInSecondStalls()
        {
            StartAt(course.physicsDry, Transmission.Manual);
            car.Input = new DriverInput(0, 0, 0, 1);
            Assert.That(car.Shift(Selector.Second), Is.EqualTo(ShiftResult.Accepted));
            car.Body.linearVelocity = car.transform.forward * (24 / 3.6f);
            Run(1.25f, (t) => new DriverInput(0, .29f, 0, Mathf.Clamp01(1 - t * 3)));
            Assert.That(car.EngineRunning, Is.True, "The engine must be running when braking begins.");
            Run(4, _ => new DriverInput(0, 0, 1, 0));
            Assert.That(car.SpeedKph, Is.LessThan(.2f));
            Assert.That(car.EngineRunning, Is.False);
        }

        [Test]
        public void NeutralRollsBackOnAHill()
        {
            StartAt(course.physicsHill, Transmission.Manual);
            Vector3 initial = car.transform.position;
            Run(2f, _ => default);
            Assert.That(car.ForwardSpeed, Is.LessThan(-1));
            Assert.That(car.transform.position.z, Is.LessThan(initial.z - .5f));
        }

        [Test]
        public void HillStartAtBitePointClimbs()
        {
            StartAt(course.physicsHill, Transmission.Manual, releaseHandbrake: false);
            car.Input = new DriverInput(0, 0, 0, 1);
            Assert.That(car.Shift(Selector.First), Is.EqualTo(ShiftResult.Accepted));
            float Throttle() => Mathf.Clamp01(.48f + (2000 - car.EngineRpm) / 1150);
            Run(1.25f, _ => new DriverInput(0, Throttle(), 0, 1));
            Run(.52f, t => new DriverInput(0, Throttle(), 0, Mathf.Lerp(1, .25f, t / .52f)));
            Vector3 start = car.transform.position;
            car.ToggleHandbrake();
            float rearward = 0;
            Run(3.2f, _ => new DriverInput(0, Throttle(), 0, .25f), () =>
                rearward = Mathf.Min(rearward, car.transform.position.z - start.z));
            TestContext.WriteLine($"Hill start {car.transform.position.z - start.z:0.00} m, minimum {rearward:0.00}, RPM {car.EngineRpm:0}");
            Assert.That(rearward, Is.GreaterThan(-.075f), "Distance the car rolled back");
            Assert.That(car.transform.position.z, Is.GreaterThan(start.z + .65f));
            Assert.That(car.EngineRunning, Is.True);
        }

        [Test]
        public void AutomaticCreepsWhenBrakeIsReleased()
        {
            StartAt(course.physicsDry, Transmission.Automatic);
            car.Input = new DriverInput(0, 0, 1, 0);
            Assert.That(car.Shift(Selector.Drive), Is.EqualTo(ShiftResult.Accepted));
            Run(12, _ => default);
            Assert.That(car.SpeedKph, Is.InRange(5f, 8f));
        }

        [Test]
        public void BrakingDistanceIsLongerOnDirt()
        {
            float dry = BrakeDistance(course.physicsDry);
            float dirt = BrakeDistance(course.physicsDirt);
            TestContext.WriteLine($"Braking 50–0 km/h: asphalt {dry:0.00} m, dirt {dirt:0.00} m");
            Assert.That(dry, Is.InRange(10f, 14f));
            Assert.That(dirt, Is.GreaterThanOrEqualTo(dry * 1.3f));
        }

        [Test]
        public void FullThrottleReaches100Kph()
        {
            StartAt(course.physicsDry, Transmission.Manual);
            car.Input = new DriverInput(0, 0, 0, 1);
            Assert.That(car.Shift(Selector.First), Is.EqualTo(ShiftResult.Accepted));
            float elapsed = 0, change = 0;
            bool shifted = false;
            for (; elapsed < 20 && car.ForwardSpeed * 3.6f < 100; elapsed += Step)
            {
                float gearedRpm = car.ForwardSpeed / (Mathf.PI * 2 * car.spec.wheelRadius) * 60 *
                                  car.spec.finalDrive * car.spec.Ratio(car.Selection);
                if (elapsed > 1.05f && change <= 0 && car.EngineRpm > 5950 && gearedRpm > 5710 && car.Selection < Selector.Fifth)
                {
                    TestContext.WriteLine($"Shift at {elapsed:0.00}s: {car.SpeedKph:0.0} km/j, gear {car.Selection}, {car.EngineRpm:0} RPM");
                    change = .31f;
                    shifted = false;
                }
                float clutch = elapsed < .72f ? Mathf.Clamp01(1 - Mathf.Max(0, elapsed - .11f) / .61f) : 0;
                if (change > 0)
                {
                    clutch = Mathf.Min(1, change * 9);
                    if (!shifted && change <= .22f)
                    {
                        car.Input = new DriverInput(0, 0, 0, 1);
                        Assert.That(car.Shift(car.Selection + 1), Is.EqualTo(ShiftResult.Accepted));
                        shifted = true;
                    }
                    change -= Step;
                }
                car.Input = new DriverInput(0, change > .16f ? 0 : 1, 0, clutch);
                Tick();
            }
            TestContext.WriteLine($"0–100: {elapsed:0.00} s, gear {car.Selection}, {car.SpeedKph:0.0} km/h");
            Assert.That(elapsed, Is.InRange(11f, 15f));
        }

        [Test]
        public void FifthGearRatioMatchesCruisingRpm()
        {
            float rpm = (100 / 3.6f) / (Mathf.PI * 2 * car.spec.wheelRadius) * 60 *
                        car.spec.finalDrive * car.spec.Ratio(Selector.Fifth);
            Assert.That(rpm, Is.InRange(2800f, 3100f));
        }

        [Test]
        public void HandbrakeHoldsOnAHillForOneMinute()
        {
            StartAt(course.physicsHill, Transmission.Manual, releaseHandbrake: false);
            Vector3 initial = car.transform.position;
            Run(60, _ => default);
            Assert.That(Vector3.Distance(initial, car.transform.position), Is.LessThan(.01f));
        }

        [Test]
        public void FixedStepsAreIndependentOfFrameChunking()
        {
            float reference = DriveAtFrequency(60);
            Assert.That(reference, Is.GreaterThan(2));
            Assert.That(DriveAtFrequency(30), Is.EqualTo(reference).Within(reference * .03f));
            Assert.That(DriveAtFrequency(120), Is.EqualTo(reference).Within(reference * .03f));
        }

        [Test]
        public void GearLocksRejectUnsafeShifts()
        {
            var powertrain = new Powertrain(car.spec);
            powertrain.Reset(Transmission.Manual, true);
            Assert.That(powertrain.Shift(Selector.First, default, 0, Assistance.Realistic), Is.EqualTo(ShiftResult.PressClutch));
            Assert.That(powertrain.Shift(Selector.Reverse, new DriverInput(0, 0, 0, 1), 3, Assistance.Realistic), Is.EqualTo(ShiftResult.StopFirst));
            powertrain.Reset(Transmission.Automatic, true);
            Assert.That(powertrain.Shift(Selector.Drive, default, 0, Assistance.Realistic), Is.EqualTo(ShiftResult.PressBrake));
            Assert.That(powertrain.Shift(Selector.Drive, new DriverInput(0, 0, 1, 0), 0, Assistance.Realistic), Is.EqualTo(ShiftResult.Accepted));
            Assert.That(powertrain.Shift(Selector.Park, new DriverInput(0, 0, 1, 0), 5, Assistance.Realistic), Is.EqualTo(ShiftResult.StopFirst));
            Assert.That(powertrain.Shift(Selector.Reverse, new DriverInput(0, 0, 1, 0), -2, Assistance.Realistic), Is.EqualTo(ShiftResult.StopFirst));
        }

        [Test]
        public void ParkingAlignmentAndRedLightDetectionUseCourseData()
        {
            foreach (ParkingBay bay in course.parking)
            {
                Assert.That(bay.Contains(bay.target.position, .1f));
                Assert.That(bay.Aligned((bay.reverse ? -1 : 1) * bay.target.forward));
                Assert.That(bay.Aligned(bay.target.right), Is.False);
            }
            TrafficJunction lights = course.junction;
            Assert.That(lights.CrossedRed(-10, -9, -2.6f, SignalColor.Red));
            Assert.That(lights.CrossedRed(-10, -9, -2.6f, SignalColor.Green), Is.False);
        }

        float DriveAtFrequency(int frameRate)
        {
            StartAt(course.physicsDry, Transmission.Automatic);
            car.Input = new DriverInput(0, 0, 1, 0);
            car.Shift(Selector.Drive);
            int steps = 0;
            for (int frame = 1; frame <= frameRate * 4; frame++)
            {
                int scheduled = 400 * frame / (frameRate * 4);
                while (steps < scheduled)
                {
                    car.Input = new DriverInput(.012f, .52f, 0, 0);
                    Tick();
                    steps++;
                }
            }
            return car.SpeedKph;
        }

        void ManualLaunch(Selector gear, float release)
        {
            StartAt(course.physicsDry, Transmission.Manual);
            car.Input = new DriverInput(0, 0, 0, 1);
            Assert.That(car.Shift(gear), Is.EqualTo(ShiftResult.Accepted));
            int i = 0;
            Run(release + 7, t =>
            {
                if (i++ % 50 == 0 && t < release + 2)
                    TestContext.WriteLine($"{t:0.0}s: {car.EngineRpm:0} rpm, {car.SpeedKph:0.00} km/h, running {car.EngineRunning}");
                return new DriverInput(0, 0, 0, Mathf.Clamp01(1 - t / release));
            });
        }

        float BrakeDistance(Transform point)
        {
            StartAt(point, Transmission.Manual);
            car.Body.linearVelocity = car.transform.forward * (50 / 3.6f);
            Vector3 before = car.transform.position;
            Run(4, _ => new DriverInput(0, 0, 1, 0));
            Assert.That(car.SpeedKph, Is.LessThan(.4f));
            return car.transform.position.z - before.z;
        }

        void StartAt(Transform marker, Transmission transmission, bool releaseHandbrake = true)
        {
            car.ResetAt(TrainingCourse.At(marker), transmission, true);
            Run(1.4f, _ => default);
            if (releaseHandbrake) car.ToggleHandbrake();
        }

        void Run(float seconds, System.Func<float, DriverInput> input, System.Action measure = null)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds / Step); i++)
            {
                car.Input = input(i * Step);
                Tick();
                measure?.Invoke();
            }
        }

        void Tick()
        {
            car.StepPhysics(Step);
            Physics.Simulate(Step);
        }
    }
}
