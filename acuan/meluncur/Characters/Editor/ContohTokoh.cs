using System.Collections.Generic;
using Acuan.Core.Art;
using UnityEditor;
using UnityEngine;
using static Acuan.Characters.EditorTools.Sculpt;

namespace Acuan.Characters.EditorTools
{
    /// <summary>
    /// Contoh paling pendek membuat tokoh dari rumus, tanpa aset luar: makhluk bulat setinggi 0,9 m.
    /// Urutannya selalu sama: tulang, badan (gumpalan rumus), bagian kecil (bola, tabung), lalu simpan.
    /// Jalankan: tools/unity.sh method Acuan.Characters.EditorTools.ContohTokoh.Panggang
    /// </summary>
    public static class ContohTokoh
    {
        // Warna tetap punya nomor; nomor yang sama bisa diberi warna lain untuk kostum lain.
        const int Mata = FurBit.Swatch, Kilau = Mata + 1, Paruh = Mata + 2, Daun = Mata + 3, Batang = Mata + 4;

        static readonly Vector3 Bahu = new Vector3(0.26f, 0.46f, 0f), Tangan = new Vector3(0.40f, 0.27f, 0.05f);

        // Rumus jarak: negatif di dalam, positif di luar. Smooth melebur dua bentuk tanpa garis sambungan.
        static float Badan(Vector3 p)
        {
            float d = Sdf.Smooth(Sdf.Ellipsoid(p, new Vector3(0f, 0.32f, 0f), new Vector3(0.31f, 0.30f, 0.28f)),
                                 Sdf.Ellipsoid(p, new Vector3(0f, 0.60f, 0.01f), new Vector3(0.25f, 0.23f, 0.23f)), 0.10f);
            Vector3 m = Sdf.MirrorX(p);     // satu rumus untuk kiri dan kanan
            d = Sdf.Smooth(d, Lengan(m), 0.04f);
            return Mathf.Max(Sdf.Smooth(d, Sdf.Ellipsoid(m, new Vector3(0.13f, 0.045f, 0.10f), new Vector3(0.095f, 0.05f, 0.14f)), 0.035f), -p.y);
        }
        static float Lengan(Vector3 m) => Sdf.Capsule(m, Bahu, Tangan, 0.055f, 0.065f);

        static Palette Warna()
        {
            var w = new Palette { fur = new Color(0.27f, 0.55f, 0.72f), white = new Color(1f, 0.96f, 0.88f), blush = new Color(1f, 0.55f, 0.5f), layers = FurBit.White | FurBit.Blush };
            w.swatch = new[] { new Color(0.10f, 0.09f, 0.12f), Color.white, new Color(0.98f, 0.66f, 0.22f), new Color(0.45f, 0.75f, 0.32f), new Color(0.40f, 0.30f, 0.20f) };
            return w;
        }

        [MenuItem("Acuan/Panggang Contoh Tokoh")]
        public static void Panggang()
        {
            var bahan = new Material(Shader.Find("Acuan/Toon")) { name = "ContohTokoh" };
            System.IO.Directory.CreateDirectory(ResourceDir); AssetDatabase.Refresh(); AssetDatabase.CreateAsset(bahan, ResourceDir + "/ContohTokoh.mat");

            var s = new Sculpt("contoh_tokoh");
            int akar = s.AddBone("root", -1, Vector3.zero), badan = s.AddBone("body", akar, new Vector3(0f, 0.05f, 0f)), kepala = s.AddBone("head", badan, new Vector3(0f, 0.48f, 0f));
            int kiri = s.AddBone("armL", badan, new Vector3(-Bahu.x, Bahu.y, Bahu.z)), kanan = s.AddBone("armR", badan, Bahu);

            // Bobot tulang juga dari rumus: titik ikut bagian yang paling dekat, melebur selebar 3 cm di sendi.
            s.Blob(Badan, 0.018f, 1400, 0,
                Blend(0.03f, (badan, p => Sdf.Ellipsoid(p, new Vector3(0f, 0.28f, 0f), new Vector3(0.29f, 0.28f, 0.27f))), (kepala, p => Sdf.Sphere(p, new Vector3(0f, 0.64f, 0f), 0.22f)),
                    (kanan, p => Lengan(p)), (kiri, p => Lengan(new Vector3(-p.x, p.y, p.z)))),
                Bit(FurBit.White, p => p.z < 0.05f ? -0.03f : -Sdf.Smooth(Sdf.Ellipsoid(p, new Vector3(0f, 0.30f, 0.25f), new Vector3(0.20f, 0.23f, 0.18f)), Sdf.Ellipsoid(p, new Vector3(0f, 0.60f, 0.22f), new Vector3(0.17f, 0.13f, 0.14f)), 0.05f)),
                Bit(FurBit.Blush, p => 0.038f - (Sdf.MirrorX(p) - new Vector3(0.135f, 0.555f, 0.20f)).magnitude),
                Set(Paruh - Mata, p => 0.075f - p.y));

            foreach (float sisi in new[] { -1f, 1f })
            {
                // Hit = tembak dari depan ke permukaan, jadi mata selalu menempel walau bentuk kepala diubah.
                Vector3 di = Hit(Badan, new Vector3(0.095f * sisi, 0.645f, 1f), Vector3.back); Quaternion hadap = Quaternion.LookRotation(Gradient(Badan, di, 0.006f), Vector3.up);
                s.Ball(di, new Vector3(0.034f, 0.044f, 0.016f), hadap, 10, Mata, Rigid(kepala));
                s.Ball(di + hadap * new Vector3(-0.010f, 0.016f, 0.013f), new Vector3(0.011f, 0.013f, 0.006f), hadap, 8, Kilau, Rigid(kepala));
            }
            s.Ball(Hit(Badan, new Vector3(0f, 0.585f, 1f), Vector3.back), new Vector3(0.050f, 0.026f, 0.048f), Quaternion.identity, 10, Paruh, Rigid(kepala));

            var batang = new List<Vector3>(); for (int k = 0; k <= 6; k++) { float u = k / 6f; batang.Add(new Vector3(0.03f * u * u, 0.81f + 0.10f * u, 0f)); }
            s.Tube(batang, u => Vector2.one * Mathf.Lerp(0.013f, 0.007f, u), 6, Batang, Rigid(kepala));
            s.Ball(new Vector3(0.10f, 0.925f, 0f), new Vector3(0.080f, 0.012f, 0.042f), Quaternion.Euler(0f, 0f, 18f), 10, Daun, Rigid(kepala));

            // Palet null = warna diisi saat berjalan lewat MeshPainter, untuk tokoh yang bisa ganti kostum.
            s.SaveRig(Warna(), bahan, new Bounds(new Vector3(0f, 0.45f, 0f), Vector3.one * 1.4f));
            AssetDatabase.SaveAssets();
        }
    }
}
