using Acuan.Core;
using UnityEngine;

namespace Acuan.UI
{
    /// <summary>Nyawa habis: coba lagi atau kembali ke dermaga.</summary>
    sealed class FailScreen : Screen_
    {
        readonly MissionDefinition mission; RectTransform card;
        public FailScreen(MissionDefinition m) => mission = m;

        protected override void Build()
        {
            float w = Mathf.Min(CW, 960f), h = 700f, pad = 56f, inner = w - pad * 2f;
            card = Kit.Card(Safe, "gagal", (W - w) * 0.5f, H - h - 40f, w, h, 60, Theme.Paper, 0.3f);
            Kit.Icon(card, "heart", Theme.Line, w * 0.5f, 100, 130);
            Kit.Line(card, Str.Failed, 76, Theme.Ink, pad, 180, inner, 92, TextAnchor.MiddleCenter, true);
            Kit.Line(card, Str.FailedHint, 38, Theme.InkSoft, pad, 276, inner, 56);
            Kit.TextButton(card, Str.PlayAgain, pad, 362, inner, 164, Look.Primary, () => Ui.Flow.RestartMission(), "replay", 66);
            Kit.TextButton(card, Str.Dock, pad, 552, inner, 130, Look.Quiet, () => Ui.Flow.GoHome(), "home", 46);
        }

        public override void Enter() { base.Enter(); Tween.Slide(card, card.anchoredPosition + Vector2.down * 600f, 0.35f); }
    }
}
