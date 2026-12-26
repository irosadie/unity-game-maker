using Acuan.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Acuan.UI
{
    /// <summary>Peningkatan alat: empat kartu, sepuluh tingkat, satu tombol beli per kartu.</summary>
    sealed class ToolsScreen : Screen_
    {
        static readonly string[] Icons = { "up_board", "up_canopy", "up_swoop", "up_magnet" };
        Text balance; RectTransform list;

        protected override void Backdrop() => Fill(Theme.PaperDeep);

        protected override void Build()
        {
            balance = Header(Str.Tools, true);
            Kit.Label(Safe, Str.ToolsNote, 38, Theme.InkSoft, X, 172, CW, 100, TextAnchor.MiddleLeft);
            list = Kit.Node(Safe, "daftar", 0, 0, W, H);
            Cards();
        }

        void Cards()
        {
            // Kartu meninggi di layar panjang supaya ruangnya terpakai.
            float gap = 28f, h = Mathf.Clamp((H - 300f - 60f) / Economy.UpgradeCount - gap, 344f, 430f);
            for (int i = 0; i < Economy.UpgradeCount; i++) Card((Upgrade)i, 300f + i * (h + gap), h);
        }

        void Card(Upgrade u, float y, float h)
        {
            int level = Meta.Level(u); bool full = level >= Economy.MaxLevel;
            var c = Kit.Card(list, u.ToString(), X, y, CW, h, 48, Theme.Paper, 0.14f);
            Kit.Box(c, "alas", 32, 32, 148, 148, 42, Theme.Teal); Kit.Icon(c, Icons[(int)u], Theme.Paper, 106, 106, 104);
            Kit.Line(c, Str.UpName(u), 58, Theme.Ink, 210, 26, 400, 74, TextAnchor.MiddleLeft, true);
            Kit.Line(c, Str.UpInfo(u), 40, Theme.InkSoft, 210, 96, CW - 242, 54, TextAnchor.MiddleLeft);
            string value = full ? Str.UpValue(u, level) : Str.UpValue(u, level) + "  →  " + Str.UpValue(u, level + 1);
            Kit.Line(c, value.Replace("→", ">"), 40, Theme.Teal, 210, 148, CW - 242, 50, TextAnchor.MiddleLeft);

            const float BW = 330f;
            float pw = CW - 64f - BW - 40f, step = pw / Economy.MaxLevel;
            Kit.Line(c, Str.Level(level), 36, Theme.InkSoft, 36, h - 128, pw, 48, TextAnchor.MiddleLeft);
            for (int k = 0; k < Economy.MaxLevel; k++)
            {
                bool on = k < level;
                Kit.Box(c, "tingkat", 36 + k * step, h - 70, step - 8, on ? 30 : 30, 12, on ? Theme.Teal : Theme.Line);
            }
            if (full)
            {
                Kit.Box(c, "penuh", CW - 32 - BW, h - 142, BW, 110, 55, Theme.TealSoft);
                Kit.Icon(c, "check", Theme.Teal, CW - 32 - BW + 56, h - 87, 48);
                Kit.Line(c, Str.MaxLevel, 38, Theme.Ink, CW - 32 - BW + 90, h - 142, BW - 110, 110, TextAnchor.MiddleLeft);
                return;
            }
            int cost = Meta.NextCost(u); bool can = Meta.Fish >= cost;
            UiButton b = null;
            b = Kit.TextButton(c, L.Num(cost), CW - 32 - BW, h - 156, BW, 132, can ? Look.Teal : Look.Quiet, () => Buy(u, level, b), "fish", 56);
        }

        void Buy(Upgrade u, int level, UiButton b)
        {
            switch (Meta.BuyUpgrade(u, level))
            {
                case BuyResult.Ok:
                    foreach (Transform t in list) Object.Destroy(t.gameObject);
                    Cards();
                    balance.text = L.Num(Meta.Fish);
                    Tween.Pop(list.GetChild(list.childCount - Economy.UpgradeCount + (int)u), 0f, 0.96f, 0.3f);
                    break;
                case BuyResult.NotEnough: b.Refuse(); Ui.Toast(Str.Short(Meta.NextCost(u) - Meta.Fish), "fish"); break;
            }
        }
    }
}
