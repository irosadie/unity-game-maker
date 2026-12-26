using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Acuan.Feedback
{
    /// <summary>
    /// Bunyi ketuk untuk semua tombol tanpa kerja sama modul UI: mencatat Selectable yang ditekan,
    /// lalu berbunyi saat jari diangkat di dekat titik tekan. Hanya bekerja pada frame tekan dan lepas.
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
