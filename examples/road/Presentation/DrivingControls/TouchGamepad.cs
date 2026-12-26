using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Example.Presentation.DrivingControls
{
    /// <summary>A virtual gamepad moved by on-screen buttons, so vehicles need no touch code.</summary>
    public sealed class TouchGamepad : IDisposable
    {
        private readonly Gamepad _device = InputSystem.AddDevice<Gamepad>("Touch Controls");

        public void Send(float steer, float throttle, float brake, bool turbo, bool horn) =>
            InputSystem.QueueStateEvent(_device, new GamepadState
            {
                leftStick = new Vector2(steer, 0f),
                rightTrigger = throttle,
                leftTrigger = brake
            }.WithButton(GamepadButton.South, turbo).WithButton(GamepadButton.West, horn));

        public void Dispose() => InputSystem.RemoveDevice(_device);
    }
}
