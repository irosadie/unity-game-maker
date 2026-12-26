using System.Collections.Generic;
using UnityEngine;

namespace Example.Characters
{
    /// <summary>Colour sample indices shared by the Hero and the kittens.</summary>
    public static class Swatch
    {
        public const int Pink = 0, Eye = 1, Shine = 2, Iris = 3, Line = 4, Bag = 5, BagTrim = 6, Scarf = 7, Mouth = 8, Whisker = 9, Accent = 10, Accent2 = 11, Count = 12;
    }

    /// <summary>All fur patterns and canopy colours. An unknown id falls back to the default.</summary>
    public static class Coats
    {
        static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }

        static Palette Fur(string fur, string stripe, string white, int layers, string iris = "B5651D", string patchA = "3A3234", string patchB = "F09A3E", string point = "5A4038", string pink = "FF9FA0")
        {
            var p = new Palette
            {
                fur = Hex(fur), stripe = Hex(stripe), white = Hex(white), patchA = Hex(patchA), patchB = Hex(patchB), point = Hex(point), blush = Hex("FF7F78"), layers = layers | FurBit.Blush,
                swatch = new Color[Swatch.Count]
            };
            var s = p.swatch;
            s[Swatch.Pink] = Hex(pink); s[Swatch.Eye] = Hex("1E1416"); s[Swatch.Shine] = Color.white; s[Swatch.Iris] = Hex(iris); s[Swatch.Line] = Hex("5A2E2A");
            s[Swatch.Bag] = Hex("1F8A8C"); s[Swatch.BagTrim] = Hex("FFE9C2"); s[Swatch.Scarf] = Hex("E8483F"); s[Swatch.Mouth] = Hex("B23A48"); s[Swatch.Whisker] = Hex("FFFFFF");
            s[Swatch.Accent] = Hex("E8483F"); s[Swatch.Accent2] = Hex("FFD24A");
            return p;
        }

        const int Tabby = FurBit.White | FurBit.Stripe, Bicolor = FurBit.White, Solid = 0, SolidTabby = FurBit.Stripe,
            Calico = FurBit.White | FurBit.PatchA | FurBit.PatchB, Points = FurBit.Point, Cow = FurBit.White | FurBit.PatchA;

        public static Palette Hero(string id)
        {
            switch (id)
            {
                case "grey": return Fur("9AA3B5", "6A7389", "FFFFFF", Tabby, "4E9BC4");
                case "black": { var p = Fur("3D3848", "2A2634", "FFF6EA", Bicolor, "E0B13A"); p.swatch[Swatch.Eye] = Hex("120E14"); return p; }
                case "white": return Fur("FFF8EE", "EBDCCB", "FFFFFF", SolidTabby, "4AA3D8");
                case "calico": return Fur("FFF6E9", "E8D5C0", "FFFFFF", Calico, "7FA843");
                case "siam": return Fur("F6E6CD", "E2CBA9", "FFFFFF", Points, "3F8FE0", point: "6B4A3E");
                default: return Fur("FF9D3C", "DE6A1C", "FFF7EA", Tabby);
            }
        }

        /// <summary>Kitten accessory; mesh name is "acc_" + id.</summary>
        public static readonly string[] Accessories = { "ribbon", "flower", "leaf", "bell", "scarf", "star", "hat" };

        public readonly struct KittenLook
        {
            public readonly Palette palette; public readonly string accessory;
            public KittenLook(Palette p, string accessory, string accent, string accent2) { palette = p; this.accessory = accessory; p.swatch[Swatch.Accent] = Hex(accent); p.swatch[Swatch.Accent2] = Hex(accent2); }
        }

        static readonly Dictionary<string, KittenLook> Kittens = new Dictionary<string, KittenLook>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Clear() => Kittens.Clear();

        public static KittenLook Kitten(string id)
        {
            id ??= "marmalade";
            if (Kittens.TryGetValue(id, out var look)) return look;
            look = MakeKitten(id); Kittens[id] = look; return look;
        }

