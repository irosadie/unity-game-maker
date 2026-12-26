using System;
using System.Collections.Generic;
using UnityEngine;

namespace Example
{
    public sealed class DriveSession : MonoBehaviour
    {
        public VehicleRig car;
        public TrainingCourse course;
        public DriveCamera driveCamera;
        public Material lineMaterial;
        DriverControls controls;
        DriveHud hud;
        Coach coach;
        EngineSound sound;
        LineRenderer guide;
        LineRenderer trajectory;
        readonly IntroTraining intro = new();
        readonly List<Vector3> trail = new(600);
        readonly List<Pose> rewind = new(120);
        readonly List<Vector3> journeyErrors = new(16);
        readonly RouteGuide route = new();
        readonly DrivingReport report = new();
        readonly Queue<(float time, float yaw)> headings = new();
        readonly float[] signalledAt = { -99, -99 };
        readonly List<Vector3> linePoints = new();
        ParkingPilot pilot;
        float trailStep = .12f, nextTrail, nextRewind, settle, parked, overspeed, rollback, revs, introStarted, demoTime, turnCooldown;
        float wrongSide, offRoad, contactCooldown, upsideDown;
        int lastDirection, maneuvers, mirrors, announced, spokenLeg;
        bool baseGate, beltCounted, routeEnabled, speedCounted, wrongCounted, offRoadCounted, continueFromIntro;
        Vector3 lastPosition;
        public Activity SelectedActivity { get; set; }
        public Activity CurrentActivity { get; private set; }
        public Transmission SelectedTransmission { get; set; }
        public Assistance SelectedAssistance { get; set; } = Assistance.Learning;
        public SteeringMode SelectedSteering { get; set; }
        public int ParkingIndex { get; set; }
        public int ZoneIndex { get; set; }
        public int Density { get; set; } = 1;
        public ParkingMode ParkingStyle { get; set; }
        public bool GuidedRoute { get; set; }
        public bool FourFingers { get; set; }
        public bool CoachMuted { get; set; }
        public float CoachVolume { get; set; } = 1;
        public float EngineVolume { get; set; } = 1;
        public float EffectsVolume { get; set; } = 1;
        public bool Seatbelt { get; private set; }
        public bool Lights => car.HeadlightsOn;
        public bool Wipers => car.WipersOn;
        public bool IsMenu { get; private set; }
        public bool IsPaused { get; private set; }
        public bool IsComplete { get; private set; }
        public bool HasCrashed { get; private set; }
        public bool Demonstrating => CurrentActivity == Activity.Parking && ParkingStyle == ParkingMode.Demonstration;
        public IntroTraining Intro => intro;
        public Coach Instructor => coach;
        public ParkingBay Bay => course.parking[ParkingIndex];
        public int CurrentZone => course.Zone(car.transform.position);
        public int SpeedLimit => TrainingCourse.SpeedLimit(CurrentZone);
        public int ContactCount => report[Fault.Contact];
        public int ViolationCount => report.Violations;
        public int StallCount => report[Fault.Stall];
        public int Maneuvers => maneuvers;
        public int MirrorCount => (mirrors & 1) + (mirrors >> 1 & 1) + (mirrors >> 2 & 1);
        public bool MirrorChecked(int index) => (mirrors >> index & 1) == 1;
        public DrivingReport Report => report;
        public IReadOnlyList<Vector3> Trail => trail;
        public IReadOnlyList<Vector3> ErrorPoints => journeyErrors;
        public bool RouteEnabled => routeEnabled;
        public RouteGuide Route => route;
        /// The current manoeuvre step while a parking bay is demonstrated or guided.
        public ParkingPilot Pilot => pilot;

