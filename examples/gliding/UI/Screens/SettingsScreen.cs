using System;
using Example.Meta;
using UnityEngine;

namespace Example.UI
{
    sealed class SettingsScreen : Screen_
    {
        /// <summary>Opened on top of the pause screen.</summary>
        public bool Overlay;
        static float keptScroll;
        RectTransform content;
        protected override int Order => Overlay ? 45 : 20;
        protected override void Backdrop() => Fill(Theme.PaperDeep);

        protected override void Build()
        {
            Header(Str.Settings, false, Overlay ? (Action)Ui.CloseSheet : null);
            var s = Meta.Data.settings;
            bool store = Meta.Store.Available;
            const float Row = 176f, Gap = 28f;
            float total = 24f + Card(3) + Card(4) + Card(1) + Card(store ? 2 : 1) + 190f;
            float Card(int rows) => rows * Row + Gap + 24f;
            (_, content) = Kit.Scroll(Safe, 0, 190, W, H - 190, total);
            content.anchoredPosition = new Vector2(content.anchoredPosition.x, Mathf.Clamp(keptScroll, 0f, Mathf.Max(0f, total - (H - 190))));

            float y = 12f;
            RectTransform card = null; float cy = 0f;
            void Begin(int rows) { card = Kit.Card(content, "group", X, y, CW, rows * Row + 24f, 48, Theme.Paper, 0.12f); y += Card(rows); cy = 12f; }
            float RowAt(string icon, string title, string info, float titleW)
            {
                Kit.Box(card, "alas", 28, cy + 38, 100, 100, 32, Theme.TealSoft); Kit.Icon(card, icon, Theme.Teal, 78, cy + 88, 66);
                if (string.IsNullOrEmpty(info)) Kit.Line(card, title, 46, Theme.Ink, 156, cy, titleW, Row, TextAnchor.MiddleLeft);
                else
                {
                    Kit.Line(card, title, 46, Theme.Ink, 156, cy + 28, titleW, 64, TextAnchor.MiddleLeft);
                    var t = Kit.Label(card, info, 34, Theme.InkSoft, 156, cy + 88, titleW, 78, TextAnchor.UpperLeft);
                    while (t.fontSize > 30 && t.preferredHeight > 80f) t.fontSize -= 1;
                }
                float at = cy; cy += Row; return at;
            }
            float sliderW = CW * 0.46f, sliderX = CW - sliderW - 36f, sideW = sliderX - 156f - 20f, toggleW = CW - 156f - 250f;

            Begin(3);
            float a = RowAt("sound", Str.Sound, null, sideW);
            Kit.Slider(card, sliderX, a + 33, sliderW, s.sfx, v => Meta.Set(d => d.sfx = v, false), v => Meta.Set(d => d.sfx = v));
            a = RowAt("music", Str.Music, null, sideW);
            Kit.Slider(card, sliderX, a + 33, sliderW, s.music, v => Meta.Set(d => d.music = v, false), v => Meta.Set(d => d.music = v));
            a = RowAt("vibrate", Str.Haptics, null, toggleW);
            Kit.Toggle(card, CW - 204, a + 42, s.haptics, v => Meta.Set(d => d.haptics = v));

            Begin(4);
            a = RowAt("steer", Str.Steer, Str.SteerInfo, sideW);
            // 0.5 - 1 - 2 is made symmetrical: slider middle = normal.
            Kit.Slider(card, sliderX, a + 33, sliderW, Mathf.Log(s.steer, 2f) * 0.5f + 0.5f, v => Meta.Set(d => d.steer = ToSteer(v), false), v => Meta.Set(d => d.steer = ToSteer(v)));
            a = RowAt("tap", Str.TapHold, Str.TapHoldInfo, toggleW);
            Kit.Toggle(card, CW - 204, a + 42, s.tapToHold, v => Meta.Set(d => d.tapToHold = v));
            a = RowAt("motion", Str.ReducedMotion, Str.ReducedMotionInfo, toggleW);
            Kit.Toggle(card, CW - 204, a + 42, s.reducedMotion, v => Meta.Set(d => d.reducedMotion = v));
            a = RowAt("globe", Str.Language, null, 260f);
            LanguagePicker(card, a);

            Begin(1);
            a = RowAt("shield", Str.Share, Str.ShareInfo, toggleW);
            Kit.Toggle(card, CW - 204, a + 42, s.consent == Consent.Granted, v => Meta.SetConsent(v));

            Begin(store ? 2 : 1);
            if (store) { a = RowAt("heart", Str.Restore, null, CW - 260f); Link(card, a, () => Meta.RestorePurchases(n => Ui.Toast(Str.Restored(n)))); }
            a = RowAt("trash", Str.Erase, null, CW - 260f);
            Link(card, a, () => Ui.OpenSheet(() => new ConfirmSheet(Str.EraseAsk, Str.EraseInfo, Str.EraseYes, Erase)));
            Kit.Label(content, Str.Credits + "\nExample " + Application.version, 32, Theme.InkSoft, X, y, CW, 100);
        }

        static float ToSteer(float v) => Mathf.Pow(2f, (v - 0.5f) * 2f);

        void Link(Transform card, float at, Action click)
        {
            Kit.Icon(card, "chevron", Theme.InkSoft, CW - 84, at + 88, 60);
            Kit.Wrap(Kit.Node(card, "baris", 0, at, CW, 176f), click).Face = null;
        }

        void LanguagePicker(Transform card, float at)
        {
            float w = CW - 156f - 300f, x = CW - w - 36f, half = w * 0.5f;
            Kit.Box(card, "holder", x, at + 30, w, 116, 58, Theme.PaperDeep);
            for (int i = 0; i < 2; i++)
            {
                string code = i == 0 ? "id" : "en"; bool on = L.Code == code;
                var n = Kit.Node(card, code, x + half * i + 8, at + 38, half - 16, 100);
                if (on) Kit.Box(n, "select", 0, 0, half - 16, 100, 50, Theme.Teal);
                Kit.Line(n, i == 0 ? "Indonesia" : "English", 40, on ? Theme.Paper : Theme.Ink, 12, 0, half - 40, 98);
                Kit.Wrap(n, () => { if (L.Code != code) Meta.SetLanguage(code); }).Face = null;
            }
        }

        void Erase() { Meta.EraseEverything(); Ui.Flow.GoHome(); }

        protected override void OnClose() => keptScroll = content != null ? content.anchoredPosition.y : 0f;
    }
}
