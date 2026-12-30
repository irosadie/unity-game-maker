using System;
using System.Collections.Generic;
using UnityEngine;

namespace Example.UI
{
    /// <summary>
    /// One atlas for all shapes and icons so the UI is drawn in few draw calls.
    /// The picture is made by IconBaker (Editor) from distance functions; the list here decides the layout.
    /// Run `tools/unity.sh method Example.UI.EditorTools.IconBaker.Bake` after adding a name.
    /// </summary>
    public static class IconSheet
    {
        public const int Columns = 14, Rows = 7, Cell = 144, Pad = 4, Width = 2048, Height = 1024;

        public static readonly string[] Names =
        {
            // base shapes (9-slice)
            "round", "shadow", "ring", "circle", "glow",
            // buttons and marks
            "back", "close", "pause", "play", "home", "map", "hanger", "tools", "letter", "gear", "lock", "check", "replay", "chevron", "plus",
            "badge", "badge_empty", "gems", "pin", "arrow", "thumb", "star", "heart", "film", "trash", "secret",
            // settings
            "sound", "music", "vibrate", "motion", "steer", "tap", "globe", "shield",
            // tools and mission types
            "up_board", "up_canopy", "up_swoop", "up_magnet", "t_delivery", "t_landing", "t_buddies", "cat",
            // receivers
            "n_otter", "n_tapir", "n_turtle", "n_hornbill", "n_proboscis", "n_dolphin",
            // map decorations
            "d_tree", "d_bush", "d_rock", "d_lotus", "d_karst", "d_cloud", "d_boat", "d_tail", "d_light", "d_palm", "d_falls", "d_bigtree",
            // costumes: slot prefix + id
            "Fur/orange", "Fur/grey", "Fur/black", "Fur/white", "Fur/calico", "Fur/siam",
            "Board/coconut", "Board/watermelon", "Board/gems", "Board/cloud", "Board/wood",
            "Canopy/caramel", "Canopy/strawberry", "Canopy/matcha", "Canopy/sky", "Canopy/sunset", "Canopy/batik",
            "Hat/none", "Hat/courier_cap", "Hat/caping", "Hat/leaf_crown", "Hat/pilot_goggles",
            "Trail/foam", "Trail/petal", "Trail/star", "Trail/rainbow"
        };

        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static Texture2D sheet;

        /// <summary>Cell rectangle in pixels, origin bottom left.</summary>
        public static RectInt CellRect(int i) => new RectInt((i % Columns) * Cell + Pad, (i / Columns) * Cell + Pad, Cell - Pad * 2, Cell - Pad * 2);

        public static Sprite Get(string name)
        {
            if (cache.TryGetValue(name, out var s) && s != null) return s;
            if (sheet == null) sheet = Resources.Load<Texture2D>("UI/icons");
            int i = Array.IndexOf(Names, name);
            if (i < 0 || sheet == null) { Debug.LogError("Icon not found: " + name); return null; }
            var r = CellRect(i);
            int size = r.width;
            // 9-slice shapes are stretched from their middle.
            float border = i < 3 ? size * 0.5f - 1f : 0f;
            s = Sprite.Create(sheet, new Rect(r.x, r.y, r.width, r.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.one * border);
            s.name = name;
            return cache[name] = s;
        }

        /// <summary>Corner radius of the "round" sprite in atlas pixels.</summary>
        public const float RoundRadius = (Cell - Pad * 2) * 0.5f - 1f;
    }
}
