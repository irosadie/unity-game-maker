using System;
using System.Collections.Generic;
using UnityEngine;

namespace Acuan.UI
{
    /// <summary>Animasi kecil memakai waktu tak berskala, supaya tetap jalan saat jeda.</summary>
    sealed class Tweens
    {
        sealed class Item { public UnityEngine.Object owner; public float t, dur; public Func<float, float> ease; public Action<float> apply; public Action done; public bool dead; }
        readonly List<Item> items = new List<Item>();
        /// <summary>Kurangi gerakan: perpindahan langsung ke akhir, hanya pudar yang tetap halus.</summary>
        public bool Reduced;

        public static readonly Func<float, float> Out = t => 1f - (1f - t) * (1f - t) * (1f - t);
        public static readonly Func<float, float> Linear = t => t;
        /// <summary>Melewati target sedikit lalu kembali.</summary>
        public static readonly Func<float, float> Spring = t => 1f + 2.2f * Mathf.Pow(t - 1f, 3f) + 1.2f * (t - 1f) * (t - 1f);

        public void Run(UnityEngine.Object owner, float dur, Action<float> apply, Func<float, float> ease = null, float delay = 0f, Action done = null, bool fade = false)
        {
            if (Reduced && !fade) { dur = 0f; ease = Linear; }
            var i = new Item { owner = owner, dur = dur, t = -delay, ease = ease ?? Out, apply = apply, done = done };
            apply(i.ease(0f));
            items.Add(i);
        }

        public void Fade(CanvasGroup g, float to, float dur, Action done = null) { float from = g.alpha; Run(g, dur, k => g.alpha = Mathf.Lerp(from, to, k), Linear, 0f, done, true); }

        public void Pop(Transform t, float delay = 0f, float from = 0.4f, float dur = 0.38f) => Run(t, dur, k => t.localScale = Vector3.one * Mathf.LerpUnclamped(from, 1f, k), Spring, delay);

        public void Slide(RectTransform t, Vector2 from, float dur = 0.34f, float delay = 0f) { Vector2 to = t.anchoredPosition; Run(t, dur, k => t.anchoredPosition = Vector2.LerpUnclamped(from, to, k), Out, delay); }

        public void Kill(UnityEngine.Object owner) { foreach (var i in items) if (ReferenceEquals(i.owner, owner)) i.dead = true; }

        /// <summary>Lompat ke akhir, misalnya saat pemain mengetuk untuk melewati animasi hasil.</summary>
        public void Finish(UnityEngine.Object owner)
        {
            for (int n = 0; n < items.Count; n++)
            {
                var i = items[n];
                if (i.dead || !ReferenceEquals(i.owner, owner)) continue;
                i.dead = true; i.apply(i.ease(1f)); i.done?.Invoke();
            }
        }

        public void Tick(float dt)
        {
            int count = items.Count;
            for (int n = 0; n < count; n++)
            {
                var i = items[n];
                if (i.dead) continue;
                if (i.owner == null) { i.dead = true; continue; }
                i.t += dt;
                if (i.t < 0f) continue;
                float k = i.dur <= 0f ? 1f : Mathf.Clamp01(i.t / i.dur);
                i.apply(i.ease(k));
                if (k >= 1f) { i.dead = true; i.done?.Invoke(); }
            }
            for (int n = items.Count - 1; n >= 0; n--) if (items[n].dead) items.RemoveAt(n);
        }
    }
}