        void Awake()
        {
            Application.targetFrameRate = 60;
            Time.fixedDeltaTime = Application.isMobilePlatform ? .02f : .01f;
            controls = gameObject.AddComponent<DriverControls>();
            controls.Vehicle = car;
            controls.ActionPressed += HandleAction;
            controls.GearPressed += Shift;
            controls.Info += text => coach.Say("tilt", text, CoachPriority.Tip, true);
            coach = gameObject.AddComponent<Coach>();
            coach.Initialize();
            sound = car.gameObject.AddComponent<EngineSound>();
            sound.Initialize(car);
            driveCamera.Initialize(car, controls);
            car.Stalled += OnStall;
            car.Impact += OnImpact;
            course.junction.RedLightCrossed += OnRed;
            guide = MakeLine("Lesson hint", .22f);
            trajectory = MakeLine("Wheel projection", .10f);
            foreach (LineRenderer line in new[] { guide, trajectory })
            {
                // Lay the ribbon flat on the road instead of facing the camera.
                line.alignment = LineAlignment.TransformZ;
                line.transform.rotation = Quaternion.Euler(90, 0, 0);
                line.numCornerVertices = 3;
            }
            LoadSettings();
            hud = gameObject.AddComponent<DriveHud>();
            hud.Build(this, controls);
            OpenMenu();
        }

        void OnDestroy()
        {
            Time.timeScale = 1;
            if (car)
            {
                car.Stalled -= OnStall;
                car.Impact -= OnImpact;
            }
            if (course && course.junction) course.junction.RedLightCrossed -= OnRed;
        }

        void OnApplicationPause(bool pause)
        {
            if (pause && hud && !IsMenu && !IsPaused && !IsComplete && !HasCrashed) Pause();
        }

        public void OpenMenu()
        {
            Time.timeScale = 1;
            IsMenu = true;
            IsPaused = IsComplete = HasCrashed = false;
            controls.Driving = false;
            controls.Clear();
            coach.ResetMessages();
            course.SetStreetActive(false);
            HideLines();
            car.ResetAt(TrainingCourse.At(course.intro), SelectedTransmission, false);
            driveCamera.Menu = true;
            hud.RefreshMenu();
        }

        public void Begin()
        {
            SaveSettings();
            CurrentActivity = SelectedActivity;
            ResetRun();
        }

        public void ResetRun()
        {
            Time.timeScale = 1;
            IsMenu = IsPaused = IsComplete = HasCrashed = false;
            controls.Driving = !Demonstrating;
            controls.Clear();
            controls.Mode = SelectedSteering == SteeringMode.Tilt && controls.HasTilt ? SteeringMode.Tilt : SteeringMode.Wheel;
            car.Assistance = SelectedAssistance;
            routeEnabled = CurrentActivity == Activity.FreeDrive && GuidedRoute;
            route.Reset();
            pilot = null;
            bool street = CurrentActivity == Activity.FreeDrive;
            course.SetStreetActive(false);
            course.SetStreetActive(street);
            if (street)
            {
                int count = Density == 0 ? 0 : Density == 1 ? 6 : course.traffic.Length;
                for (int i = count; i < course.traffic.Length; i++) course.traffic[i].gameObject.SetActive(false);
            }

            Transform spawn = CurrentActivity switch
            {
                Activity.Parking => Bay.start,
                Activity.Basics => course.basics,
                Activity.FreeDrive => course.freeStarts[routeEnabled ? 0 : ZoneIndex],
                _ => course.intro
            };
            bool prepared = CurrentActivity != Activity.Basics || continueFromIntro;
            car.ResetAt(TrainingCourse.At(spawn), Demonstrating ? Transmission.Automatic : SelectedTransmission, prepared);
            controls.CenterTilt();
            Seatbelt = CurrentActivity is Activity.FreeDrive or Activity.Parking || continueFromIntro;
            car.HeadlightsOn = car.WipersOn = false;
            intro.Reset();
            introStarted = Time.unscaledTime;
            coach.Muted = CoachMuted;
            coach.ResetMessages();
            driveCamera.Menu = false;
            driveCamera.SetView(Demonstrating ? CameraView.Overhead : CameraView.Cockpit);
            guide.positionCount = trajectory.positionCount = 0;
            settle = .65f;
            parked = overspeed = rollback = revs = demoTime = turnCooldown = wrongSide = offRoad = contactCooldown = upsideDown = 0;
            baseGate = beltCounted = speedCounted = wrongCounted = offRoadCounted = false;
            lastDirection = maneuvers = mirrors = announced = 0;
            spokenLeg = -1;
            signalledAt[0] = signalledAt[1] = -99;
            headings.Clear();
            report.Clear();
            lastPosition = car.transform.position;
            if (CurrentActivity == Activity.Parking && ParkingStyle != ParkingMode.Independent)
                pilot = new ParkingPilot(ParkingPlan.For(Bay, car.spec.wheelbase));
            trail.Clear();
            rewind.Clear();
            journeyErrors.Clear();
            nextTrail = nextRewind = 0;
            trailStep = .12f;
            hud.RefreshMenu();

            if (CurrentActivity == Activity.Introduction) ExplainIntro();
            if (CurrentActivity == Activity.Basics)
            {
                if (continueFromIntro) coach.Say("basics_ready", "Setup done. Drive straight to the yellow line, then stop smoothly.", CoachPriority.Tip, true);
                else coach.Say("basics", "Fasten your belt and start the engine. Drive straight to the line, then stop smoothly.", CoachPriority.Tip, true);
            }
            if (Demonstrating) coach.Say("demo", "Watch the demo first. See when the wheel is turned and straightened.", CoachPriority.Tip, true);
            else if (CurrentActivity == Activity.Parking) coach.Say("park_" + ParkingIndex, Bay.instruction, CoachPriority.Tip, true);
            if (street) coach.Say("drive", "Start in the left lane. Watch the markings, mirrors, and vehicles around you.", CoachPriority.Tip, true);
            continueFromIntro = false;
        }

