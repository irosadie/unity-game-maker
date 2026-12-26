using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Example.Feedback
{
    /// <summary>
    /// Tap sound for every button without help from the UI module: remembers the pressed Selectable,
    /// then plays when the finger lifts near the press point. Only works on press and release frames.
    /// </summary>
    sealed class UiTapSound
    {
        readonly List<RaycastResult> hits = new List<RaycastResult>(8);
        PointerEventData data; EventSystem owner;
        Vector2 start; bool armed;

        public bool Clicked()
        {
            var pointer = Pointer.current;
            if (pointer == null || EventSystem.current == null) return false;
            if (pointer.press.wasPressedThisFrame) { start = pointer.position.ReadValue(); armed = OverButton(start); }
            if (!pointer.press.wasReleasedThisFrame || !armed) return false;
            armed = false;
            return (pointer.position.ReadValue() - start).magnitude < Screen.width * 0.08f;
        }

        bool OverButton(Vector2 at)
        {
            if (owner != EventSystem.current) { owner = EventSystem.current; data = new PointerEventData(owner); }
            data.position = at; hits.Clear(); owner.RaycastAll(data, hits);
            if (hits.Count == 0) return false;
            var s = hits[0].gameObject.GetComponentInParent<Selectable>();
            return s != null && s.IsInteractable() && !(s is Scrollbar);
        }
    }
}
