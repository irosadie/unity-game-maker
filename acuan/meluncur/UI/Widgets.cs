using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Acuan.UI
{
    /// <summary>Tombol: muka turun menutupi bibir bawah saat ditekan, lalu memantul kembali.</summary>
    sealed class UiButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerClickHandler
    {
        public RectTransform Face;
        public Image Hit;
        public Action Clicked;
        public float Lip;
        Vector2 rest;
        float lastClick = -1f;

        void Start() { if (Face != null) rest = Face.anchoredPosition; }

        public void OnPointerDown(PointerEventData e)
        {
            if (Face == null) return;
            UiRoot.Tween.Kill(Face);
            if (Lip <= 0f) rest = Face.anchoredPosition;
            if (Lip > 0f) Face.anchoredPosition = rest + Vector2.down * (Lip * 0.8f); else Face.localScale = Vector3.one * 0.92f;
        }

        public void OnPointerUp(PointerEventData e)
        {
            if (Face == null) return;
            var face = Face; Vector2 from = face.anchoredPosition; float scale = face.localScale.x;
            UiRoot.Tween.Run(face, 0.28f, k => { face.anchoredPosition = Vector2.LerpUnclamped(from, rest, k); face.localScale = Vector3.one * Mathf.LerpUnclamped(scale, 1f, k); }, Tweens.Spring);
        }

        public void OnPointerClick(PointerEventData e)
        {
            // Ketukan ganda yang tidak sengaja dianggap satu.
            if (Time.unscaledTime - lastClick < 0.25f) return;
            lastClick = Time.unscaledTime;
            Clicked?.Invoke();
        }

        /// <summary>Menggeleng pelan: "belum bisa".</summary>
        public void Refuse()
        {
            var face = Face; UiRoot.Tween.Kill(face); face.localScale = Vector3.one;
            UiRoot.Tween.Run(face, 0.35f, k => face.anchoredPosition = rest + Vector2.right * (Mathf.Sin(k * Mathf.PI * 5f) * 14f * (1f - k)), Tweens.Linear);
        }
    }

    /// <summary>Penggeser nilai 0..1.</summary>
    sealed class UiSlider : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler, IInitializePotentialDragHandler
    {
        public RectTransform Track, Fill, Knob;
        public Action<float> Changed, Committed;
        public float Value { get; private set; }

        public void Set(float v)
        {
            Value = Mathf.Clamp01(v);
            float w = Track.rect.width;
            Fill.sizeDelta = new Vector2(Mathf.Max(Fill.sizeDelta.y, w * Value), Fill.sizeDelta.y);
            Knob.anchoredPosition = new Vector2(w * Value, Knob.anchoredPosition.y);
        }

        void Read(PointerEventData e)
        {
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(Track, e.position, null, out var p)) return;
            Set((p.x - Track.rect.xMin) / Track.rect.width);
            Changed?.Invoke(Value);
        }
        public void OnInitializePotentialDrag(PointerEventData e) => e.useDragThreshold = false;
        public void OnPointerDown(PointerEventData e) => Read(e);
        public void OnDrag(PointerEventData e) => Read(e);
        public void OnPointerUp(PointerEventData e) => Committed?.Invoke(Value);
    }

    /// <summary>Bidang kosong untuk memutar Tokoh di lemari.</summary>
    sealed class DragPad : MonoBehaviour, IDragHandler
    {
        public Action<float> Dragged;
        public void OnDrag(PointerEventData e) => Dragged?.Invoke(e.delta.x / Mathf.Max(1, Screen.width));
    }

    /// <summary>Bidang sentuh tanpa gambar.</summary>
    sealed class Touch : Graphic
    {
        protected override void OnPopulateMesh(VertexHelper vh) => vh.Clear();
    }

    /// <summary>Pita surat udara: garis miring selang-seling.</summary>
    sealed class Stripe : MaskableGraphic
    {
        public Color Other = Color.white, Gap = Color.white;
        const float Step = 46f;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = GetPixelAdjustedRect();
            Quad(vh, r.xMin, r.xMax, r.xMin, r.xMax, r.yMin, r.yMax, Gap);
            float skew = r.height * 0.9f;
            int n = 0;
            for (float x = r.xMin - skew; x < r.xMax; x += Step, n++)
            {
                Color c = n % 2 == 0 ? color : Other;
                float a = x, b = x + Step * 0.6f;
                Quad(vh, Mathf.Clamp(a, r.xMin, r.xMax), Mathf.Clamp(b, r.xMin, r.xMax), Mathf.Clamp(a + skew, r.xMin, r.xMax), Mathf.Clamp(b + skew, r.xMin, r.xMax), r.yMin, r.yMax, c);
            }
        }
        static void Quad(VertexHelper vh, float bl, float br, float tl, float tr, float y0, float y1, Color c)
        {
            int i = vh.currentVertCount;
            vh.AddVert(new Vector3(bl, y0), c, default); vh.AddVert(new Vector3(tl, y1), c, default); vh.AddVert(new Vector3(tr, y1), c, default); vh.AddVert(new Vector3(br, y0), c, default);
            vh.AddTriangle(i, i + 1, i + 2); vh.AddTriangle(i, i + 2, i + 3);
        }
    }

    /// <summary>Kertas perangko dengan tepi berlubang-lubang.</summary>
    sealed class Stamp : MaskableGraphic
    {
        const float Tooth = 26f, Depth = 8f;
        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            var r = GetPixelAdjustedRect();
            vh.AddVert(r.center, color, default);
            int nx = Mathf.Max(2, Mathf.RoundToInt(r.width / Tooth)), ny = Mathf.Max(2, Mathf.RoundToInt(r.height / Tooth));
            Edge(vh, new Vector2(r.xMin, r.yMin), new Vector2(r.xMin, r.yMax), Vector2.right, ny);
            Edge(vh, new Vector2(r.xMin, r.yMax), new Vector2(r.xMax, r.yMax), Vector2.down, nx);
            Edge(vh, new Vector2(r.xMax, r.yMax), new Vector2(r.xMax, r.yMin), Vector2.left, ny);
            Edge(vh, new Vector2(r.xMax, r.yMin), new Vector2(r.xMin, r.yMin), Vector2.up, nx);
            int n = vh.currentVertCount - 1;
            for (int i = 0; i < n; i++) vh.AddTriangle(0, 1 + i, 1 + (i + 1) % n);
        }
        void Edge(VertexHelper vh, Vector2 a, Vector2 b, Vector2 inward, int teeth)
        {
            const int Sub = 8;
            for (int i = 0; i < teeth * Sub; i++)
            {
                float t = i / (float)(teeth * Sub), s = Mathf.Sin(t * teeth * Mathf.PI);
                vh.AddVert(Vector2.Lerp(a, b, t) + inward * (Depth * s * s), color, default);
            }
        }
    }
}
