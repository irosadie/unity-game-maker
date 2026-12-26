using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace Example.World
{
    /// <summary>Records everything created at runtime so it can be released at once.</summary>
    public sealed class WorldParts
    {
        public readonly Transform root;
        readonly List<Object> owned = new List<Object>();
        public WorldParts(Transform parent, string name) { root = new GameObject(name).transform; root.SetParent(parent, false); }
        public T Own<T>(T o) where T : Object { owned.Add(o); return o; }
        public MeshRenderer Place(string name, Mesh mesh, Material material, Vector3 position = default, bool shadows = false, Transform parent = null)
        {
            var go = new GameObject(name); go.transform.SetParent(parent != null ? parent : root, false); go.transform.localPosition = position;
            go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = material;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; r.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
            return r;
        }
        readonly List<(GameObject go, float z)> near = new List<(GameObject, float)>();
        /// <summary>Small objects that only need drawing when the camera is near (distance along z).</summary>
        public MeshRenderer Nearby(MeshRenderer r) { near.Add((r.gameObject, r.bounds.center.z)); return r; }
        readonly List<(GameObject[] steps, float from, float to)> ground = new List<(GameObject[], float, float)>();
        /// <summary>A ground or water chunk with three row densities: near, over 130 m, over 330 m.</summary>
        public void Steps(MeshRenderer full, MeshRenderer half, MeshRenderer quarter, float from, float to) { half.gameObject.SetActive(false); quarter.gameObject.SetActive(false); ground.Add((new[] { full.gameObject, half.gameObject, quarter.gameObject }, from, to)); }
        public void Focus(float z)
        {
            for (int i = 0; i < ground.Count; i++) { var g = ground[i]; float d = Mathf.Max(g.from - z, z - g.to); int use = d > 330f ? 2 : d > 130f ? 1 : 0; for (int k = 0; k < 3; k++) if (g.steps[k].activeSelf != (k == use)) g.steps[k].SetActive(k == use); }
            for (int i = 0; i < near.Count; i++) { float d = near[i].z - z; bool on = d > -170f && d < 430f; if (near[i].go.activeSelf != on) near[i].go.SetActive(on); }
        }
        public void Dispose()
        {
            foreach (var o in owned) if (o != null) Object.Destroy(o);
            owned.Clear(); if (root != null) Object.Destroy(root.gameObject);
        }
    }

    /// <summary>Assembles moving cards for the Puff shader and ribbons for the Flow shader.</summary>
    public sealed class FxBrush
    {
        readonly List<Vector3> pos = new List<Vector3>(), vel = new List<Vector3>(); readonly List<Color32> col = new List<Color32>(); readonly List<Vector4> a = new List<Vector4>(), b = new List<Vector4>(), c = new List<Vector4>(); readonly List<int> tri = new List<int>();
        public int Count => pos.Count;
        public void Puff(Vector3 p, Vector3 velocity, Vector2 size, Color color, float period, float phase, float grow = 1.6f, float gravity = 0f, float spin = 0f, Vector2 axis = default)
        {
            int s = pos.Count; for (int i = 0; i < 4; i++) { pos.Add(p); vel.Add(velocity); col.Add(color); a.Add(new Vector4(i == 0 || i == 3 ? -1f : 1f, i < 2 ? -1f : 1f, size.x, size.y)); b.Add(new Vector4(period, phase, grow, spin)); c.Add(new Vector4(axis.x, 0f, axis.y, gravity)); }
            tri.Add(s); tri.Add(s + 1); tri.Add(s + 2); tri.Add(s); tri.Add(s + 2); tri.Add(s + 3);
        }
        /// <summary>A ribbon along left/right points. flow = (speed, scale across, scale along, density).</summary>
        public void Ribbon(IList<Vector3> left, IList<Vector3> right, Color color, Vector4 flow, float softEnds, float glow, float acrossTiles = 1f)
        {
            int s = pos.Count, n = left.Count; float run = 0f;
            for (int i = 0; i < n; i++)
            {
                if (i > 0) run += Vector3.Distance((left[i] + right[i]) * .5f, (left[i - 1] + right[i - 1]) * .5f);
                for (int k = 0; k < 2; k++) { pos.Add(k == 0 ? left[i] : right[i]); vel.Add(Vector3.up); col.Add(color); a.Add(new Vector4(k, run, 0f, 0f)); b.Add(flow); c.Add(new Vector4(i / (n - 1f), softEnds, glow, 0f)); }
                if (i > 0) { int q = s + i * 2; tri.Add(q - 2); tri.Add(q - 1); tri.Add(q + 1); tri.Add(q - 2); tri.Add(q + 1); tri.Add(q); }
            }
        }
        /// <param name="slack">Widening of the mesh bounds because vertices move in the shader.</param>
        public Mesh ToMesh(string name, float slack)
        {
            var m = new Mesh { name = name, indexFormat = pos.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 }; m.SetVertices(pos); m.SetNormals(vel); m.SetColors(col); m.SetUVs(0, a); m.SetUVs(1, b); m.SetUVs(2, c); m.SetTriangles(tri, 0);
            m.RecalculateBounds(); var bd = m.bounds; bd.Expand(slack); m.bounds = bd; m.UploadMeshData(true); return m;
        }
    }
}
