using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Example
{
    public sealed class HudGesture : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IDragHandler, IInitializePotentialDragHandler
    {
        int activePointer = int.MinValue;
        public Action<PointerEventData> Down;
        public Action<PointerEventData> Drag;
        public Action<PointerEventData> Up;
        public Action Canceled;

        public void OnInitializePotentialDrag(PointerEventData data) => data.useDragThreshold = false;
        public void OnPointerDown(PointerEventData data)
        {
            if (activePointer != int.MinValue) return;
            activePointer = data.pointerId;
            Down?.Invoke(data);
        }

        public void OnDrag(PointerEventData data)
        {
            if (activePointer == data.pointerId) Drag?.Invoke(data);
        }

        public void OnPointerUp(PointerEventData data)
        {
            if (activePointer != data.pointerId) return;
            activePointer = int.MinValue;
            Up?.Invoke(data);
        }

        void OnDisable()
        {
            if (activePointer == int.MinValue) return;
            activePointer = int.MinValue;
            Canceled?.Invoke();
        }

        public Vector2 Point(PointerEventData data)
        {
            RectTransform rect = (RectTransform)transform;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, data.position, data.pressEventCamera, out Vector2 p);
            return p;
        }

        public Vector2 Normalized(PointerEventData data)
        {
            Rect rect = ((RectTransform)transform).rect;
            Vector2 p = Point(data);
            return new Vector2((p.x - rect.xMin) / rect.width, (p.y - rect.yMin) / rect.height);
        }
    }
}
