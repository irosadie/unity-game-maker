using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Example.Game;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityMeshSimplifier;

namespace Example.EditorTools
{
    /// <summary>Turns raw GLB files into prefabs that save draw calls: every part without a texture is merged into one vertex color material.</summary>
    public static partial class AssetBaker
    {
        const string Root = "Assets/_Example/", Models = Root + "Art/Models/", Tex = Root + "Art/Textures/Model/", Out = Root + "Baked/";
        [Serializable] class Info { public string name, baseMap, normalMap, alpha; public float[] color, emissive; public float metallic, roughness, cutoff; public bool hasOrm, doubleSided; }
        [Serializable] class Item { public string asset; public Info[] mats; }
        [Serializable] class Table { public Item[] items; }
        static Dictionary<string, Dictionary<string, Info>> table;
        static Dictionary<string, Material> mats;
        static Material vertexMat;
        static Catalog cat;

        class Bucket { public Material mat; public List<int> tris = new List<int>(); }
        class Builder
        {
            public List<Vector3> v = new List<Vector3>(), n = new List<Vector3>(); public List<Color32> c = new List<Color32>();
            public List<Vector2> uv = new List<Vector2>(); public List<Vector4> m = new List<Vector4>();
            public List<BoneWeight> w = new List<BoneWeight>(); public List<Transform> bones = new List<Transform>(); public List<Matrix4x4> bind = new List<Matrix4x4>();
            public Dictionary<Material, Bucket> b = new Dictionary<Material, Bucket>(); public bool normalMapped;
            public string rideablePart;
            public List<Vector4> detail = new List<Vector4>();
        }

        static void ReadMaterialTable() =>
            table = JsonUtility.FromJson<Table>(File.ReadAllText(Models + "materials.json")).items.ToDictionary(
                i => i.asset, i => i.mats.GroupBy(m => m.name).ToDictionary(g => g.Key, g => g.First()));

        public static void BakeAll()
        {
            ReadMaterialTable();
            mats = new Dictionary<string, Material>();
            AssetDatabase.DeleteAsset(Out.TrimEnd('/')); AssetDatabase.CreateFolder(Root.TrimEnd('/'), "Baked");
            foreach (var d in new[] { "Mesh", "Mat", "Prefab" }) AssetDatabase.CreateFolder(Out.TrimEnd('/'), d);
            FixTextures(); FixCharacterImport();
            cat = ScriptableObject.CreateInstance<Catalog>(); AssetDatabase.CreateAsset(cat, Out + "Catalog.asset");
            vertexMat = Save(new Material(Shader.Find("Example/Vertex")), "vertex"); cat.vertexMaterial = vertexMat;
            cat.jackets = new[] { "blue", "orange", "red" }.Select(j => AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + "jacket_" + j + ".jpg")).ToArray();

            foreach (var g in table.Keys.GroupBy(k => k.Length > 3 && k[k.Length - 3] == '_' && k[k.Length - 2] == 'L' ? k.Substring(0, k.Length - 3) : k))
            {
                if (g.Key.EndsWith("_P")) continue; // player motorbike: assembled by Rig below, not a static prefab
                if (g.Key.StartsWith("c_")) Character(g.Key, g.First());
                else Static(g.Key, g.OrderBy(x => x).Skip(g.Key == "b_minimarket" && g.Count() > 1 ? 1 : 0).ToArray());
            }
            PrepareMotorMaterials();
            foreach (var bike in new[] { "underbone", "maxi" }) Rig("v_" + bike + "_P", "r_" + bike);
            Npc(); RiderGearBaker.Bake(); EditorUtility.SetDirty(cat); AssetDatabase.SaveAssets();
            Debug.Log($"EXAMPLE bake done: {cat.entries.Count} prefabs, {mats.Count} textured materials");
        }

        static Material Save(Material m, string name) { m.enableInstancing = false; AssetDatabase.CreateAsset(m, Out + "Mat/" + name + ".mat"); return m; }