        static KittenLook MakeKitten(string id)
        {
            switch (id)
            {
                case "marmalade": return new KittenLook(Fur("FFA040", "E0701E", "FFF6E8", Tabby), "ribbon", "3FA9E0", "FFFFFF");
                case "grey": return new KittenLook(Fur("A3ABBA", "737C90", "FFFFFF", Tabby, "4E9BC4"), "bell", "E8483F", "FFD24A");
                case "stripes": return new KittenLook(Fur("FFF6E9", "E8D5C0", "FFFFFF", Calico, "7FA843"), "flower", "FF7FA8", "FFD24A");
                case "snow": return new KittenLook(Fur("FFFDF8", "EDE4DA", "FFFFFF", Solid, "55B4E8"), "scarf", "5FB0E8", "FFFFFF");
                case "coffee": return new KittenLook(Fur("8A5A3C", "5E3A26", "F3DEC2", Tabby, "D9A441"), "hat", "F2E2C4", "8A5A3C");
                case "sesame": return new KittenLook(Fur("EAD9BE", "3A3234", "FFFFFF", SolidTabby, "9A7B3A"), "leaf", "6DB04A", "3F7F35");
                case "ginger": return new KittenLook(Fur("E88B4A", "B95A24", "FFE8CC", SolidTabby), "star", "FFD24A", "FFF2B8");
                case "cloudy": return new KittenLook(Fur("6F7A92", "4C556B", "E4EAF4", Bicolor, "F2C94C"), "scarf", "F2C94C", "FFFFFF");
                case "honey": return new KittenLook(Fur("FFC65C", "E09A2A", "FFF8E2", Tabby), "flower", "FFFFFF", "F29A2E");
                case "charcoal": return new KittenLook(Fur("37323C", "262230", "FFFFFF", Solid, "F2C230"), "bell", "FF6B8B", "FFD24A");
                case "milk": return new KittenLook(Fur("FFF3E2", "F0D9BA", "FFFFFF", SolidTabby, "C98A4A"), "ribbon", "FF8FB0", "FFFFFF");
                case "caramel": return new KittenLook(Fur("D08A4C", "A86428", "FFF1DC", Bicolor), "hat", "E8483F", "FFE9C2");
                case "ash": return new KittenLook(Fur("8E8A92", "68646E", "D9D6DC", SolidTabby, "79B255"), "star", "7EC8F0", "FFFFFF");
                case "rice": return new KittenLook(Fur("FFFFFF", "EEEEEE", "FFFFFF", Cow, "79B255"), "leaf", "8CC152", "4F8A2E");
                case "turmeric": return new KittenLook(Fur("FFB52E", "E88A12", "FFFFFF", Bicolor), "scarf", "7A4BB0", "FFD24A");
                case "clove": return new KittenLook(Fur("5B3A34", "3E2622", "E8CDB8", Bicolor, "E0A53A"), "flower", "FF9A5A", "FFE08A");
                case "cloud": return new KittenLook(Fur("E6EEF8", "C3D0E2", "FFFFFF", Tabby, "5AA9E6"), "star", "FFE27A", "FFFFFF");
                case "spots": return new KittenLook(Fur("F3D9A8", "FFFFFF", "FFFFFF", FurBit.PatchA | FurBit.White, patchA: "8A5A34"), "bell", "37A58C", "FFD24A");
                case "jasmine": return new KittenLook(Fur("FFFBF0", "F1E6D0", "FFFFFF", Points, "4AA3D8", point: "E9B08A"), "flower", "FFFFFF", "FFD24A");
                case "meatball": return new KittenLook(Fur("A88470", "83604E", "F2E2D4", Tabby, "8FB84E"), "hat", "FFFFFF", "E8483F");
                case "sunset": return new KittenLook(Fur("F58A6B", "C95A5E", "FFE6D2", Tabby, "8A5AC8"), "scarf", "8A5AC8", "FFC27A");
                case "sand": return new KittenLook(Fur("E3C79A", "C29E68", "FFF5E2", Tabby, "4FA3A0"), "leaf", "4FB39A", "2E7F6E");
                case "salt": return new KittenLook(Fur("F2F4F7", "9AA3B5", "FFFFFF", SolidTabby, "6FB7E8"), "ribbon", "2F6FB8", "FFFFFF");
                case "pepper": return new KittenLook(Fur("4A4650", "2A2730", "DAD6E0", Tabby, "9BC84A"), "scarf", "E8483F", "FFFFFF");
                case "coconut": return new KittenLook(Fur("FFF8EC", "E9D9C2", "FFFFFF", Points, "3F8FE0", point: "6B4A3E"), "leaf", "6DB04A", "3F7F35");
                case "wave": return new KittenLook(Fur("7FA3C0", "54789A", "F2FAFF", Tabby, "F2B53A"), "star", "FF8A6B", "FFE2C8");
                case "coral": return new KittenLook(Fur("FFB59A", "F08468", "FFF4EC", Bicolor, "3FA79E"), "ribbon", "FF5E6E", "FFFFFF");
                case "tempeh": return new KittenLook(Fur("D9BC8A", "FFFFFF", "FFFFFF", Calico, "8A6A2E", patchA: "7A5636", patchB: "F0DDB8"), "hat", "4F8A4A", "F2D27A");
                case "squid": return new KittenLook(Fur("B7A3C8", "8D77A4", "FFF6FF", Tabby, "E07AA8"), "bell", "4E5FC4", "FFD24A");
                case "moon": return new KittenLook(Fur("4F5678", "363C5A", "FFF3CF", Bicolor, "FFE27A"), "star", "FFE27A", "FFFFFF");
            }
            // New id: pick a fixed look from its letters.
            int h = 17; foreach (char c in id) h = h * 31 + c; h &= 0x7fffffff;
            Color fur = Color.HSVToRGB((h % 100) / 100f * 0.12f + 0.02f, 0.2f + h % 7 * 0.08f, 0.6f + h % 5 * 0.09f);
            string f = ColorUtility.ToHtmlStringRGB(fur), st = ColorUtility.ToHtmlStringRGB(fur * 0.7f);
            return new KittenLook(Fur(f, st, "FFF8EE", h % 3 == 0 ? Tabby : h % 3 == 1 ? Bicolor : SolidTabby), Accessories[h / 7 % Accessories.Length], "3FA9E0", "FFD24A");
        }

