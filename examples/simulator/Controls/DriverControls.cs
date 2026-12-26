using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Example
{
    public enum DriveAction { Ignition, Handbrake, Camera, LeftSignal, RightSignal, Pause, Restart, Horn, Center, Belt, Lights, Wiper }

    public sealed class DriverControls : MonoBehaviour
    {
        static readonly Selector[] ManualGears = { Selector.First, Selector.Second, Selector.Third, Selector.Fourth, Selector.Fifth, Selector.Neutral };
        static readonly Selector[] AutomaticGears = { Selector.Park, Selector.Reverse, Selector.Neutral, Selector.Drive, Selector.Low };
        readonly Key[] gearKeys = { Key.Digit1, Key.Digit2, Key.Digit3, Key.Digit4, Key.Digit5, Key.N };
        readonly TiltSteering tilt = new();
        float throttle, brake, clutch, stickSteering, screenSteering;
        float touchThrottle, touchBrake, touchClutch;
        float reverseTime, gamepadShiftTime;
        bool wheelHeld, reverseSent, gearGate, clutchLocked, padLooking;
        Selector? gamepadTarget;
        Vector2 cameraLook;
        float wheelAdd;
        public IVehicle Vehicle { private get; set; }
        public SteeringMode Mode { get; set; }
        public bool Driving { private get; set; }
        public DriverInput Frame { get; private set; }
        public Vector2 Look => cameraLook;
        public bool ClutchLocked => clutchLocked;
        public float TouchWheel => screenSteering;
        public bool HasTilt => tilt.Available;
        public bool TiltUsesFallback => tilt.UsesFallback;
        public float TiltRange { get; set; } = 50;
        public event Action<DriveAction> ActionPressed;
        public event Action<Selector> GearPressed;
        public event Action<string> Info;

        void OnEnable() => tilt.Enable();
        void OnDisable() => tilt.Disable();

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (!Driving)
            {
                if (keyboard?.escapeKey.wasPressedThisFrame == true || Gamepad.current?.startButton.wasPressedThisFrame == true)
                    Press(DriveAction.Pause);
                return;
            }

            Gamepad pad = Gamepad.current;
            float dt = Mathf.Min(.05f, Time.unscaledDeltaTime);
            float throttleTarget = Mathf.Max(touchThrottle, pad?.rightTrigger.ReadValue() ?? 0,
                keyboard?.wKey.isPressed == true ? 1 : 0);
            float brakeTarget = Mathf.Max(touchBrake, pad?.leftTrigger.ReadValue() ?? 0,
                keyboard?.sKey.isPressed == true ? 1 : 0);
            float clutchTarget = Mathf.Max(touchClutch, pad?.leftShoulder.isPressed == true || keyboard?.leftShiftKey.isPressed == true ? 1 : 0);
            throttle = Mathf.MoveTowards(throttle, throttleTarget, dt * (touchThrottle > 0 || pad?.rightTrigger.isPressed == true ? 11 : throttleTarget > throttle ? 1.67f : 6));
            brake = Mathf.MoveTowards(brake, brakeTarget, dt * (touchBrake > 0 || pad?.leftTrigger.isPressed == true ? 14 : brakeTarget > brake ? 1.67f : 9));
            clutch = Mathf.MoveTowards(clutch, clutchTarget, dt * (clutchTarget > clutch ? 14 : touchClutch > 0 || clutchLocked ? 10 : .84f));

            float steerKey = (keyboard?.dKey.isPressed == true ? 1 : 0) - (keyboard?.aKey.isPressed == true ? 1 : 0);
            stickSteering = Mathf.MoveTowards(stickSteering, steerKey, dt * (steerKey == 0 ? 3.7f : 2.1f));
            if (!wheelHeld && Vehicle.SpeedKph > 10)
                screenSteering = Mathf.MoveTowards(screenSteering, 0, dt * Mathf.Lerp(.42f, 1.65f, Mathf.InverseLerp(10, 70, Vehicle.SpeedKph)));

            float steer = Mode == SteeringMode.Tilt && tilt.Available ? tilt.Read(dt, TiltRange) : screenSteering;
            float padSteer = pad?.leftStick.ReadValue().x ?? 0;
            if (Mathf.Abs(stickSteering) > .001f) steer = stickSteering;
            else if (Mathf.Abs(padSteer) > .075f) steer = padSteer;
            Frame = new DriverInput(steer, throttle, brake, clutch);
            Vehicle.Input = Frame;

            if (keyboard != null)
            {
                ReadKeyboard(keyboard, dt);
                if (!wheelHeld)
                {
                    float lookX = (keyboard.rightArrowKey.isPressed ? 1 : 0) - (keyboard.leftArrowKey.isPressed ? 1 : 0);
                    float lookY = (keyboard.upArrowKey.isPressed ? 1 : 0) - (keyboard.downArrowKey.isPressed ? 1 : 0);
                    wheelAdd = Mathf.MoveTowards(wheelAdd, lookX, dt * 6);
                    if (lookX != 0 || lookY != 0 || Mathf.Abs(wheelAdd) > .01f)
                        cameraLook = new Vector2(wheelAdd, lookY);
                }
            }

            if (pad != null) ReadGamepad(pad, dt);
        }

        void ReadKeyboard(Keyboard key, float dt)
        {
            if (key.escapeKey.wasPressedThisFrame) Press(DriveAction.Pause);
            if (!Driving) return;
            if (key.iKey.wasPressedThisFrame) Press(DriveAction.Ignition);
            if (key.spaceKey.wasPressedThisFrame) Press(DriveAction.Handbrake);
            if (key.cKey.wasPressedThisFrame) Press(DriveAction.Camera);
            if (key.qKey.wasPressedThisFrame) Press(DriveAction.LeftSignal);
            if (key.eKey.wasPressedThisFrame) Press(DriveAction.RightSignal);
            if (key.backspaceKey.wasPressedThisFrame) Press(DriveAction.Restart);
            if (key.hKey.wasPressedThisFrame) Press(DriveAction.Horn);
            if (key.bKey.wasPressedThisFrame) Press(DriveAction.Belt);
            if (key.lKey.wasPressedThisFrame) Press(DriveAction.Lights);
            if (key.vKey.wasPressedThisFrame) Press(DriveAction.Wiper);

            if (Vehicle.Transmission == Transmission.Manual)
            {
                for (int i = 0; i < gearKeys.Length; i++)
                    if (key[gearKeys[i]].wasPressedThisFrame) Select(ManualGears[i]);
                if (key.rKey.isPressed)
                {
                    reverseTime += dt;
                    if (!reverseSent && reverseTime >= .30f)
                    {
                        reverseSent = true;
                        Select(Selector.Reverse);
                    }
                }
                else
                {
                    reverseTime = 0;
                    reverseSent = false;
                }
            }
            else
            {
                if (key.pKey.wasPressedThisFrame) Select(Selector.Park);
                if (key.rKey.wasPressedThisFrame) Select(Selector.Reverse);
                if (key.nKey.wasPressedThisFrame) Select(Selector.Neutral);
                if (key.digit1Key.wasPressedThisFrame || key.enterKey.wasPressedThisFrame) Select(Selector.Drive);
                if (key.digit2Key.wasPressedThisFrame) Select(Selector.Low);
            }
        }

        void ReadGamepad(Gamepad pad, float dt)
        {
            if (pad.startButton.wasPressedThisFrame) Press(DriveAction.Pause);
            if (!Driving) return;
            if (pad.buttonNorth.wasPressedThisFrame) Press(DriveAction.Ignition);
            if (pad.buttonEast.wasPressedThisFrame) Press(DriveAction.Handbrake);
            if (pad.selectButton.wasPressedThisFrame) Press(DriveAction.Camera);
            if (pad.dpad.left.wasPressedThisFrame) Press(DriveAction.LeftSignal);
            if (pad.dpad.right.wasPressedThisFrame) Press(DriveAction.RightSignal);
            if (pad.dpad.down.wasPressedThisFrame) Press(DriveAction.Belt);
            Vector2 stick = pad.rightStick.ReadValue();
            if (pad.buttonSouth.isPressed)
            {
                Selector? target;
                if (Vehicle.Transmission == Transmission.Manual)
                {
                    if (Mathf.Abs(stick.y) < .39f)
                        target = stick.sqrMagnitude < .04f ? null : Selector.Neutral;
                    else if (stick.x > .39f) target = stick.y > 0 ? Selector.Fifth : Selector.Reverse;
                    else if (stick.x < -.39f) target = stick.y > 0 ? Selector.First : Selector.Second;
                    else target = stick.y > 0 ? Selector.Third : Selector.Fourth;
                }
                else
                {
                    target = stick.sqrMagnitude < .08f ? null : AutomaticGears[
                        Mathf.Clamp(Mathf.RoundToInt((1 - stick.y) * 2), 0, 4)];
                }

                if (target.HasValue)
                {
                    if (target != gamepadTarget) gamepadShiftTime = 0;
                    gamepadTarget = target;
                    gamepadShiftTime += dt;
                }
                gearGate = true;
            }
            else
            {
                if (gearGate && gamepadTarget.HasValue &&
                    (gamepadTarget != Selector.Reverse || Vehicle.Transmission == Transmission.Automatic || gamepadShiftTime >= .3f))
                    Select(gamepadTarget.Value);
                gamepadTarget = null;
                gamepadShiftTime = 0;
                gearGate = false;
                bool looking = stick.sqrMagnitude > .024f;
                if (looking || padLooking) cameraLook = looking ? stick : Vector2.zero;
                padLooking = looking;
            }
        }

        public void Press(DriveAction action) => ActionPressed?.Invoke(action);
        public void Select(Selector gear) => GearPressed?.Invoke(gear);

        public void CenterTilt()
        {
            if (tilt.Calibrate())
            {
                if (tilt.UsesFallback) Info?.Invoke("Steering uses the accelerometer. Hold the phone fairly upright.");
            }
            else if (Mode == SteeringMode.Tilt)
            {
                Info?.Invoke("The sensor is not ready. Hold the phone fairly upright, then tap Center.");
            }
            screenSteering = 0;
        }

        public void SetWheel(float value, bool held)
        {
            screenSteering = Mathf.Clamp(value, -1, 1);
            wheelHeld = held;
        }

        public void SetLook(Vector2 value) => cameraLook = Vector2.ClampMagnitude(value, 1.5f);

        public void SetPedal(int pedal, float value)
        {
            if (pedal == 0) touchClutch = value;
            else if (pedal == 1) touchBrake = value;
            else touchThrottle = value;
        }

        public void LockClutch(float target)
        {
            clutchLocked = true;
            touchClutch = target;
        }

        public void UnlockClutch()
        {
            clutchLocked = false;
            touchClutch = 0;
        }

        public void Clear()
        {
            throttle = brake = clutch = stickSteering = screenSteering = 0;
            touchThrottle = touchBrake = touchClutch = reverseTime = gamepadShiftTime = 0;
            wheelHeld = clutchLocked = gearGate = reverseSent = false;
            gamepadTarget = null;
            cameraLook = Vector2.zero;
            Frame = default;
            if (Vehicle != null) Vehicle.Input = default;
        }
    }

    sealed class TiltSteering
    {
        Sensor sensor;
        float baseline;
        Quaternion attitudeBaseline;
        float smoothed;
        bool centered;
        bool relativeAttitude;
        public bool Available => sensor != null && sensor.added;
        public bool UsesFallback => sensor is Accelerometer;

        public void Enable()
        {
            sensor = (Sensor)GravitySensor.current ?? (Sensor)AttitudeSensor.current ?? Accelerometer.current;
            if (sensor == null) return;
            InputSystem.EnableDevice(sensor);
            if (sensor is not AttitudeSensor) sensor.samplingFrequency = 60;
        }

        public void Disable()
        {
            if (Available) InputSystem.DisableDevice(sensor);
        }

        public bool Calibrate()
        {
            if (!Available) return false;
            if (sensor is AttitudeSensor attitude)
            {
                attitudeBaseline = attitude.attitude.ReadValue();
                relativeAttitude = true;
            }
            else
            {
                if (!TryAngle(out baseline)) return false;
                relativeAttitude = false;
            }

            smoothed = 0;
            return centered = true;
        }

        public float Read(float dt, float range)
        {
            if (!centered && !Calibrate()) return 0;
            float current;
            if (relativeAttitude && sensor is AttitudeSensor attitude)
            {
                Quaternion relative = Quaternion.Inverse(attitudeBaseline) * attitude.attitude.ReadValue();
                Vector3 up = relative * Vector3.up;
                current = Mathf.Atan2(-up.x, up.y) * Mathf.Rad2Deg;
            }
            else
            {
                if (!TryAngle(out float angle)) return smoothed;
                current = Mathf.DeltaAngle(baseline, angle);
            }

            float input = Mathf.Sign(current) * Mathf.Pow(Mathf.InverseLerp(1.5f, range, Mathf.Abs(current)), 1.34f);
            smoothed = Mathf.Lerp(smoothed, input, 1 - Mathf.Exp(-dt / .019f));
            return smoothed;
        }

        bool TryAngle(out float angle)
        {
            Vector3 g = sensor is GravitySensor gravity ? gravity.gravity.ReadValue() :
                sensor is Accelerometer accel ? accel.acceleration.ReadValue() : Vector3.zero;
            angle = Mathf.Atan2(-g.x, -g.y) * Mathf.Rad2Deg;
            return new Vector2(g.x, g.y).sqrMagnitude > g.sqrMagnitude * .04f && g.sqrMagnitude > .01f;
        }
    }
}
