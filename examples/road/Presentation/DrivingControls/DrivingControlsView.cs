using Example.Presentation.Common;
using System;
using Example.Domain.Settings;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace Example.Presentation.DrivingControls
{
    /// <summary>On-screen steering and pedals for touch devices.</summary>
    [RequireComponent(typeof(UIDocument))]
    public sealed class DrivingControlsView : MonoBehaviour
    {
        private const string PressedClass = "control--pressed";
        private const float WheelLimitDegrees = 110f;
        private const float WheelFullLockDegrees = 90f;
        private const float WheelReturnDegreesPerSecond = 500f;
        private const float WheelTurnSeconds = 0.12f; // A key is all or nothing; hands take a moment to turn a wheel.
        private const float WheelHubPixels = 30f;

        private TouchGamepad _gamepad;
        private bool _left;
        private bool _right;
        private bool _gas;
        private bool _brake;
        private bool _turbo;
        private bool _horn;
        private SteeringMode _steering;
        private VisualElement _wheelArt;
        private VisualElement _leftButton, _rightButton, _gasPedal, _brakePedal;
        private float _wheelDegrees;
        private float _shownDegrees;
        private float _shownVelocity;
        private float _pointerDegrees;
        private int _wheelPointer = PointerId.invalidPointerId;

        /// <summary>Shows the chosen way to steer and the number of turbo charges.</summary>
        public void Bind(object viewModel, SteeringMode steering)
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            root.Localize();
            root.dataSource = viewModel;
            _steering = steering;
            Show(root, "left", steering == SteeringMode.Buttons);
            Show(root, "right", steering == SteeringMode.Buttons);
            Show(root, "wheel", steering == SteeringMode.Wheel);
            Show(root, "zone-left", steering == SteeringMode.Touch);
            Show(root, "zone-right", steering == SteeringMode.Touch);
            if (steering == SteeringMode.Tilt && Accelerometer.current != null) InputSystem.EnableDevice(Accelerometer.current);
        }

        private void OnEnable()
        {
            _gamepad = new TouchGamepad();
            var root = GetComponent<UIDocument>().rootVisualElement;
            Hold(_leftButton = root.Q("left"), pressed => _left = pressed);
            Hold(_rightButton = root.Q("right"), pressed => _right = pressed);
            Hold(root.Q("zone-left"), pressed => _left = pressed);
            Hold(root.Q("zone-right"), pressed => _right = pressed);
            Turn(root.Q("wheel"));
            Hold(_gasPedal = root.Q("gas"), pressed => _gas = pressed);
            Hold(_brakePedal = root.Q("brake"), pressed => _brake = pressed);
            Hold(root.Q("turbo"), pressed => _turbo = pressed);
            Hold(root.Q("horn"), pressed => _horn = pressed);
        }

        private void OnDisable()
        {
            _left = _right = _gas = _brake = _turbo = _horn = false;
            _wheelDegrees = _shownDegrees = _shownVelocity = 0f;
            _wheelPointer = PointerId.invalidPointerId;
            if (_steering == SteeringMode.Tilt && Accelerometer.current != null) InputSystem.DisableDevice(Accelerometer.current);
            _gamepad?.Dispose();
            _gamepad = null;
        }

        // The wheel and the tilt change without a new press, so they are sent every frame.
        private void Update()
        {
            if (_steering == SteeringMode.Wheel)
            {
                if (_wheelPointer == PointerId.invalidPointerId)
                    _wheelDegrees = Mathf.MoveTowards(_wheelDegrees, 0f, WheelReturnDegreesPerSecond * Time.deltaTime);
                Send();
            }
            else if (_steering == SteeringMode.Tilt)
            {
                Send();
            }
        }

        /// <summary>
        /// Shows what the driver does, also with a keyboard or a gamepad: the wheel turns along and the pedals go down.
        /// Call every frame.
        /// </summary>
        public void Follow(float steer, float throttle, float brake)
        {
            // Under a finger the wheel is where the finger holds it.
            if (_wheelPointer != PointerId.invalidPointerId)
            {
                _shownDegrees = _wheelDegrees;
                _shownVelocity = 0f;
            }
            else if (Time.deltaTime > 0f)
            {
                _shownDegrees = Mathf.SmoothDamp(_shownDegrees, steer * WheelFullLockDegrees, ref _shownVelocity, WheelTurnSeconds);
            }
            _wheelArt.style.rotate = new Rotate(_shownDegrees);
            _leftButton.EnableInClassList(PressedClass, _left || steer < -0.1f);
            _rightButton.EnableInClassList(PressedClass, _right || steer > 0.1f);
            _gasPedal.EnableInClassList(PressedClass, _gas || throttle > 0.1f);
            _brakePedal.EnableInClassList(PressedClass, _brake || brake > 0.1f);
        }

        private void Turn(VisualElement wheel)
        {
            _wheelArt = wheel.Q("wheel-art");

            // Screen Y points down, so this angle grows clockwise, the same way a positive rotation turns.
            Vector2 FromHub(Vector3 position) => (Vector2)position - wheel.worldBound.center;
            float Degrees(Vector2 arm) => Mathf.Atan2(arm.y, arm.x) * Mathf.Rad2Deg;

            wheel.RegisterCallback<PointerDownEvent>(e =>
            {
                if (_wheelPointer != PointerId.invalidPointerId) return;
                _wheelPointer = e.pointerId;
                _pointerDegrees = Degrees(FromHub(e.position));
                wheel.CapturePointer(e.pointerId);
            });
            wheel.RegisterCallback<PointerMoveEvent>(e =>
            {
                if (e.pointerId != _wheelPointer) return;
                var arm = FromHub(e.position);
                if (arm.magnitude < WheelHubPixels) return;
                var degrees = Degrees(arm);
                _wheelDegrees = Mathf.Clamp(_wheelDegrees + Mathf.DeltaAngle(_pointerDegrees, degrees), -WheelLimitDegrees, WheelLimitDegrees);
                _pointerDegrees = degrees;
            });
            wheel.RegisterCallback<PointerUpEvent>(e => wheel.ReleasePointer(e.pointerId));
            wheel.RegisterCallback<PointerCancelEvent>(e => wheel.ReleasePointer(e.pointerId));
            wheel.RegisterCallback<PointerCaptureOutEvent>(_ => _wheelPointer = PointerId.invalidPointerId);
        }

        private static void Show(VisualElement root, string name, bool visible) =>
            root.Q(name).style.display = visible ? DisplayStyle.Flex : DisplayStyle.None;

        private float Steer()
        {
            switch (_steering)
            {
                case SteeringMode.Wheel:
                    return Mathf.Clamp(_wheelDegrees / WheelFullLockDegrees, -1f, 1f);
                case SteeringMode.Tilt:
                    return Accelerometer.current == null ? 0f : TiltSteering.FromGravity(Accelerometer.current.acceleration.ReadValue());
                default:
                    return (_right ? 1f : 0f) - (_left ? 1f : 0f);
            }
        }

        private void Hold(VisualElement control, Action<bool> set)
        {
            void Change(bool pressed)
            {
                set(pressed);
                control.EnableInClassList(PressedClass, pressed);
                Send();
            }

            control.RegisterCallback<PointerDownEvent>(e =>
            {
                // Capturing keeps the pedal down when the thumb slides off the button.
                control.CapturePointer(e.pointerId);
                Change(true);
            });
            control.RegisterCallback<PointerUpEvent>(e => control.ReleasePointer(e.pointerId));
            control.RegisterCallback<PointerCancelEvent>(e => control.ReleasePointer(e.pointerId));
            control.RegisterCallback<PointerCaptureOutEvent>(_ => Change(false));
        }

        private void Send() =>
            _gamepad?.Send(Steer(), _gas ? 1f : 0f, _brake ? 1f : 0f, _turbo, _horn);
    }
}
