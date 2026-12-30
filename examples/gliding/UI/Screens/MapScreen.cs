using Example.Core;
using Example.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Example.UI
{
    /// <summary>The map: one river seen from above, flowing from the forest, through the lake, to the sea.</summary>
    sealed class MapScreen : Screen_
    {
        const float StopGap = 330f, HeadH = 520f, Tail = 260f;
        static readonly RiverGraphic.Look[] Looks =
        {
            L3("BBD6A2", "D9E3B6", "79BFC4", "8CCBCD"), L3("C6D8DC", "E4ECEA", "86B9D6", "9AC8E0"), L3("F1D3A6", "FBE7C4", "5FA3B8", "72B3C4")
        };
        static RiverGraphic.Look L3(string land, string bank, string water, string light) => new RiverGraphic.Look { land = Theme.Hex(land), bank = Theme.Hex(bank), water = Theme.Hex(water), light = Theme.Hex(light) };

        ScrollRect scroll; RectTransform content, bob; float total, bobY, time;
        readonly float[] starts = new float[WorldIds.Count];
        float swing;

        float StartOf(int world) => 190f + (world - 1) * (HeadH + WorldIds.MissionsPerWorld * StopGap);
        float StopY(int world, int index) => StartOf(world) + HeadH + (index - 0.5f) * StopGap;
        float CenterAt(float y) => Mathf.Sin(y * 0.0046f + 0.6f) * swing + Mathf.Sin(y * 0.0021f) * swing * 0.3f;
        float HalfAt(float y)
        {
            float w3 = Mathf.InverseLerp(starts[2] - 200f, starts[2] + 900f, y), w2 = Mathf.InverseLerp(starts[1] - 200f, starts[1] + 500f, y);
            return Mathf.Lerp(Mathf.Lerp(128f, 178f, Mathf.SmoothStep(0, 1, w2)), W * 0.36f, Mathf.SmoothStep(0, 1, w3)) + Mathf.Sin(y * 0.011f) * 14f;
        }

        protected override void Backdrop() => Fill(Looks[0].land);

        protected override void Build()
        {
            swing = Mathf.Min(W * 0.24f, 300f);
            total = StartOf(3) + HeadH + WorldIds.MissionsPerWorld * StopGap + Tail;
            for (int i = 0; i < starts.Length; i++) starts[i] = StartOf(i + 1);

            var area = Ui.CanvasSize;
            (scroll, content) = Kit.Scroll(Root, 0, 0, area.x, area.y, total, false);
            content.gameObject.AddComponent<Canvas>(); content.gameObject.AddComponent<GraphicRaycaster>();
            var river = Kit.Node(content, "river", 0, 0, area.x, total).gameObject.AddComponent<RiverGraphic>();
            river.raycastTarget = false; river.Starts = starts; river.Looks = Looks; river.Center = CenterAt; river.Half = HalfAt;

            float mid = area.x * 0.5f;
            Decorate(area.x, mid);
            var suggested = Meta.Suggested();
            for (int w = 1; w <= WorldIds.Count; w++)
            {
                WorldHead(w, mid);
                for (int i = 1; i <= WorldIds.MissionsPerWorld; i++) Stop(w, i, mid, suggested);
            }

            // The header floats above the map, on its own canvas so scrolled content does not cover it.
            var over = Safe.gameObject.AddComponent<Canvas>(); over.overrideSorting = true; over.sortingOrder = Order + 1; Safe.gameObject.AddComponent<GraphicRaycaster>();
            Kit.Round(Safe, "back", M, 28, 120, Ui.Back);
            var title = Kit.Card(Safe, "title", M + 148, 34, 250, 108, 54, Theme.Paper, 0.2f);
            Kit.Line(title, Str.Map, 60, Theme.Ink, 20, 0, 210, 106, TextAnchor.MiddleCenter, true);
            Kit.PillFit(Safe, "badge", Theme.Rose, Meta.TotalBadges + "/90", W - M, 34, 108, true);

            FocusOn(suggested != null ? StopY(suggested.world, suggested.index) : 0f);
        }

        internal void FocusOn(float y)
        {
            float max = Mathf.Max(0f, total - Ui.CanvasSize.y);
            content.anchoredPosition = new Vector2(content.anchoredPosition.x, Mathf.Clamp(y - Ui.CanvasSize.y * 0.52f, 0f, max));
        }
        internal void FocusWorld(int w) => FocusOn(StartOf(w) + 700f);

        void WorldHead(int w, float mid)
        {
            const float CardW = 820f;
            bool open = Meta.WorldUnlocked(w); int have = Meta.WorldBadges(w); var info = Meta.LockOf(w, 1); bool counting = info.kind == LockKind.WorldBadges;
            float y = StartOf(w) + 70f, h = open ? 210f : counting ? 330f : 260f;
            var c = Kit.Card(content, "world" + w, mid - CardW * 0.5f, y, CardW, h, 48, Theme.Paper, 0.2f);
            Kit.AirMail(c, 48, 0, CardW - 96, 14);
            Kit.Line(c, Str.World(w), 68, Theme.Ink, 40, 34, CardW - 80, 86, TextAnchor.MiddleCenter, true);
            if (open) { Kit.Line(c, Str.BadgesOf(have, 30), 42, Theme.InkSoft, 40, 122, CardW - 80, 60); return; }
            Kit.Icon(c, "lock", Theme.Teal, 86, 178, 70);
            Kit.Label(c, Str.Lock(info), 40, Theme.Ink, 146, 122, CardW - 186, 112, TextAnchor.MiddleLeft);
            if (!counting) return;
            float barW = CardW - 96f, k = Mathf.Clamp01(info.have / (float)info.need);
            Kit.Box(c, "rel", 48, 262, barW, 26, 13, Theme.Line);
            if (k > 0f) Kit.Box(c, "content", 48, 262, Mathf.Max(26f, barW * k), 26, 13, Theme.Teal);
        }

        void Stop(int w, int i, float mid, MissionDefinition suggested)
        {
            string id = MetaService.MissionId(w, i); var def = Meta.Def(id); var locked = Meta.LockOf(w, i);
            float y = StopY(w, i), x = mid + CenterAt(y); bool done = Meta.Completed(id), here = suggested != null && suggested.id == id;
            float size = here ? 184f : 156f;
            var n = Kit.Node(content, id, x - size * 0.5f, y - size * 0.5f, size, size);
            var shade = Theme.Ink; shade.a = 0.26f; Kit.Box(n, "shadow", -24, -10, size + 48, size + 48, size, shade, "shadow");
            Kit.Box(n, "edge", 0, 0, size, size, size, Color.white);
            Kit.Box(n, "content", 13, 13, size - 26, size - 26, size, here ? Theme.Orange : done ? Theme.Teal : locked.Open ? Theme.Paper : Theme.PaperDeep);
            if (locked.Open || done) Kit.Line(n, i.ToString(), here ? 88 : 72, done && !here ? Theme.Paper : Theme.Ink, 0, -2, size, size, TextAnchor.MiddleCenter, true);
            else Kit.Icon(n, "lock", Theme.InkSoft, size * 0.5f, size * 0.5f - 2, 72);

            if (done)
            {
                var tag = Kit.Card(content, "badges", x - 100, y + size * 0.5f + 6, 200, 66, 33, Theme.Paper, 0.14f);
                Kit.Badges(tag, Meta.BadgeBits(id), 100, 33, 46, 10);
            }
            if (here)
            {
                bob = Kit.Node(content, "hero", x - 74, y - size * 0.5f - 178, 148, 166); bobY = bob.anchoredPosition.y;
                Kit.Icon(bob, "pin", Color.white, 74, 90, 196); Kit.Icon(bob, "circle", Theme.TealSoft, 74, 68, 112); Kit.Icon(bob, "Fur/" + Meta.Data.loadout.fur, Color.white, 74, 68, 104);
            }
            Kit.Wrap(n, () => Ui.OpenSheet(() => new MissionSheet(w, i, def, locked)));
        }

        void Decorate(float width, float mid)
        {
            string[][] sets = { new[] { "d_tree", "d_bush", "d_tree", "d_rock", "d_bush", "d_tree" }, new[] { "d_karst", "d_bush", "d_karst", "d_rock", "d_cloud", "d_bush" }, new[] { "d_palm", "d_rock", "d_palm", "d_bush", "d_palm", "d_rock" } };
            // Decorations typical of a world in fixed places, the rest scattered with a random that is always the same.
            var rnd = new System.Random(41);
            float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            for (float y = 60f; y < total - 40f; y += 132f)
            {
                int w = y < starts[1] ? 0 : y < starts[2] ? 1 : 2;
                foreach (int side in new[] { -1, 1 })
                {
                    float s = R(120f, 210f), edge = mid + CenterAt(y) + side * (HalfAt(y) + 60f + s * 0.5f), far = side < 0 ? -20f : width + 20f;
                    if ((far - edge) * side < 0f) continue;
                    float x = Mathf.Lerp(edge, far, R(0f, 1f));
                    if (NearHead(y)) x = Mathf.Lerp(edge, far, 0.96f);
                    Kit.Icon(content, sets[w][rnd.Next(sets[w].Length)], Color.white, x, y + R(-40f, 40f), s);
                }
                if (w == 0 && rnd.Next(5) == 0 && !NearHead(y)) Kit.Icon(content, "d_lotus", Color.white, mid + CenterAt(y) + R(-0.8f, 0.8f) * HalfAt(y), y, 74f);
            }
            Special(1, 2.5f, "d_bigtree", 340f); Special(1, 7.5f, "d_bigtree", 300f);
            Special(2, 3.5f, "d_karst", 340f); Special(2, 6.5f, "d_karst", 300f); Special(2, 9f, "d_cloud", 320f);
            Water(3, 2.5f, "d_boat", 230f); Water(3, 5.5f, "d_tail", 230f); Special(3, 8.5f, "d_light", 270f);

            bool NearHead(float y) { foreach (float s in starts) if (y > s - 60f && y < s + 440f) return true; return false; }
            void Special(int w, float i, string icon, float size)
            {
                float y = StopY(w, 1) + (i - 1f) * StopGap, c = CenterAt(y); int side = c > 0f ? -1 : 1;
                Kit.Icon(content, icon, Color.white, Mathf.Clamp(mid + c + side * (HalfAt(y) + size * 0.52f), size * 0.36f, width - size * 0.36f), y, size);
            }
            void Water(int w, float i, string icon, float size)
            {
                float y = StopY(w, 1) + (i - 1f) * StopGap, c = CenterAt(y); int side = c > 0f ? -1 : 1;
                Kit.Icon(content, icon, Color.white, mid + c + side * HalfAt(y) * 0.6f, y, size);
            }
        }

        public override void Tick(float dt)
        {
            if (bob == null || Tween.Reduced) return;
            time += dt; bob.anchoredPosition = new Vector2(bob.anchoredPosition.x, bobY + Mathf.Abs(Mathf.Sin(time * 2.6f)) * 16f);
        }
    }
}
