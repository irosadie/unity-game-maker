using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Acuan.World.EditorTools
{
    /// <summary>Aturan impor model dan tekstur foto-scan di Resources/World/Scan.</summary>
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

    /// <summary>Membuat material foto-scan dan mesh teratai.</summary>
    public static class ScanBaker
    {
        internal const string Folder = "Assets/Acuan/World/Resources/World/Scan";

        [MenuItem("Acuan/Dunia/Buat Ulang Aset Scan")]
        public static void Run()
        {
            AssetDatabase.Refresh();
            // nama, terang, garis basah, netralkan warna, lumut
            foreach (var (name, bright, line, grey, moss) in new[] {
                ("batu", 2.3f, -100f, .45f, .75f), ("kerikil", 2f, -100f, .35f, .4f), ("batang", 2.3f, -100f, .15f, .55f), ("tunggul", 2f, -100f, .1f, .5f), ("balon", 1.25f, -100f, 0f, 0f),
                ("batu_basah", 2.3f, -.6f, .45f, .75f), ("batang_basah", 2.5f, -.18f, .12f, .28f), ("dahan_basah", 2.4f, -.18f, .1f, .45f) })
            {
                string texture = name.Replace("_basah", "");
                var m = Material(Folder + "/" + name + ".mat", "Acuan/World/Scan");
                m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/" + texture + "_warna.jpg"));
                m.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(Folder + "/" + texture + "_normal.jpg"));
                m.SetFloat("_Bright", bright); m.SetFloat("_Waterline", line); m.SetFloat("_Grey", grey); m.SetFloat("_Moss", moss);
            }
            Material(Folder + "/teratai.mat", "Acuan/World/Lotus");
            LotusBaker.Bake(Save);
            AssetDatabase.SaveAssets();
            Debug.Log("ACUAN SCAN aset selesai");
        }

        static Material Material(string path, string shader)
        {
            var s = Shader.Find(shader); var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(s); AssetDatabase.CreateAsset(m, path); }
            m.shader = s; m.enableInstancing = true; EditorUtility.SetDirty(m); return m;
        }

        static void Save(Mesh mesh)
        {
            string path = Folder + "/" + mesh.name + ".asset"; Debug.Log($"ACUAN MESH {mesh.name}: {mesh.triangles.Length / 3} segitiga");
            var old = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (old == null) AssetDatabase.CreateAsset(mesh, path);
            else { string n = mesh.name; EditorUtility.CopySerialized(mesh, old); old.name = n; EditorUtility.SetDirty(old); Object.DestroyImmediate(mesh); }
        }
    }
}
