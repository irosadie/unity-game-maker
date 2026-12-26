using System.Collections.Generic;
using UnityEngine;

namespace Example.Gameplay
{
    /// <summary>Foam around rocks and logs.</summary>
    static class NaturalMeshes
    {
        // ---------- foam ----------
        /// <summary>A flat ribbon around a centre line 2*half long on the x axis, from radius inner to outer.</summary>
        public static Mesh Foam(float half, float inner, float outer)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            const int n = 48;
            for (int i = 0; i <= n; i++)
            {
                float a = i * Mathf.PI * 2f / n;
                var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                var centre = new Vector3(Mathf.Sign(dir.x) * Mathf.Min(half, Mathf.Abs(dir.x) * 1000f), 0f, 0f);
                v.Add(centre + dir * inner); uv.Add(new Vector2(0f, i / (float)n));
                v.Add(centre + dir * outer); uv.Add(new Vector2(1f, i / (float)n));
                if (i == 0) continue;
                int q = i * 2;
                t.Add(q - 2); t.Add(q); t.Add(q - 1); t.Add(q - 1); t.Add(q); t.Add(q + 1);
            }
            var m = new Mesh();
            m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateBounds();
            return m;
        }
    }
}
