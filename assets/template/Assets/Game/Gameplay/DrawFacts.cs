#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System.Collections.Generic;
using System.Linq;
using __NS__.Core;
using UnityEngine;

namespace __NS__.Gameplay
{
    /// <summary>Checks P1 to P3 of the maths audit: can the camera leave things out, are distant models simpler, is nothing created while playing. Test builds only.</summary>
    public static class DrawFacts
    {
        const string Pooling = "Assets/Game/Gameplay/ScenePool.cs";
        static long Triangles(Mesh m) { long n = 0; for (int i = 0; i < m.subMeshCount; i++) n += m.GetIndexCount(i) / 3; return n; }
        static Mesh MeshOf(Renderer r) => r is SkinnedMeshRenderer s ? s.sharedMesh : r != null && r.TryGetComponent(out MeshFilter f) ? f.sharedMesh : null;

        public static IEnumerable<AuditFact> Live(Camera cam, RenderLoad load, int madeLate)
        {
            yield return new AuditFact { code = "P3", label = "objects created while playing", actual = madeLate, unit = "objects", source = Pooling, calculation = "all of them were made while the level loaded", impact = "a hitch in busy moments", fix = "size = DrawMath.PoolSize or the pool's Peak" };
            float memory = load.Average("memory/frame"); if (!float.IsNaN(memory)) yield return new AuditFact { code = "P3", label = "managed memory per frame", actual = memory, expected = GraphicsMath.MemoryPerFrame, atMost = true, unit = "bytes", source = "Profiler, GC Allocated In Frame", calculation = $"{memory * 60f * 60f / 1048576f:0.0} MB per minute at 60 fps", impact = "the garbage collector interrupts the game", fix = "find the script in the Profiler, column GC Alloc: strings, LINQ, new lists and closures in Update" };
            if (cam == null) yield break;

            float view = cam.farClipPlane; long all = 0, stuck = 0; Renderer longest = null; float reach = 0f, outside = 0f; string worst = "none"; int checkedMeshes = 0; var seen = new HashSet<Mesh>(); var heavy = new Dictionary<Mesh, (float ratio, string text, long triangles, int budget)>();
            foreach (var r in Object.FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                var m = MeshOf(r); if (m == null || !r.enabled) continue; long n = r.isPartOfStaticBatch ? m.GetIndexCount(Mathf.Min(r.subMeshStartIndex, m.subMeshCount - 1)) / 3 : Triangles(m); all += n; float size = r.bounds.size.magnitude; if (size > reach) { reach = size; longest = r; }
                if (size > view * 0.5f) stuck += n;
                if (m.isReadable && !r.isPartOfStaticBatch && seen.Add(m)) { checkedMeshes++; var b = m.bounds; float scale = Mathf.Max(1e-5f, b.size.magnitude); foreach (var v in m.vertices) { float d = Mathf.Sqrt(b.SqrDistance(v)) / scale; if (d > outside) { outside = d; worst = r.name; } } }
                if (n < 2000 || m.lodCount > 1 || r.isPartOfStaticBatch || r.GetComponentInParent<LODGroup>() != null) continue;
                float away = Mathf.Max(cam.nearClipPlane, Vector3.Distance(cam.transform.position, r.bounds.ClosestPoint(cam.transform.position))), height = DrawMath.ScreenHeight(size, away, cam.fieldOfView); int budget = DrawMath.TriangleBudget(height, cam.pixelHeight, 4f); float ratio = n / (float)budget; // 4 pixels: far beyond the target of 16, so only clear waste is reported
                if (away < view && (!heavy.TryGetValue(m, out var h) || ratio > h.ratio)) heavy[m] = (ratio, $"{r.name} at {away:0} m", n, budget);
            }
            yield return new AuditFact { code = "P1", label = "triangles in objects too long to leave the view", actual = all > 0 ? stuck * 100f / all : 0f, expected = 25f, atMost = true, unit = "%", source = longest != null ? "longest: " + longest.name : "scene", calculation = $"longest {reach:0} m, view {view:0} m; counted from half the view distance", impact = "drawn from start to finish although most of it is out of view", fix = "cut the mesh into pieces of about a fifth of the view distance" };
            yield return new AuditFact { code = "P1", label = "vertices outside the bounds of their mesh", actual = outside * 100f, expected = 1f, atMost = true, unit = "% of its size", source = worst, calculation = $"{checkedMeshes} readable meshes", impact = "vanishes at the edge of the screen while still in view", fix = "mesh.RecalculateBounds() after changing vertices" };
            foreach (var (m, h) in heavy) yield return new AuditFact { code = "P2", label = $"{h.text}, without simpler versions", actual = h.triangles, expected = h.budget, atMost = true, unit = "triangles", source = "mesh " + m.name, calculation = "2 x pi / 4 x (height on screen)^2 / 4 pixels", impact = "triangles smaller than 4 pixels cost time and show nothing", fix = "generateMeshLods = true on import, or Detail.Levels" };
            foreach (var g in Object.FindObjectsByType<LODGroup>(FindObjectsSortMode.None).GroupBy(g => g.name).Select(g => g.First())) foreach (var f in Steps(g)) yield return f;
        }

        /// <summary>Every level must be clearly simpler than the one before, or it only costs memory.</summary>
        public static IEnumerable<AuditFact> Steps(LODGroup group)
        {
            var lods = group.GetLODs(); long before = 0;
            for (int i = 0; i < lods.Length; i++)
            {
                if (lods[i].renderers.Any(r => r != null && r.isPartOfStaticBatch)) yield break; // the mesh is shared by then, the editor half has the real numbers
                long n = lods[i].renderers.Select(MeshOf).Where(m => m != null).Sum(Triangles); if (i > 0 && before > 0) yield return new AuditFact { code = "P2", label = $"{group.name} LOD{i} against LOD{i - 1}", actual = n * 100f / before, expected = 70f, atMost = true, unit = "%", source = "LODGroup " + group.name, calculation = $"{n} / {before} triangles", impact = "an extra model in memory that saves almost nothing", fix = "simplify further (about half per level) or drop the level" };
                before = n;
            }
        }
    }
}
#endif