        static void FixTextures()
        {
            AssetDatabase.StartAssetEditing();
            foreach (var p in Directory.GetFiles(Root + "Art/Textures", "*.*", SearchOption.AllDirectories).Where(f => !f.EndsWith(".meta")))
            {
                var t = (TextureImporter)AssetImporter.GetAtPath(p); if (t == null || t.userData == "example") continue;
                bool nor = p.Contains("nor_gl") || p.EndsWith("_normal.jpg") || p.EndsWith("_nor.jpg");
                t.textureType = nor ? TextureImporterType.NormalMap : TextureImporterType.Default; t.mipmapEnabled = true; t.anisoLevel = p.Contains("Surface") ? 4 : 1; t.streamingMipmaps = false;
                t.alphaIsTransparency = p.EndsWith(".png") && !p.Contains("worker_strands"); t.mipMapsPreserveCoverage = p.EndsWith(".png"); t.alphaTestReferenceValue = .4f; t.isReadable = false;
                t.SetPlatformTextureSettings(new TextureImporterPlatformSettings { name = "Android", overridden = true, maxTextureSize = 1024, format = nor || p.Contains("Surface") ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_8x8 });
                t.userData = "example"; t.SaveAndReimport();
            }
            AssetDatabase.StopAssetEditing(); AssetDatabase.Refresh();
        }

        static void FixCharacterImport()
        {
            foreach (var p in Directory.GetFiles(Models, "c_*.glb"))
            {
                var im = AssetImporter.GetAtPath(p); var so = new SerializedObject(im); var it = so.GetIterator(); bool hit = false;
                while (it.Next(true)) if (it.name.ToLower().Contains("animationmethod")) { hit = true; if (it.intValue != 1) { it.intValue = 1; so.ApplyModifiedPropertiesWithoutUndo(); im.SaveAndReimport(); } break; }
                if (!hit) Debug.LogWarning("glTF animation settings not found: " + p);
            }
        }

