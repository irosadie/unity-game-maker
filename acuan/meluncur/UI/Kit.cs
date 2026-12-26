using System;
using UnityEngine;
using UnityEngine.UI;

namespace Acuan.UI
{
    enum Look { Primary, Teal, Paper, Quiet }

    /// <summary>
    /// Pembuat elemen. Koordinat mengikuti kebiasaan desain: asal kiri atas, y ke bawah, satuan kanvas (3 satuan = 1 dp di layar 360 dp).
    /// Tidak memakai LayoutGroup supaya tidak ada penghitungan ulang tata letak saat bermain.
    /// </summary>
    static class Kit
    {
        /// <summary>48 dp di layar 360 x 640 dp.</summary>
        public const float MinTouch = 160f;

        public static RectTransform Node(Transform parent, string name, float x, float y, float w, float h)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            Place(rt, x, y, w, h);
            return rt;
        }

        public static void Place(RectTransform rt, float x, float y, float w, float h)
        {
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f); rt.pivot = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = new Vector2(w, h); rt.anchoredPosition = new Vector2(x + w * 0.5f, -y - h * 0.5f);
        }

        public static RectTransform Stretch(Transform parent, string name)
        {
            var rt = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rt.SetParent(parent, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        public static Image Icon(Transform parent, string icon, Color color, float cx, float cy, float size)
        {
            var img = Node(parent, icon, cx - size * 0.5f, cy - size * 0.5f, size, size).gameObject.AddComponent<Image>();
            img.sprite = IconSheet.Get(icon); img.color = color; img.raycastTarget = false;
            return img;
        }

        public static Image Box(Transform parent, string name, float x, float y, float w, float h, float radius, Color color, string sprite = "round")
        {
            var img = Node(parent, name, x, y, w, h).gameObject.AddComponent<Image>();
            img.sprite = IconSheet.Get(sprite); img.type = Image.Type.Sliced; img.color = color; img.raycastTarget = false;
            img.pixelsPerUnitMultiplier = IconSheet.RoundRadius / Mathf.Max(1f, Mathf.Min(radius, Mathf.Min(w, h) * 0.5f));
            return img;
        }

        /// <summary>Kartu kertas dengan bayangan lembut.</summary>
        public static RectTransform Card(Transform parent, string name, float x, float y, float w, float h, float radius, Color color, float shadow = 0.22f)
        {
            var root = Node(parent, name, x, y, w, h);
            if (shadow > 0f)
            {
                const float B = 34f; var c = Theme.Ink; c.a = shadow;
                Box(root, "bayangan", -B, -B + 14f, w + B * 2f, h + B * 2f, radius + B, c, "shadow");
            }
            Box(root, "kertas", 0, 0, w, h, radius, color);
            return root;
        }

        public static Text Label(Transform parent, string text, float size, Color color, float x, float y, float w, float h, TextAnchor anchor = TextAnchor.MiddleCenter, bool head = false)
        {
            var t = Node(parent, "teks", x, y, w, h).gameObject.AddComponent<Text>();
            t.font = head ? Theme.Head : Theme.Body; t.fontSize = Mathf.RoundToInt(size); t.color = color; t.alignment = anchor;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.lineSpacing = head ? 0.95f : 0.88f;
            t.raycastTarget = false; t.supportRichText = false; t.text = text;
            return t;
        }

        /// <summary>Satu baris yang mengecil seperlunya agar muat, tidak pernah di bawah 30.</summary>
        public static Text Line(Transform parent, string text, float size, Color color, float x, float y, float w, float h, TextAnchor anchor = TextAnchor.MiddleCenter, bool head = false)
        {
            var t = Label(parent, text, size, color, x, y, w, h, anchor, head);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            Fit(t);
            return t;
        }

        public static void Fit(Text t)
        {
            float w = t.rectTransform.sizeDelta.x;
            while (t.fontSize > 30 && t.preferredWidth > w) t.fontSize -= 2;
        }

        /// <summary>Label beberapa baris: mengecil sampai kata terpanjang muat, supaya kata tidak terpotong di tengah.</summary>
        public static Text Words(Text t)
        {
            while (t.fontSize > 30 && LongestWord(t) > t.rectTransform.sizeDelta.x) t.fontSize -= 1;
            return t;
        }

        public static float LongestWord(Text t)
        {
            float max = 0f; var set = t.GetGenerationSettings(Vector2.zero);
            foreach (var word in t.text.Split(' ', '\n')) max = Mathf.Max(max, t.cachedTextGeneratorForLayout.GetPreferredWidth(word, set) / t.pixelsPerUnit);
            return max;
        }

        public static float HeightOf(Text t) => t.preferredHeight;

        static (Color face, Color lip, Color text) Colors(Look look) => look switch
        {
            Look.Primary => (Theme.Orange, Theme.OrangeLip, Theme.Ink), Look.Teal => (Theme.Teal, Theme.TealLip, Theme.Paper),
            Look.Quiet => (Theme.PaperDeep, Theme.Lip, Theme.InkSoft), _ => (Theme.Paper, Theme.Lip, Theme.Ink)
        };

        /// <summary>Tombol dengan bibir bawah. Isi tambahan ditempel ke Face.</summary>
        public static UiButton Button(Transform parent, string name, float x, float y, float w, float h, Look look, Action click, float radius = 48f, bool shadow = true)
        {
            var (face, lip, _) = Colors(look);
            var root = Node(parent, name, x, y, w, h);
            const float L = 12f;
            if (shadow) { const float B = 26f; var c = Theme.Ink; c.a = 0.2f; Box(root, "bayangan", -B, -B + 14f, w + B * 2f, h + B * 2f, radius + B, c, "shadow"); }
            var bottom = Box(root, "bibir", 0, 0, w, h, radius, lip);
            var top = Node(root, "muka", 0, 0, w, h - L);
            Box(top, "isi", 0, 0, w, h - L, radius, face);
            return Wire(root, bottom, top, click, L);
        }

        static UiButton Wire(RectTransform root, Image hit, RectTransform face, Action click, float lip)
        {
            hit.raycastTarget = true;
            float px = Mathf.Max(0f, MinTouch - root.sizeDelta.x) * 0.5f, py = Mathf.Max(0f, MinTouch - root.sizeDelta.y) * 0.5f;
            hit.raycastPadding = new Vector4(-px, -py, -px, -py);
            var b = root.gameObject.AddComponent<UiButton>();
            b.Face = face; b.Hit = hit; b.Clicked = click; b.Lip = lip;
            return b;
        }

        public static UiButton TextButton(Transform parent, string text, float x, float y, float w, float h, Look look, Action click, string icon = null, float size = 50f)
        {
            var b = Button(parent, text, x, y, w, h, look, click, Mathf.Min(52f, h * 0.5f));
            var color = Colors(look).text;
            float ih = h - 12f, iconSize = icon != null ? ih * 0.44f : 0f, gap = icon != null ? 20f : 0f;
            var t = Line(b.Face, text, size, color, 32f + iconSize + gap, 0, w - 64f - iconSize - gap, ih, TextAnchor.MiddleCenter, true);
            if (icon != null)
            {
                // Ikon dan teks dipusatkan sebagai satu kelompok.
                float tw = Mathf.Min(t.preferredWidth, t.rectTransform.sizeDelta.x), start = (w - tw - iconSize - gap) * 0.5f;
                Icon(b.Face, icon, icon == "fish" ? Color.white : color, start + iconSize * 0.5f, ih * 0.5f, iconSize);
                Place(t.rectTransform, start + iconSize + gap, 0, tw + 2f, ih);
            }
            return b;
        }

        /// <summary>Tombol bulat dengan ikon.</summary>
        public static UiButton Round(Transform parent, string icon, float x, float y, float size, Action click, Look look = Look.Paper, bool shadow = true)
        {
            var b = Button(parent, icon, x, y, size, size + 8f, look, click, size, shadow);
            Icon(b.Face, icon, Colors(look).text, size * 0.5f, (size - 4f) * 0.5f, size * 0.5f);
            return b;
        }

        /// <summary>Tombol tak terlihat di atas gambar yang sudah ada, membesar-kecil saat ditekan.</summary>
        public static UiButton Wrap(RectTransform root, Action click)
        {
            var hit = root.gameObject.AddComponent<Touch>();
            float px = Mathf.Max(0f, MinTouch - root.sizeDelta.x) * 0.5f, py = Mathf.Max(0f, MinTouch - root.sizeDelta.y) * 0.5f;
            hit.raycastPadding = new Vector4(-px, -py, -px, -py);
            var b = root.gameObject.AddComponent<UiButton>();
            b.Face = root; b.Clicked = click;
            return b;
        }

        /// <summary>Kapsul yang lebarnya mengikuti angka. right = x adalah tepi kanan.</summary>
        public static (RectTransform root, Text text) PillFit(Transform parent, string icon, Color tint, string value, float x, float y, float h, bool right = false)
        {
            var probe = Label(parent, value, Mathf.RoundToInt(h * 0.46f), Theme.Ink, 0, 0, 600, h, TextAnchor.MiddleLeft, true);
            float w = h * 1.4f + probe.preferredWidth;
            probe.gameObject.SetActive(false); UnityEngine.Object.Destroy(probe.gameObject);
            return Pill(parent, icon, tint, value, right ? x - w : x, y, w, h);
        }

        /// <summary>Kapsul ikon dan angka dengan lebar tetap.</summary>
        public static (RectTransform root, Text text) Pill(Transform parent, string icon, Color tint, string value, float x, float y, float w, float h, float shadow = 0.2f)
        {
            var root = Card(parent, icon, x, y, w, h, h * 0.5f, Theme.Paper, shadow);
            Icon(root, icon, tint, h * 0.56f, h * 0.5f, h * 0.68f);
            var t = Line(root, value, h * 0.46f, Theme.Ink, h * 0.98f, 0, w - h * 1.36f, h, TextAnchor.MiddleLeft, true);
            return (root, t);
        }

        /// <summary>Tiga jejak kaki. Yang belum didapat berupa garis, bukan sekadar warna lain.</summary>
        public static Image[] Paws(Transform parent, int bits, float cx, float cy, float size, float gap)
        {
            var r = new Image[3];
            for (int i = 0; i < 3; i++)
            {
                bool on = (bits & (1 << i)) != 0;
                r[i] = Icon(parent, on ? "paw" : "paw_empty", on ? Theme.Rose : Theme.InkFaint, cx + (i - 1) * (size + gap), cy, size);
            }
            return r;
        }

        public static Stripe AirMail(Transform parent, float x, float y, float w, float h)
        {
            var s = Node(parent, "pita", x, y, w, h).gameObject.AddComponent<Stripe>();
            s.color = Theme.Teal; s.Other = Theme.Rose; s.Gap = Theme.Paper; s.raycastTarget = false;
            return s;
        }

        /// <summary>Perangko bergambar penerima.</summary>
        public static RectTransform StampOf(Transform parent, string icon, Color back, float x, float y, float w, float h, float tilt = 5f)
        {
            var root = Node(parent, "perangko", x, y, w, h);
            var shade = Theme.Ink; shade.a = 0.2f;
            Box(root, "bayangan", -20f, -8f, w + 40f, h + 40f, 40f, shade, "shadow");
            var paper = Node(root, "tepi", 0, 0, w, h).gameObject.AddComponent<Stamp>(); paper.color = Color.white; paper.raycastTarget = false;
            Box(root, "warna", 18f, 18f, w - 36f, h - 36f, 14f, back);
            Icon(root, icon, Color.white, w * 0.5f, h * 0.5f, Mathf.Min(w, h) - 54f);
            root.localRotation = Quaternion.Euler(0, 0, tilt);
            return root;
        }

        public static UiSlider Slider(Transform parent, float x, float y, float w, float value, Action<float> changed, Action<float> committed)
        {
            const float H = 110f, T = 22f, K = 72f;
            var root = Node(parent, "penggeser", x, y, w, H);
            var hit = root.gameObject.AddComponent<Touch>(); hit.raycastPadding = new Vector4(-24, -24, -24, -24);
            var track = Box(root, "rel", K * 0.5f, (H - T) * 0.5f, w - K, T, T, Theme.Line);
            var fill = Box(track.transform, "isi", 0, 0, T, T, T, Theme.Teal).rectTransform;
            fill.pivot = new Vector2(0, 0.5f); fill.anchorMin = fill.anchorMax = new Vector2(0, 0.5f); fill.anchoredPosition = Vector2.zero;
            var knob = Node(track.transform, "tombol", 0, 0, K, K); knob.anchorMin = knob.anchorMax = new Vector2(0, 0.5f); knob.anchoredPosition = Vector2.zero;
            Box(knob, "tepi", 0, 0, K, K, K, Theme.Teal); Box(knob, "isi", 9, 9, K - 18, K - 18, K, Theme.Paper);
            var s = root.gameObject.AddComponent<UiSlider>();
            s.Track = track.rectTransform; s.Fill = fill; s.Knob = knob; s.Changed = changed; s.Committed = committed;
            s.Set(value);
            return s;
        }

        public static UiButton Toggle(Transform parent, float x, float y, bool on, Action<bool> changed)
        {
            const float W = 168f, H = 92f, K = 72f;
            var root = Node(parent, "sakelar", x, y, W, H);
            var back = Box(root, "latar", 0, 0, W, H, H, Theme.Teal);
            var knob = Node(root, "tombol", 0, 10, K, K);
            Box(knob, "isi", 0, 0, K, K, K, Theme.Paper);
            var mark = Icon(knob, "check", Theme.Teal, K * 0.5f, K * 0.5f, K * 0.6f);
            bool state = on;
            void Show(float k) { back.color = Color.Lerp(Theme.InkFaint, Theme.Teal, k); knob.anchoredPosition = new Vector2(Mathf.LerpUnclamped(10f, W - K - 10f, k) + K * 0.5f, knob.anchoredPosition.y); }
            void Mark() { mark.sprite = IconSheet.Get(state ? "check" : "close"); mark.color = state ? Theme.Teal : Theme.InkSoft; }
            Show(on ? 1f : 0f); Mark();
            var b = Wrap(root, null);
            b.Clicked = () =>
            {
                state = !state; bool now = state;
                Mark(); UiRoot.Tween.Kill(knob);
                UiRoot.Tween.Run(knob, 0.2f, k => Show(now ? k : 1f - k));
                changed(state);
            };
            return b;
        }

        /// <summary>Daftar gulir tegak. Isi punya Canvas sendiri sehingga menggulir tidak menyusun ulang gambar.</summary>
        public static (ScrollRect scroll, RectTransform content) Scroll(Transform parent, float x, float y, float w, float h, float contentHeight, bool clip = true)
        {
            var view = Node(parent, "gulir", x, y, w, h);
            view.gameObject.AddComponent<Touch>();
            if (clip) view.gameObject.AddComponent<RectMask2D>();
            var content = Node(view, "isi", 0, 0, w, Mathf.Max(h, contentHeight));
            content.pivot = new Vector2(0.5f, 1f); content.anchoredPosition = new Vector2(w * 0.5f, 0f);
            var s = view.gameObject.AddComponent<ScrollRect>();
            s.viewport = view; s.content = content; s.horizontal = false; s.vertical = true; s.scrollSensitivity = 40f;
            s.movementType = contentHeight > h ? ScrollRect.MovementType.Elastic : ScrollRect.MovementType.Clamped; s.decelerationRate = 0.12f;
            return (s, content);
        }
    }
}
