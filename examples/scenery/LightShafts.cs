using System.Collections.Generic;
using UnityEngine;

namespace Example.Scenery
{
    /// <summary>Sunbeams and lamp beams without volumetric light: flat ribbons that turn around their own axis to face the camera (LightShaft.shader).</summary>
    public static class LightShafts
    {
        /// <summary>One ribbon from `from` along `axis`. The shader widens it, so the mesh is only a line with two sides.</summary>
        public struct Beam { public Vector3 from, axis; public float length, startWidth, endWidth, phase; }

        public static GameObject Build(string name, IReadOnlyList<Beam> beams, Material material, Transform parent)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var extra = new List<Vector2>(); var t = new List<int>();
            var bounds = new Bounds(); bool first = true;
            foreach (var b in beams)
            {
                Vector3 axis = b.axis.normalized; int q = v.Count;
                for (int end = 0; end < 2; end++)
                {
                    Vector3 at = b.from + axis * (b.length * end); float width = end == 0 ? b.startWidth : b.endWidth;
                    for (int side = 0; side < 2; side++) { v.Add(at); n.Add(axis); uv.Add(new Vector2(side, end)); extra.Add(new Vector2(width, b.phase)); }
                    if (first) { bounds = new Bounds(at, Vector3.zero); first = false; } else bounds.Encapsulate(at);
                    bounds.Encapsulate(at + Vector3.one * width); bounds.Encapsulate(at - Vector3.one * width); // the shader widens it
                }
                t.AddRange(new[] { q, q + 2, q + 1, q + 1, q + 2, q + 3 });
            }
            var mesh = new Mesh { name = name }; mesh.SetVertices(v); mesh.SetNormals(n); mesh.SetUVs(0, uv); mesh.SetUVs(1, extra); mesh.SetTriangles(t, 0); mesh.bounds = bounds;
            var g = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer)); g.transform.SetParent(parent, false); g.GetComponent<MeshFilter>().sharedMesh = mesh;
            var r = g.GetComponent<MeshRenderer>(); r.sharedMaterial = material; r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off; r.receiveShadows = false;
            return g;
        }
    }
}
