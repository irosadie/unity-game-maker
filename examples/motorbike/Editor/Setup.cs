using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Example.EditorTools
{
    /// <summary>Batch mode entry point. Example: Unity -batchmode -executeMethod Example.EditorTools.Setup.Pipeline</summary>
    public static class Setup
    {
        const string S = "Assets/_Example/Settings/";
        public static void Pipeline()
        {
            if (!AssetDatabase.IsValidFolder("Assets/_Example/Settings")) AssetDatabase.CreateFolder("Assets/_Example", "Settings");
            var lo = Make("Low", .75f, 1, 1024, 34, false, 1); var hi = Make("High", 1f, 2, 2048, 62, true, 2);
            GraphicsSettings.defaultRenderPipeline = hi;
            var q = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]); var a = q.FindProperty("m_QualitySettings"); a.arraySize = 2;
            for (int i = 0; i < 2; i++)
            {
                var e = a.GetArrayElementAtIndex(i); e.FindPropertyRelative("name").stringValue = i == 0 ? "Low" : "High"; e.FindPropertyRelative("customRenderPipeline").objectReferenceValue = i == 0 ? lo : hi;
                e.FindPropertyRelative("vSyncCount").intValue = 0; e.FindPropertyRelative("lodBias").floatValue = i == 0 ? .8f : 1.4f; e.FindPropertyRelative("skinWeights").intValue = 4; e.FindPropertyRelative("anisotropicTextures").intValue = 1;
                var ex = e.FindPropertyRelative("excludedTargetPlatforms"); if (ex != null) ex.arraySize = 0;
            }
            q.FindProperty("m_CurrentQuality").intValue = 1; var per = q.FindProperty("m_PerPlatformDefaultQuality"); for (int i = 0; i < per.arraySize; i++) per.GetArrayElementAtIndex(i).FindPropertyRelative("second").intValue = 1;
            q.ApplyModifiedPropertiesWithoutUndo();
            PlayerSettings.colorSpace = ColorSpace.Linear; PlayerSettings.companyName = "EXAMPLE"; PlayerSettings.productName = "EXAMPLE";
            AssetDatabase.SaveAssets();
        }
        static UniversalRenderPipelineAsset Make(string n, float scale, int cascades, int shadow, float dist, bool hdr, int msaa)
        {
            AssetDatabase.DeleteAsset(S + n + "_R.asset"); AssetDatabase.DeleteAsset(S + n + ".asset");
            var r = ScriptableObject.CreateInstance<UniversalRendererData>(); AssetDatabase.CreateAsset(r, S + n + "_R.asset"); ResourceReloader.ReloadAllNullIn(r, UniversalRenderPipelineAsset.packagePath);
            r.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(UniversalRenderPipelineAsset.packagePath + "/Runtime/Data/PostProcessData.asset"); EditorUtility.SetDirty(r);
            var u = UniversalRenderPipelineAsset.Create(r); AssetDatabase.CreateAsset(u, S + n + ".asset");
            u.renderScale = scale; u.shadowDistance = dist; u.supportsHDR = hdr; u.msaaSampleCount = msaa; u.shadowCascadeCount = cascades; u.maxAdditionalLightsCount = 2;
            var so = new SerializedObject(u); so.FindProperty("m_MainLightShadowmapResolution").intValue = shadow; so.FindProperty("m_SoftShadowsSupported").boolValue = hdr; so.FindProperty("m_AdditionalLightsRenderingMode").intValue = 1; so.FindProperty("m_AdditionalLightShadowsSupported").boolValue = false; so.ApplyModifiedPropertiesWithoutUndo();
            return u;
        }

        public static void Bake() { Pipeline(); AssetBaker.BakeAll(); Sheet(); }

        /// <summary>Preview sheet of every prefab for visual checks.</summary>
        public static void Sheet()
        {
            var cat = AssetDatabase.LoadAssetAtPath<Example.Game.Catalog>("Assets/_Example/Baked/Catalog.asset");
            var l = new GameObject("l").AddComponent<Light>(); l.type = LightType.Directional; l.intensity = 1.6f; l.transform.rotation = Quaternion.Euler(42, 150, 0);
            RenderSettings.ambientMode = AmbientMode.Flat; RenderSettings.ambientLight = new Color(.45f, .48f, .52f);
            var cam = new GameObject("c").AddComponent<Camera>(); cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.55f, .6f, .65f); cam.fieldOfView = 28;
            ShaderUtil.allowAsyncCompilation = false; const int C = 9, W = 220; int rows = Mathf.CeilToInt(cat.entries.Count / (float)C); var o = new Texture2D(C * W, rows * W, TextureFormat.RGB24, false); var rt = new RenderTexture(W, W, 24); cam.targetTexture = rt;
            for (int i = 0; i < cat.entries.Count; i++)
            {
                var g = Object.Instantiate(cat.entries[i].prefab, new Vector3(0, 0, 0), Quaternion.identity); var b = new Bounds(); bool f = true;
                foreach (var lg in g.GetComponentsInChildren<LODGroup>()) lg.ForceLOD(0);
                foreach (var r in g.GetComponentsInChildren<Renderer>()) { if (f) b = r.bounds; else b.Encapsulate(r.bounds); f = false; }
                cam.transform.position = b.center + new Vector3(.75f, .4f, 1).normalized * b.extents.magnitude * 4.3f; cam.transform.LookAt(b.center); cam.farClipPlane = 1000; cam.Render();
                RenderTexture.active = rt; o.ReadPixels(new Rect(0, 0, W, W), i % C * W, (rows - 1 - i / C) * W); Object.DestroyImmediate(g);
            }
            o.Apply(); Directory.CreateDirectory("Shots"); File.WriteAllBytes("Shots/sheet.png", o.EncodeToPNG());
            for (int i = 0; i < cat.entries.Count; i++) { int t = 0, m = 0; foreach (var mf in cat.entries[i].prefab.GetComponentsInChildren<Renderer>()) { var me = mf is SkinnedMeshRenderer s ? s.sharedMesh : mf.GetComponent<MeshFilter>().sharedMesh; if (mf.name == "L1" || mf.name == "L2") continue; t += (int)(me.triangles.Length / 3); m += me.subMeshCount; } Debug.Log($"EXAMPLE {cat.entries[i].id} tris {t} submesh {m} bounds"); }
        }
    }
}