        public void Pause()
        {
            IsPaused = true;
            Time.timeScale = 0;
            controls.Driving = false;
            controls.Clear();
            coach.Silence();
            hud.RefreshMenu();
        }

        public void Resume()
        {
            if (!IsPaused) return;
            IsPaused = false;
            Time.timeScale = 1;
            controls.Driving = !Demonstrating;
            hud.RefreshMenu();
        }

        public void ReplayTenSeconds()
        {
            if (rewind.Count == 0)
            {
                ResetRun();
                return;
            }

            int index = Mathf.Max(0, rewind.Count - 21);
            Pose pose = rewind[index];
            // Older points stay available in case the learner needs to go back again.
            rewind.RemoveRange(index, rewind.Count - index);
            PutBack(pose);
            coach.Say("replay", "The car is back at a standstill, in neutral, with the handbrake on.", CoachPriority.Tip, true);
        }

        /// Places the car on the nearest road when it is lost, stuck or upside down.
        public void ReturnToRoad()
        {
            PutBack(RoadMap.NearestLane(car.transform.position, car.transform.forward));
            coach.Say("rescue", "The car was returned to the nearest road. Release the handbrake when ready.", CoachPriority.Tip, true);
        }

        void PutBack(Pose pose)
        {
            car.ResetAt(pose, SelectedTransmission, true);
            HasCrashed = IsPaused = false;
            Time.timeScale = 1;
            controls.Clear();
            controls.Driving = true;
            settle = .55f;
            upsideDown = offRoad = wrongSide = 0;
            headings.Clear();
            lastPosition = pose.position;
            coach.ResetMessages();
            hud.RefreshMenu();
        }

        public void ChangeAssist(Assistance value)
        {
            SelectedAssistance = value;
            car.Assistance = value;
            SaveSettings();
        }

        public void ChangeSteering(SteeringMode value)
        {
            SelectedSteering = value;
            controls.Mode = controls.HasTilt ? value : SteeringMode.Wheel;
            controls.Clear();
            controls.CenterTilt();
            SaveSettings();
        }

