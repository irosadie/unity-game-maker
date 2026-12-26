using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using static Example.HudKit;

namespace Example
{
    public sealed class DriveHud : MonoBehaviour
    {
        static readonly Selector[] HPattern = { Selector.First, Selector.Third, Selector.Fifth, Selector.Neutral, Selector.Second, Selector.Fourth, Selector.Reverse };
        static readonly Selector[] AutoPattern = { Selector.Park, Selector.Reverse, Selector.Neutral, Selector.Drive, Selector.Low };
        static readonly ParkingMode[] ParkingOrder = { ParkingMode.Demonstration, ParkingMode.Guided, ParkingMode.Independent };
        static readonly string[] AssistanceNotes =
        {
            "Relaxed: the clutch is assisted, good for getting to know the road first.",
            "Learning: you press the clutch yourself, the bite point is marked on the pedal.",
            "Real: no assistance, the engine can stall like in a real car."
        };

        sealed class Pedal
        {
            public RectTransform Box, Pad, Fill;
            public Image Skin;
            public Text Name;
        }

        DriveSession session;
        DriverControls controls;
        RectTransform safe, drive, menu, modal, coach, wheel, wheelArt, gear, banner, intro, keys, gauge, gaugeNeedle, manualGate, autoGate, manualKnob, autoKnob;
        Image manualMark, autoMark;
        readonly RectTransform[] mirrors = new RectTransform[3];
        readonly Image[] mirrorTicks = new Image[3];
        readonly Pedal[] pedals = new Pedal[3];
        IconKey left, right, handbrake, ignition, belt, lamps, wipers, center;
        RectTransform skipDemo, panelArea, clutchPlate, introBar;
        Text speed, zone, bannerText, bannerDistance, coachText, introStep, introTitle, introText, gearHint, gaugeGear, gaugeSpeed;
        Image bannerIcon, limit, coachStripe, ring;
        HudDrawing clutchDiscs;
        RectTransform clutchMark;
        Rect safeArea;
        int safeWidth, safeHeight;
        bool showTouch, clutchDragUnlocked;
        Selector? hovering;
        float gearHintUntil, startedAt;

