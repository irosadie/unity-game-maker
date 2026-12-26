using System;
using UnityEngine.InputSystem;

namespace Example.Gameplay.Input
{
    /// <summary>
    /// Keyboard and gamepad keys for the screens around the drive. Android's back button arrives as Escape.
    /// Driving itself is read by <see cref="DrivingInput"/>.
    /// </summary>
    public sealed class MenuKeys : IDisposable
    {
        private readonly InputActionMap _map = new("Menu");

        public MenuKeys()
        {
            Add("Confirm", () => Confirm?.Invoke(), "<Keyboard>/enter", "<Keyboard>/numpadEnter", "<Keyboard>/space");
            Add("Back", () => Back?.Invoke(), "<Keyboard>/escape", "<Keyboard>/p", "<Gamepad>/start");
            Add("Simulator", () => Simulator?.Invoke(), "<Keyboard>/m");
            Add("Restart", () => Restart?.Invoke(), "<Keyboard>/r");
            Add("View", () => View?.Invoke(), "<Keyboard>/c", "<Gamepad>/buttonNorth");
            _map.Enable();
        }

        public event Action Confirm;
        public event Action Back;
        public event Action Simulator;
        public event Action Restart;
        public event Action View;

        public void Dispose() => _map.Dispose();

        private void Add(string name, Action pressed, params string[] paths)
        {
            var action = _map.AddAction(name, InputActionType.Button);
            foreach (var path in paths) action.AddBinding(path);
            action.performed += _ => pressed();
        }
    }
}