        public void ProgressIntro(bool all)
        {
            if (all || intro.Task == IntroTask.Prepare)
            {
                CurrentActivity = SelectedActivity = Activity.Basics;
                // A learner who finished every step keeps the belt on and the engine running.
                continueFromIntro = !all && Seatbelt && car.EngineRunning;
                ResetRun();
                return;
            }

            intro.Advance(car.Transmission == Transmission.Manual);
            driveCamera.SetView(CameraView.Cockpit);
            if (intro.Task == IntroTask.Prepare)
            {
                car.ResetAt(TrainingCourse.At(course.intro), SelectedTransmission, false);
                controls.Clear();
                Seatbelt = false;
            }
            else if (intro.Task == IntroTask.Handbrake)
            {
                car.ResetAt(TrainingCourse.At(course.intro), SelectedTransmission, true);
                controls.Clear();
            }
            introStarted = Time.unscaledTime;
            ExplainIntro();
        }

        void ExplainIntro() => coach.Say("intro_" + intro.Task.ToString().ToLowerInvariant() +
            (intro.Task is IntroTask.Gears or IntroTask.Prepare && car.Transmission == Transmission.Automatic ? "_auto" : ""),
            intro.Instruction(car.Transmission == Transmission.Manual), CoachPriority.Tip, true);

        public void CheckMirror(int index)
        {
            driveCamera.ToggleMirror(index);
            mirrors |= 1 << index;
            if (CurrentActivity == Activity.Introduction) intro.Mirror(index);
        }

        public void CheckPanel()
        {
            if (CurrentActivity == Activity.Introduction) intro.Panel();
        }

        public void HandleAction(DriveAction action)
        {
            if (action == DriveAction.Pause)
            {
                if (IsPaused) Resume();
                else if (!IsMenu && !IsComplete && !HasCrashed) Pause();
                return;
            }
            if (IsMenu || IsPaused || IsComplete || HasCrashed) return;
            switch (action)
            {
                case DriveAction.Ignition:
                    if (car.ToggleIgnition()) sound.Click(EngineCue.Ignition);
                    else coach.Say("start_lock", "Select N or P, or press the clutch before starting a manual engine.", CoachPriority.Correction);
                    break;
                case DriveAction.Handbrake: car.ToggleHandbrake(); sound.Click(EngineCue.Shift); break;
                case DriveAction.Camera: driveCamera.Cycle(); break;
                case DriveAction.LeftSignal: car.ToggleSignal(-1); break;
                case DriveAction.RightSignal: car.ToggleSignal(1); break;
                case DriveAction.Restart: ResetRun(); break;
                case DriveAction.Horn: sound.Click(EngineCue.Horn); break;
                case DriveAction.Center: controls.CenterTilt(); break;
                case DriveAction.Belt: Seatbelt = !Seatbelt; sound.Click(EngineCue.Shift); break;
                case DriveAction.Lights: car.HeadlightsOn = !car.HeadlightsOn; sound.Click(EngineCue.Shift); break;
                case DriveAction.Wiper: car.WipersOn = !car.WipersOn; sound.Click(EngineCue.Shift); break;
            }
        }

        void Shift(Selector selector)
        {
            Selector previous = car.Selection;
            if (CurrentActivity == Activity.Introduction && intro.Task < IntroTask.Gears)
            {
                coach.Say("intro_wait", "The gear lever comes up shortly. Finish this step first.", CoachPriority.Correction);
                return;
            }
            ShiftResult result = car.Shift(selector);
            if (result == ShiftResult.Accepted)
            {
                if (previous == selector) return;
                sound.Click(EngineCue.Shift);
                return;
            }
            sound.Click(EngineCue.Miss);
            if (result == ShiftResult.PressClutch)
                coach.Say("shift_clutch", "The gear did not engage. Press the clutch deeper before moving the lever.", CoachPriority.Correction);
            else if (result == ShiftResult.PressBrake)
                coach.Say("shift_brake", "Hold the foot brake before moving the lever out of or into P.", CoachPriority.Correction);
            else if (result == ShiftResult.StopFirst)
                coach.Say("shift_stop", "Stop the car before selecting this position.", CoachPriority.Correction);
        }

