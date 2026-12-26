using System.IO;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Acuan.World.EditorTools
{
    /// <summary>Membuat semua tekstur, mesh, dan material dunia. Aman dijalankan ulang: aset lama diisi ulang tanpa mengganti GUID.</summary>
    public static class WorldAssetBaker
    {
        const string Root = "Assets/Acuan/World/Resources/World", Meshes = Root + "/Meshes";

        [MenuItem("Acuan/Dunia/Buat Ulang Semua Aset")]
        public static void All() { Textures(); Models(); Materials(); Done(); }
        [MenuItem("Acuan/Dunia/Buat Ulang Mesh")]
        public static void ModelsOnly() { Models(); Materials(); Done(); }
        public static void MaterialsOnly() { Materials(); Done(); }

        static void Done() { AssetDatabase.SaveAssets(); Debug.Log("ACUAN DUNIA aset selesai"); }
        static void Textures() { Directory.CreateDirectory(Root); AtlasPainter.Paint(Root); }

        static void Models()
        {
            Directory.CreateDirectory(Meshes); AssetDatabase.Refresh(); int tris = 0;
            void Save(Mesh m)
            {
                string path = Meshes + "/" + m.name + ".asset"; var log = m.triangles.Length / 3; tris += log; Debug.Log($"ACUAN MESH {m.name}: {log} segitiga, {m.vertexCount} titik");
                MeshUtility.Optimize(m); var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                if (old == null) AssetDatabase.CreateAsset(m, path); else { string n = m.name; EditorUtility.CopySerialized(m, old); old.name = n; EditorUtility.SetDirty(old); Object.DestroyImmediate(m); }
            }
            PlantBaker.Bake(Save); LandmarkBaker.Bake(Save);
        }

        static Material Mat(string name, string shader)
        {
            string path = Root + "/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(path); var s = Shader.Find(shader);
            if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, path); }
            m.shader = s; m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
        }
        static void Materials()
        {
            T Tex<T>(string n) where T : Object => AssetDatabase.LoadAssetAtPath<T>(Root + "/" + n + ".png");
            var atlas = Tex<Texture2D>("Atlas");
            Mat("Sky", "Acuan/World/Sky"); Mat("Water", "Acuan/World/Water").SetTexture("_Ripple", Tex<Texture2D>("Ripple")); Mat("Terrain", "Acuan/World/Terrain"); Mat("Backdrop", "Acuan/World/Backdrop"); Mat("Flow", "Acuan/World/Flow"); Mat("CloudSea", "Acuan/World/CloudSea");
            Mat("Plants", "Acuan/World/Foliage").SetTexture("_MainTex", atlas);
            var lm = Mat("Landmark", "Acuan/World/Foliage"); lm.SetTexture("_MainTex", atlas); lm.EnableKeyword("_DETAIL"); lm.SetFloat("_Detail", 1f); lm.SetFloat("_TintAmount", 0f);
            var wood = Mat("Wood", "Acuan/World/Foliage"); wood.SetTexture("_MainTex", atlas); wood.SetFloat("_TintAmount", 0f);
            Mat("Puff", "Acuan/World/Puff"); var glow = Mat("PuffGlow", "Acuan/World/Puff"); glow.SetFloat("_Additive", 1f);
            var leaf = Mat("PuffLeaf", "Acuan/World/Puff"); leaf.SetTexture("_MainTex", atlas); leaf.EnableKeyword("_LEAF"); leaf.SetFloat("_Leaf", 1f);
            void Solid(string n, float gloss, float emission, float rim, string rimColor, float wiggle = 0f) { var m = Mat(n, "Acuan/World/Solid"); m.SetFloat("_Gloss", gloss); m.SetFloat("_Emission", emission); m.SetFloat("_Rim", rim); m.SetColor("_RimColor", WorldLook.Hex(rimColor)); m.SetFloat("_Wiggle", wiggle); }
            Solid("Fish", .9f, .5f, .7f, "FFF0B0", .32f); Solid("Creature", .5f, .06f, .4f, "FFE0C0"); Solid("Glow", 0f, 2.2f, 0f, "FFFFFF"); Solid("Boat", .15f, .05f, .25f, "FFE0C0");
            // Data pascaproses milik URP dirujuk di sini karena renderer proyek belum menyimpannya.
            string cfg = Root + "/WorldConfig.asset"; var c = AssetDatabase.LoadAssetAtPath<WorldConfig>(cfg); if (c == null) { c = ScriptableObject.CreateInstance<WorldConfig>(); AssetDatabase.CreateAsset(c, cfg); }
            c.postProcess = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset"); EditorUtility.SetDirty(c);
        }
    }
}
