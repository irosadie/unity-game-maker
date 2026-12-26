using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Example.Core.Art;
using UnityEditor;
using UnityEngine;

namespace Example.Characters.EditorTools
{
    /// <summary>
    /// Sculpting table: collects SDF blobs, tubes and spheres into one mesh with one skeleton.
    /// Colour borders are cut exactly on the pattern lines, so stripes stay sharp even with few triangles.
    /// </summary>
    sealed class Sculpt
    {
        public const string BakedDir = "Assets/Example/Characters/Baked", ResourceDir = "Assets/Example/Characters/Resources/Characters";

        public readonly struct Region
        {
            public readonly Func<Vector3, float> mask; public readonly Func<int, int> apply;
            public Region(Func<Vector3, float> mask, Func<int, int> apply) { this.mask = mask; this.apply = apply; }
        }
        /// <summary>positive mask = inside the pattern.</summary>
        public static Region Bit(int bit, Func<Vector3, float> mask) => new Region(mask, c => c >= FurBit.Swatch ? c : c | bit);
        public static Region Set(int swatch, Func<Vector3, float> mask) => new Region(mask, _ => FurBit.Swatch + swatch);

        sealed class Bone { public string name; public int parent; public Vector3 pos; public Quaternion rot; }
        readonly List<Bone> bones = new List<Bone>();
        readonly List<Vector3> pos = new List<Vector3>(), nor = new List<Vector3>();
        readonly List<Vector2> codes = new List<Vector2>();
        readonly List<BoneWeight> weights = new List<BoneWeight>();
        readonly List<int> tris = new List<int>();
        readonly List<Func<Vector3, float>> solids = new List<Func<Vector3, float>>();
        public readonly string name;
        public int Triangles => tris.Count / 3;
        /// <summary>Strength of the shading in creases.</summary>
        public float occlusion = 0.85f;

        public Sculpt(string name) { this.name = name; }

        // ---------- Bones ----------
        public int AddBone(string bone, int parent, Vector3 p, Quaternion? r = null) { bones.Add(new Bone { name = bone, parent = parent, pos = p, rot = r ?? Quaternion.identity }); return bones.Count - 1; }
        public static Func<Vector3, BoneWeight> Rigid(int bone) => _ => new BoneWeight { boneIndex0 = bone, weight0 = 1f };
        /// <summary>Weights blend by the distance to each part; soft = joint width.</summary>
        public static Func<Vector3, BoneWeight> Blend(float soft, params (int bone, Func<Vector3, float> sdf)[] parts) => p =>
        {
            var list = new List<(int bone, float w)>(); float min = float.MaxValue;
            foreach (var part in parts) min = Mathf.Min(min, part.sdf(p));
            foreach (var part in parts) list.Add((part.bone, Mathf.Exp(-(part.sdf(p) - min) / soft)));
            return Pack(list);
        };
        public static BoneWeight Pack(List<(int bone, float w)> list)
        {
            var top = list.GroupBy(x => x.bone).Select(g => (bone: g.Key, w: g.Sum(x => x.w))).OrderByDescending(x => x.w).Take(4).ToList();
            float sum = top.Sum(x => x.w); while (top.Count < 4) top.Add((0, 0f));
            return new BoneWeight { boneIndex0 = top[0].bone, weight0 = top[0].w / sum, boneIndex1 = top[1].bone, weight1 = top[1].w / sum, boneIndex2 = top[2].bone, weight2 = top[2].w / sum, boneIndex3 = top[3].bone, weight3 = top[3].w / sum };
        }

        // ---------- Shapes ----------
        /// <summary>Organic blob. detail = sample cell size, budget = triangles after simplification (before pattern cuts).</summary>
        public void Blob(Func<Vector3, float> sdf, float detail, int budget, int code, Func<Vector3, BoneWeight> weight, params Region[] regions)
        {
            solids.Add(sdf);
            var mesh = SdfMesher.Build(name, FindBounds(sdf), Resolution(sdf, detail), sdf, (_, _) => Color.white);
            var v = new List<Vector3>(mesh.vertices); var t = new List<int>(mesh.triangles);
            UnityEngine.Object.DestroyImmediate(mesh);
            Vector3 Project(Vector3 p) { for (int i = 0; i < 3; i++) p -= Gradient(sdf, p, detail * 0.4f) * Mathf.Clamp(sdf(p), -detail, detail); return p; }
            Decimator.Run(v, t, budget, Project);
            Emit(v, null, t, code, weight, regions, Project, p => Gradient(sdf, p, detail * 0.5f));
        }

