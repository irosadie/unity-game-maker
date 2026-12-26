using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Example.World.EditorTools
{
    /// <summary>Import rules for the photo-scanned models and textures in Resources/World/Scan.</summary>
    sealed class ScanImport : AssetPostprocessor
    {
        bool Ours => assetPath.StartsWith(ScanBaker.Folder + "/");

        void OnPreprocessTexture()
        {
            if (!Ours) return;
            var t = (TextureImporter)assetImporter;
            t.textureType = assetPath.EndsWith("_normal.jpg") ? TextureImporterType.NormalMap : TextureImporterType.Default;
            t.maxTextureSize = 1024; t.mipmapEnabled = true; t.anisoLevel = 4; t.textureCompression = TextureImporterCompression.Compressed;
        }

        void OnPreprocessModel()
        {
            if (!Ours) return;
            var m = (ModelImporter)assetImporter;
            m.materialImportMode = ModelImporterMaterialImportMode.None; m.importAnimation = false; m.animationType = ModelImporterAnimationType.None;
            m.isReadable = false; m.importNormals = ModelImporterNormals.Import; m.importTangents = ModelImporterTangents.CalculateMikk; m.meshCompression = ModelImporterMeshCompression.Low;
        }
    }

    /// <summary>Creates the photo-scan materials and the water lily meshes.</summary>
    public static class ScanBaker
    {
        internal const string Folder = "Assets/Example/World/Resources/World/Scan";

        [MenuItem("Example/World/Rebuild Scan Assets")]
        public static void Run()
        {
            AssetDatabase.Refresh();
            // name, brightness, wet line, neutralise colour, moss
            foreach (var (name, bright, line, grey, moss) in new[] {
                ("rock", 2.3f, -100f, .45f, .75f), ("pebble", 2f, -100f, .35f, .4f), ("log", 2.3f, -100f, .15f, .55f), ("stump", 2f, -100f, .1f, .5f), ("balloon", 1.25f, -100f, 0f, 0f),
                ("wet_rock", 2.3f, -.6f, .45f, .75f), ("wet_log", 2.5f, -.18f, .12f, .28f), ("wet_branch", 2.4f, -.18f, .1f, .45f) })
            {
                string texture = name.Replace("_wet", "");
                var m = Material(Folder + "/" + name + ".mat", "Example/World/Scan");
                m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/" + texture + "_color.jpg"));
                m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/" + texture + "_normal.jpg"));
                m.SetFloat("_Bright", bright); m.SetFloat("_Waterline", line); m.SetFloat("_Grey", grey); m.SetFloat("_Moss", moss);
            }
            Material(Folder + "/lotus.mat", "Example/World/Lotus");
            LotusBaker.Bake(Save);
            AssetDatabase.SaveAssets();
            Debug.Log("EXAMPLE SCAN assets done");
        }

        static Material Material(string path, string shader)
        {
            var s = Shader.Find(shader); var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, path); }
            m.shader = s; m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
        }

        static void Save(Mesh mesh)
        {
            string path = Folder + "/" + mesh.name + ".asset"; Debug.Log($"EXAMPLE MESH {mesh.name}: {mesh.triangles.Length / 3} triangles");
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old == null) AssetDatabase.CreateAsset(mesh, path);
            else { string n = mesh.name; EditorUtility.CopySerialized(mesh, old); old.name = n; EditorUtility.SetDirty(old); Object.DestroyImmediate(mesh); }
        }
    }
}
