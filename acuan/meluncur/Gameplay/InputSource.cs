using Acuan.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Acuan.Gameplay
{
    /// <summary>Sentuhan, mouse, atau papan ketik (A/D atau panah untuk belok, Spasi untuk menukik).</summary>
    public sealed class InputSource
    {
        readonly GestureReader gesture = new GestureReader();
        bool wasDown, blocked;

        public GlideInput Read(float dt, IMetaService meta)
        {
            gesture.TapToHold = meta != null && meta.TapToHold;
            gesture.Sensitivity = meta != null ? meta.SteerSensitivity : 1f;

            var pointer = Pointer.current;
            bool down = pointer != null && pointer.press.isPressed;
            if (down && !wasDown) blocked = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            wasDown = down;
            Vector2 pos = pointer != null ? pointer.position.ReadValue() / Mathf.Max(1, Mathf.Min(Screen.width, Screen.height)) : default;
            var input = gesture.Update(down && !blocked, pos, dt);

            var keys = Keyboard.current;
            if (keys != null)
            {
                float x = (keys.dKey.isPressed || keys.rightArrowKey.isPressed ? 1f : 0f) - (keys.aKey.isPressed || keys.leftArrowKey.isPressed ? 1f : 0f);
                if (x != 0f) input.steer = x;
                if (keys.spaceKey.isPressed || keys.downArrowKey.isPressed) input.dive = true;
            }
            return input;
        }

        public void Reset() => gesture.Reset();
    }
}