        public void Build(DriveSession owner, DriverControls driver)
        {
            session = owner;
            controls = driver;
            showTouch = Application.isMobilePlatform;
            Load();

            var canvasObject = new GameObject("Driver panel", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasObject.transform.SetParent(transform, false);
            canvasObject.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.matchWidthOrHeight = .53f;
            safe = Slot(canvasObject.transform, "Safe area", 0, 0, 1, 1);

            if (!EventSystem.current)
            {
                var eventObject = new GameObject("UI input", typeof(EventSystem));
                eventObject.transform.SetParent(transform, false);
                eventObject.AddComponent<InputSystemUIInputModule>().AssignDefaultActions();
            }

            drive = Slot(safe, "Driving HUD", 0, 0, 1, 1);
            BuildDrive();
            menu = Slot(safe, "Lesson menu", 0, 0, 1, 1);
            modal = Slot(safe, "Session panel", 0, 0, 1, 1);
        }

        public void RefreshMenu()
        {
            bool blocked = session.IsPaused || session.IsComplete || session.HasCrashed;
            drive.gameObject.SetActive(!session.IsMenu && !blocked);
            menu.gameObject.SetActive(session.IsMenu);
            modal.gameObject.SetActive(blocked);
            if (!session.IsMenu && !blocked) startedAt = Time.unscaledTime;
            if (session.IsMenu) BuildMenu();
            if (blocked) BuildModal();
        }

        // ---------------------------------------------------------------- menu

        void BuildMenu()
        {
            Clear(menu);
            Flat(menu, -.03f, -.03f, .74f, 1.06f, new Color(.055f, .063f, .071f, .96f), true);
            Transform sheet = Slot(menu, "Lesson choices", .035f, 0, .47f, 1);
            Label(sheet, "Example", 62, Paper, 0, .042f, .8f, .098f, true);
            Label(sheet, "Learn to drive, slowly and properly", 25, Muted, .003f, .132f, .8f, .042f);
            Image sound = Plate(sheet, .905f, .058f, .095f, .080f, Slate, "Coach voice");
            Press(sound.gameObject, sound, () =>
            {
                session.CoachMuted = session.Instructor.Muted = !session.CoachMuted;
                BuildMenu();
            }, true);
            Art(sound.transform, session.CoachMuted ? "Icons/mute" : "Icons/sound", .18f, .16f, .64f, .68f).color = session.CoachMuted ? Bad : Paper;

            string[] names = { "Intro", "Basics", "Parking", "Free drive" };
            for (int i = 0; i < names.Length; i++)
            {
                int index = i;
                bool chosen = (int)session.SelectedActivity == i;
                Image card = Plate(sheet, i * .2525f, .200f, .2425f, .212f, chosen ? Accent : Raised, names[i]);
                var mask = Plate(card.transform, .024f, .022f, .952f, .956f, Slate, "Photo").gameObject.AddComponent<Mask>();
                mask.showMaskGraphic = true;
                Image photo = Art(mask.transform, "Hud/Photo" + i, 0, 0, 1, 1, false);
                photo.enabled = photo.sprite;
                photo.color = chosen ? Color.white : new Color(.62f, .64f, .66f);
                Flat(mask.transform, 0, .70f, 1, .30f, new Color(.05f, .06f, .07f, .82f));
                Label(mask.transform, names[i], 24, chosen ? Accent : Paper, .04f, .71f, .92f, .27f, true, TextAnchor.MiddleCenter);
                Press(card.gameObject, card, () => { session.SelectedActivity = (Activity)index; BuildMenu(); }, true);
            }

            switch (session.SelectedActivity)
            {
                case Activity.Parking:
                    Cycling(sheet, $"{session.Bay.title}   {session.ParkingIndex + 1}/{session.course.parking.Length}", 0, .437f, 1, .072f, step =>
                    {
                        session.ParkingIndex = (session.ParkingIndex + step + session.course.parking.Length) % session.course.parking.Length;
                        BuildMenu();
                    });
                    Choices(sheet, new[] { "Demo", "Guided", "Solo" }, Array.IndexOf(ParkingOrder, session.ParkingStyle),
                        i => { session.ParkingStyle = ParkingOrder[i]; BuildMenu(); }, 0, .522f, 1, .068f);
                    break;
                case Activity.FreeDrive:
                    Choices(sheet, new[] { "City", "Village", "Main road", "Dirt road", "Guided route" }, session.GuidedRoute ? 4 : session.ZoneIndex, i =>
                    {
                        session.GuidedRoute = i == 4;
                        if (i < 4) session.ZoneIndex = i;
                        BuildMenu();
                    }, 0, .437f, 1, .072f, 21);
                    Label(sheet, "Traffic", 22, Muted, .003f, .522f, .2f, .068f);
                    Choices(sheet, new[] { "Quiet", "Normal", "Busy" }, session.Density, i => { session.Density = i; BuildMenu(); }, .20f, .522f, .80f, .068f);
                    break;
                default:
                    Label(sheet, session.SelectedActivity == Activity.Introduction
                        ? "Get to know the wheel, pedals, gear lever, and mirrors one by one with the coach. About 5 minutes."
                        : "Start the car from cold, drive straight between the cones, then stop right on the yellow line.",
                        25, Paper, .003f, .437f, .97f, .145f, false, TextAnchor.UpperLeft);
                    break;
            }

            Label(sheet, "Car", 22, Muted, .003f, .607f, .30f, .042f);
            Choices(sheet, new[] { "Manual", "Auto" }, (int)session.SelectedTransmission,
                i => { session.SelectedTransmission = (Transmission)i; BuildMenu(); }, 0, .651f, .385f, .068f);
            if (session.SelectedTransmission == Transmission.Manual)
            {
                Label(sheet, "Clutch assist", 22, Muted, .418f, .607f, .50f, .042f);
                Choices(sheet, new[] { "Relaxed", "Learner", "Realistic" }, (int)session.SelectedAssistance,
                    i => { session.SelectedAssistance = (Assistance)i; BuildMenu(); }, .415f, .651f, .585f, .068f);
            }
            Label(sheet, session.SelectedTransmission == Transmission.Manual
                ? AssistanceNotes[(int)session.SelectedAssistance]
                : "Automatic: no clutch pedal, just gas, brake, and the P R N D L lever.", 20, Muted, .003f, .724f, .99f, .038f);

            if (Application.isMobilePlatform || showTouch)
            {
                if (controls.HasTilt)
                    Choices(sheet, new[] { "On-screen wheel", "Tilt phone" }, (int)session.SelectedSteering,
                        i => { session.SelectedSteering = (SteeringMode)i; BuildMenu(); }, 0, .776f, .62f, .064f, 21);
                else
                    Label(sheet, "On-screen wheel. This device has no tilt sensor.", 20, Muted, .003f, .776f, .60f, .064f);
                Text grip = TextButton(sheet, "4-finger grip", .64f, .776f, .36f, .064f, () => { session.FourFingers = !session.FourFingers; BuildMenu(); }, session.FourFingers, 21);
                grip.text = session.FourFingers ? "4 fingers on" : "4-finger grip";
            }
            else
            {
                Label(sheet, "Keyboard, mouse, or gamepad", 20, Muted, .003f, .776f, .60f, .064f);
                TextButton(sheet, "Screen controls", .64f, .776f, .36f, .064f, () => { showTouch = true; BuildMenu(); }, false, 21);
            }

            Text begin = TextButton(sheet, "Start lesson   →", 0, .857f, 1, .092f, session.Begin, true, 32);
            if (EventSystem.current && Gamepad.current != null) EventSystem.current.SetSelectedGameObject(begin.transform.parent.gameObject);
            Label(menu, "A companion to driving school, not a replacement for practice on the road.", 18, new Color(1, 1, 1, .72f), .60f, .945f, .385f, .036f, false, TextAnchor.MiddleRight, true);
        }

        // ---------------------------------------------------------------- driving

        void BuildDrive()
        {
            RectTransform look = Slot(drive, "Look area", 0, .12f, 1, .88f);
            HudGesture lookGesture = Gesture(look);
            Vector2 lookOrigin = default;
            lookGesture.Down = e => lookOrigin = lookGesture.Point(e);
            lookGesture.Drag = e => controls.SetLook((lookGesture.Point(e) - lookOrigin) / 110);
            lookGesture.Up = _ => controls.SetLook(Vector2.zero);
            lookGesture.Canceled = () => controls.SetLook(Vector2.zero);

            panelArea = Slot(drive, "Instrument panel", .375f, .60f, .25f, .175f);
            Gesture(panelArea).Up = _ => session.CheckPanel();

            new IconKey(drive, "Pause", "pause", .012f, .020f, .061f, .108f, () => controls.Press(DriveAction.Pause));
            new IconKey(drive, "Camera", "camera", .012f, .137f, .061f, .108f, () => controls.Press(DriveAction.Camera));

            for (int i = 0; i < 3; i++)
            {
                int index = i;
                RectTransform shell = Plate(drive, 0, 0, .1f, .1f, new Color(.03f, .032f, .036f, 1), "Mirror " + i).rectTransform;
                mirrors[i] = shell;
                RectTransform frame = Slot(shell, "Frame", 0, 0, 1, 1);
                frame.offsetMin = Vector2.one * 5;
                frame.offsetMax = -Vector2.one * 5;
                var raw = frame.gameObject.AddComponent<RawImage>();
                raw.texture = session.driveCamera.MirrorTexture(i);
                raw.uvRect = new Rect(1, 0, -1, 1);
                raw.raycastTarget = false;
                mirrorTicks[i] = Art(shell, "Icons/check", i == 1 ? .90f : .80f, .06f, i == 1 ? .08f : .16f, .26f);
                mirrorTicks[i].color = Good;
                Gesture(shell).Up = _ => session.CheckMirror(index);
            }

            limit = Art(drive, "Hud/Limit50", .938f, .020f, .050f, .089f);
            Plate(drive, .926f, .114f, .074f, .108f, Ink, "Speed");
            speed = Label(drive, "0", 40, Paper, .928f, .108f, .070f, .056f, true, TextAnchor.MiddleCenter, true);
            Label(drive, "km/h", 17, Paper, .928f, .158f, .070f, .026f, true, TextAnchor.MiddleCenter, true);
            zone = Label(drive, "", 17, Muted, .926f, .186f, .074f, .030f, true, TextAnchor.MiddleCenter, true);

            banner = Plate(drive, .33f, .140f, .34f, .080f, Ink, "Hint").rectTransform;
            Image tile = Plate(banner, .012f, .09f, .115f, .82f, Accent);
            bannerIcon = Art(tile.transform, "Icons/straight", .12f, .12f, .76f, .76f);
            bannerIcon.color = new Color(.09f, .09f, .09f);
            bannerText = Label(banner, "", 25, Paper, .150f, .08f, .665f, .84f, true);
            bannerDistance = Label(banner, "", 25, Accent, .815f, .08f, .165f, .84f, true, TextAnchor.MiddleRight);

            coach = Plate(drive, .30f, .232f, .40f, .096f, Ink, "Instructor").rectTransform;
            coachStripe = Plate(coach, 0, .12f, .008f, .76f, Accent);
            Portrait(coach, .022f, .08f, .108f, .84f);
            coachText = Label(coach, "", 22, Paper, .150f, .06f, .83f, .88f);

            BuildIntro();
            BuildWheel();
            BuildPedal(0, "Clutch", "Hud/PedalClutch", .215f, .690f, .094f, .290f);
            BuildPedal(1, "Brake", "Hud/PedalBrake", .722f, .690f, .102f, .290f);
            BuildPedal(2, "Gas", "Hud/PedalGas", .842f, .630f, .094f, .350f);
            BuildGear();
            BuildGauge();

            const float w = .061f, h = .108f, y = .872f;
            left = new IconKey(drive, "Left signal", "signal-left", .020f, .505f, w, h, () => controls.Press(DriveAction.LeftSignal));
            right = new IconKey(drive, "Right signal", "signal-right", .088f, .505f, w, h, () => controls.Press(DriveAction.RightSignal));
            center = new IconKey(drive, "Center", "center", .020f, .872f, w, h, () => controls.Press(DriveAction.Center));
            float x = .318f;
            IconKey Next(string name, string icon, DriveAction action)
            {
                var key = new IconKey(drive, name, icon, x, y, w, h, () => controls.Press(action));
                x += .066f;
                return key;
            }
            handbrake = Next("Handbrake", "handbrake", DriveAction.Handbrake);
            ignition = Next("Engine", "starter", DriveAction.Ignition);
            belt = Next("Seatbelt", "seatbelt", DriveAction.Belt);
            lamps = Next("Lamp", "lamp", DriveAction.Lights);
            wipers = Next("Wiper", "wiper", DriveAction.Wiper);
            Next("Horn", "horn", DriveAction.Horn);

            skipDemo = TextButton(drive, "Skip demo", .42f, .775f, .16f, .075f, () => session.BeginGuided(), false, 22, false).transform.parent as RectTransform;
            keys = Plate(drive, .012f, .795f, .295f, .180f, Ink, "Keyboard keys").rectTransform;
            Label(keys, "", 20, Paper, .045f, .05f, .92f, .90f).name = "Fill";
            ring = Ring(drive);
        }

        static void Portrait(Transform parent, float x, float y, float w, float h)
        {
            var mask = Plate(parent, x, y, w, h, Raised, "Instructor photo").gameObject.AddComponent<Mask>();
            mask.showMaskGraphic = true;
            Art(mask.transform, "Hud/Instructor", -.02f, .02f, 1.04f, 1.04f);
        }

        void BuildIntro()
        {
            intro = Plate(drive, .285f, .140f, .43f, .262f, Ink, "Introduction card").rectTransform;
            Portrait(intro, .020f, .055f, .130f, .42f);
            introStep = Label(intro, "", 19, Accent, .175f, .045f, .60f, .115f, true);
            introTitle = Label(intro, "", 33, Paper, .175f, .150f, .80f, .175f, true);
            introText = Label(intro, "", 23, Paper, .175f, .325f, .80f, .345f, false, TextAnchor.UpperLeft);
            Transform track = Plate(intro, .025f, .715f, .95f, .022f, Raised).transform;
            introBar = Plate(track, 0, 0, .1f, 1, Accent).rectTransform;
            TextButton(intro, "Skip step", .025f, .775f, .30f, .180f, () => session.ProgressIntro(false), false, 20, false);
            TextButton(intro, "Go to practice", .665f, .775f, .31f, .180f, () => session.ProgressIntro(true), false, 20, false);
            clutchPlate = Plate(drive, .168f, .492f, .15f, .135f, Ink, "Clutch open").rectTransform;
            clutchDiscs = Slot(clutchPlate, "Plate", .06f, .06f, .88f, .64f).gameObject.AddComponent<HudDrawing>();
            clutchDiscs.kind = DrawingKind.Discs;
            clutchDiscs.color = Accent;
            clutchDiscs.raycastTarget = false;
            Label(clutchPlate, "Engine   |   Wheels", 17, Muted, 0, .72f, 1, .24f, true, TextAnchor.MiddleCenter);
        }

        void BuildWheel()
        {
            wheel = Slot(drive, "On-screen wheel", .008f, .628f, .200f, .3555f);
            Image art = Art(wheel, "Hud/SteeringWheel", 0, 0, 1, 1);
            wheelArt = art.rectTransform;
            HudGesture steer = Gesture(wheel);
            float lastAngle = 0;
            steer.Down = e =>
            {
                Vector2 p = steer.Point(e);
                lastAngle = Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg;
                controls.SetWheel(controls.TouchWheel, true);
            };
            steer.Drag = e =>
            {
                Vector2 p = steer.Point(e);
                if (p.sqrMagnitude < 400) return;
                float angle = Mathf.Atan2(p.x, p.y) * Mathf.Rad2Deg;
                controls.SetWheel(controls.TouchWheel + Mathf.DeltaAngle(lastAngle, angle) / 200, true);
                lastAngle = angle;
            };
            steer.Up = _ => controls.SetWheel(controls.TouchWheel, false);
            steer.Canceled = () => controls.SetWheel(0, false);
        }

        void BuildPedal(int index, string title, string picture, float x, float y, float w, float h)
        {
            const float light = .30f;
            RectTransform box = Slot(drive, title + " screen", x, y, w, h);
            var pedal = new Pedal { Box = box };
            pedals[index] = pedal;
            pedal.Skin = Art(box, picture, .13f, index == 2 ? .02f : .20f, .87f, index == 2 ? .84f : .64f);
            pedal.Pad = pedal.Skin.rectTransform;
            Image track = Plate(box, 0, .06f, .075f, .78f, new Color(.05f, .06f, .07f, .82f));
            pedal.Fill = Plate(track.transform, 0, 1, 1, 0, index == 1 ? Bad : Accent).rectTransform;
            if (index == 0) clutchMark = Flat(track.transform, -.35f, .55f, 1.7f, .16f, Good).rectTransform;
            pedal.Name = Label(box, title, 20, Paper, .08f, .87f, .92f, .12f, true, TextAnchor.MiddleCenter, true);
            pedal.Name.gameObject.AddComponent<Outline>().effectColor = new Color(0, 0, 0, .75f);

            HudGesture gesture = Gesture(box);
            Vector2 origin = default;
            float value = 0;
            gesture.Down = e =>
            {
                origin = gesture.Normalized(e);
                clutchDragUnlocked = index == 0 && controls.ClutchLocked;
                if (clutchDragUnlocked)
                {
                    controls.UnlockClutch();
                    value = 0;
                    return;
                }
                // The clutch starts fully down; gas and brake start light and follow the finger up.
                value = index == 0 ? 1 : light;
                controls.SetPedal(index, value);
            };
            gesture.Drag = e =>
            {
                if (index == 0 && clutchDragUnlocked) return;
                Vector2 movement = gesture.Normalized(e) - origin;
                value = Mathf.Clamp01(index == 0 ? 1 - Mathf.Abs(movement.y) * 1.7f : light + movement.y * 1.7f);
                if (index == 0 && Mathf.Abs(movement.x) > .55f)
                {
                    if (!controls.ClutchLocked) controls.LockClutch(value);
                }
                else if (index != 0 || !controls.ClutchLocked)
                    controls.SetPedal(index, value);
            };
            gesture.Up = _ =>
            {
                if (index != 0 || !controls.ClutchLocked) controls.SetPedal(index, 0);
            };
            gesture.Canceled = () => controls.SetPedal(index, 0);
        }

        void BuildGear()
        {
            gear = Slot(drive, "Gear lever", .855f, .340f, .132f, .285f);
            gearHint = Label(gear, "", 18, Paper, -.4f, 0, 1.4f, .13f, true, TextAnchor.MiddleRight, true);
            manualGate = Slot(gear, "H pattern", 0, .15f, 1, .85f);
            Gate(manualGate, "Hud/GateManual", "Hud/KnobManual", 1, .34f, out manualKnob);
            autoGate = Slot(gear, "P R N D L", .38f, .15f, .62f, .85f);
            Gate(autoGate, "Hud/GateAuto", "Hud/KnobAuto", .55f, .46f, out autoKnob);
            Image Mark(RectTransform gate) => Plate(gate.GetChild(0), 0, 0, .1f, .1f, new Color(Accent.r, Accent.g, Accent.b, .38f), "Current gear");
            manualMark = Mark(manualGate);
            autoMark = Mark(autoGate);
            InstallGearGesture(manualGate, true);
            InstallGearGesture(autoGate, false);
        }

        static void Gate(RectTransform area, string picture, string knobPicture, float aspect, float size, out RectTransform knob)
        {
            RectTransform plate = Slot(area, "Plate", 0, 0, 1, 1);
            var fit = plate.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fit.aspectRatio = aspect;
            Art(plate, picture, 0, 0, 1, 1);
            knob = Art(plate, knobPicture, 0, 0, size, size * aspect).rectTransform;
        }

        static Vector2 GateSpot(Selector gear, bool manual)
        {
            if (!manual) return new Vector2(.70f, .14f + .18f * Array.IndexOf(AutoPattern, gear));
            int i = Array.IndexOf(HPattern, gear);
            if (i == 3 || i < 0) return new Vector2(.5f, .5f);
            return new Vector2(.18f + (i < 3 ? i : i - 4) * .32f, i < 3 ? .27f : .73f);
        }

        void InstallGearGesture(RectTransform layout, bool manual)
        {
            HudGesture gesture = Gesture(layout);
            float entered = 0;
            Selector hovered = Selector.Neutral;
            void Pick(PointerEventData e)
            {
                Vector2 p = gesture.Normalized(e);
                Selector value;
                if (manual)
                {
                    int column = Mathf.Clamp(Mathf.RoundToInt((p.x - .18f) / .32f), 0, 2);
                    value = p.y > .62f ? HPattern[column] : p.y < .38f ? HPattern[column + 4] : Selector.Neutral;
                }
                else value = AutoPattern[Mathf.Clamp(Mathf.RoundToInt((1 - p.y - .14f) / .18f), 0, 4)];
                if (value != hovered) entered = Time.unscaledTime;
                hovered = value;
                hovering = value;
            }
            gesture.Down = e => { entered = Time.unscaledTime; Pick(e); };
            gesture.Drag = Pick;
            gesture.Up = e =>
            {
                Pick(e);
                hovering = null;
                if (manual && hovered == Selector.Reverse && Time.unscaledTime - entered < .29f) ShowGearHint("Hold briefly for R");
                else controls.Select(hovered);
            };
            gesture.Canceled = () => hovering = null;
        }

        void ShowGearHint(string text)
        {
            gearHint.text = text;
            gearHintUntil = Time.unscaledTime + 1.8f;
        }

        void BuildGauge()
        {
            gauge = Slot(drive, "Speedometer", .016f, .262f, .126f, .224f);
            Art(gauge, "Hud/SpeedDial", 0, 0, 1, 1);
            gaugeGear = Label(gauge, "N", 28, Accent, .35f, .80f, .30f, .15f, true, TextAnchor.MiddleCenter);
            gaugeSpeed = Label(gauge, "0", 16, Paper, .35f, .22f, .30f, .14f, true, TextAnchor.MiddleCenter);
            gaugeNeedle = Art(gauge, "Hud/Needle", 0, 0, 1, 1).rectTransform;
        }

        void LateUpdate()
        {
            if (safe == null) return;
            UpdateSafeArea();
            if (session.IsMenu || session.IsPaused || session.IsComplete || session.HasCrashed) return;

            VehicleRig car = session.car;
            bool manual = car.Transmission == Transmission.Manual;
            bool isIntro = session.CurrentActivity == Activity.Introduction;
            bool cockpit = session.driveCamera.View == CameraView.Cockpit;
            bool demo = session.Demonstrating;
            bool hands = showTouch && !demo;

            ShowSpeed(car, cockpit);
            ShowMirrors(cockpit, isIntro);
            ShowBanner(isIntro);

            handbrake.Set(car.Handbrake, Bad);
            ignition.Set(!car.EngineRunning, Bad);
            belt.Set(!session.Seatbelt, Bad);
            lamps.Set(session.Lights, Good);
            wipers.Set(session.Wipers, Good);
            bool flash = Mathf.Repeat(Time.time * 1.55f, 1) < .54f;
            left.Set(car.Signal < 0 && flash, Good);
            right.Set(car.Signal > 0 && flash, Good);
            foreach (IconKey key in new[] { handbrake, ignition, belt, lamps, wipers, left, right }) key.Rect.gameObject.SetActive(!demo);

            intro.gameObject.SetActive(isIntro);
            clutchPlate.gameObject.SetActive(isIntro && session.Intro.Task == IntroTask.Clutch);
            if (isIntro)
            {
                int total = manual ? 10 : 9;
                introStep.text = $"Step {session.Intro.Number(manual)} of {total}";
                introTitle.text = session.Intro.Title(manual);
                introText.text = session.Intro.Instruction(manual) + (showTouch ? "" : "\n" + KeyHint(session.Intro.Task, manual));
                introBar.anchorMax = new Vector2(Mathf.Clamp01((float)session.Intro.Number(manual) / total), 1);
                clutchDiscs.separation = car.Input.Clutch;
                clutchDiscs.SetVerticesDirty();
            }

            string message = session.Instructor.VisibleText;
            bool speaking = message.Length > 0 && (!isIntro || session.Instructor.Priority != CoachPriority.Tip);
            coach.gameObject.SetActive(speaking);
            if (speaking)
            {
                coachStripe.color = session.Instructor.Priority switch { CoachPriority.Danger => Bad, CoachPriority.Correction => Accent, _ => Good };
                coachText.text = message;
                bool wide = cockpit && session.driveCamera.EnlargedMirror == 1;
                Position(coach, .30f, isIntro ? .42f : wide ? .33f : banner.gameObject.activeSelf ? .232f : .140f, .40f, .096f);
            }

            bool tilt = controls.Mode == SteeringMode.Tilt;
            wheel.gameObject.SetActive(hands && !tilt);
            wheelArt.localRotation = Quaternion.Euler(0, 0, -car.Input.Steer * 200);
            center.Rect.gameObject.SetActive(hands && tilt);
            ShowGear(car, manual, demo);
            ShowPedals(car, manual, hands, isIntro, tilt);
            skipDemo.gameObject.SetActive(demo);
            keys.gameObject.SetActive(!showTouch && !demo && !isIntro && Time.unscaledTime - startedAt < 16);
            if (keys.gameObject.activeSelf)
                keys.GetChild(0).GetComponent<Text>().text = manual
                    ? "W S  gas, brake      A D  steer\nShift  clutch         1–5, N  gears (hold R)\nI  engine  B  belt    Space  handbrake\nQ E  signals  C  camera     Esc  pause"
                    : "W S  gas, brake      A D  steer\nP R N  lever       1  drive (D)\nI  engine  B  belt    Space  handbrake\nQ E  signals  C  camera     Esc  pause";
            ShowRing(isIntro, manual);
        }

        void ShowSpeed(VehicleRig car, bool cockpit)
        {
            int value = Mathf.RoundToInt(car.SpeedKph);
            speed.text = value.ToString();
            bool street = session.CurrentActivity == Activity.FreeDrive;
            limit.gameObject.SetActive(street);
            zone.text = street ? TrainingCourse.ZoneNames[session.CurrentZone] : "";
            if (street) limit.sprite = Picture("Hud/Limit" + session.SpeedLimit);
            speed.color = street && value > session.SpeedLimit + 5 ? Bad : Paper;
            gauge.gameObject.SetActive(session.driveCamera.View == CameraView.Chase && !session.Demonstrating);
            if (cockpit) return;
            gaugeNeedle.localRotation = Quaternion.Euler(0, 0, 135 - 270 * Mathf.Clamp01(car.SpeedKph / 180));
            gaugeGear.text = GearName(car.Selection);
            gaugeSpeed.text = $"{Mathf.RoundToInt(car.EngineRpm / 50) * 50} rpm";
        }

        void ShowMirrors(bool cockpit, bool isIntro)
        {
            int zoom = session.driveCamera.EnlargedMirror;
            for (int i = 0; i < 3; i++)
            {
                mirrors[i].gameObject.SetActive(cockpit && !session.Demonstrating);
                float big = zoom == i ? 1.75f : 1;
                if (i == 1) Position(mirrors[i], .5f - .095f * big, .018f, .19f * big, .104f * big);
                else Position(mirrors[i], i == 0 ? .085f : .918f - .110f * big, .020f, .110f * big, .126f * big);
                mirrorTicks[i].enabled = session.MirrorChecked(i) && (isIntro || session.CurrentActivity == Activity.Parking);
            }
        }

        void ShowBanner(bool isIntro)
        {
            string text = null, icon = "straight", distance = "";
            bool backwards = false;
            if (session.RouteEnabled)
            {
                RouteGuide route = session.Route;
                text = route.Text;
                icon = route.OffRoute ? "u-turn" : route.Turn switch { RouteTurn.Left => "turn-left", RouteTurn.Right => "turn-right", RouteTurn.Finish => "check", _ => "straight" };
                if (!route.OffRoute) distance = route.Distance > 95 ? $"{Mathf.Round(route.Distance / 50) * 50:0} m" : $"{Mathf.Ceil(route.Distance / 10) * 10:0} m";
            }
            else if (session.Pilot != null)
            {
                ParkingPilot pilot = session.Pilot;
                text = pilot.Hint;
                if (pilot.Finished) icon = "parking";
                else
                {
                    ParkingPlan.Leg leg = pilot.Plan.Legs[pilot.LegIndex];
                    icon = leg.Curvature > 0 ? "turn-right" : leg.Curvature < 0 ? "turn-left" : "straight";
                    backwards = leg.Curvature == 0 && leg.Direction < 0;
                    distance = $"{pilot.Remaining:0.0} m";
                }
            }
            else if (session.CurrentActivity == Activity.Parking)
            {
                text = session.Bay.title;
                icon = "parking";
            }
            bool covered = session.driveCamera.View == CameraView.Cockpit && session.driveCamera.EnlargedMirror == 1;
            banner.gameObject.SetActive(text != null && !isIntro);
            if (text == null) return;
            Position(banner, .33f, covered ? .220f : .140f, .34f, .080f);
            bannerText.text = text;
            bannerDistance.text = distance;
            bannerIcon.sprite = Picture("Icons/" + icon);
            bannerIcon.rectTransform.localRotation = Quaternion.Euler(0, 0, backwards ? 180 : 0);
        }

        void ShowGear(VehicleRig car, bool manual, bool demo)
        {
            gear.gameObject.SetActive(!demo);
            manualGate.gameObject.SetActive(manual);
            autoGate.gameObject.SetActive(!manual);
            RectTransform knob = manual ? manualKnob : autoKnob;
            Vector2 spot = GateSpot(hovering ?? car.Selection, manual);
            float size = manual ? .34f : .46f, height = manual ? .34f : .46f * .55f;
            Vector2 min = new(spot.x - size / 2, 1 - spot.y - height / 2);
            Vector2 eased = Vector2.Lerp(knob.anchorMin, min, 1 - Mathf.Exp(-Time.unscaledDeltaTime * 22));
            knob.anchorMin = eased;
            knob.anchorMax = eased + new Vector2(size, height);
            if (Time.unscaledTime > gearHintUntil) gearHint.text = hovering == Selector.Reverse && manual ? "Hold briefly for R" : "";
            // Light up the engraved letter of the gear that is really engaged, not the one under the finger.
            Vector2 engaged = GateSpot(car.Selection, manual);
            Image mark = manual ? manualMark : autoMark;
            mark.enabled = !manual || car.Selection != Selector.Neutral;
            Vector2 letter = manual ? new Vector2(engaged.x, engaged.y < .5f ? .125f : .88f) : new Vector2(.29f, engaged.y);
            Vector2 half = manual ? new Vector2(.085f, .075f) : new Vector2(.15f, .075f);
            mark.rectTransform.anchorMin = new Vector2(letter.x - half.x, 1 - letter.y - half.y);
            mark.rectTransform.anchorMax = new Vector2(letter.x + half.x, 1 - letter.y + half.y);
        }

        void ShowPedals(VehicleRig car, bool manual, bool hands, bool isIntro, bool tilt)
        {
            for (int i = 0; i < 3; i++)
            {
                Pedal pedal = pedals[i];
                bool needed = i > 0 || manual && (car.Assistance != Assistance.Relaxed || isIntro && session.Intro.Task == IntroTask.Clutch);
                pedal.Box.gameObject.SetActive(hands && needed);
                float value = i == 0 ? car.Input.Clutch : i == 1 ? car.Input.Brake : car.Input.Throttle;
                pedal.Fill.anchorMin = Vector2.zero;
                pedal.Fill.anchorMax = new Vector2(1, value);
                pedal.Pad.localScale = new Vector3(1 - .05f * value, 1 - .10f * value, 1);
                pedal.Skin.color = Color.Lerp(Color.white, new Color(.66f, .66f, .66f), value);
            }
            pedals[0].Name.text = controls.ClutchLocked ? "Locked" : "Clutch";
            // Tilt steering frees the left thumb, so the clutch moves to the edge.
            bool top = session.FourFingers && !tilt;
            Position(pedals[0].Box, top ? .012f : tilt ? .020f : .215f, top ? .255f : tilt ? .560f : .690f, .094f, top ? .240f : .290f);
            Position(left.Rect, top ? .125f : .020f, tilt ? .430f : .505f, .061f, .108f);
            Position(right.Rect, top ? .193f : .088f, tilt ? .430f : .505f, .061f, .108f);
            clutchMark.gameObject.SetActive(car.Assistance == Assistance.Learning || isIntro);
        }

        void ShowRing(bool isIntro, bool manual)
        {
            RectTransform target = !isIntro ? null : session.Intro.Task switch
            {
                IntroTask.Steering => wheel, IntroTask.Gas => pedals[2].Box, IntroTask.Brake => pedals[1].Box, IntroTask.Clutch => pedals[0].Box,
                IntroTask.Gears => manual ? manualGate : autoGate, IntroTask.Handbrake => handbrake.Rect,
                IntroTask.Mirrors => mirrors[session.MirrorChecked(0) ? session.MirrorChecked(1) ? 2 : 1 : 0],
                IntroTask.Signals => session.car.Signal < 0 ? right.Rect : left.Rect, IntroTask.Panel => panelArea,
                IntroTask.Prepare => !session.Seatbelt ? belt.Rect : !session.car.Handbrake ? handbrake.Rect : session.car.EngineRunning ? null : ignition.Rect,
                _ => null
            };
            ring.gameObject.SetActive(target && target.gameObject.activeInHierarchy);
            if (!ring.gameObject.activeSelf) return;
            float pulse = .5f + .5f * Mathf.Sin(Time.unscaledTime * 5);
            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector2 low = drive.InverseTransformPoint(corners[0]), high = drive.InverseTransformPoint(corners[2]);
            RectTransform rect = ring.rectTransform;
            rect.anchorMin = rect.anchorMax = Vector2.one * .5f;
            rect.anchoredPosition = (low + high) / 2 - drive.rect.center;
            rect.sizeDelta = high - low + Vector2.one * (10 + 8 * pulse);
            ring.color = new Color(Accent.r, Accent.g, Accent.b, .55f + .45f * pulse);
        }

        static string KeyHint(IntroTask task, bool manual) => task switch
        {
            IntroTask.Steering => "A and D keys",
            IntroTask.Gas => "Hold the W key",
            IntroTask.Brake => "Hold the S key",
            IntroTask.Clutch => "Hold left Shift, then release",
            IntroTask.Gears => manual ? "Hold Shift, then press 1, 2, N, and hold R" : "Hold S, then press 1 (D) and R",
            IntroTask.Handbrake => "Space bar",
            IntroTask.Mirrors => "Click all three mirrors on the screen",
            IntroTask.Signals => "Q and E keys. Lights L, horn H, wipers V",
            IntroTask.Panel => "Click the panel behind the wheel",
            _ => manual ? "B belt, Space handbrake, N, then I" : "B belt, Space handbrake, hold S then P, then I"
        };

        // ---------------------------------------------------------------- pause and report

        void BuildModal()
        {
            Clear(modal);
            Image shade = Flat(modal, -.05f, -.05f, 1.1f, 1.1f, new Color(.03f, .035f, .04f, .66f));
            shade.raycastTarget = true;
            if (session.IsComplete) BuildReport();
            else if (session.HasCrashed) BuildCrash();
            else BuildPause();
        }

        void BuildCrash()
        {
            Transform panel = Plate(modal, .29f, .20f, .42f, .60f, Ink).transform;
            Label(panel, "The car crashed", 46, Paper, .07f, .06f, .86f, .16f, true);
            Label(panel, "Relax, this is the place to learn. Go back to about 10 seconds before the crash, or start over.", 25, Muted, .07f, .22f, .86f, .22f, false, TextAnchor.UpperLeft);
            TextButton(panel, "Back 10 seconds", .07f, .48f, .86f, .15f, session.ReplayTenSeconds, true, 28);
            TextButton(panel, "Restart lesson", .07f, .66f, .42f, .13f, session.ResetRun);
            TextButton(panel, "See report", .51f, .66f, .42f, .13f, session.Complete);
            TextButton(panel, "Main menu", .07f, .82f, .86f, .12f, session.OpenMenu, false, 22);
        }

        void BuildPause()
        {
            Transform panel = Plate(modal, .17f, .09f, .66f, .82f, Ink).transform;
            Label(panel, "Paused", 46, Paper, .04f, .035f, .5f, .11f, true);
            bool clutch = session.SelectedTransmission == Transmission.Manual;
            Label(panel, clutch ? "Clutch assist" : "Car", 21, Muted, .04f, .155f, .4f, .05f);
            if (clutch)
                Choices(panel, new[] { "Relaxed", "Learner", "Realistic" }, (int)session.SelectedAssistance,
                    i => { session.ChangeAssist((Assistance)i); BuildModal(); }, .04f, .207f, .54f, .085f);
            else
                Label(panel, "Automatic, no clutch", 24, Paper, .04f, .207f, .54f, .085f);
            Label(panel, "Controls", 21, Muted, .04f, .308f, .4f, .05f);
            if (controls.HasTilt)
                Choices(panel, new[] { "On-screen wheel", "Tilt phone" }, (int)session.SelectedSteering,
                    i => { session.ChangeSteering((SteeringMode)i); BuildModal(); }, .04f, .36f, .54f, .085f);
            else
                Choices(panel, new[] { "Keyboard, gamepad", "Screen pedals" }, showTouch ? 1 : 0, i => { showTouch = i == 1; BuildModal(); }, .04f, .36f, .54f, .085f);

            Level(panel, "Instructor", "Icons/sound", session.CoachVolume, v => session.CoachVolume = v, .04f, .475f, .54f, .075f);
            Level(panel, "Engine", "Icons/engine", session.EngineVolume, v => session.EngineVolume = v, .04f, .565f, .54f, .075f);
            Level(panel, "Effects", "Icons/horn", session.EffectsVolume, v => session.EffectsVolume = v, .04f, .655f, .54f, .075f);
            Cycling(panel, $"Field of view {session.driveCamera.CockpitFov:0}°", .04f, .765f, .54f, .080f,
                i => { session.driveCamera.CockpitFov = Mathf.Clamp(session.driveCamera.CockpitFov + 5 * i, 50, 85); BuildModal(); }, 22);
            Choices(panel, new[] { "Shake off", "Shake on" }, session.driveCamera.CameraShake ? 1 : 0,
                i => { session.driveCamera.CameraShake = i == 1; BuildModal(); }, .04f, .862f, .54f, .080f, 21);

            void Action(string title, float y, Action click, bool primary = false, float h = .098f) =>
                TextButton(panel, title, .63f, y, .33f, h, click, primary, primary ? 28 : 24);
            Action("Continue driving", .155f, session.Resume, true, .135f);
            Action("Restart lesson", .315f, session.ResetRun);
            if (session.CurrentActivity == Activity.FreeDrive) Action("Back to the road", .428f, session.ReturnToRoad);
            else if (session.CurrentActivity == Activity.Parking) Action("Watch demo", .428f, () => { session.ParkingStyle = ParkingMode.Demonstration; session.ResetRun(); });
            else Action("Skip to Basics", .428f, () => { session.Resume(); session.ProgressIntro(true); });
            Action(session.SelectedTransmission == Transmission.Manual ? "Switch to automatic" : "Switch to manual", .541f, () =>
            {
                session.SelectedTransmission = session.SelectedTransmission == Transmission.Manual ? Transmission.Automatic : Transmission.Manual;
                session.Begin();
            });
            if (session.CurrentActivity != Activity.Introduction) Action("Finish, see report", .654f, session.Complete);
            Action("Main menu", .844f, () => { session.SaveSettings(); session.OpenMenu(); });
        }

        void BuildReport()
        {
            DrivingReport report = session.Report;
            bool manual = session.SelectedTransmission == Transmission.Manual;
            Transform panel = Plate(modal, .10f, .06f, .80f, .88f, Ink).transform;
            Label(panel, "Lesson report", 44, Paper, .035f, .030f, .5f, .10f, true);
            List<string> fixes = report.Improvements(session.CurrentActivity, session.MirrorCount, session.Maneuvers);
            string verdict = session.CurrentActivity == Activity.Parking
                ? report[Fault.Contact] == 0 ? "Passed" : "Try again" : fixes.Count == 0 ? "Clean, no violations" : fixes.Count == 1 ? "Already good" : "Needs more practice";
            Color tint = fixes.Count == 0 || verdict == "Passed" ? Good : Accent;
            Label(panel, verdict, 30, tint, .035f, .122f, .5f, .065f, true);

            string[] values = { $"{Mathf.FloorToInt(report.Seconds / 60)}:{Mathf.FloorToInt(report.Seconds % 60):00}",
                report.Metres < 1000 ? $"{report.Metres:0} m" : $"{report.Metres / 1000:0.0} km", report.Violations.ToString(), report[Fault.Contact].ToString(), report[Fault.Stall].ToString() };
            string[] captions = { "Time", "Distance", "Violation", "Touch", "Stalls" };
            for (int i = 0; i < values.Length; i++)
            {
                Transform cell = Plate(panel, .035f + i * .109f, .205f, .101f, .135f, Slate).transform;
                Label(cell, values[i], 30, i > 1 && values[i] != "0" ? Accent : Paper, .03f, .08f, .94f, .52f, true, TextAnchor.MiddleCenter);
                Label(cell, captions[i], 17, Muted, .03f, .60f, .94f, .30f, false, TextAnchor.MiddleCenter);
            }

            float y = .368f;
            void Row(string icon, Color color, string text, float height)
            {
                Art(panel, "Icons/" + icon, .035f, y + .012f, .034f, .055f).color = color;
                Label(panel, text, 23, Paper, .082f, y, .495f, height);
                y += height + .010f;
            }
            Row("check", Good, report.Strength(session.CurrentActivity, session.MirrorCount, manual), .082f);
            foreach (string fix in fixes) Row("brake-warning", Accent, fix, .082f);
            Row("right", Muted, report.NextStep(session.CurrentActivity, manual), .082f);

            Transform map = Plate(panel, .610f, .060f, .355f, .660f, Slate).transform;
            var trace = Slot(map, "Trail", .04f, .04f, .92f, .82f).gameObject.AddComponent<HudDrawing>();
            trace.kind = DrawingKind.Route;
            trace.color = Accent;
            trace.raycastTarget = false;
            trace.Trail = session.Trail;
            trace.Errors = session.ErrorPoints;
            Label(map, session.ErrorPoints.Count > 0 ? "The car's trail. Crosses mark the mistakes." : "The car's trail seen from above.", 18, Muted, .05f, .885f, .9f, .09f, false, TextAnchor.MiddleCenter);

            TextButton(panel, "Restart lesson", .035f, .855f, .265f, .105f, session.ResetRun, fixes.Count > 0, 26);
            if (session.CurrentActivity == Activity.Parking)
                TextButton(panel, "Next bay", .312f, .855f, .265f, .105f, () =>
                {
                    session.ParkingIndex = (session.ParkingIndex + 1) % session.course.parking.Length;
                    session.Begin();
                }, fixes.Count == 0, 26);
            if (session.CurrentActivity == Activity.Basics)
                TextButton(panel, "Continue to parking", .312f, .855f, .265f, .105f, () =>
                {
                    session.SelectedActivity = Activity.Parking;
                    session.ParkingIndex = 0;
                    session.Begin();
                }, fixes.Count == 0, 26);
            TextButton(panel, "Main menu", .610f, .855f, .355f, .105f, session.OpenMenu, false, 26);
        }

        void UpdateSafeArea()
        {
            Rect current = Screen.safeArea;
            if (current == safeArea && safeWidth == Screen.width && safeHeight == Screen.height) return;
            safeArea = current;
            safeWidth = Mathf.Max(1, Screen.width);
            safeHeight = Mathf.Max(1, Screen.height);
            safe.anchorMin = new Vector2(current.xMin / safeWidth, current.yMin / safeHeight);
            safe.anchorMax = new Vector2(current.xMax / safeWidth, current.yMax / safeHeight);
        }

        public static string GearName(Selector value) => value switch
        {
            Selector.Park => "P",
            Selector.Reverse => "R",
            Selector.Neutral => "N",
            Selector.Drive => "D",
            Selector.Low => "L",
            _ => ((int)value).ToString()
        };
    }
}