        void OnStall(StallCause cause)
        {
            report.Add(Fault.Stall);
            string key = cause == StallCause.Braking ? "stall_brake" : cause == StallCause.HighGear ? "stall_gear" : "stall_clutch";
            string advice = cause == StallCause.Braking ? "The engine stalled while stopping. Press the clutch before the car stops." :
                cause == StallCause.HighGear ? "The gear is too high to pull away. Restart the engine, then select first gear." :
                "The clutch was released too quickly. Restart the engine and pause briefly at the bite point.";
            coach.Say(key, advice, CoachPriority.Correction);
            RememberError();
        }

        void OnRed()
        {
            report.Add(Fault.RedLight);
            RememberError();
            coach.Say("red", "The car crossed the line on red. Brake earlier and stop behind the line.", CoachPriority.Danger);
        }

        void OnImpact(float impact)
        {
            if (IsMenu || IsPaused || IsComplete || HasCrashed || Demonstrating || settle > 0) return;
            if (contactCooldown > 0 && impact < 3.1f) return;
            contactCooldown = 1.2f;
            report.Add(Fault.Contact);
            RememberError();
            sound.Click(EngineCue.Bump);
            coach.Say("bump", "Something was touched. Slow down and check your mirrors and the space around you.", CoachPriority.Danger);
            if (CurrentActivity != Activity.FreeDrive || impact < 3.1f) return;
            HasCrashed = true;
            controls.Driving = false;
            controls.Clear();
            Time.timeScale = 0;
            hud.RefreshMenu();
        }

        void Update()
        {
            sound.EngineLevel = EngineVolume;
            sound.EffectsLevel = EffectsVolume;
            coach.Volume = CoachVolume;
            if (IsMenu || IsPaused || HasCrashed || IsComplete) return;
            float dt = Time.deltaTime;
            settle = Mathf.MoveTowards(settle, 0, dt);
            contactCooldown = Mathf.MoveTowards(contactCooldown, 0, dt);
            car.SeatbeltWarning = !Seatbelt;
            if (CurrentActivity == Activity.Introduction)
            {
                if (Time.unscaledTime - introStarted > .36f && intro.Evaluate(car, Seatbelt, SelectedAssistance == Assistance.Relaxed))
                    ProgressIntro(false);
                return;
            }
            if (Demonstrating)
            {
                UpdateDemo(dt);
                return;
            }

            TrackTrail();
            report.Seconds += dt;
            report.Metres += Vector3.Distance(lastPosition, car.transform.position);
            lastPosition = car.transform.position;
            if (!Seatbelt && car.SpeedKph > 3)
            {
                coach.Say("belt", "Fasten your seat belt before continuing.", CoachPriority.Correction);
                if (!beltCounted) report.Add(Fault.Belt);
                beltCounted = true;
            }
            upsideDown = car.transform.up.y < .35f ? upsideDown + dt : 0;
            if (upsideDown > 1.5f || !RoadMap.InsideMap(car.transform.position))
            {
                if (CurrentActivity == Activity.FreeDrive) ReturnToRoad();
                else ResetRun();
                return;
            }

            if (CurrentActivity == Activity.Basics) UpdateBasics();
            if (CurrentActivity == Activity.Parking) UpdateParking(dt);
            if (CurrentActivity == Activity.FreeDrive) UpdateFreeDrive(dt);

            revs = car.Transmission == Transmission.Manual && car.EngineRpm > 3500 && car.Selection >= Selector.First &&
                   car.Selection < Selector.Fifth ? revs + dt : 0;
            if (revs > 3) coach.Say("revs", "The engine is revving high. Lift off the gas, press the clutch, then shift up.", CoachPriority.Tip);
            rollback = car.ForwardSpeed < -.30f && car.Selection != Selector.Reverse &&
                       car.transform.forward.y > .13f ? rollback + dt : 0;
            if (rollback > .7f) coach.Say("rollback", "The car is rolling back. Hold it with the handbrake, then find the bite point before releasing it.", CoachPriority.Correction);
            if (car.Input.Throttle > .3f && !car.EngineRunning)
                coach.Say("engine_off", "The engine is still off. Press the start button first.", CoachPriority.Correction);
            else if (car.Input.Throttle > .3f && car.Transmission == Transmission.Automatic && car.Selection is Selector.Neutral or Selector.Park)
                coach.Say("select_drive", "The lever is not in D yet. Hold the foot brake, then select D.", CoachPriority.Correction);
            if (car.Handbrake && car.Input.Throttle > .6f && car.Selection is not Selector.Neutral and not Selector.Park)
                coach.Say("brake_on", "The handbrake is still on. Release it when you are ready to go.", CoachPriority.Correction);
        }

