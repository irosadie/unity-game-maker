using System;
using System.Collections.Generic;
using UnityEngine;

namespace Acuan.UI
{
    /// <summary>
    /// Satu atlas untuk semua bentuk dan ikon supaya UI tergambar dalam sedikit draw call.
    /// Gambarnya dibuat IconBaker (Editor) dari fungsi jarak; daftar di sini menentukan letaknya.
    /// Jalankan `tools/unity.sh method Acuan.UI.EditorTools.IconBaker.Bake` setelah menambah nama.
    /// </summary>
    public static class IconSheet
    {
        public const int Columns = 14, Rows = 7, Cell = 144, Pad = 4, Width = 2048, Height = 1024;

        public static readonly string[] Names =
        {
            // bentuk dasar (9 potong)
            "round", "shadow", "ring", "circle", "glow",
            // tombol dan tanda
            "back", "close", "pause", "play", "home", "map", "hanger", "tools", "letter", "gear", "lock", "check", "replay", "chevron", "plus",
            "paw", "paw_empty", "fish", "pin", "arrow", "thumb", "star", "heart", "film", "trash", "secret",
            // pengaturan
            "sound", "music", "vibrate", "motion", "steer", "tap", "globe", "shield",
            // alat dan jenis misi
            "up_board", "up_canopy", "up_swoop", "up_magnet", "t_delivery", "t_landing", "t_kittens", "cat",
            // penerima
            "n_berang", "n_tapir", "n_penyu", "n_enggang", "n_bekantan", "n_lumba",
            // hiasan peta
            "d_tree", "d_bush", "d_rock", "d_lotus", "d_karst", "d_cloud", "d_boat", "d_tail", "d_light", "d_palm", "d_falls", "d_bigtree",
            // kostum: awalan slot + id
            "Fur/oranye", "Fur/abu", "Fur/hitam", "Fur/putih", "Fur/belang_tiga", "Fur/siam",
            "Board/kelapa", "Board/semangka", "Board/ikan", "Board/awan", "Board/kayu",
            "Canopy/karamel", "Canopy/stroberi", "Canopy/matcha", "Canopy/langit", "Canopy/senja", "Canopy/batik",
            "Hat/none", "Hat/topi_kurir", "Hat/caping", "Hat/mahkota_daun", "Hat/kacamata_pilot",
            "Trail/buih", "Trail/kelopak", "Trail/bintang", "Trail/pelangi"
        };

        static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();
        static Texture2D sheet;

        /// <summary>Kotak sel dalam piksel, asal kiri bawah.</summary>
        public static RectInt CellRect(int i) => new RectInt((i % Columns) * Cell + Pad, (i / Columns) * Cell + Pad, Cell - Pad * 2, Cell - Pad * 2);

        public static Sprite Get(string name)
        {
            if (cache.TryGetValue(name, out var s) && s != null) return s;
            if (sheet == null) sheet = Resources.Load<Texture2D>("UI/icons");
            int i = Array.IndexOf(Names, name);
            if (i < 0 || sheet == null) { Debug.LogError("Ikon tidak ada: " + name); return null; }
            var r = CellRect(i);
            int size = r.width;
            // Bentuk 9 potong diregangkan dari tengahnya.
            float border = i < 3 ? size * 0.5f - 1f : 0f;
            s = Sprite.Create(sheet, new Rect(r.x, r.y, r.width, r.height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.one * border);
            s.name = name;
            return cache[name] = s;
        }

        /// <summary>Jari-jari sudut sprite "round" dalam piksel atlas.</summary>
        public const float RoundRadius = (Cell - Pad * 2) * 0.5f - 1f;
    }
}