        // ---------- material ----------
        static Material MatFor(string asset, Info i, bool vehicle)
        {
            bool blend = i.alpha == "BLEND";
            if (string.IsNullOrEmpty(i.baseMap) && (!blend || vehicle)) return vertexMat;
            string key = $"{i.baseMap}|{i.normalMap}|{i.alpha}|{string.Join(",", i.color.Select(c => c.ToString("F2")))}|{i.roughness:F1}|{i.metallic:F1}|{i.doubleSided}";
            if (mats.TryGetValue(key, out var m)) return m;
            m = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            if (!string.IsNullOrEmpty(i.baseMap)) m.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + i.baseMap));
            m.SetColor("_BaseColor", new Color(i.color[0], i.color[1], i.color[2], i.color[3]).gamma);
            if (!string.IsNullOrEmpty(i.normalMap)) { m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Tex + i.normalMap)); m.EnableKeyword("_NORMALMAP"); }
            m.SetFloat("_Metallic", i.hasOrm ? 0 : i.metallic * .8f); m.SetFloat("_Smoothness", i.hasOrm ? .18f : Mathf.Clamp01(1 - i.roughness) * .9f);
            if (i.alpha == "MASK") { m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", .4f); m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = (int)RenderQueue.AlphaTest; }
            if (i.doubleSided || i.alpha == "MASK") { m.SetFloat("_Cull", 0); m.doubleSidedGI = true; }
            if (blend)
            {
                bool hair = asset.StartsWith("c_");
                if (hair) { m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", .35f); m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = (int)RenderQueue.AlphaTest; m.SetFloat("_Cull", 0); }
                else { m.SetFloat("_Surface", 1); m.SetFloat("_SrcBlend", (int)BlendMode.SrcAlpha); m.SetFloat("_DstBlend", (int)BlendMode.OneMinusSrcAlpha); m.SetFloat("_ZWrite", 0); m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT"); m.SetOverrideTag("RenderType", "Transparent"); m.renderQueue = (int)RenderQueue.Transparent; m.SetFloat("_Smoothness", .9f); }
            }
            Save(m, $"{mats.Count:000}_{i.name.Replace(' ', '_').Replace('.', '_')}"); mats[key] = m; return m;
        }

        // ---------- merging ----------
        static void Append(Builder o, string asset, Mesh mesh, Material[] ms, Matrix4x4 x, int boneBase = -1, BoneWeight[] bw = null, Func<string, bool> filter = null)
        {
            var V = mesh.vertices; var N = mesh.normals; var U = mesh.uv; bool vehicle = asset.StartsWith("v_") || asset.StartsWith("c_"); var info = table[asset]; bool flip = x.determinant < 0;
            for (int s = 0; s < mesh.subMeshCount; s++)
            {
                var nm = ms[Mathf.Min(s, ms.Length - 1)].name.Replace(" (Instance)", ""); if (!info.TryGetValue(nm, out var i)) { Debug.LogWarning(asset + ": material missing " + nm); continue; }
                if (nm == "glass_clear" || nm.Contains("lashes") || (filter != null && !filter(nm))) continue;
                bool rideable = o.rideablePart != null;
                bool clearLamp = rideable && nm == "glass_lamp";
                var mat = rideable ? clearLamp ? motorGlass : motorSurface : MatFor(asset, i, vehicle);
                if (!o.b.TryGetValue(mat, out var bk)) o.b[mat] = bk = new Bucket { mat = mat };
                if (!string.IsNullOrEmpty(i.normalMap)) o.normalMapped = true;
                bool glass = i.alpha == "BLEND" && vehicle;
                var col = new Color(i.color[0], i.color[1], i.color[2]).gamma; if (glass) col *= .25f; col.a = 1;
                float em = Mathf.Max(i.emissive[0], Mathf.Max(i.emissive[1], i.emissive[2]));
                if (em > .01f) { var e = new Color(i.emissive[0] / em, i.emissive[1] / em, i.emissive[2] / em).gamma; col = Color.Lerp(col, e, .8f); }
                var mv = new Vector4(glass ? .2f : i.metallic, glass ? .95f : Mathf.Clamp01(1 - i.roughness), Mathf.Min(em, 2), nm == "paint" || nm == "fabric_colored" ? 1 : 0);
                var detail = rideable ? MotorFinish(asset, o.rideablePart, nm, ref col, ref mv) : Vector4.zero;
                bool replaceReflector = o.rideablePart == "steering" && nm == "chrome" && asset.StartsWith("v_underbone");
                var remap = new Dictionary<int, int>();
                var t = mesh.GetTriangles(s);
                for (int k = 0; k < t.Length; k++)
                {
                    if (replaceReflector && k % 3 == 0 && IsUnderboneReflector(x.MultiplyPoint3x4(V[t[k]])) &&
                        IsUnderboneReflector(x.MultiplyPoint3x4(V[t[k + 1]])) && IsUnderboneReflector(x.MultiplyPoint3x4(V[t[k + 2]])))
                    {
                        k += 2;
                        continue;
                    }
                    int a = t[flip ? (k / 3) * 3 + 2 - k % 3 : k];
                    if (!remap.TryGetValue(a, out int r))
                    {
                        remap[a] = r = o.v.Count; o.v.Add(x.MultiplyPoint3x4(V[a])); var nn = N.Length > 0 ? x.MultiplyVector(N[a]).normalized : Vector3.up;
                        if (nm == "strands" && asset.StartsWith("c_worker") && nn.x * V[a].x + nn.z * (V[a].z + .02f) < 0) nn = -nn; // headscarf fringe: its original normals face the body
                        o.n.Add(nn);
                        o.uv.Add(U.Length > 0 ? U[a] : Vector2.zero); o.c.Add(col); o.m.Add(mv);
                        if (rideable) o.detail.Add(detail);
                        if (boneBase >= 0) { var w = bw != null ? bw[a] : new BoneWeight { weight0 = 1 }; w.boneIndex0 += boneBase; w.boneIndex1 += boneBase; w.boneIndex2 += boneBase; w.boneIndex3 += boneBase; o.w.Add(w); }
                    }
                    bk.tris.Add(r);
                }
                // The underbone's mirror glass is a single triangle in the original model: replace it with a disc in front of the mirror housing (sized from the housing's geometry).
                if (nm == "mirror" && asset.StartsWith("v_underbone")) foreach (int side in new[] { -1, 1 })
                {
                    var c0 = new Vector3(side * .2745f, .565f, -.0765f); const float rad = .0445f; var N0 = new Vector3(0, .08f, -1).normalized; var T0 = Vector3.Cross(N0, Vector3.up).normalized; var U0 = Vector3.Cross(T0, N0); int o0 = o.v.Count; void V1(Vector3 p) { o.v.Add(p); o.n.Add(N0); o.uv.Add(Vector2.zero); o.c.Add(new Color(.62f, .72f, .80f)); o.m.Add(new Vector4(.35f, .9f, .10f, 0)); if (rideable) o.detail.Add(Vector4.zero); }
                    V1(c0); for (int k = 0; k < 20; k++) { float a = k * Mathf.PI / 10; V1(c0 + (T0 * Mathf.Cos(a) + U0 * Mathf.Sin(a)) * rad); } for (int k = 0; k < 20; k++) { int i1 = o0 + 1 + k, i2 = o0 + 1 + (k + 1) % 20; bk.tris.AddRange(new[] { o0, i1, i2, o0, i2, i1 }); }
                }
            }
        }

        static Mesh Build(Builder o, string name, out Material[] ms, int targetTris = 0, bool update = false)
        {
            string path = Out + "Mesh/" + name + ".asset";
            var existing = update ? AssetDatabase.LoadAssetAtPath<Mesh>(path) : null;
            var m = existing ? existing : new Mesh();
            if (existing) m.Clear(false);
            m.name = name;
            m.indexFormat = o.v.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            m.SetVertices(o.v); m.SetNormals(o.n); m.SetColors(o.c); m.SetUVs(0, o.uv); m.SetUVs(1, o.m);
            if (o.detail.Count != 0) m.SetUVs(2, o.detail);
            var L = o.b.Values.ToList(); m.subMeshCount = L.Count; for (int i = 0; i < L.Count; i++) m.SetTriangles(L[i].tris, i);
            if (o.w.Count > 0) { m.boneWeights = o.w.ToArray(); m.bindposes = o.bind.ToArray(); }
            int tris = L.Sum(b => b.tris.Count) / 3;
            if (targetTris > 0 && tris > targetTris)
            {
                var s = new MeshSimplifier(); s.SimplificationOptions = new SimplificationOptions { PreserveBorderEdges = false, PreserveUVSeamEdges = true, PreserveUVFoldoverEdges = false, EnableSmartLink = true, VertexLinkDistance = 1e-4, MaxIterationCount = 100, Agressiveness = 7 };
                s.Initialize(m); s.SimplifyMesh((float)targetTris / tris); var bind = m.bindposes; m = s.ToMesh(); m.name = name; if (o.w.Count > 0) m.bindposes = bind;
            }
            if (o.normalMapped) m.RecalculateTangents();
            m.RecalculateBounds(); MeshUtility.Optimize(m);
            if (existing)
            {
                m.UploadMeshData(false);
                EditorUtility.SetDirty(m);
            }
            else AssetDatabase.CreateAsset(m, path);
            ms = L.Select(b => b.mat).ToArray();
            return m;
        }

        static GameObject Load(string asset) => (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(Models + asset + ".glb"));
        static void Register(GameObject go, string id) { var p = PrefabUtility.SaveAsPrefabAsset(go, Out + "Prefab/" + id + ".prefab"); UnityEngine.Object.DestroyImmediate(go); cat.entries.Add(new Catalog.Entry { id = id, prefab = p }); }

        static GameObject MeshObject(string name, Transform parent, Mesh mesh, Material[] ms)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = mesh; g.AddComponent<MeshRenderer>().sharedMaterials = ms; return g;
        }

        static void Static(string id, string[] lods)
        {
            var root = new GameObject(id); var L = new List<LOD>(); Bounds bb = default;
            for (int i = 0; i < lods.Length; i++)
            {
                var src = Load(lods[i]); var o = new Builder();
                foreach (var f in src.GetComponentsInChildren<MeshFilter>()) Append(o, lods[i], f.sharedMesh, f.GetComponent<MeshRenderer>().sharedMaterials, src.transform.worldToLocalMatrix * f.transform.localToWorldMatrix);
                UnityEngine.Object.DestroyImmediate(src);
                var g = MeshObject("L" + i, root.transform, Build(o, lods[i], out var ms, id.StartsWith("p_") ? 2200 : 0), ms); var r = g.GetComponent<MeshRenderer>(); if (i == 0) bb = r.bounds;
                if (i > 0) r.shadowCastingMode = lods.Length > 2 && i == lods.Length - 1 ? ShadowCastingMode.Off : ShadowCastingMode.On;
                float h = lods.Length == 1 ? .012f : i == lods.Length - 1 ? .012f : i == 0 ? .3f : .1f; L.Add(new LOD(h, new Renderer[] { r }));
            }
            var lg = root.AddComponent<LODGroup>(); lg.SetLODs(L.ToArray()); lg.RecalculateBounds();
            if (id.StartsWith("b_") || id.StartsWith("p_concrete")) { var c = root.AddComponent<BoxCollider>(); c.center = bb.center; c.size = bb.size; }
            Register(root, id);
        }

        /// <summary>Coarse simplification: vertices within one grid cell are merged. Suits small objects made of many separate parts.</summary>
        static Builder Cluster(Builder o, float cell)
        {
            var r = new Builder(); var bk = new Bucket { mat = vertexMat }; r.b[vertexMat] = bk; var map = new Dictionary<(int, int, int, int), int>(); var idx = new int[o.v.Count]; var sum = new List<Vector3>(); var cnt = new List<int>();
            for (int i = 0; i < o.v.Count; i++) { var p = o.v[i]; var n = o.n[i]; int face = Mathf.Abs(n.x) > Mathf.Abs(n.y) && Mathf.Abs(n.x) > Mathf.Abs(n.z) ? (n.x > 0 ? 0 : 1) : Mathf.Abs(n.y) > Mathf.Abs(n.z) ? (n.y > 0 ? 2 : 3) : n.z > 0 ? 4 : 5; var key = (Mathf.RoundToInt(p.x / cell), Mathf.RoundToInt(p.y / cell), Mathf.RoundToInt(p.z / cell), face); if (!map.TryGetValue(key, out int k)) { map[key] = k = r.v.Count; r.v.Add(p); r.n.Add(n); r.uv.Add(Vector2.zero); r.c.Add(o.c[i]); r.m.Add(o.m[i]); sum.Add(Vector3.zero); cnt.Add(0); } sum[k] += p; cnt[k]++; idx[i] = k; }
            var pos = new Dictionary<(int, int, int), (Vector3 s, int n)>(); foreach (var kv in map) { var c = (kv.Key.Item1, kv.Key.Item2, kv.Key.Item3); pos.TryGetValue(c, out var q); pos[c] = (q.s + sum[kv.Value], q.n + cnt[kv.Value]); } foreach (var kv in map) { var q = pos[(kv.Key.Item1, kv.Key.Item2, kv.Key.Item3)]; r.v[kv.Value] = q.s / q.n; }
            var seen = new HashSet<(Vector3, Vector3, Vector3)>(); foreach (var b in o.b.Values) for (int i = 0; i < b.tris.Count; i += 3) { int a = idx[b.tris[i]], c = idx[b.tris[i + 1]], d = idx[b.tris[i + 2]]; Vector3 A = r.v[a], C = r.v[c], D = r.v[d]; if (A == C || C == D || A == D || !seen.Add((A, C, D))) continue; bk.tris.Add(a); bk.tris.Add(c); bk.tris.Add(d); } return r;
        }
        /// <summary>Relinks animation clips to the people prefabs without a full bake.</summary>
        public static void LinkClips()
        {
            foreach (var p in Directory.GetFiles(Out + "Prefab", "c_*.prefab"))
            {
                string id = Path.GetFileNameWithoutExtension(p); var root = PrefabUtility.LoadPrefabContents(p); var old = root.GetComponentInChildren<Animation>(true); var host = old.gameObject; UnityEngine.Object.DestroyImmediate(old); var anim = host.AddComponent<Animation>(); anim.playAutomatically = false;
                foreach (var f in Directory.GetFiles(Out + "Mesh", id + "_*.anim")) { var c = AssetDatabase.LoadAssetAtPath<AnimationClip>(f); anim.AddClip(c, c.name); }
                PrefabUtility.SaveAsPrefabAsset(root, p); PrefabUtility.UnloadPrefabContents(root); int n = 0; foreach (AnimationState s in AssetDatabase.LoadAssetAtPath<GameObject>(p).GetComponentInChildren<Animation>(true)) if (s.clip) n++; Debug.Log("EXAMPLE klip " + id + " " + n);
            }
            AssetDatabase.SaveAssets();
        }
        public static void NpcOnly() { cat = AssetDatabase.LoadAssetAtPath<Catalog>(Out + "Catalog.asset"); vertexMat = cat.vertexMaterial; cat.entries.RemoveAll(e => e.id == "v_npc"); foreach (var l in new[] { "", "_L0", "_L1" }) AssetDatabase.DeleteAsset(Out + "Mesh/v_npc" + l + ".asset"); Npc(); EditorUtility.SetDirty(cat); AssetDatabase.SaveAssets(); }
        /// <summary>A local's motorbike with its rider in one mesh and one material, so busy traffic stays light.</summary>
        static void Npc()
        {
            var bikeMesh = cat.Get("v_underbone").GetComponentsInChildren<MeshFilter>().OrderBy(f => f.sharedMesh.triangles.Length).First().sharedMesh; var o = new Builder(); var bk = new Bucket { mat = vertexMat }; o.b[vertexMat] = bk;
            void Add(Mesh m, Matrix4x4 x, int sub, Func<int, Color32> color, Func<int, Vector4> prop) { int b0 = o.v.Count; var V = m.vertices; var N = m.normals; var map = new Dictionary<int, int>(); foreach (int a in m.GetTriangles(sub)) { if (!map.TryGetValue(a, out int r)) { map[a] = r = o.v.Count; o.v.Add(x.MultiplyPoint3x4(V[a])); o.n.Add(x.MultiplyVector(N[a]).normalized); o.uv.Add(Vector2.zero); o.c.Add(color(a)); o.m.Add(prop(a)); } bk.tris.Add(r); } }
            var bc = bikeMesh.colors32; var bm = new List<Vector4>(); bikeMesh.GetUVs(1, bm); for (int s = 0; s < bikeMesh.subMeshCount; s++) Add(bikeMesh, Matrix4x4.identity, s, i => bc[i], i => bm[i]); int bikeTris = bk.tris.Count / 3;
            var parent = new GameObject("npc").transform; var rider = RiderRig.Attach(cat.Get("c_rider"), parent, cat.sitPose, new Vector3(0, .87f, -.26f), false); foreach (var (x, sg) in new[] { ("_l", -1f), ("_r", 1f) }) { RiderRig.Limb(rider.b["upperarm" + x], rider.b["lowerarm" + x], rider.b["hand" + x], new Vector3(.325f * sg, 1.065f, .235f), new Vector3(.8f * sg, -1.1f, -.3f)); RiderRig.Limb(rider.b["thigh" + x], rider.b["calf" + x], rider.b["foot" + x], new Vector3(.2f * sg, .40f, .04f), new Vector3(.35f * sg, .7f, 1.2f)); }
            rider.transform.Find("body").GetComponent<SkinnedMeshRenderer>().sharedMesh =
                AssetDatabase.LoadAssetAtPath<Mesh>(Out + "Mesh/c_rider_body.asset");
            foreach (var sk in rider.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var baked = new Mesh(); sk.BakeMesh(baked, true); var uv = sk.sharedMesh.uv; var vc = sk.sharedMesh.colors32; var vm = new List<Vector4>(); sk.sharedMesh.GetUVs(1, vm); var x = sk.transform.localToWorldMatrix;
                for (int s = 0; s < baked.subMeshCount; s++)
                {
                    var m = sk.sharedMaterials[s]; if (m.name.Contains("strands")) continue; var tex = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null; Color[] px = null; const int W = 256; if (tex) { var rt = RenderTexture.GetTemporary(W, W, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); Graphics.Blit(tex, rt); RenderTexture.active = rt; var t2 = new Texture2D(W, W, TextureFormat.RGBA32, false); t2.ReadPixels(new Rect(0, 0, W, W), 0, 0); t2.Apply(); px = t2.GetPixels(); RenderTexture.active = null; RenderTexture.ReleaseTemporary(rt); }
                    Color C(int i) { if (px == null) return vc[i]; int u = (int)(Mathf.Repeat(uv[i].x, 1) * (W - 1)), v = (int)(Mathf.Repeat(uv[i].y, 1) * (W - 1)); return px[v * W + u]; }
                    bool Green(Color c) => c.g > c.r * 1.12f && c.g > c.b * 1.12f; Add(baked, x, s, i => { var c = C(i); if (Green(c)) { float l = Mathf.Max(c.r, Mathf.Max(c.g, c.b)); c = new Color(l, l, l); } c.a = 1; return c; }, i => new Vector4(0, .25f, 0, Green(C(i)) ? .5f : 0));
                }
            }
            UnityEngine.Object.DestroyImmediate(parent.gameObject); var root = new GameObject("v_npc"); var lods = new List<LOD>(); int t0 = bk.tris.Count / 3; string info = "";
            for (int l = 0; l < 2; l++) { var c = Cluster(o, l == 0 ? .021f : .062f); var mesh = Build(c, "v_npc_L" + l, out var ms); info += " " + mesh.triangles.Length / 3; var g = MeshObject("L" + l, root.transform, mesh, ms); lods.Add(new LOD(l == 0 ? .14f : .012f, new Renderer[] { g.GetComponent<MeshRenderer>() })); }
            var lg = root.AddComponent<LODGroup>(); lg.SetLODs(lods.ToArray()); lg.RecalculateBounds(); Debug.Log($"EXAMPLE npc {t0} triangles reduced to{info}"); Register(root, "v_npc");
        }

        static void Rig(string asset, string id, bool update = false)
        {
            var src = Load(asset); var root = new GameObject(id);
            var parts = src.GetComponentsInChildren<MeshFilter>();
            foreach (var name in new[] { "body", "steering", "wheel_front", "wheel_rear" })
            {
                var o = new Builder { rideablePart = name }; Vector3 pivot = Vector3.zero;
                foreach (var f in parts)
                {
                    string part = f.name; for (var t = f.transform; t != null && t != src.transform; t = t.parent) if (t.name == "steering" || t.name.StartsWith("wheel_")) { part = t.name; break; }
                    bool mine = name == "body" ? part != "steering" && !part.StartsWith("wheel_") : part == name; if (!mine) continue;
                    if (name != "body") pivot = src.transform.InverseTransformPoint(src.GetComponentsInChildren<Transform>().First(t => t.name == name).position);
                    Append(o, asset, f.sharedMesh, f.GetComponent<MeshRenderer>().sharedMaterials, Matrix4x4.Translate(-pivot) * src.transform.worldToLocalMatrix * f.transform.localToWorldMatrix);
                }
                if (name == "steering" && id == "r_underbone") AddUnderboneReflector(o);
                var g = MeshObject(name, root.transform, Build(o, id + "_" + name, out var ms, update: update), ms); g.transform.localPosition = pivot;
            }
            UnityEngine.Object.DestroyImmediate(src);
            if (update)
            {
                PrefabUtility.SaveAsPrefabAsset(root, Out + "Prefab/" + id + ".prefab");
                UnityEngine.Object.DestroyImmediate(root);
            }
            else Register(root, id);
        }

        static float Area(Mesh m) { var v = m.vertices; float a = 0; for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); for (int i = 0; i < t.Length; i += 3) a += Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]).magnitude / 2; } return a; }
        /// <summary>Simplifies one body part. If its surface area shrinks by more than 8% (pieces vanished with it), retry finer, then give up and use the original mesh.</summary>
        static Mesh Slim(Mesh src, string label, int target)
        {
            int n = src.triangles.Length / 3; if (n <= target) return src; float a0 = Area(src);
            for (int k = 0; k < 4; k++)
            {
                float goal = target * (1 + k * .6f); if (goal >= n) break; var s = new MeshSimplifier(); s.SimplificationOptions = new SimplificationOptions { PreserveBorderEdges = k > 0, PreserveUVSeamEdges = k > 1, EnableSmartLink = true, VertexLinkDistance = 1e-5, MaxIterationCount = 100, Agressiveness = 6 };
                s.Initialize(src); s.SimplifyMesh(goal / n); var m = s.ToMesh(); m.bindposes = src.bindposes; float r = Area(m) / a0; int c = m.triangles.Length / 3; Debug.Log($"EXAMPLE slim {label} {n} -> {c} area {r:P0} attempt {k}"); if (r > .92f && r < 1.1f && c > target * .5f) return m;
            }
            return src;
        }

        static void Character(string id, string asset)
        {
            var src = Load(asset); var clips = AssetDatabase.LoadAllAssetsAtPath(Models + asset + ".glb").OfType<AnimationClip>().ToArray();
            var skins = src.GetComponentsInChildren<SkinnedMeshRenderer>(); var skeleton = skins[0].rootBone != null ? skins[0].rootBone : skins[0].bones[0];
            while (skeleton.parent != null && skeleton.parent != src.transform) skeleton = skeleton.parent;
            if (id == "c_rider") RecordSit(src, clips.First(c => c.name == "sit"));
            var root = new GameObject(id);
            var head = src.GetComponentsInChildren<Transform>().First(t => t.name == "head");
            foreach (var part in new[] { "body", "head" })
            {
                bool wantHead = part == "head"; var o = new Builder();
                bool IsHead(string n) => n.StartsWith("head") || n.Contains("strands") || n.Contains("hair") || n.Contains("lashes");
                foreach (var s in skins) { var sm = id == "c_rider" ? s.sharedMesh : Slim(s.sharedMesh, id + " " + s.name, s.name == "Head" ? 2800 : s.name == "Body" ? 99999 : s.name == "hair" ? 1800 : s.name.StartsWith("cloth") ? 3200 : 700); bool worn = s.name.Contains("helmet") || s.name.Contains("hat") || s.name.Contains("cap") || s.name.Contains("hair") || s.name.Contains("head"); int b0 = o.bones.Count; o.bones.AddRange(s.bones); o.bind.AddRange(s.sharedMesh.bindposes); Append(o, asset, sm, s.sharedMaterials, Matrix4x4.identity, b0, sm.boneWeights, n => (worn || IsHead(n)) == wantHead); }
                foreach (var f in src.GetComponentsInChildren<MeshFilter>())
                {
                    var bone = f.transform.parent; bool worn = bone == head || bone.IsChildOf(head); int b0 = o.bones.Count; o.bones.Add(bone); o.bind.Add(bone.worldToLocalMatrix * f.transform.localToWorldMatrix);
                    Append(o, asset, f.sharedMesh, f.GetComponent<MeshRenderer>().sharedMaterials, Matrix4x4.identity, b0, null, n => (worn || IsHead(n)) == wantHead);
                }
                if (o.v.Count == 0) continue;
                var mesh = Build(o, id + "_" + part, out var ms, id == "c_rider" ? 9000 : 0);
                var g = new GameObject(part); g.transform.SetParent(root.transform, false); var r = g.AddComponent<SkinnedMeshRenderer>(); r.sharedMesh = mesh; r.sharedMaterials = ms; r.bones = o.bones.ToArray(); r.rootBone = o.bones[0]; r.localBounds = new Bounds(Vector3.zero, Vector3.one * 2.4f); r.updateWhenOffscreen = false;
            }
            PrefabUtility.UnpackPrefabInstance(src, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            // The skeleton moves to the new prefab, the original mesh nodes are dropped.
            foreach (Transform t in src.transform.Cast<Transform>().ToArray()) if (t.GetComponentInChildren<SkinnedMeshRenderer>() == null || t == skeleton) { }
            var holder = new GameObject("frame").transform; holder.SetParent(root.transform, false);
            foreach (var r in src.GetComponentsInChildren<Renderer>()) { var mf = r.GetComponent<MeshFilter>(); UnityEngine.Object.DestroyImmediate(r); if (mf) UnityEngine.Object.DestroyImmediate(mf); }
            foreach (var a in src.GetComponentsInChildren<Animation>()) UnityEngine.Object.DestroyImmediate(a);
            foreach (Transform t in src.transform.Cast<Transform>().ToArray()) t.SetParent(holder, false);
            var anim = holder.gameObject.AddComponent<Animation>(); anim.playAutomatically = false;
            foreach (var c in clips)
            {
                if (c.name == "sit" || c.name == "run") continue; var copy = UnityEngine.Object.Instantiate(c); copy.name = c.name; copy.legacy = true; copy.wrapMode = WrapMode.Loop;
                foreach (var bd in AnimationUtility.GetCurveBindings(copy)) if (bd.propertyName.StartsWith("blendShape")) AnimationUtility.SetEditorCurve(copy, bd, null);
                AssetDatabase.CreateAsset(copy, Out + "Mesh/" + id + "_" + c.name + ".anim"); anim.AddClip(copy, copy.name); // must match the asset name, otherwise Unity makes a copy that is not saved along
            }
            UnityEngine.Object.DestroyImmediate(src); Register(root, id);
        }

        static void RecordSit(GameObject src, AnimationClip sit)
        {
            var g = UnityEngine.Object.Instantiate(src); sit.SampleAnimation(g, 0);
            var ts = g.GetComponentsInChildren<Transform>().Where(t => t != g.transform && t.GetComponent<Renderer>() == null).ToArray();
            cat.sitPose = new SitPose { bones = ts.Select(t => t.name).ToArray(), rotations = ts.Select(t => t.localRotation).ToArray(), pelvis = ts.First(t => t.name.ToLower().Contains("pelvis") || t.name == "hips").localPosition };
            Debug.Log("EXAMPLE bones: " + string.Join(" ", ts.Where(t => !t.name.StartsWith("Bip01") && !t.name.Contains("_0")).Select(t => t.name + g.transform.InverseTransformPoint(t.position).ToString("F2"))));
            UnityEngine.Object.DestroyImmediate(g);
        }
    }
}