        void UpdateBasics()
        {
            Vector3 gate = course.basicsGate.position;
            float longitudinal = Vector3.Dot(car.transform.position - gate, course.basicsGate.forward);
            if (!baseGate && Vector3.Distance(car.transform.position, gate) < 7 && car.SpeedKph > 1.2f)
            {
                baseGate = true;
                coach.Say("basics_stop", "Good. Stop near the yellow line.", CoachPriority.Tip);
            }
            if (baseGate && Mathf.Abs(longitudinal) < 6 && Vector3.Distance(car.transform.position, gate) < 8 &&
                car.SpeedKph < .75f && car.Input.Brake > .16f && Seatbelt) Complete();
        }

        void UpdateParking(float dt)
        {
            int direction = car.ForwardSpeed > .34f ? 1 : car.ForwardSpeed < -.34f ? -1 : 0;
            if (direction != 0 && direction != lastDirection)
            {
                if (lastDirection != 0) maneuvers++;
                lastDirection = direction;
            }

            bool contained = Bay.Aligned(car.transform.forward);
            for (int i = 0; i < 4 && contained; i++) contained = Bay.Contains(car.WheelPosition(i), .14f);
            contained &= Bay.Contains(car.transform.position + car.transform.forward * VehicleRig.HalfLength, 0) &&
                         Bay.Contains(car.transform.position - car.transform.forward * VehicleRig.HalfLength, 0);

            bool held = car.SpeedKph < .65f && (car.Handbrake || car.Selection == Selector.Park);
            parked = contained && held ? parked + dt : 0;
            if (parked >= 1.05f)
            {
                Complete();
                return;
            }

            if (pilot != null)
            {
                pilot.Observe(car);
                DrawGuide();
                SpeakStep();
            }
            if (driveCamera.View == CameraView.Overhead && ParkingStyle == ParkingMode.Guided) DrawProjection();
            else trajectory.positionCount = 0;
        }

        void DrawProjection()
        {
            const int count = 18;
            float angle = car.RoadWheelAngle * Mathf.Deg2Rad;
            float direction = car.Selection == Selector.Reverse ? -1 : 1;
            Vector3 position = car.transform.position + Vector3.up * .12f;
            trajectory.startColor = trajectory.endColor = new Color(.3f, 1, .74f);
            trajectory.positionCount = count;
            for (int i = 0; i < count; i++)
            {
                trajectory.SetPosition(i, position);
                Vector3 heading = Quaternion.AngleAxis(Mathf.Rad2Deg * Mathf.Tan(angle) * i * .23f * direction / car.spec.wheelbase,
                    car.transform.up) * car.transform.forward;
                position += heading * (.23f * direction);
            }
        }

        void DrawGuide()
        {
            linePoints.Clear();
            for (int leg = pilot.LegIndex; leg < pilot.Plan.Legs.Count; leg++) pilot.Plan.Trace(leg, linePoints);
            float height = Bay.start.position.y + .075f;
            guide.startColor = new Color(1, .78f, .24f, .95f);
            guide.endColor = new Color(1, .95f, .75f, .55f);
            guide.positionCount = linePoints.Count;
            for (int i = 0; i < linePoints.Count; i++)
            {
                Vector3 point = linePoints[i];
                // Follow the ramp of the sloped bay.
                if (Physics.Raycast(point + Vector3.up * 3, Vector3.down, out RaycastHit hit, 5, 1 << RoadLayer)) point.y = hit.point.y + .06f;
                else point.y = height;
                guide.SetPosition(i, point);
            }
        }

        const int RoadLayer = 9;

