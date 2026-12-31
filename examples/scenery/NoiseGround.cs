using System.Collections.Generic;
using UnityEngine;

namespace Example.Scenery
{
    /// <summary>A rocky island: a smooth shape, then noise on top where it should be rough. Submeshes: 0 rock, 1 soil, 2 wet rock.</summary>
    public static class NoiseGround
    {
        public const float Radius = 15f, Size = 40f, Sea = 0f, Wavelength = 5f; public const int Octaves = 3;
        public static readonly Vector2 Flat = new Vector2(0f, 1f); // where the tower stands

        /// <summary>Height at a point. `rough` = 0 gives the blockout: the same island without noise.</summary>
        public static float Height(float x, float z, float rough = 1f)
        {
            float wobble = SceneryMath.Fbm(x / 9f + 31f, z / 9f + 7f, 2) * 2.5f * rough; // an uneven outline, not an ellipse
            float r = Mathf.Sqrt(x * x + z * z * 2.2f) + wobble, inside = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(Radius, Radius * 0.6f, r));
            float h = Mathf.Lerp(-1.6f, 2f, inside);
            float edge = 4f * inside * (1f - inside) + 0.12f; // strongest on the cliff, weak on top and under water
            h += rough * edge * 1.3f * SceneryMath.Ridged(x / Wavelength, z / Wavelength, Octaves);
            h = Mathf.Lerp(h, SceneryMath.Terrace(h, 0.75f), rough * Mathf.Clamp01(edge) * 0.85f); // ledges on the cliff, not on the flat top
            float nearTower = Mathf.InverseLerp(4.5f, 2.6f, Vector2.Distance(new Vector2(x, z), Flat));
            return Mathf.Lerp(h, 2f, nearTower);
        }

        public static Mesh Build(float rough)
        {
            float step = SceneryMath.GridStep(Wavelength, Octaves); int n = Mathf.CeilToInt(Size / step), w = n + 1;
            var v = new Vector3[w * w]; var uv = new Vector2[w * w];
            for (int j = 0; j < w; j++) for (int i = 0; i < w; i++)
            {
                float x = i * step - Size / 2f, z = j * step - Size / 2f; v[j * w + i] = new Vector3(x, Height(x, z, rough), z); uv[j * w + i] = new Vector2(x, z) / 2f;
            }
            var tris = new[] { new List<int>(), new List<int>(), new List<int>() };
            void Add(int a, int b, int c)
            {
                Vector3 up = Vector3.Cross(v[b] - v[a], v[c] - v[a]).normalized; float y = (v[a].y + v[b].y + v[c].y) / 3f;
                int kind = y < Sea + 0.45f ? 2 : up.y > 0.82f && y > 1.2f ? 1 : 0;
                tris[kind].Add(a); tris[kind].Add(b); tris[kind].Add(c);
            }
            for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) { int q = j * w + i; Add(q, q + w, q + 1); Add(q + 1, q + w, q + w + 1); }
            var mesh = new Mesh { name = "Island", indexFormat = v.Length > 65535 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 }; // set before the points: past 65,535 they need 32 bit
            mesh.vertices = v; mesh.uv = uv; mesh.subMeshCount = 3;
            for (int i = 0; i < 3; i++) mesh.SetTriangles(tris[i], i);
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            return mesh;
        }
    }
}
