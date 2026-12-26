using UnityEngine;
using UnityEngine.UI;

namespace Acuan.UI
{
    /// <summary>Daratan dan sungai di peta sebagai satu mesh datar. Digambar sekali; menggulir hanya memindahkan kanvas.</summary>
    sealed class RiverGraphic : MaskableGraphic
    {
        public struct Look { public Color land, bank, water, light; }
        /// <summary>Batas atas tiap dunia (satuan kanvas dari atas), ditutup dengan tinggi total.</summary>
        public float[] Starts;
        public Look[] Looks;
        public System.Func<float, float> Center, Half;
        const float Step = 28f, Blend = 170f;

        Look At(float y)
        {
            int i = 0; while (i < Looks.Length - 1 && y > Starts[i + 1]) i++;
            var a = Looks[i];
            if (i < Looks.Length - 1 && Starts[i + 1] - y < Blend) return Mix(a, Looks[i + 1], 0.5f * (1f - (Starts[i + 1] - y) / Blend));
            if (i > 0 && y - Starts[i] < Blend) return Mix(Looks[i - 1], a, 0.5f + 0.5f * (y - Starts[i]) / Blend);
            return a;
        }
        static Look Mix(in Look a, in Look b, float t) => new Look { land = Color.Lerp(a.land, b.land, t), bank = Color.Lerp(a.bank, b.bank, t), water = Color.Lerp(a.water, b.water, t), light = Color.Lerp(a.light, b.light, t) };

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (Starts == null) return;
            var r = GetPixelAdjustedRect();
            int n = Mathf.CeilToInt(r.height / Step);
            Strip(vh, r, n, y => (r.xMin, r.xMax), y => At(y).land);
            Soft(vh, r, n, 1f, 40f, y => At(y).bank);
            Soft(vh, r, n, 1f, 0f, y => At(y).water);
            Soft(vh, r, n, 0.62f, 0f, y => At(y).light);
            // Garis arus pendek yang mengikuti kelokan.
            for (float y = 60f, k = 0; y < r.height - 120f; y += 86f, k++)
            {
                float side = Mathf.Sin(k * 2.4f) * 0.74f, len = 46f + 26f * Mathf.Sin(k * 1.7f);
                var c = Color.white; c.a = 0.42f;
                int b = vh.currentVertCount; const int Seg = 6;
                for (int s = 0; s <= Seg; s++)
                {
                    float t = s / (float)Seg, yy = y + (t - 0.5f) * 2f * len, x = r.center.x + Center(yy) + side * Half(yy), w = 5f * Mathf.Sin(t * Mathf.PI) + 0.5f;
                    vh.AddVert(new Vector3(x - w, r.yMax - yy), c, default); vh.AddVert(new Vector3(x + w, r.yMax - yy), c, default);
                    if (s > 0) { int i = b + s * 2; vh.AddTriangle(i - 2, i - 1, i + 1); vh.AddTriangle(i - 2, i + 1, i); }
                }
            }
        }

        /// <summary>Pita dengan pinggiran 3 satuan yang memudar, pengganti anti-alias.</summary>
        void Soft(VertexHelper vh, Rect r, int n, float scale, float extra, System.Func<float, Color> color)
        {
            const float E = 3f;
            Color Clear(float y) { var c = color(y); c.a = 0f; return c; }
            Strip(vh, r, n, y => Band(r, y, scale, extra), color);
            Strip(vh, r, n, y => { var (a, _) = Band(r, y, scale, extra); return (a - E, a); }, Clear, color);
            Strip(vh, r, n, y => { var (_, b) = Band(r, y, scale, extra); return (b, b + E); }, color, Clear);
        }

        (float, float) Band(Rect r, float y, float scale, float extra)
        {
            float c = r.center.x + Center(y), h = Half(y) * scale + extra;
            return (Mathf.Max(r.xMin, c - h), Mathf.Min(r.xMax, c + h));
        }

        static void Strip(VertexHelper vh, Rect r, int n, System.Func<float, (float a, float b)> edge, System.Func<float, Color> color, System.Func<float, Color> color2 = null)
        {
            int start = vh.currentVertCount;
            for (int i = 0; i <= n; i++)
            {
                float y = Mathf.Min(r.height, i * Step); var (a, b) = edge(y); var c = color(y);
                vh.AddVert(new Vector3(a, r.yMax - y), c, default); vh.AddVert(new Vector3(b, r.yMax - y), color2 != null ? color2(y) : c, default);
                if (i > 0) { int k = start + i * 2; vh.AddTriangle(k - 2, k - 1, k + 1); vh.AddTriangle(k - 2, k + 1, k); }
            }
        }
    }
}
