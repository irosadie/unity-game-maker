using Example.Core;
using UnityEngine;

namespace Example.UI
{
    sealed class PauseScreen : Screen_
    {
        readonly MissionDefinition mission; RectTransform card;
        public PauseScreen(MissionDefinition m) => mission = m;
        protected override int Order => 30;
        protected override void Backdrop() => Fill(Theme.Scrim);

        protected override void Build()
        {
            float w = Mathf.Min(CW, 880f), h = 1120f, pad = 56f, inner = w - pad * 2f;
            card = Kit.Card(Safe, "pause", (W - w) * 0.5f, (H - h) * 0.5f, w, h, 60, Theme.Paper, 0.3f);
            Kit.AirMail(card, 60, 0, w - 120, 18);
            Kit.Icon(card, "cat", Theme.Teal, w * 0.5f, 122, 130);
            Kit.Line(card, Str.Paused, 70, Theme.Ink, pad, 196, inner, 92, TextAnchor.MiddleCenter, true);
            if (mission != null) Kit.Line(card, Str.MissionLine(mission), 40, Theme.InkSoft, pad, 286, inner, 56);
            float y = 380f;
            Kit.TextButton(card, Str.Resume, pad, y, inner, 170, Look.Primary, () => Ui.Flow.SetPaused(false), "play", 68); y += 194f;
            Kit.TextButton(card, Str.Restart, pad, y, inner, 150, Look.Quiet, () => Ui.Flow.RestartMission(), "replay"); y += 170f;
            Kit.TextButton(card, Str.Settings, pad, y, inner, 150, Look.Quiet, () => Ui.OpenSettings(), "gear"); y += 170f;
            Kit.TextButton(card, Str.ToDock, pad, y, inner, 150, Look.Quiet, () => Ui.Flow.GoHome(), "home");
        }

        public override void Enter() { base.Enter(); Tween.Pop(card, 0f, 0.86f, 0.3f); }
    }
}
