using System.Collections.Generic;
using UnityEngine;

namespace Acuan.Characters
{
    /// <summary>Lapisan corak bulu. Disimpan per sudut mesh sebagai bit, lalu diwarnai sesuai kostum.</summary>
    public static class FurBit
    {
        public const int White = 1, Stripe = 2, PatchA = 4, PatchB = 8, Point = 16, Blush = 32;
        /// <summary>Kode mulai dari sini adalah indeks contoh warna, bukan corak bulu.</summary>
        public const int Swatch = 256;
    }

    /// <summary>Kumpulan warna (sRGB) untuk mewarnai satu mesh.</summary>
    public sealed class Palette
    {
        public Color fur = Color.white, stripe, white = Color.white, patchA, patchB, point, blush = new Color(1f, 0.55f, 0.5f);
        /// <summary>Lapisan yang dipakai corak ini.</summary>
        public int layers;
        public Color[] swatch = System.Array.Empty<Color>();

        public Color Resolve(int code)
        {
            if (code >= FurBit.Swatch) { int i = code - FurBit.Swatch; return i < swatch.Length ? swatch[i] : Color.magenta; }
            int on = code & layers;
            Color c = fur;
            if ((on & FurBit.PatchB) != 0) c = patchB;
            if ((on & FurBit.PatchA) != 0) c = patchA;
            if ((on & FurBit.Stripe) != 0) c = Color.Lerp(c, stripe, 0.9f);
            if ((on & FurBit.White) != 0) c = white;
            if ((on & FurBit.Point) != 0) c = point;
            if ((on & FurBit.Blush) != 0) c = Color.Lerp(c, blush, 0.6f);
            return c;
        }
    }

    /// <summary>
    /// Mewarnai mesh yang sudah dipanggang. uv.x = kode warna, uv.y = keteduhan lekuk (0 gelap, 1 terang).
    /// Hanya warna vertex yang ditulis ulang, jadi ganti kostum tidak membangun bentuk apa pun.
    /// </summary>
    public static class MeshPainter
    {
        static readonly List<Vector2> Codes = new List<Vector2>();
        static readonly List<Color32> Colors = new List<Color32>();
        static readonly Color Shade = new Color(0.62f, 0.47f, 0.52f);

        public static void Paint(Mesh mesh, Palette palette)
        {
            mesh.GetUVs(0, Codes);
            Colors.Clear();
            int last = -1; Color c = Color.white;
            for (int i = 0; i < Codes.Count; i++)
            {
                int code = Mathf.RoundToInt(Codes[i].x);
                if (code != last) { c = palette.Resolve(code); last = code; }
                Color shaded = c * Color.Lerp(Shade, Color.white, Codes[i].y);
                shaded.a = 1f;
                Colors.Add(shaded.linear); // vertex color tidak dikonversi Unity; shader bekerja di ruang linear
            }
            mesh.SetColors(Colors);
        }
    }
}
