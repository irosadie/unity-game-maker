using System.Collections.Generic;
using System.Linq;
using Example.Core;
using Example.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Example.UI
{
    /// <summary>Wardrobe: the Hero on top can be rotated, choices below. Pressing a choice tries it on at once.</summary>
    sealed class WardrobeScreen : Screen_
    {
        static readonly string[] TabIcons = { "Fur/orange", "Board/coconut", "Canopy/caramel", "Hat/courier_cap", "Trail/star" };
        static int keptTab;
        internal int Tab { get => keptTab; set => keptTab = value; }
        RectTransform panel, body; Text balance; readonly List<Image> tabBacks = new List<Image>(); readonly List<Text> tabTexts = new List<Text>();
        CosmeticItem picked; float orbit, bodyTop; RectTransform hint;

        protected override void Build()
        {
            var pad = Kit.Node(Root, "rotate", 0, 0, Ui.CanvasSize.x, Ui.CanvasSize.y); pad.gameObject.AddComponent<Touch>(); pad.SetAsFirstSibling();
            pad.gameObject.AddComponent<DragPad>().Dragged = d => { orbit += d * 260f; Ui.Flow.SetWardrobeView(true, orbit); if (hint != null) { Object.Destroy(hint.gameObject); hint = null; } };

            Kit.Round(Safe, "back", M, 28, 120, Ui.Back);
            balance = Kit.PillFit(Safe, "gems", Color.white, L.Num(Meta.Gem), W - M, 34, 108, true).text;

            bool wide = H < 2000f;
            float h = wide ? 830f : 1010f, w = PanelW;
            panel = Kit.Node(Safe, "choices", (W - w) * 0.5f, H - h, w, h);
            Kit.Card(panel, "alas", 0, 0, w, h + 160f, 64, Theme.Paper, 0.28f); panel.gameObject.AddComponent<Touch>();

            hint = Kit.Card(Safe, "hint", (W - 480) * 0.5f, H - h - 108, 480, 76, 38, Theme.Paper, 0.16f);
            var say = Kit.Line(hint, Str.DragHint, 36, Theme.Ink, 92, 0, 370, 74, TextAnchor.MiddleLeft);
            float left = (480f - 64f - say.preferredWidth) * 0.5f; Kit.Place(say.rectTransform, left + 64f, 0, say.preferredWidth + 2f, 74); Kit.Icon(hint, "steer", Theme.Teal, left + 24f, 38, 48);

            bool store = Meta.Store.Available; int tabs = store ? 6 : 5;
            if (keptTab >= tabs) keptTab = 0;
            float tw = (w - 48f) / tabs;
            for (int i = 0; i < tabs; i++)
            {
                int n = i; var t = Kit.Node(panel, "tab" + i, 24 + i * tw, 22, tw, 164);
                tabBacks.Add(Kit.Box(t, "select", 6, 0, tw - 12, 164, 40, Theme.TealSoft));
                Kit.Icon(t, i < 5 ? TabIcons[i] : "heart", i < 5 ? Color.white : Theme.Rose, tw * 0.5f, 62, 88);
                tabTexts.Add(Kit.Line(t, i < 5 ? Str.SlotName((Slot)i) : Str.Packs, 34, Theme.Ink, 6, 110, tw - 12, 48));
                Kit.Wrap(t, () => Select(n)).Face = null;
            }
            bodyTop = 204f; body = Kit.Node(panel, "content", 0, bodyTop, w, h - bodyTop);
            Ui.Flow.SetWardrobeView(true, orbit);
            Select(keptTab);
        }

        void Select(int tab)
        {
            keptTab = tab;
            for (int i = 0; i < tabBacks.Count; i++) { tabBacks[i].enabled = i == tab; tabTexts[i].color = i == tab ? Theme.Ink : Theme.InkSoft; }
            picked = tab < 5 ? Cosmetics.Find((Slot)tab, Cosmetics.Get(Meta.Data.loadout, (Slot)tab)) : null;
            Ui.Flow.PreviewCosmetics(Meta.Loadout);
            Fill();
        }

        void Fill()
        {
            foreach (Transform t in body) Object.Destroy(t.gameObject);
            if (keptTab < 5) Items(); else Packs();
            balance.text = L.Num(Meta.Gem);
        }

        void Items()
        {
            float w = body.sizeDelta.x, h = body.sizeDelta.y, inner = w - M * 2f;
            var list = Cosmetics.In((Slot)keptTab).ToList();
            int cols = H < 2000f ? 6 : 3; float Gap = cols == 3 ? 20f : 14f;
            float cw = (inner - Gap * (cols - 1)) / cols, nameH = cols == 3 ? 50f : 88f, ch = 220f + nameH;
            for (int i = 0; i < list.Count; i++)
            {
                var item = list[i]; bool on = picked != null && item.id == picked.id, own = Meta.Owns(item), worn = Meta.Wearing(item);
                var c = Kit.Node(body, item.id, M + (i % cols) * (cw + Gap), (i / cols) * (ch + Gap), cw, ch);
                if (on) Kit.Box(c, "frame", -7, -7, cw + 14, ch + 14, 47, Theme.Teal);
                Kit.Box(c, "alas", 0, 0, cw, ch, 40, on ? Theme.Paper : Theme.PaperDeep);
                Kit.Icon(c, item.Key, Color.white, cw * 0.5f, 82, 136);
                if (cols == 3) Kit.Line(c, item.Name, 36, Theme.Ink, 10, 154, cw - 20, nameH); else Kit.Words(Kit.Label(c, item.Name, 34, Theme.Ink, 4, 154, cw - 8, nameH));
                Status(c, item, own, worn, cw, 156f + nameH);
                Kit.Wrap(c, () => Pick(item));
            }
            Action(M, h - 208f, inner);
        }

        void Status(Transform c, CosmeticItem item, bool own, bool worn, float w, float y)
        {
            string text, icon; Color tint = Theme.Teal;
            if (worn) { icon = "check"; text = L.Pick("In use", "On"); }
            else if (own) { Kit.Line(c, Str.Owned, 34, Theme.InkSoft, 10, y, w - 20, 48); return; }
            else if (item.gems > 0) { icon = "gems"; tint = Color.white; text = L.Num(item.gems); }
            else if (item.badges > 0) { icon = "badge"; tint = Theme.Rose; text = item.badges.ToString(); }
            else { icon = "cat"; text = item.buddies.ToString(); }
            float ic = w < 200f ? 34f : 42f, off = ic + (w < 200f ? 4f : 10f);
            var t = Kit.Line(c, text, 36, Theme.Ink, 0, y, w - off - 20f, 48, TextAnchor.MiddleLeft);
            float tw = t.preferredWidth, start = (w - tw - off) * 0.5f;
            Kit.Place(t.rectTransform, start + off, y, tw + 2f, 48f); Kit.Icon(c, icon, tint, start + ic * 0.5f, y + 24f, ic);
        }

        void Pick(CosmeticItem item)
        {
            picked = item;
            Ui.Flow.PreviewCosmetics(Cosmetics.With(Meta.Loadout, item.slot, item.id));
            Fill();
        }

        void Action(float x, float y, float w)
        {
            if (picked == null) return;
            var item = picked; UiButton b = null;
            if (Meta.Wearing(item)) { Info("check", Theme.Teal, Str.Wearing, w); return; }
            if (Meta.Owns(item)) { Kit.TextButton(body, Str.Wear, x, y, w, 164, Look.Primary, () => { Meta.Equip(item); Fill(); }, "check", 64); return; }
            if (Meta.Trying(item)) { Info("check", Theme.Teal, Str.TryReady, w); return; }
            bool tryAd = Meta.CanOfferAd; float main = tryAd ? w * 0.6f : w;
            if (item.gems > 0)
                b = Kit.TextButton(body, Str.Buy(item.gems), x, y, main, 164, Meta.Gem >= item.gems ? Look.Primary : Look.Quiet, () => Buy(item, b), "gems", 54);
            else Info(item.badges > 0 ? "badge" : "cat", item.badges > 0 ? Theme.Rose : Theme.Teal, item.badges > 0 ? Str.NeedBadge(Meta.TotalBadges, item.badges) : Str.NeedBuddy(Meta.Data.buddies.Count, item.buddies), main);
            if (tryAd) Kit.TextButton(body, Str.TryOnce, x + main + 20, y, w - main - 20, 164, Look.Quiet, () => Meta.TryCosmetic(item, ok => { if (ok && Root != null) { Ui.Toast(Str.TryReady); Fill(); Ui.Flow.PreviewCosmetics(Meta.Loadout); } }), "film", 42);

            void Info(string icon, Color tint, string text, float iw)
            {
                Kit.Box(body, "description", x, y, iw, 152, 50, Theme.TealSoft); Kit.Icon(body, icon, tint, x + 70, y + 76, 72);
                var t = Kit.Label(body, text, 42, Theme.Ink, x + 126, y, iw - 156, 152, TextAnchor.MiddleLeft);
                while (t.fontSize > 32 && t.preferredHeight > 130f) t.fontSize -= 2;
            }
        }

        void Buy(CosmeticItem item, UiButton b)
        {
            var r = Meta.BuyCosmetic(item);
            if (r == BuyResult.Ok) { Fill(); Tween.Pop(balance.transform, 0f, 1.2f, 0.25f); }
            else if (r == BuyResult.NotEnough) { b.Refuse(); Ui.Toast(Str.Short(item.gems - Meta.Gem), "gems"); }
        }

        void Packs()
        {
            float w = body.sizeDelta.x, inner = w - M * 2f, h = body.sizeDelta.y - 20f;
            const float RowH = 268f, Gap = 20f;
            var (_, content) = Kit.Scroll(body, 0, 0, w, h, Products.All.Length * (RowH + Gap) + 20f);
            for (int i = 0; i < Products.All.Length; i++)
            {
                var p = Products.All[i]; bool own = Meta.Purchased(p);
                var c = Kit.Node(content, p.id, M, i * (RowH + Gap), inner, RowH);
                Kit.Box(c, "alas", 0, 0, inner, RowH, 44, Theme.PaperDeep);
                Kit.Line(c, p.Name, 50, Theme.Ink, 36, 14, inner - 72, 66, TextAnchor.MiddleLeft, true);
                if (p.supporter) Kit.Line(c, Str.SupporterPerk, 34, Theme.InkSoft, 36, 72, inner - 72, 46, TextAnchor.MiddleLeft);
                float iy = p.supporter ? 190f : 170f, size = p.supporter ? 118f : 140f;
                for (int k = 0; k < p.items.Length; k++) Kit.Icon(c, p.items[k], Color.white, 36 + size * 0.5f + k * (size + 14f), iy, size);
                if (own) { Kit.Box(c, "owned", inner - 320, RowH - 136, 284, 104, 52, Theme.TealSoft); Kit.Icon(c, "check", Theme.Teal, inner - 262, RowH - 84, 48); Kit.Line(c, Str.Owned, 40, Theme.Ink, inner - 226, RowH - 136, 170, 104, TextAnchor.MiddleLeft); }
                else Kit.TextButton(c, Meta.Store.Price(p.id), inner - 320, RowH - 150, 290, 128, Look.Teal, () => Meta.Purchase(p, s => { if (s == PurchaseStatus.Purchased && Root != null) { Ui.Toast(Str.Thanks, "heart"); Fill(); } }), null, 48);
            }
        }

        public override void Enter() { base.Enter(); Tween.Slide(panel, panel.anchoredPosition + Vector2.down * 500f, 0.34f); }

        protected override void OnClose()
        {
            // Things that were only tried on are taken off again.
            Ui.Flow.PreviewCosmetics(Meta.Loadout);
            Ui.Flow.SetWardrobeView(false, 0f);
        }
    }
}
