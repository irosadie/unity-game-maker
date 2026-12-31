using System.Collections.Generic;
using UnityEngine;

namespace Example.Scenery
{
    /// <summary>Procedural modelling: a side view (radius, height) turned around the upright axis. Towers, pillars, pots, tree trunks.</summary>
    public static class Lathe
    {
        /// <summary>`part[i]` is the submesh (material) of the piece between point i and i+1. Every face has its own points, so edges stay sharp.</summary>
        public static Mesh Build(Vector2[] profile, int[] part, int sides, int parts)
        {
            var v = new List<Vector3>(); var uv = new List<Vector2>(); var tris = new List<int>[parts];
            for (int p = 0; p < parts; p++) tris[p] = new List<int>();
            Vector3 At(Vector2 point, float a) => new Vector3(Mathf.Cos(a) * point.x, point.y, Mathf.Sin(a) * point.x);
            float along = 0f;
            for (int i = 0; i + 1 < profile.Length; i++)
            {
                Vector2 low = profile[i], high = profile[i + 1]; float next = along + Vector2.Distance(low, high);
                for (int k = 0; k < sides; k++)
                {
                    float a0 = k * Mathf.PI * 2f / sides, a1 = (k + 1) * Mathf.PI * 2f / sides, width = low.x * Mathf.PI * 2f / sides; int q = v.Count;
                    v.Add(At(low, a0)); v.Add(At(high, a0)); v.Add(At(high, a1)); v.Add(At(low, a1));
                    uv.Add(new Vector2(k * width, along) / 2f); uv.Add(new Vector2(k * width, next) / 2f); uv.Add(new Vector2((k + 1) * width, next) / 2f); uv.Add(new Vector2((k + 1) * width, along) / 2f);
                    tris[part[i]].AddRange(new[] { q, q + 1, q + 2, q, q + 2, q + 3 }); // clockwise seen from outside
                }
                along = next;
            }
            var mesh = new Mesh { name = "Lathe", subMeshCount = parts };
            mesh.SetVertices(v); mesh.SetUVs(0, uv);
            for (int p = 0; p < parts; p++) mesh.SetTriangles(tris[p], p);
            mesh.RecalculateNormals(); mesh.RecalculateTangents(); mesh.RecalculateBounds();
            return mesh;
        }
    }
}
