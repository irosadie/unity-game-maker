using System.Linq;
using Acuan.Core;
using Acuan.Meta;
using UnityEngine;

namespace Acuan.UI
{
    /// <summary>Dermaga. Bagian tengah dibiarkan kosong untuk Tokoh dan anak kucing.</summary>
    sealed class HomeScreen : Screen_
    {
        RectTransform top, bottom;

        protected override void Build()
        {
            top = Kit.Node(Safe, "atas", 0, 0, W, 200); bottom = Kit.Node(Safe, "bawah", 0, 0, W, H);
            float after = M + Kit.PillFit(top, "fish", Color.white, L.Num(Meta.Fish), M, 34, 108).root.sizeDelta.x + 24f;
            var kittens = Kit.PillFit(top, "cat", Theme.Teal, $"{Meta.Data.kittens.Count}/{KittenIds.All.Length}", after, 34, 108);
            Kit.Wrap(kittens.root, () => Ui.Open(Page.Album));
            Kit.Round(top, "gear", W - M - 120, 28, 120, () => Ui.OpenSettings());

            const float TileH = 196f, Gap = 24f, PlayH = 196f;
            float tileY = H - 36f - TileH, w = (CW - Gap * 3f) / 4f;
            Tile(0, "map", Str.Map, () => Ui.Open(Page.Map), null);
            Tile(1, "hanger", Str.Wardrobe, () => Ui.Open(Page.Wardrobe), null);
            bool canUpgrade = Enumerable.Range(0, Economy.UpgradeCount).Any(i => Meta.Level((Upgrade)i) < Economy.MaxLevel && Meta.NextCost((Upgrade)i) <= Meta.Fish);
            Tile(2, "tools", Str.Tools, () => Ui.Open(Page.Tools), canUpgrade ? "arrow" : null);
            Tile(3, "letter", Str.Letter, () => Ui.OpenSheet(() => new DailySheet()), Meta.Daily.done ? "check" : "text");

            void Tile(int i, string icon, string label, System.Action click, string badge)
            {
                var b = Kit.Button(bottom, icon, X + i * (w + Gap), tileY, w, TileH, Look.Paper, click, 44f);
                Kit.Icon(b.Face, icon, Theme.Teal, w * 0.5f, 72, 92);
                Kit.Line(b.Face, label, 38, Theme.Ink, 10, 122, w - 20, 54);
                if (badge == null) return;
                float bw = badge == "text" ? 104f : 60f;
                var mark = Kit.Box(b.Face, "tanda", w - bw + 10, -20, bw, 60, 30, badge == "text" ? Theme.Rose : Theme.Teal);
                if (badge == "text") { mark.color = Theme.Hex("B9434F"); Kit.Line(mark.transform, Str.New, 32, Color.white, 6, 0, bw - 12, 58); }
                else Kit.Icon(mark.transform, badge, Theme.Paper, 30, 30, 38);
            }

            var next = Meta.Suggested();
            var play = Kit.Button(bottom, "meluncur", X, tileY - PlayH - 34, CW, PlayH, Look.Primary, () => { if (next != null) Ui.StartMission(next.id); }, 70f);
            var stamp = Kit.Node(play.Face, "tujuan", 34, 22, 140, 140);
            Kit.Box(stamp, "alas", 0, 0, 140, 140, 70, Theme.Paper);
            if (next != null) Kit.Icon(stamp, "n_" + next.recipient, Color.white, 70, 70, 118);
            Kit.Line(play.Face, Str.Play, 84, Theme.Ink, 200, 18, CW - 300, 96, TextAnchor.MiddleLeft, true);
            if (next != null) Kit.Line(play.Face, Str.MissionLine(next), 38, Theme.Ink, 202, 112, CW - 320, 50, TextAnchor.MiddleLeft);
            Kit.Icon(play.Face, "chevron", Theme.Ink, CW - 80, (PlayH - 12) * 0.5f, 84);
        }

        public override void Enter()
        {
            base.Enter();
            Tween.Slide(top, top.anchoredPosition + Vector2.up * 120f);
            Tween.Slide(bottom, bottom.anchoredPosition + Vector2.down * 200f);
        }
    }
}
