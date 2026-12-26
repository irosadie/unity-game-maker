using System.IO;
using __NS__.Core;
using __NS__.Gameplay;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace __NS__.EditorTools
{
    /// <summary>Menyiapkan proyek dari nol: URP, pengaturan pemain, tuning, dan scene. Aman dijalankan ulang.</summary>
    public static class ProjectSetup
    {
        const string Settings = "Assets/Game/Settings", ScenePath = "Assets/Game/Scenes/Game.unity";
        static readonly bool Landscape = __LEBAR__ > __TINGGI__;
        /// <summary>Taruh ikon 1024x1024 di sini lalu jalankan setup. Tanpa ini aplikasi memakai logo Unity.</summary>
        public const string IconPath = "Assets/Game/Icon.png";

        [MenuItem("Game/Siapkan Proyek")]
        public static void Run()
        {
            Directory.CreateDirectory(Settings); Directory.CreateDirectory("Assets/Game/Scenes"); AssetDatabase.Refresh();
            var pipeline = Pipeline();
            GraphicsSettings.defaultRenderPipeline = pipeline;
            for (int i = 0; i < QualitySettings.names.Length; i++) { QualitySettings.SetQualityLevel(i, false); QualitySettings.renderPipeline = pipeline; QualitySettings.vSyncCount = 0; }

            PlayerSettings.companyName = "__TITLE__"; PlayerSettings.productName = "__TITLE__";
            foreach (var target in new[] { NamedBuildTarget.Android, NamedBuildTarget.iOS, NamedBuildTarget.Standalone }) PlayerSettings.SetApplicationIdentifier(target, "__ID__");
            if (Landscape)
            {
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation; // boleh dibalik, tidak pernah tegak
                PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
                PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            }
            else PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            // OpenGL ES 3 dulu: Vulkan pernah berhenti di layar gelap pada emulator. Vulkan tetap cadangan.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3, GraphicsDeviceType.Vulkan });
            PlayerSettings.defaultScreenWidth = __LEBAR__; PlayerSettings.defaultScreenHeight = __TINGGI__;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true; // perekam tetap jalan saat jendela tidak di depan
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            so.FindProperty("activeInputHandler").intValue = 1; // Input System
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSettings.serializationMode = SerializationMode.ForceText;
            Icon();

            string path = Settings + "/Tuning.asset";
            var tuning = AssetDatabase.LoadAssetAtPath<Tuning>(path);
            if (tuning == null) { tuning = ScriptableObject.CreateInstance<Tuning>(); AssetDatabase.CreateAsset(tuning, path); }
            BuildScene(tuning, Look());
            AssetDatabase.SaveAssets();
            Debug.Log("GAME SETUP OK");
        }

        public static bool HasIcon => AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath) != null;

        static void Icon()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon == null) { Debug.LogWarning("GAME IKON belum ada, aplikasi memakai logo Unity: " + IconPath); return; }
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        }

        static UniversalRenderPipelineAsset Pipeline()
        {
            string rp = Settings + "/Renderer.asset", pp = Settings + "/URP.asset";
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(pp);
            if (asset != null) return asset;
            var renderer = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(renderer, rp);
            ResourceReloader.ReloadAllNullIn(renderer, UniversalRenderPipelineAsset.packagePath);
            // Tanpa baris ini bloom dan tonemapping diam-diam tidak menyala.
            renderer.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(UniversalRenderPipelineAsset.packagePath + "/Runtime/Data/PostProcessData.asset");
            EditorUtility.SetDirty(renderer);
            asset = UniversalRenderPipelineAsset.Create(renderer);
            asset.supportsHDR = true; asset.msaaSampleCount = 4; asset.renderScale = 1f; asset.useSRPBatcher = true;
            asset.shadowDistance = 130f; asset.shadowCascadeCount = 2;
            asset.supportsCameraDepthTexture = false; asset.supportsCameraOpaqueTexture = false; // nyalakan hanya saat efek membutuhkannya
            AssetDatabase.CreateAsset(asset, pp);
            var so = new SerializedObject(asset); so.FindProperty("m_SoftShadowsSupported").boolValue = true; so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        /// <summary>Tampilan dasar yang sudah disetujui: kontras enak, tidak pucat, tidak ada bagian hitam total.</summary>
        static VolumeProfile Look()
        {
            string path = Settings + "/Look.asset";
            var p = AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
            if (p != null) return p;
            p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, path);
            T Add<T>() where T : VolumeComponent { var c = p.Add<T>(true); AssetDatabase.AddObjectToAsset(c, p); return c; }
            Add<Tonemapping>().mode.value = TonemappingMode.ACES;
            var color = Add<ColorAdjustments>(); color.contrast.value = 22f; color.saturation.value = 22f; color.postExposure.value = 0.28f;
            var bloom = Add<Bloom>(); bloom.intensity.value = 0.35f; bloom.threshold.value = 0.95f; bloom.scatter.value = 0.62f;
            Add<Vignette>().intensity.value = 0.2f;
            EditorUtility.SetDirty(p);
            return p;
        }

        static void BuildScene(Tuning tuning, VolumeProfile look)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Kamera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            var cam = camGo.GetComponent<Camera>(); cam.nearClipPlane = 0.2f; cam.farClipPlane = 1600f;
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.72f, 0.84f, 0.88f);
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            var sun = new GameObject("Matahari").AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(48f, 150f, 0f);
            var volume = new GameObject("Tampilan").AddComponent<Volume>(); volume.isGlobal = true; volume.sharedProfile = look;
            var game = new GameObject("Game").AddComponent<GameDirector>(); game.tuning = tuning; game.cam = cam;
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = 0.004f; RenderSettings.fogColor = cam.backgroundColor;
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        }
    }
}