        void SpeakStep()
        {
            if (spokenLeg == pilot.LegIndex || spokenLeg < 0 && demoTime < 5.5f)
            {
                demoTime += Time.deltaTime;
                return;
            }
            spokenLeg = pilot.LegIndex;
            coach.Say(pilot.Voice, pilot.Hint + ".", CoachPriority.Tip, true);
        }

        void UpdateDemo(float dt)
        {
            DrawGuide();
            SpeakStep();
            parked = pilot.Finished && car.Handbrake ? parked + dt : 0;
            if (parked < 2.4f) return;
            BeginGuided();
        }

        public void BeginGuided()
        {
            ParkingStyle = ParkingMode.Guided;
            ResetRun();
            coach.Say("demo_done", "Now it is your turn. Follow the line on the ground.", CoachPriority.Tip, true);
        }

        void FixedUpdate()
        {
            if (Demonstrating && pilot != null && !IsMenu && !IsPaused && !IsComplete)
                car.Input = pilot.Drive(car, Time.fixedDeltaTime);
        }

        void UpdateFreeDrive(float dt)
        {
            overspeed = car.SpeedKph > SpeedLimit + 5 ? overspeed + dt : 0;
            if (Sustained(overspeed, 3, ref speedCounted, Fault.Speed))
                coach.Say("speed_" + SpeedLimit, $"The limit in this zone is {SpeedLimit} km/h. Ease off the gas and brake gradually.", CoachPriority.Correction);

            bool onLane = RoadMap.TryLane(car.transform.position, car.transform.forward, out float right);
            wrongSide = onLane && right > .55f && car.ForwardSpeed > 1.5f ? wrongSide + dt : 0;
            if (Sustained(wrongSide, 3.5f, ref wrongCounted, Fault.WrongSide))
                coach.Say("wrong_side", "The car is in the right lane. Return to the left of the center line.", CoachPriority.Correction);

            offRoad = car.OffRoad && car.SpeedKph > 4 ? offRoad + dt : 0;
            if (Sustained(offRoad, 1.2f, ref offRoadCounted, Fault.OffRoad))
                coach.Say("offroad", "A wheel left the road. Slow down, then ease back onto the asphalt.", CoachPriority.Correction);

            CheckSignals(dt);
            if (!routeEnabled) return;
            route.Update(car.transform.position);
            if (route.Finished)
            {
                Complete();
                return;
            }
            guide.startColor = new Color(1, .78f, .24f, .9f);
            guide.endColor = new Color(1, .78f, .24f, 0);
            route.Draw(guide);
            if (route.OffRoute)
            {
                coach.Say("offroute", "The car left the route. Return to the guide line.", CoachPriority.Tip);
                return;
            }
            // Announce each turn twice: early enough to signal, then again close by.
            int stage = route.StepNumber * 2 + (route.Distance < 34 ? 2 : route.Distance < 95 ? 1 : 0);
            if (stage <= announced || stage == route.StepNumber * 2) return;
            announced = stage;
            string key = route.Turn switch { RouteTurn.Left => "nav_left", RouteTurn.Right => "nav_right", RouteTurn.Finish => "nav_finish", _ => "nav_straight" };
            string text = route.Turn switch
            {
                RouteTurn.Left => "Get the left signal ready. Turn left ahead.", RouteTurn.Right => "Get the right signal ready. Turn right ahead.",
                RouteTurn.Finish => "The destination is close. Slow down.", _ => "At the next junction, go straight."
            };
            coach.Say(key, text, CoachPriority.Tip);
        }

        /// Counts a fault once per episode, after it has lasted long enough to be deliberate.
        bool Sustained(float seconds, float limit, ref bool counted, Fault fault)
        {
            if (seconds == 0) counted = false;
            if (seconds < limit || counted) return false;
            counted = true;
            report.Add(fault);
            RememberError();
            return true;
        }

