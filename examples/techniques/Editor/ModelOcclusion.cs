using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Example.Techniques.EditorTools
{
    /// <summary>
    /// The nearest thing to light baking for models that are placed while the game runs (levels from data, endless roads): corner shade is stored in the model itself, so it works at any place and any angle.
    /// It holds shade only, no coloured bounced light; that part comes from the sky. Materials of Game/Surface get "_ModelAo" switched on.
    /// </summary>
    public static class ModelOcclusion
    {
        /// <param name="reach">Metres within which something nearby takes light away.</param>
        /// <param name="maxEdge">Longer edges are split first: the shade is stored per corner point, and a wall with four corners has no room for it. 0.25 is smooth up close; 0.5 needs a quarter of the points but shows a jagged edge, so only for things far away.</param>
        public static void Bake(string prefabPath, float reach = 1.5f, float maxEdge = 0.25f, int rays = 128)
        {
            string folder = Path.ChangeExtension(prefabPath, null) + "Meshes/"; Directory.CreateDirectory(folder); AssetDatabase.Refresh();
            var root = PrefabUtility.LoadPrefabContents(prefabPath); var physics = root.scene.GetPhysicsScene(); var added = new List<Object>(); int points = 0;
            try
            {
                var parts = root.GetComponentsInChildren<MeshFilter>(); var made = new List<(MeshFilter part, Mesh mesh)>();
                foreach (var p in parts) { if (p.sharedMesh == null) continue; var c = p.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = p.sharedMesh; added.Add(c); }
                var ground = new GameObject("Ground"); ground.transform.SetParent(root.transform, false); var box = ground.AddComponent<BoxCollider>(); box.center = new Vector3(0f, -0.5f, 0f); box.size = new Vector3(200f, 1f, 200f); added.Add(ground); // stands on y = 0
                Physics.SyncTransforms(); bool back = Physics.queriesHitBackfaces; Physics.queriesHitBackfaces = true;
                for (int i = 0; i < parts.Length; i++)
                {
                    if (parts[i].sharedMesh == null) continue; var m = Split(parts[i].sharedMesh, parts[i].transform.localToWorldMatrix, maxEdge); m.name = parts[i].name + i; var v = m.vertices; var n = m.normals; var shade = new Color[v.Length]; points += v.Length;
                    for (int k = 0; k < v.Length; k++)
                    {
                        Vector3 at = parts[i].transform.TransformPoint(v[k]), up = parts[i].transform.TransformDirection(n[k]).normalized; at += up * 0.02f; var turn = Quaternion.FromToRotation(Vector3.up, up); float open = 0f;
                        for (int r = 0; r < rays; r++)
                        {
                            float a = r * 2.399963f, h = (r + 0.5f) / rays, s = Mathf.Sqrt(h); // evenly spread, weighted by the cosine
                            open += physics.Raycast(at, turn * new Vector3(s * Mathf.Cos(a), Mathf.Sqrt(1f - h), s * Mathf.Sin(a)), out var hit, reach) ? hit.distance / reach : 1f;
                        }
                        float o = Mathf.Max(open / rays, 0.25f); shade[k] = new Color(o, o, o, 1f);
                    }
                    m.colors = Soften(m, shade); string at2 = folder + m.name + ".asset"; AssetDatabase.DeleteAsset(at2); AssetDatabase.CreateAsset(m, at2); made.Add((parts[i], m));
                }
                Physics.queriesHitBackfaces = back; foreach (var o in added) Object.DestroyImmediate(o);
                foreach (var (part, mesh) in made) { part.sharedMesh = mesh; foreach (var mat in part.GetComponent<Renderer>().sharedMaterials) if (mat != null && mat.HasProperty("_ModelAo")) { mat.SetFloat("_ModelAo", 1f); mat.EnableKeyword("_MODEL_AO"); EditorUtility.SetDirty(mat); } }
                PrefabUtility.SaveAsPrefabAsset(root, prefabPath); Debug.Log($"GAME MODEL AO {Path.GetFileName(prefabPath)}: {made.Count} parts, {points} points");
            }
            finally { PrefabUtility.UnloadPrefabContents(root); AssetDatabase.SaveAssets(); }
        }

        /// <summary>Averages every point with its neighbours, so no single point stands out as a tooth along an edge.</summary>
        static Color[] Soften(Mesh m, Color[] shade)
        {
            for (int pass = 0; pass < 2; pass++)
            {
                var sum = new float[shade.Length]; var count = new int[shade.Length]; var t = m.triangles;
                for (int i = 0; i < t.Length; i += 3) for (int k = 0; k < 3; k++) { int a = t[i + k], b = t[i + (k + 1) % 3]; sum[a] += shade[b].r; count[a]++; sum[b] += shade[a].r; count[b]++; }
                var next = new Color[shade.Length]; for (int i = 0; i < next.Length; i++) { float s = count[i] > 0 ? Mathf.Lerp(shade[i].r, sum[i] / count[i], 0.5f) : shade[i].r; next[i] = new Color(s, s, s, 1f); } shade = next;
            }
            return shade;
        }

        /// <summary>Halves every edge longer than the limit. Neighbours split the same edge at the same place, so no gaps open.</summary>
        static Mesh Split(Mesh from, Matrix4x4 world, float limit)
        {
            var v = new List<Vector3>(from.vertices); var n = new List<Vector3>(from.normals); var t = new List<Vector4>(from.tangents); var uv = new List<Vector2>(from.uv); bool hasT = t.Count == v.Count, hasUv = uv.Count == v.Count; var middle = new Dictionary<(int, int), int>();
            int Half(int a, int b)
            {
                var key = a < b ? (a, b) : (b, a); if (middle.TryGetValue(key, out int i)) return i; i = v.Count; v.Add((v[a] + v[b]) * 0.5f); n.Add((n[a] + n[b]).normalized); if (hasUv) uv.Add((uv[a] + uv[b]) * 0.5f);
                if (hasT) { Vector3 d = ((Vector3)t[a] + (Vector3)t[b]).normalized; t.Add(new Vector4(d.x, d.y, d.z, t[a].w)); } return middle[key] = i;
            }
            float Length(int a, int b) => world.MultiplyVector(v[a] - v[b]).magnitude;
            var parts = new List<List<int>>();
            for (int s = 0; s < from.subMeshCount; s++)
            {
                var todo = new Stack<(int, int, int)>(); var old = from.GetTriangles(s); for (int i = 0; i < old.Length; i += 3) todo.Push((old[i], old[i + 1], old[i + 2])); var done = new List<int>();
                while (todo.Count > 0)
                {
                    var (a, b, c) = todo.Pop(); float ab = Length(a, b), bc = Length(b, c), ca = Length(c, a); float most = Mathf.Max(ab, bc, ca);
                    if (most <= limit || v.Count > 60000) { done.Add(a); done.Add(b); done.Add(c); continue; }
                    if (most == ab) { int m = Half(a, b); todo.Push((a, m, c)); todo.Push((m, b, c)); } else if (most == bc) { int m = Half(b, c); todo.Push((b, m, a)); todo.Push((m, c, a)); } else { int m = Half(c, a); todo.Push((c, m, b)); todo.Push((m, a, b)); }
                }
                parts.Add(done);
            }
            var mesh = new Mesh { indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16 }; mesh.SetVertices(v); mesh.SetNormals(n); if (hasT) mesh.SetTangents(t); if (hasUv) mesh.SetUVs(0, uv); mesh.subMeshCount = parts.Count; for (int s = 0; s < parts.Count; s++) mesh.SetTriangles(parts[s], s); mesh.RecalculateBounds(); return mesh;
        }
    }
}
