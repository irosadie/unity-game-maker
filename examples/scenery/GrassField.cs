using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Example.Scenery
{
    /// <summary>Instanced foliage: one clump of blades, drawn thousands of times. Thinned by the quality tier, swayed in the shader.</summary>
    public sealed class GrassField : MonoBehaviour
    {
        public const float PerSquareMetre = 7f; const int MostInOneCall = 1023;
        public Material material;
        Mesh clump; Matrix4x4[] places; Bounds bounds;

        public int Count { get; private set; } // how many are drawn now
        public int Full => places?.Length ?? 0;

        /// <summary>Scatter on a jittered grid, only where `ground` accepts the point. The order is shuffled, so drawing fewer thins evenly.</summary>
        public void Plant(Rect area, System.Func<float, float, Vector3?> ground, int seed)
        {
            clump = Clump(seed); var rnd = new System.Random(seed); float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            float cell = 1f / Mathf.Sqrt(PerSquareMetre); var list = new List<Matrix4x4>(); bounds = default; bool first = true;
            for (float z = area.yMin; z < area.yMax; z += cell) for (float x = area.xMin; x < area.xMax; x += cell)
            {
                var at = ground(x + R(-0.4f, 0.4f) * cell, z + R(-0.4f, 0.4f) * cell); if (at == null) continue;
                list.Add(Matrix4x4.TRS(at.Value, Quaternion.Euler(0f, R(0f, 360f), 0f), Vector3.one * R(0.7f, 1.3f)));
                if (first) { bounds = new Bounds(at.Value, Vector3.zero); first = false; } else bounds.Encapsulate(at.Value);
            }
            for (int i = list.Count - 1; i > 0; i--) { int j = rnd.Next(i + 1); (list[i], list[j]) = (list[j], list[i]); }
            bounds.Expand(2f); // blade height and wind: the shader moves points Unity knows nothing about
            places = list.ToArray(); Thin(1f);
        }

        /// <summary>`density` is the tier's detailDensity.</summary>
        public void Thin(float density) => Count = Mathf.RoundToInt(Full * Mathf.Clamp01(density));

        void Update()
        {
            if (places == null || material == null) return;
            var rp = new RenderParams(material) { worldBounds = bounds, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true };
            for (int start = 0; start < Count; start += MostInOneCall) Graphics.RenderMeshInstanced(rp, clump, 0, places, Mathf.Min(MostInOneCall, Count - start), start);
        }

        /// <summary>Six tapered blades. uv.y = height in the blade: 0 stays still, 1 moves most.</summary>
        static Mesh Clump(int seed)
        {
            var rnd = new System.Random(seed + 1); float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int blade = 0; blade < 6; blade++)
            {
                var root = new Vector3(R(-0.16f, 0.16f), 0f, R(-0.16f, 0.16f)); float turn = R(0f, 6.283f), height = R(0.28f, 0.58f);
                Vector3 side = new Vector3(Mathf.Cos(turn), 0f, Mathf.Sin(turn)) * 0.028f, lean = new Vector3(R(-0.16f, 0.16f), 0f, R(-0.16f, 0.16f));
                int q = v.Count;
                for (int k = 0; k <= 2; k++)
                {
                    float h = k / 2f; var c = root + Vector3.up * (height * h) + lean * (h * h);
                    v.Add(c - side * (1f - h * 0.8f)); v.Add(c + side * (1f - h * 0.8f)); uv.Add(new Vector2(0f, h)); uv.Add(new Vector2(1f, h));
                }
                for (int k = 0; k < 2; k++) { int a = q + k * 2; t.AddRange(new[] { a, a + 2, a + 1, a + 1, a + 2, a + 3 }); }
            }
            var mesh = new Mesh { name = "GrassClump" }; mesh.SetVertices(v); mesh.SetUVs(0, uv); mesh.SetTriangles(t, 0); mesh.RecalculateNormals(); mesh.RecalculateBounds();
            return mesh;
        }
    }
}
