using System.IO;
using UnityEditor;
using UnityEditor.Rendering;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Example.World.EditorTools
{
    /// <summary>Creates all world textures, meshes and materials. Safe to rerun: old assets are refilled without changing GUIDs.</summary>
    public static class WorldAssetBaker
    {
        const string Root = "Assets/Example/World/Resources/World", Meshes = Root + "/Meshes";

        [MenuItem("Example/World/Rebuild All Assets")]
        public static void All() { Textures(); Models(); Materials(); Done(); }
        [MenuItem("Example/World/Rebuild Meshes")]
        public static void ModelsOnly() { Models(); Materials(); Done(); }
        public static void MaterialsOnly() { Materials(); Done(); }

        static void Done() { AssetDatabase.SaveAssets(); Debug.Log("EXAMPLE WORLD assets done"); }
        static void Textures() { Directory.CreateDirectory(Root); AtlasPainter.Paint(Root); }

        static void Models()
        {
            Directory.CreateDirectory(Meshes); AssetDatabase.Refresh(); int tris = 0;
            void Save(Mesh m)
            {
                string path = Meshes + "/" + m.name + ".asset"; var log = m.triangles.Length / 3; tris += log; Debug.Log($"EXAMPLE MESH {m.name}: {log} triangles, {m.vertexCount} vertices");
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
            Mat("Sky", "Example/World/Sky"); Mat("Water", "Example/World/Water").SetTexture("_Ripple", Tex<Texture2D>("Ripple")); Mat("Terrain", "Example/World/Terrain"); Mat("Backdrop", "Example/World/Backdrop"); Mat("Flow", "Example/World/Flow"); Mat("CloudSea", "Example/World/CloudSea");
            Mat("Plants", "Example/World/Foliage").SetTexture("_MainTex", atlas);
            var lm = Mat("Landmark", "Example/World/Foliage"); lm.SetTexture("_MainTex", atlas); lm.EnableKeyword("_DETAIL"); lm.SetFloat("_Detail", 1f); lm.SetFloat("_TintAmount", 0f);
            var wood = Mat("Wood", "Example/World/Foliage"); wood.SetTexture("_MainTex", atlas); wood.SetFloat("_TintAmount", 0f);
            Mat("Puff", "Example/World/Puff"); var glow = Mat("PuffGlow", "Example/World/Puff"); glow.SetFloat("_Additive", 1f);
            var leaf = Mat("PuffLeaf", "Example/World/Puff"); leaf.SetTexture("_MainTex", atlas); leaf.EnableKeyword("_LEAF"); leaf.SetFloat("_Leaf", 1f);
            void Solid(string n, float gloss, float emission, float rim, string rimColor, float wiggle = 0f) { var m = Mat(n, "Example/World/Solid"); m.SetFloat("_Gloss", gloss); m.SetFloat("_Emission", emission); m.SetFloat("_Rim", rim); m.SetColor("_RimColor", WorldLook.Hex(rimColor)); m.SetFloat("_Wiggle", wiggle); }
            Solid("Fish", .9f, .5f, .7f, "FFF0B0", .32f); Solid("Creature", .5f, .06f, .4f, "FFE0C0"); Solid("Glow", 0f, 2.2f, 0f, "FFFFFF"); Solid("Boat", .15f, .05f, .25f, "FFE0C0");
            // URP's post-process data is referenced here because the project renderer does not store it yet.
            string cfg = Root + "/WorldConfig.asset"; var c = AssetDatabase.LoadAssetAtPath<WorldConfig>(cfg); if (c == null) { c = ScriptableObject.CreateInstance<WorldConfig>(); AssetDatabase.CreateAsset(c, cfg); }
            c.postProcess = AssetDatabase.LoadAssetAtPath<PostProcessData>("Packages/com.unity.render-pipelines.universal/Runtime/Data/PostProcessData.asset"); EditorUtility.SetDirty(c);
        }
    }
}
