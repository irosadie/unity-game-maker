using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Acuan.World
{
    /// <summary>Petak atlas daun. Tata letaknya dibuat AtlasPainter dan dipakai semua mesh dunia.</summary>
    public static class Atlas
    {
        const float P = 6f / 1024f;
        static Rect R(float x, float y, float w, float h) => Rect.MinMaxRect(x + P, y + P, x + w - P, y + h - P);
        public static readonly Rect Leaves = R(0f, .5f, .5f, .5f), Needles = R(.5f, .5f, .5f, .5f), Palm = R(0f, .25f, .5f, .25f), Fern = R(.5f, .25f, .5f, .25f),
            Banana = R(0f, 0f, .25f, .25f), Grass = R(.25f, 0f, .25f, .25f), Vine = R(.5f, 0f, .125f, .25f), Petal = R(.625f, 0f, .125f, .125f), Flowers = R(.625f, .125f, .125f, .125f),
            LeafFill = new Rect(.17f, .67f, .16f, .16f), NeedleFill = new Rect(.67f, .67f, .16f, .16f), Bark = R(.75f, 0f, .125f, .25f), Solid = R(.875f, 0f, .125f, .25f);
    }

    /// <summary>Perakit mesh: tabung, kartu daun, balok, gumpalan. Warna ditulis sebagai sRGB; shader yang meluruskannya.</summary>
    public sealed class MeshBrush
    {
        public readonly List<Vector3> pos = new List<Vector3>();
        public readonly List<Vector3> nor = new List<Vector3>();
        public readonly List<Color32> col = new List<Color32>();
        public readonly List<Vector4> uv = new List<Vector4>();
        public readonly List<int> tri = new List<int>();
        /// <summary>Diterapkan ke setiap titik yang ditambahkan.</summary>
        public Matrix4x4 at = Matrix4x4.identity;

        public int Add(Vector3 p, Vector3 n, Color c, Vector2 t, float sway = 0f, float flutter = 0f)
        {
            pos.Add(at.MultiplyPoint3x4(p)); nor.Add(at.MultiplyVector(n).normalized); col.Add(c); uv.Add(new Vector4(t.x, t.y, sway, flutter));
            return pos.Count - 1;
        }
        public void Tri(int a, int b, int c) { tri.Add(a); tri.Add(b); tri.Add(c); }
        public void Quad(int a, int b, int c, int d) { Tri(a, b, c); Tri(a, c, d); }

        /// <summary>Tabung sepanjang titik; jari-jari dan warna per titik. flare: tonjolan akar (jumlah, kuat) pada titik awal.</summary>
        public void Tube(IList<Vector3> path, Func<float, float> radius, int sides, Func<float, float, Color> color, float sway0 = 0f, float sway1 = 0f, Rect? rect = null, float vScale = 6f, Func<float, float, float> bump = null, bool cap = false)
        {
            var r = rect ?? Atlas.Bark; int n = path.Count, start = pos.Count; float run = 0f;
            Vector3 side = Vector3.zero;
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f);
                Vector3 fwd = (path[Mathf.Min(n - 1, i + 1)] - path[Mathf.Max(0, i - 1)]).normalized;
                side = side == Vector3.zero ? Vector3.Cross(fwd, Mathf.Abs(fwd.y) < 0.9f ? Vector3.up : Vector3.forward).normalized : Vector3.ProjectOnPlane(side, fwd).normalized;
                Vector3 up = Vector3.Cross(side, fwd);
                if (i > 0) run += (path[i] - path[i - 1]).magnitude;
                float v = Mathf.PingPong(run / vScale, 1f), rad = radius(t);
                for (int k = 0; k <= sides; k++)
                {
                    float a = k * Mathf.PI * 2f / sides; Vector3 d = side * Mathf.Cos(a) + up * Mathf.Sin(a);
                    float rr = rad * (bump != null ? bump(t, a) : 1f);
                    Add(path[i] + d * rr, d, color(t, a), new Vector2(r.x + r.width * Mathf.PingPong(k * 2f / sides, 1f), r.y + r.height * v), Mathf.Lerp(sway0, sway1, t));
                }
            }
            int w = sides + 1;
            for (int i = 0; i < n - 1; i++) for (int k = 0; k < sides; k++) { int a = start + i * w + k; Quad(a, a + 1, a + w + 1, a + w); }
            if (cap) { int c = Add(path[n - 1], (path[n - 1] - path[n - 2]).normalized, color(1f, 0f), new Vector2(r.center.x, r.center.y), sway1); int e = start + (n - 1) * w; for (int k = 0; k < sides; k++) Tri(e + k, e + k + 1, c); }
        }

        /// <summary>Kartu berpusat di c. Normal bebas supaya pencahayaan tajuk membulat.</summary>
        public void Card(Vector3 c, Vector3 right, Vector3 up, Rect r, Vector3 n, Color low, Color high, float sway, float flutter = 1f)
        {
            int a = Add(c - right - up, n, low, new Vector2(r.xMin, r.yMin), sway, flutter); Add(c + right - up, n, low, new Vector2(r.xMax, r.yMin), sway, flutter);
            Add(c + right + up, n, high, new Vector2(r.xMax, r.yMax), sway, flutter); Add(c - right + up, n, high, new Vector2(r.xMin, r.yMax), sway, flutter);
            Quad(a, a + 1, a + 2, a + 3);
        }

        /// <summary>Pelepah melengkung: dua sayap membentuk huruf V, menjuntai ke ujung.</summary>
        public void Frond(Vector3 root, Vector3 dir, float length, float width, float droop, float fold, Rect r, Color cRoot, Color cTip, int segs, float sway, float roll = 0f)
        {
            Vector3 side = Vector3.Cross(Vector3.up, dir); side = side.sqrMagnitude < 1e-4f ? Vector3.right : side.normalized;
            side = Quaternion.AngleAxis(roll, dir) * side;
            int start = pos.Count;
            for (int i = 0; i <= segs; i++)
            {
                float t = i / (float)segs;
                Vector3 p = root + dir * (length * t) + Vector3.down * (droop * t * t);
                Vector3 fwd = (dir * length + Vector3.down * (2f * droop * t)).normalized, up = Vector3.Cross(fwd, side).normalized;
                Color c = Color.Lerp(cRoot, cTip, t); Vector3 lo = Vector3.down * (width * fold);
                Vector3 n = Vector3.Slerp(up, Vector3.up, .35f);
                float s = sway * t * t;
                Add(p - side * width + lo, (n - side * .5f).normalized, c, new Vector2(Mathf.Lerp(r.xMin, r.xMax, t), r.yMin), s, t);
                Add(p, n, c, new Vector2(Mathf.Lerp(r.xMin, r.xMax, t), r.center.y), s, t * .6f);
                Add(p + side * width + lo, (n + side * .5f).normalized, c, new Vector2(Mathf.Lerp(r.xMin, r.xMax, t), r.yMax), s, t);
            }
            for (int i = 0; i < segs; i++) { int a = start + i * 3; Quad(a, a + 3, a + 4, a + 1); Quad(a + 1, a + 4, a + 5, a + 2); }
        }

        /// <summary>Elipsoid kasar; dipakai sebagai isi tajuk, batu, dan buah.</summary>
        public void Blob(Vector3 c, Vector3 radii, int sides, int rings, Func<Vector3, Color> color, float sway, Rect rect, Func<Vector3, float> bump = null, float flutter = 0f)
        {
            int start = pos.Count;
            for (int j = 0; j <= rings; j++) for (int k = 0; k <= sides; k++)
            {
                float th = Mathf.PI * j / rings, ph = Mathf.PI * 2f * (k % sides) / sides;
                var d = new Vector3(Mathf.Sin(th) * Mathf.Cos(ph), Mathf.Cos(th), Mathf.Sin(th) * Mathf.Sin(ph));
                float b = bump?.Invoke(d) ?? 1f;
                Add(c + Vector3.Scale(d, radii) * b, new Vector3(d.x / radii.x, d.y / radii.y, d.z / radii.z).normalized, color(d), new Vector2(Mathf.Lerp(rect.xMin, rect.xMax, Mathf.PingPong(k * 2f / sides, 1f)), Mathf.Lerp(rect.yMin, rect.yMax, j / (float)rings)), sway, flutter);
            }
            int w = sides + 1;
            for (int j = 0; j < rings; j++) for (int k = 0; k < sides; k++) { int a = start + j * w + k; if (j > 0) Tri(a, a + 1, a + w); if (j < rings - 1) Tri(a + 1, a + w + 1, a + w); }
        }

        /// <summary>Balok dengan rusuk serong supaya tepinya menangkap cahaya.</summary>
        public void Box(Vector3 c, Vector3 size, Color color, float bevel = 0.03f, Quaternion? rotation = null, Rect? rect = null)
        {
            var q = rotation ?? Quaternion.identity; Vector3 h = size * 0.5f; var r = rect ?? Atlas.Bark; float b = Mathf.Min(bevel, Mathf.Min(h.x, Mathf.Min(h.y, h.z)) * 0.8f);
            for (int ax = 0; ax < 3; ax++) for (int s = -1; s <= 1; s += 2)
            {
                Vector3 n = Vector3.zero, u = Vector3.zero, v = Vector3.zero; n[ax] = s; u[(ax + 1) % 3] = 1f; v[(ax + 2) % 3] = 1f;
                float hu = h[(ax + 1) % 3], hv = h[(ax + 2) % 3], hn = h[ax];
                // sisi terpanjang mengikuti serat kayu
                bool swap = hu > hv; int inner = pos.Count;
                for (int k = 0; k < 8; k++)
                {
                    bool outer = k >= 4; int e = k % 4; float su = e == 0 || e == 3 ? -1f : 1f, sv = e < 2 ? -1f : 1f;
                    Vector3 p = n * (outer ? hn - b : hn) + u * su * (outer ? hu : hu - b) + v * sv * (outer ? hv : hv - b);
                    if (outer) p = n * (hn - b) + u * su * (hu - b * 0.0f) + v * sv * (hv - b * 0.0f);
                    Vector3 nn = outer ? (n + u * su * .7f + v * sv * .7f).normalized : n;
                    var t = swap ? new Vector2(sv * .5f + .5f, su * .5f + .5f) : new Vector2(su * .5f + .5f, sv * .5f + .5f);
                    Add(c + q * p, q * nn, color, new Vector2(r.x + r.width * t.x, r.y + r.height * t.y));
                }
                void F(int i0, int i1, int i2, int i3) { if (s > 0) Quad(inner + i0, inner + i1, inner + i2, inner + i3); else Quad(inner + i0, inner + i3, inner + i2, inner + i1); }
                F(0, 1, 2, 3); F(4, 5, 1, 0); F(5, 6, 2, 1); F(6, 7, 3, 2); F(7, 4, 0, 3);
            }
        }

        public void Append(MeshBrush o, Matrix4x4 m, Color? tint = null)
        {
            int start = pos.Count; var keep = at; at = keep * m; Color k = tint ?? Color.white;
            for (int i = 0; i < o.pos.Count; i++) { Color c = o.col[i]; Add(o.pos[i], o.nor[i], new Color(c.r * k.r, c.g * k.g, c.b * k.b, c.a), new Vector2(o.uv[i].x, o.uv[i].y), o.uv[i].z, o.uv[i].w); }
            foreach (int t in o.tri) tri.Add(start + t);
            at = keep;
        }

        public Mesh ToMesh(string name)
        {
            var m = new Mesh { name = name, indexFormat = pos.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            m.SetVertices(pos); m.SetNormals(nor); m.SetColors(col); m.SetUVs(0, uv); m.SetTriangles(tri, 0); m.RecalculateBounds();
            return m;
        }
    }
}