        // ---------- Canopy ----------
        /// <summary>Canopy colour codes: 0-5 panels from centre to edge, 6 front ribbon, 7 outer ear, 8 inner ear, 9 lines, 10 emblem, 11 harness, 12 ribs, 13 lower panel.</summary>
        public const int CanopySwatches = 14;

        static Palette Canopy(string a, string b, string band, string ear, string inner, string motif, params string[] blend)
        {
            var p = new Palette { swatch = new Color[CanopySwatches] };
            for (int i = 0; i < 6; i++) p.swatch[i] = blend.Length == 6 ? Hex(blend[i]) : Hex(i % 2 == 0 ? a : b);
            p.swatch[6] = Hex(band); p.swatch[7] = Hex(ear); p.swatch[8] = Hex(inner); p.swatch[9] = Hex("FFF6E4"); p.swatch[10] = Hex(motif); p.swatch[11] = Hex("4A3B44");
            p.swatch[12] = Color.Lerp(Hex(a), Hex("5A3A3A"), 0.35f);
            return p;
        }

        public static Palette CanopyFor(string id)
        {
            switch (id)
            {
                case "strawberry": return Canopy("FF5F7E", "FFE3E8", "E23B5C", "FF5F7E", "FFD0D8", "FFFFFF");
                case "matcha": return Canopy("86B75A", "F3F2D8", "5C8F3C", "86B75A", "F6C6BE", "FFFDF0");
                case "sky": return Canopy("4FB4EE", "F4FBFF", "2B86CC", "4FB4EE", "FFC9D2", "FFFFFF");
                case "sunset": return Canopy("FFB35C", "FF8A5C", "7A4BA8", "8A55B4", "FFC48A", "FFF0D0", "FFC25E", "FFA35A", "FF825E", "EE6478", "BE5A98", "8A55B4");
                case "batik": return Canopy("2F4A86", "FFF1D6", "8A4B2A", "2F4A86", "E8B26A", "D98E3A");
                default: return Canopy("FF9D3C", "FFF1D6", "E0701E", "FF9D3C", "FFC4BE", "FFFFFF");
            }
        }

        public static readonly HashSet<string> Boards = new HashSet<string> { "coconut", "watermelon", "fish", "cloud", "wood" };
        public static readonly HashSet<string> Hats = new HashSet<string> { "courier_cap", "caping", "leaf_crown", "pilot_goggles" };
    }
}