        void CheckSignals(float dt)
        {
            float now = Time.time;
            if (car.Signal != 0) signalledAt[car.Signal < 0 ? 0 : 1] = now;
            turnCooldown = Mathf.Max(0, turnCooldown - dt);
            float yaw = car.transform.eulerAngles.y;
            headings.Enqueue((now, yaw));
            while (headings.Count > 0 && now - headings.Peek().time > 4.5f) headings.Dequeue();
            if (turnCooldown > 0 || car.ForwardSpeed < 1.5f || headings.Count == 0) return;
            float angle = Mathf.DeltaAngle(headings.Peek().yaw, yaw);
            if (Mathf.Abs(angle) < 52) return;
            turnCooldown = 7;
            headings.Clear();
            // The outer bends of the loop have no junction, so they need no signal.
            Vector3 p = car.transform.position;
            if (Mathf.Abs(p.x) > 105 && Mathf.Abs(p.z) > 90) return;
            if (now - signalledAt[angle < 0 ? 0 : 1] < 7) return;
            report.Add(Fault.Signal);
            RememberError();
            coach.Say("signal", "The car just turned without the right signal. Signal before you start to turn.", CoachPriority.Correction);
        }

        public void Complete()
        {
            IsComplete = true;
            controls.Driving = false;
            controls.Clear();
            HideLines();
            Time.timeScale = 0;
            coach.Silence();
            hud.RefreshMenu();
        }

        void TrackTrail()
        {
            if (Time.time >= nextTrail)
            {
                nextTrail = Time.time + trailStep;
                if (trail.Count == 600)
                {
                    // Keep the whole journey: thin out the older points instead of dropping them.
                    for (int i = trail.Count - 1; i > 0; i -= 2) trail.RemoveAt(i);
                    trailStep *= 2;
                }
                trail.Add(car.transform.position);
            }
            if (Time.time >= nextRewind)
            {
                nextRewind = Time.time + .5f;
                if (rewind.Count == 120) rewind.RemoveAt(0);
                rewind.Add(new Pose(car.transform.position, car.transform.rotation));
            }
        }

        void RememberError()
        {
            if (journeyErrors.Count == 16) journeyErrors.RemoveAt(0);
            journeyErrors.Add(car.transform.position);
        }

        LineRenderer MakeLine(string name, float width)
        {
            var line = new GameObject(name).AddComponent<LineRenderer>();
            line.transform.SetParent(transform);
            line.material = lineMaterial;
            line.widthMultiplier = width;
            line.positionCount = 0;
            line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            return line;
        }

        void HideLines() => guide.positionCount = trajectory.positionCount = 0;

        void LoadSettings()
        {
            SelectedTransmission = (Transmission)Mathf.Clamp(PlayerPrefs.GetInt("rk.transmission"), 0, 1);
            SelectedAssistance = (Assistance)Mathf.Clamp(PlayerPrefs.GetInt("rk.assist", 1), 0, 2);
            SelectedSteering = (SteeringMode)Mathf.Clamp(PlayerPrefs.GetInt("rk.steering"), 0, 1);
            FourFingers = PlayerPrefs.GetInt("rk.fourFingers") == 1;
            CoachMuted = PlayerPrefs.GetInt("rk.coachMute") == 1;
            CoachVolume = PlayerPrefs.GetFloat("rk.volume.coach", 1);
            EngineVolume = PlayerPrefs.GetFloat("rk.volume.engine", .8f);
            EffectsVolume = PlayerPrefs.GetFloat("rk.volume.effects", .8f);
        }

        public void SaveSettings()
        {
            PlayerPrefs.SetInt("rk.transmission", (int)SelectedTransmission);
            PlayerPrefs.SetInt("rk.assist", (int)SelectedAssistance);
            PlayerPrefs.SetInt("rk.steering", (int)SelectedSteering);
            PlayerPrefs.SetInt("rk.fourFingers", FourFingers ? 1 : 0);
            PlayerPrefs.SetInt("rk.coachMute", CoachMuted ? 1 : 0);
            PlayerPrefs.SetFloat("rk.volume.coach", CoachVolume);
            PlayerPrefs.SetFloat("rk.volume.engine", EngineVolume);
            PlayerPrefs.SetFloat("rk.volume.effects", EffectsVolume);
            PlayerPrefs.Save();
        }
    }
}