        public static Vector3 Gradient(Func<Vector3, float> f, Vector3 p, float h)
        {
            var g = new Vector3(f(p + Vector3.right * h) - f(p - Vector3.right * h), f(p + Vector3.up * h) - f(p - Vector3.up * h), f(p + Vector3.forward * h) - f(p - Vector3.forward * h));
            return g.sqrMagnitude > 1e-14f ? g.normalized : Vector3.up;
        }
        Vector3 probe;
        /// <summary>Centre of the shape search area, for objects far from the origin.</summary>
        public Sculpt Around(Vector3 center) { probe = center; return this; }
        Bounds FindBounds(Func<Vector3, float> sdf)
        {
            const float s = 0.08f; Vector3 min = Vector3.one * 99f, max = -min;
            for (float x = -1.7f; x < 1.7f; x += s) for (float y = -1.4f; y < 3f; y += s) for (float z = -1.7f; z < 1.7f; z += s)
            { var p = new Vector3(x, y, z) + probe; if (sdf(p) < s * 0.95f) { min = Vector3.Min(min, p); max = Vector3.Max(max, p); } }
            var b = new Bounds(); b.SetMinMax(min - Vector3.one * 0.07f, max + Vector3.one * 0.07f); return b;
        }
        int Resolution(Func<Vector3, float> sdf, float detail) { var s = FindBounds(sdf).size; return Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(s.x, Mathf.Max(s.y, s.z)) / detail), 8, 110); }

        /// <summary>The first surface point hit from outside.</summary>
        public static Vector3 Hit(Func<Vector3, float> sdf, Vector3 from, Vector3 dir)
        {
            dir.Normalize(); for (int i = 0; i < 160; i++) { float d = sdf(from); if (d < 0.0004f) break; from += dir * d * 0.6f; } return from;
        }

        public void Ball(Vector3 c, Vector3 r, Quaternion rot, int sides, int code, Func<Vector3, BoneWeight> weight, params Region[] regions)
        {
            int rings = Mathf.Max(3, sides / 2); var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>();
            for (int i = 0; i <= rings; i++) for (int j = 0; j < sides; j++)
            {
                float a = Mathf.PI * i / rings, b = Mathf.PI * 2f * j / sides;
                var u = new Vector3(Mathf.Sin(a) * Mathf.Cos(b), Mathf.Sin(a) * Mathf.Sin(b), Mathf.Cos(a));
                v.Add(c + rot * Vector3.Scale(u, r)); n.Add(rot * new Vector3(u.x / r.x, u.y / r.y, u.z / r.z).normalized);
            }
            Grid(t, rings + 1, sides, true);
            Emit(v, n, t, code, weight, regions, null, null);
        }

        /// <summary>Tube along points; radius(u) returns (width, thickness) for u 0..1.</summary>
        public void Tube(IReadOnlyList<Vector3> path, Func<float, Vector2> radius, int sides, int code, Func<Vector3, BoneWeight> weight, Vector3? up = null, bool closed = false, params Region[] regions)
        {
            var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>(); int m = path.Count;
            Vector3 lastUp = up ?? Vector3.up;
            for (int i = 0; i < m; i++)
            {
                Vector3 prev = path[closed ? (i + m - 1) % m : Mathf.Max(0, i - 1)], next = path[closed ? (i + 1) % m : Mathf.Min(m - 1, i + 1)];
                Vector3 dir = (next - prev).normalized; Vector3 hint = up ?? lastUp;
                Vector3 side = Vector3.Cross(hint, dir); if (side.sqrMagnitude < 1e-5f) side = Vector3.Cross(Vector3.forward, dir); side.Normalize();
                Vector3 top = Vector3.Cross(dir, side); lastUp = top; Vector2 r = radius(m > 1 ? i / (float)(m - 1) : 0f);
                for (int j = 0; j < sides; j++)
                {
                    float a = Mathf.PI * 2f * j / sides, c = Mathf.Cos(a), s = Mathf.Sin(a);
                    v.Add(path[i] + side * (c * r.x) + top * (s * r.y)); n.Add((side * (c * r.y) + top * (s * r.x)).normalized);
                }
            }
            Grid(t, m, sides, true);
            if (closed) for (int j = 0; j < sides; j++) { int a = (m - 1) * sides + j, b = (m - 1) * sides + (j + 1) % sides, c = j, d = (j + 1) % sides; t.Add(a); t.Add(b); t.Add(d); t.Add(a); t.Add(d); t.Add(c); }
            Emit(v, n, t, code, weight, regions, null, null);
        }

        /// <summary>Lathed object around the Y axis: profile (radius, height) from top to bottom.</summary>
        public void Lathe(Vector3 c, Vector2[] profile, int sides, int code, Func<Vector3, BoneWeight> weight, params Region[] regions)
        {
            for (int k = 0; k < profile.Length - 1; k++) // each segment has its own normals so the corners stay crisp
            {
                var v = new List<Vector3>(); var n = new List<Vector3>(); var t = new List<int>(); Vector2 d = profile[k + 1] - profile[k];
                for (int i = 0; i < 2; i++) for (int j = 0; j < sides; j++)
                {
                    float a = j * Mathf.PI * 2f / sides; var dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)); Vector2 q = profile[k + i];
                    v.Add(c + dir * q.x + Vector3.up * q.y); n.Add((dir * -d.y + Vector3.up * d.x).normalized);
                }
                Grid(t, 2, sides, true); Emit(v, n, t, code, weight, regions, null, null);
            }
        }

        /// <summary>A custom mesh (canopy). Triangle winding is fixed to follow the normals.</summary>
        public void Raw(List<Vector3> v, List<Vector3> n, List<int> t, int code, Func<Vector3, BoneWeight> weight, params Region[] regions) => Emit(v, n, t, code, weight, regions, null, null);

        static void Grid(List<int> t, int rows, int cols, bool wrap)
        {
            for (int i = 0; i < rows - 1; i++) for (int j = 0; j < (wrap ? cols : cols - 1); j++)
            { int a = i * cols + j, b = i * cols + (j + 1) % cols, c = a + cols, d = b + cols; t.Add(a); t.Add(b); t.Add(d); t.Add(a); t.Add(d); t.Add(c); }
        }

        /// <summary>Marks the distance of another object that also darkens creases (without creating a mesh).</summary>
        public void Occluder(Func<Vector3, float> sdf) => solids.Add(sdf);

        void Emit(List<Vector3> v, List<Vector3> n, List<int> t, int baseCode, Func<Vector3, BoneWeight> weight, Region[] regions, Func<Vector3, Vector3> project, Func<Vector3, Vector3> normal)
        {
            var code = Enumerable.Repeat(baseCode, t.Count / 3).ToList();
            foreach (var r in regions) { Refine(v, n, t, code, r.mask, project); Split(v, n, t, code, r, project); }
            var map = new Dictionary<(int, int), int>();
            for (int f = 0; f < code.Count; f++)
            {
                int i0 = t[f * 3], i1 = t[f * 3 + 1], i2 = t[f * 3 + 2];
                Vector3 cross = Vector3.Cross(v[i1] - v[i0], v[i2] - v[i0]);
                if (cross.sqrMagnitude < 1e-14f) continue;
                if (n != null && Vector3.Dot(cross, n[i0] + n[i1] + n[i2]) < 0f) (i1, i2) = (i2, i1);
                foreach (int i in new[] { i0, i1, i2 })
                {
                    if (!map.TryGetValue((i, code[f]), out int id))
                    {
                        id = pos.Count; map[(i, code[f])] = id;
                        pos.Add(v[i]); nor.Add(n != null ? n[i].normalized : normal(v[i])); codes.Add(new Vector2(code[f], 1f)); weights.Add(weight(v[i]));
                    }
                    tris.Add(id);
                }
            }
        }

        /// <summary>Precision of the pattern lines in metres.</summary>
        public float tolerance = 0.006f;

        /// <summary>Adds triangles only where a pattern line is too fine for its base mesh.</summary>
        void Refine(List<Vector3> v, List<Vector3> n, List<int> t, List<int> code, Func<Vector3, float> mask, Func<Vector3, Vector3> project)
        {
            var m = new List<float>(); foreach (var p in v) m.Add(mask(p));
            for (int pass = 0; pass < 9; pass++)
            {
                var mark = new Dictionary<(int, int), int>(); var tested = new Dictionary<(int, int), bool>();
                (int, int) Key(int a, int b) => a < b ? (a, b) : (b, a);
                float Len(int a, int b) => (v[a] - v[b]).magnitude;
                bool Missed(int a, int b)
                {
                    if (Len(a, b) < tolerance * 3f) return false;
                    float line = m[a] * m[b] < 0f ? m[a] / (m[a] - m[b]) : -1f;
                    for (int k = 1; k < 8; k++)
                    {
                        float u = k / 8f, x = mask(Vector3.Lerp(v[a], v[b], u)); if (Mathf.Abs(x) < tolerance * 0.7f) continue;
                        bool expect = line < 0f ? m[a] + m[b] > 0f : u < line == m[a] > 0f;
                        if (x > 0f != expect) return true;
                    }
                    return false;
                }
                for (int f = 0; f < code.Count; f++)
                {
                    int a = t[f * 3], b = t[f * 3 + 1], c = t[f * 3 + 2]; bool any = false;
                    foreach (var (i, j) in new[] { (a, b), (b, c), (c, a) })
                    {
                        var key = Key(i, j); if (!tested.TryGetValue(key, out bool bad)) tested[key] = bad = Missed(i, j);
                        if (bad) { mark[key] = -1; any = true; }
                    }
                    if (any) continue;
                    // A spot in the middle of a triangle, or a line that curves too much inside it.
                    bool curved; float size = Mathf.Max(Len(a, b), Mathf.Max(Len(b, c), Len(c, a)));
                    if (size < tolerance * 4f) continue;
                    var cut = new List<Vector3>(); foreach (var (i, j) in new[] { (a, b), (b, c), (c, a) }) if (m[i] * m[j] < 0f) cut.Add(Vector3.Lerp(v[i], v[j], m[i] / (m[i] - m[j])));
                    if (cut.Count == 2) curved = Mathf.Abs(mask((cut[0] + cut[1]) * 0.5f)) > tolerance;
                    else { float x = mask((v[a] + v[b] + v[c]) / 3f); curved = Mathf.Abs(x) > tolerance * 0.7f && x > 0f != m[a] + m[b] + m[c] > 0f; }
                    if (!curved) continue;
                    mark[Len(a, b) >= Len(b, c) && Len(a, b) >= Len(c, a) ? Key(a, b) : Len(b, c) >= Len(c, a) ? Key(b, c) : Key(c, a)] = -1;
                }
                if (mark.Count == 0) break;
                foreach (var key in new List<(int, int)>(mark.Keys))
                {
                    var (a, b) = key; Vector3 p = (v[a] + v[b]) * 0.5f; if (project != null) p = project(p);
                    mark[key] = v.Count; v.Add(p); n?.Add((n[a] + n[b]).normalized); m.Add(mask(p));
                }
                int count = code.Count;
                for (int f = 0; f < count; f++)
                {
                    int a = t[f * 3], b = t[f * 3 + 1], c = t[f * 3 + 2];
                    int Mid(int i, int j) => mark.TryGetValue(Key(i, j), out int id) ? id : -1;
                    int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a); int hits = (ab >= 0 ? 1 : 0) + (bc >= 0 ? 1 : 0) + (ca >= 0 ? 1 : 0);
                    if (hits == 0) continue;
                    void Put(int slot, int i, int j, int k) { if (slot < 0) { t.Add(i); t.Add(j); t.Add(k); code.Add(code[f]); } else { t[f * 3] = i; t[f * 3 + 1] = j; t[f * 3 + 2] = k; } }
                    if (hits == 3) { Put(0, ab, bc, ca); Put(-1, a, ab, ca); Put(-1, ab, b, bc); Put(-1, ca, bc, c); continue; }
                    // Rotate so the first marked edge is a-b (and b-c when there are two).
                    while (!(ab >= 0 && (hits == 1 || bc >= 0))) { (a, b, c) = (b, c, a); (ab, bc, ca) = (bc, ca, ab); }
                    if (hits == 1) { Put(0, a, ab, c); Put(-1, ab, b, c); }
                    else { Put(0, ab, b, bc); if (Len(ab, c) < Len(a, bc)) { Put(-1, a, ab, c); Put(-1, ab, bc, c); } else { Put(-1, a, ab, bc); Put(-1, a, bc, c); } }
                }
            }
        }

        static void Split(List<Vector3> v, List<Vector3> n, List<int> t, List<int> code, Region r, Func<Vector3, Vector3> project)
        {
            var m = new List<float>(v.Count); foreach (var p in v) m.Add(r.mask(p));
            // Nudge corners that are almost exactly on the line, so no needle triangles appear.
            var snap = new Dictionary<int, (float t, int to)>();
            for (int i = 0; i < t.Count; i++)
            {
                int a = t[i], b = t[i - i % 3 + (i + 1) % 3];
                for (int k = 0; k < 2; k++, (a, b) = (b, a))
                    if (m[a] * m[b] < 0f) { float u = m[a] / (m[a] - m[b]); if (u < 0.22f && (!snap.TryGetValue(a, out var s) || u < s.t)) snap[a] = (u, b); }
            }
            var old = v.ToArray();
            foreach (var s in snap)
            {
                Vector3 p = Vector3.Lerp(old[s.Key], old[s.Value.to], s.Value.t);
                v[s.Key] = project != null ? project(p) : p; if (n != null) n[s.Key] = Vector3.Lerp(n[s.Key], n[s.Value.to], s.Value.t); m[s.Key] = 0f;
            }
            var cuts = new Dictionary<(int, int), int>();
            int Cut(int a, int b)
            {
                var key = a < b ? (a, b) : (b, a);
                if (cuts.TryGetValue(key, out int id)) return id;
                float u = m[a] / (m[a] - m[b]); Vector3 p = Vector3.Lerp(v[a], v[b], u);
                v.Add(project != null ? project(p) : p); n?.Add(Vector3.Lerp(n[a], n[b], u)); m.Add(0f);
                return cuts[key] = v.Count - 1;
            }
            int faces = code.Count;
            void Add(int a, int b, int c, bool inside, int f) { t.Add(a); t.Add(b); t.Add(c); code.Add(inside ? r.apply(code[f]) : code[f]); }
            var dead = new bool[faces];
            for (int f = 0; f < faces; f++)
            {
                int a = t[f * 3], b = t[f * 3 + 1], c = t[f * 3 + 2];
                bool pos = m[a] > 0f || m[b] > 0f || m[c] > 0f, neg = m[a] < 0f || m[b] < 0f || m[c] < 0f;
                if (!neg) { if (pos || r.mask((v[a] + v[b] + v[c]) / 3f) > 0f) code[f] = r.apply(code[f]); continue; }
                if (!pos) continue;
                dead[f] = true;
                // Rotate so a is alone on its side, or exactly on the line.
                for (int k = 0; k < 3; k++)
                {
                    if (m[a] == 0f || (m[b] != 0f && m[c] != 0f && m[a] * m[b] < 0f && m[a] * m[c] < 0f)) break;
                    (a, b, c) = (b, c, a);
                }
                if (m[a] == 0f) { int x = Cut(b, c); Add(a, b, x, m[b] > 0f, f); Add(a, x, c, m[c] > 0f, f); }
                else { int x = Cut(a, b), y = Cut(a, c); Add(a, x, y, m[a] > 0f, f); Add(x, b, c, m[b] > 0f, f); Add(x, c, y, m[b] > 0f, f); }
            }
            int w = 0;
            for (int f = 0; f < code.Count; f++)
            {
                if (f < faces && dead[f]) continue;
                for (int k = 0; k < 3; k++) t[w * 3 + k] = t[f * 3 + k]; code[w++] = code[f];
            }
            t.RemoveRange(w * 3, t.Count - w * 3); code.RemoveRange(w, code.Count - w);
        }

        // ---------- Save ----------
        Mesh ToMesh(Palette final)
        {
            for (int i = 0; i < pos.Count; i++)
            {
                float open = 0f;
                foreach (float d in new[] { 0.05f, 0.11f, 0.2f })
                {
                    float near = d; Vector3 p = pos[i] + nor[i] * d; foreach (var s in solids) near = Mathf.Min(near, s(p));
                    open += Mathf.Clamp01(near / d) / 3f;
                }
                codes[i] = new Vector2(codes[i].x, Mathf.Lerp(1f, Mathf.Clamp01(open * 1.15f), occlusion));
            }
            var mesh = new Mesh { name = name };
            mesh.SetVertices(pos); mesh.SetNormals(nor); mesh.SetUVs(0, codes); mesh.SetTriangles(tris, 0);
            if (final != null) { MeshPainter.Paint(mesh, final); mesh.SetUVs(0, (List<Vector2>)null); }
            else mesh.SetColors(new Color32[pos.Count]);
            if (bones.Count > 0) { mesh.boneWeights = weights.ToArray(); mesh.bindposes = bones.Select(b => Matrix4x4.TRS(b.pos, b.rot, Vector3.one).inverse).ToArray(); }
            mesh.RecalculateBounds();
            return mesh;
        }

        static Mesh Store(Mesh mesh, string dir)
        {
            Directory.CreateDirectory(dir); string path = $"{dir}/{mesh.name}.asset";
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old == null) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
            old.Clear(); // copied through the API: CopySerialized can leave an empty mesh
            old.vertices = mesh.vertices; old.normals = mesh.normals; old.colors32 = mesh.colors32; old.uv = mesh.uv; old.triangles = mesh.triangles;
            old.boneWeights = mesh.boneWeights; old.bindposes = mesh.bindposes; old.bounds = mesh.bounds; EditorUtility.SetDirty(old); UnityEngine.Object.DestroyImmediate(mesh); return old;
        }

        /// <param name="final">Fixed palette; null when coloured at runtime.</param>
        public void SaveMesh(Palette final) { Store(ToMesh(final), ResourceDir); Report(); }

        public void SaveRig(Palette final, Material material, Bounds bounds)
        {
            var mesh = Store(ToMesh(final), BakedDir);
            var root = new GameObject(name); var made = new Transform[bones.Count];
            for (int i = 0; i < bones.Count; i++)
            {
                made[i] = new GameObject(bones[i].name).transform;
                made[i].SetParent(bones[i].parent < 0 ? root.transform : made[bones[i].parent], false);
                made[i].SetPositionAndRotation(bones[i].pos, bones[i].rot);
            }
            var skin = root.AddComponent<SkinnedMeshRenderer>();
            if (mesh.vertexCount != pos.Count) throw new Exception("Failed to save mesh: " + name);
            skin.sharedMesh = mesh; skin.bones = made; skin.rootBone = made[0]; skin.sharedMaterial = material; skin.quality = SkinQuality.Bone4;
            bounds.center -= bones[0].pos; skin.localBounds = bounds; skin.updateWhenOffscreen = false;
            Directory.CreateDirectory(ResourceDir);
            PrefabUtility.SaveAsPrefabAsset(root, $"{ResourceDir}/{name}.prefab");
            UnityEngine.Object.DestroyImmediate(root); Report();
        }
        void Report() => Debug.Log($"EXAMPLE MESH {name}: {Triangles} triangles, {pos.Count} vertices, {bones.Count} bones");
    }
}
