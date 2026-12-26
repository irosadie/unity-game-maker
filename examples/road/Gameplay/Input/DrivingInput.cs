using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Example.Gameplay.Input
{
    /// <summary>
    /// The only place vehicles read input from. Keyboard and gamepad are bound here; touch
    /// buttons should drive a virtual gamepad so every platform shares this path.
    /// </summary>
    public sealed class DrivingInput : IDrivingInput, IDisposable
    {
        private readonly InputActionMap _map = new("Driving");
        private readonly InputAction _steer;
        private readonly InputAction _throttle;
        private readonly InputAction _brake;
        private readonly InputAction _turbo;
        private readonly InputAction _horn;

        public DrivingInput()
        {
            _steer = _map.AddAction("Steer", InputActionType.Value, expectedControlLayout: "Axis");
            // WASD and the arrow keys drive alike, as in most driving games.
            _steer.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/a").With("Positive", "<Keyboard>/d");
            _steer.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/leftArrow").With("Positive", "<Keyboard>/rightArrow");
            _steer.AddBinding("<Gamepad>/leftStick/x");

            _throttle = AddPedal("Throttle", "<Keyboard>/w", "<Keyboard>/upArrow", "<Gamepad>/rightTrigger");
            _brake = AddPedal("Brake", "<Keyboard>/s", "<Keyboard>/downArrow", "<Gamepad>/leftTrigger");
            _turbo = AddButton("Turbo", "<Keyboard>/leftShift", "<Gamepad>/buttonSouth");
            _horn = AddButton("Horn", "<Keyboard>/h", "<Gamepad>/buttonWest");
            _map.Enable();
        }

        public float Steer => Mathf.Clamp(_steer.ReadValue<float>(), -1f, 1f);
        public float Throttle => _throttle.ReadValue<float>();
        public float Brake => _brake.ReadValue<float>();
        public bool TurboPressed => _turbo.WasPressedThisFrame();
        public bool HornHeld => _horn.IsPressed();

        public void Dispose() => _map.Dispose();

        private InputAction AddPedal(string name, params string[] paths) => Add(name, InputActionType.Value, "Axis", paths);
        private InputAction AddButton(string name, params string[] paths) => Add(name, InputActionType.Button, "Button", paths);

        private InputAction Add(string name, InputActionType type, string layout, string[] paths)
        {
            var action = _map.AddAction(name, type, expectedControlLayout: layout);
            foreach (var path in paths) action.AddBinding(path);
            return action;
        }
    }
}
