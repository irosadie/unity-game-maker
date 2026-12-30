using System.Collections.Generic;
using Example.Core;
using Example.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Example.UI
{
    /// <summary>Buddy Album. The ones not found yet tell you in which mission to look.</summary>
    sealed class AlbumScreen : Screen_
    {
        Text name, trait; Image portrait;
        protected override void Backdrop() => Fill(Theme.PaperDeep);

        protected override void Build()
        {
            Header(Str.Album, false);
            Kit.Line(Safe, Str.AlbumNote, 40, Theme.InkSoft, X, 164, CW, 60, TextAnchor.MiddleLeft);
            var owned = new HashSet<string>(Meta.Data.buddies);
            const float InfoH = 220f, Gap = 20f;
            const int Cols = 5;
            float top = 250f, viewH = H - top - InfoH - 72f, cell = (CW - 40f - Gap * (Cols - 1)) / Cols;
            int rows = (BuddyIds.All.Length + Cols - 1) / Cols;
            float cellH = Mathf.Clamp((viewH - 40f) / rows - Gap, 214f, 262f), mid = (cellH - 214f) * 0.4f;
            var (_, content) = Kit.Scroll(Safe, X, top, CW, viewH, rows * (cellH + Gap) + 40f);
            for (int i = 0; i < BuddyIds.All.Length; i++)
            {
                string id = BuddyIds.All[i]; bool has = owned.Contains(id);
                var c = Kit.Node(content, id, 20 + (i % Cols) * (cell + Gap), 16 + (i / Cols) * (cellH + Gap), cell, cellH);
                Kit.Box(c, "alas", 0, 0, cell, cellH, 36, has ? Theme.Paper : Theme.Line);
                if (has)
                {
                    Kit.Box(c, "circle", cell * 0.5f - 62, 18 + mid, 124, 124, 62, Theme.Teal);
                    Kit.Icon(c, "cat", Theme.Hex(BuddyBook.Color(id)), cell * 0.5f, 80 + mid, 100);
                    Kit.Line(c, BuddyBook.Name(id), 34, Theme.Ink, 6, 148 + mid * 1.6f, cell - 12, 52);
                }
                else { Kit.Icon(c, "cat", Theme.Hex("BBAE8E"), cell * 0.5f, 88 + mid, 104); Kit.Line(c, "?", 40, Theme.InkSoft, 6, 148 + mid * 1.6f, cell - 12, 52, TextAnchor.MiddleCenter, true); }
                Kit.Wrap(c, () => Show(id, has));
            }

            var info = Kit.Card(Safe, "story", X, H - InfoH - 36f, CW, InfoH, 48, Theme.Paper, 0.2f);
            Kit.Box(info, "circle", 36, 36, 148, 148, 74, Theme.Teal);
            portrait = Kit.Icon(info, "cat", Theme.Paper, 110, 109, 118);
            name = Kit.Line(info, "", 58, Theme.Ink, 216, 30, CW - 250, 78, TextAnchor.MiddleLeft, true);
            trait = Kit.Label(info, "", 42, Theme.InkSoft, 216, 104, CW - 250, 96, TextAnchor.UpperLeft);
            string first = Meta.Data.buddies.Count > 0 ? Meta.Data.buddies[Meta.Data.buddies.Count - 1] : BuddyIds.All[0];
            Show(first, owned.Contains(first));
        }

        void Show(string id, bool has)
        {
            name.text = has ? BuddyBook.Name(id) : "?";
            portrait.color = has ? Theme.Hex(BuddyBook.Color(id)) : Theme.TealLip;
            string text = Str.AlbumUnknown;
            if (has) text = BuddyBook.Trait(id);
            else foreach (var m in MissionCatalog.All)
            {
                bool here = m.secret != null && m.secret.id == id;
                if (!here && m.buddies != null) foreach (var k in m.buddies) here |= k.id == id;
                if (here) { text = Str.AlbumHidden(m.world, m.index); break; }
            }
            trait.text = text;
        }
    }
}
