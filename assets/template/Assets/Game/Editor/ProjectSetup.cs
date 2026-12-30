using System.IO;
using System.Linq;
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
    /// <summary>Sets the project up from zero: URP, player settings, tuning, and scene. Safe to run again.</summary>
    public static class ProjectSetup
    {
        const string Settings = "Assets/Game/Settings", ScenePath = "Assets/Game/Scenes/Game.unity";
        const float FogDensity = 0.004f;
        static readonly bool Landscape = __WIDTH__ > __HEIGHT__;
        /// <summary>Put a 1024x1024 icon here and run setup. Without it the app uses the Unity logo.</summary>
        public const string IconPath = "Assets/Game/Icon.png";

        [MenuItem("Game/Set Up Project")]
        public static void Run()
        {
            Directory.CreateDirectory(Settings); Directory.CreateDirectory("Assets/Game/Scenes"); AssetDatabase.Refresh();
            string fxPath = Settings + "/EffectSettings.asset"; var fx = AssetDatabase.LoadAssetAtPath<EffectSettings>(fxPath);
            if (fx == null) { fx = ScriptableObject.CreateInstance<EffectSettings>(); AssetDatabase.CreateAsset(fx, fxPath); }
            QualityTiers(fx);
            PlayerSettings.enableFrameTimingStats = true; // Auto quality needs the real GPU time before it dares to go up

            PlayerSettings.companyName = "__TITLE__"; PlayerSettings.productName = "__TITLE__";
            foreach (var target in new[] { NamedBuildTarget.Android, NamedBuildTarget.iOS, NamedBuildTarget.Standalone }) PlayerSettings.SetApplicationIdentifier(target, "__ID__");
            if (Landscape)
            {
                PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation; // may be flipped, never portrait
                PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true;
                PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            }
            else PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26;
            PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36;
            // OpenGL ES 3 first: Vulkan has hung on a dark screen in the emulator. Vulkan stays as the fallback.
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false);
            PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3, GraphicsDeviceType.Vulkan });
            PlayerSettings.defaultScreenWidth = __WIDTH__; PlayerSettings.defaultScreenHeight = __HEIGHT__;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true; // the recorder keeps running while the window is not in front
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/ProjectSettings.asset")[0]);
            so.FindProperty("activeInputHandler").intValue = 1; // Input System
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorSettings.serializationMode = SerializationMode.ForceText;
            Icon();

            string path = Settings + "/Tuning.asset";
            var tuning = AssetDatabase.LoadAssetAtPath<Tuning>(path);
            if (tuning == null) { tuning = ScriptableObject.CreateInstance<Tuning>(); AssetDatabase.CreateAsset(tuning, path); }
            BuildScene(tuning, Look(fx), fx);
            AssetDatabase.SaveAssets();
            Debug.Log("GAME SETUP OK");
        }

        public static bool HasIcon => AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath) != null;

        static void Icon()
        {
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath);
            if (icon == null) { Debug.LogWarning("GAME ICON missing, the app uses the Unity logo: " + IconPath); return; }
            PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
        }

        /// <summary>One pipeline asset per tier, so the build keeps exactly the shader variants the tiers need. Rebuilt from EffectSettings every time: change the numbers there.</summary>
        static void QualityTiers(EffectSettings fx)
        {
            Directory.CreateDirectory(Settings + "/Quality"); AssetDatabase.Refresh();
            var q = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/QualitySettings.asset")[0]); var levels = q.FindProperty("m_QualitySettings"); levels.arraySize = fx.tiers.Length;
            for (int i = 0; i < fx.tiers.Length; i++)
            {
                var t = fx.tiers[i]; string name = ((QualityTier)i).ToString(); var asset = Pipeline(name, t, fx); if (i == (int)QualityTier.High) GraphicsSettings.defaultRenderPipeline = asset;
                var level = levels.GetArrayElementAtIndex(i); void Set(string field, object v) { var p = level.FindPropertyRelative(field); if (v is int n) p.intValue = n; else if (v is float f) p.floatValue = f; else p.stringValue = (string)v; }
                Set("name", name); Set("vSyncCount", 0); Set("lodBias", t.lodBias); Set("meshLodThreshold", t.MeshLod); Set("globalTextureMipmapLimit", t.textureMipLimit); Set("anisotropicTextures", i == 0 ? 1 : 2); Set("skinWeights", i == 0 ? 2 : 4);
                level.FindPropertyRelative("customRenderPipeline").objectReferenceValue = asset; level.FindPropertyRelative("excludedTargetPlatforms").arraySize = 0;
            }
            q.FindProperty("m_CurrentQuality").intValue = (int)QualityTier.High; var defaults = q.FindProperty("m_PerPlatformDefaultQuality");
            for (int i = 0; i < defaults.arraySize; i++) defaults.GetArrayElementAtIndex(i).FindPropertyRelative("second").intValue = (int)QualityTier.High;
            q.ApplyModifiedPropertiesWithoutUndo();
        }

        static T Asset<T>(string path) where T : ScriptableObject
        {
            var a = AssetDatabase.LoadAssetAtPath<T>(path); if (a == null) { a = ScriptableObject.CreateInstance<T>(); AssetDatabase.CreateAsset(a, path); }
            return a;
        }

        static UniversalRendererData Renderer(string path)
        {
            var r = Asset<UniversalRendererData>(path); ResourceReloader.ReloadAllNullIn(r, UniversalRenderPipelineAsset.packagePath); r.renderingMode = RenderingMode.Forward;
            r.copyDepthMode = CopyDepthMode.AfterOpaques; // wet floors read the depth while transparent things are drawn
            // Without this line bloom and tonemapping silently stay off.
            r.postProcessData = AssetDatabase.LoadAssetAtPath<PostProcessData>(UniversalRenderPipelineAsset.packagePath + "/Runtime/Data/PostProcessData.asset");
            EditorUtility.SetDirty(r); return r;
        }

        static UniversalRenderPipelineAsset Pipeline(string name, TierSettings t, EffectSettings fx)
        {
            string folder = Settings + "/Quality/"; var main = Renderer(folder + name + "Renderer.asset"); var plain = Renderer(folder + "PlainRenderer.asset"); // plain: reflections and minimaps, no extra effects
            var occlusion = main.rendererFeatures.Find(f => f is ScreenSpaceAmbientOcclusion);
            if (t.ambientOcclusion && occlusion == null) { occlusion = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>(); occlusion.name = "AmbientOcclusion"; AssetDatabase.AddObjectToAsset(occlusion, main); main.rendererFeatures.Add(occlusion); }
            if (!t.ambientOcclusion && occlusion != null) { main.rendererFeatures.Remove(occlusion); Object.DestroyImmediate(occlusion, true); occlusion = null; }
            if (occlusion != null)
            {
                var o = new SerializedObject(occlusion); var s = o.FindProperty("m_Settings");
                s.FindPropertyRelative("Intensity").floatValue = fx.occlusionIntensity; s.FindPropertyRelative("Radius").floatValue = fx.occlusionRadius; s.FindPropertyRelative("DirectLightingStrength").floatValue = fx.occlusionOnDirectLight;
                s.FindPropertyRelative("Downsample").boolValue = name != nameof(QualityTier.XHigh); s.FindPropertyRelative("Falloff").floatValue = 60f; o.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(main);

            string path = folder + name + ".asset"; var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(path);
            if (asset == null) { asset = UniversalRenderPipelineAsset.Create(main); AssetDatabase.CreateAsset(asset, path); }
            asset.supportsHDR = true; asset.msaaSampleCount = t.msaa; asset.renderScale = t.renderScale; asset.useSRPBatcher = true;
            asset.shadowDepthBias = 0.6f; asset.shadowNormalBias = 0.4f; // the engine's 1 and 1 leave a visible gap under thin things (audit L3)
            asset.shadowDistance = t.shadowDistance; asset.shadowCascadeCount = t.shadowCascades; asset.mainLightShadowmapResolution = t.shadowResolution;
            asset.supportsCameraDepthTexture = asset.supportsCameraOpaqueTexture = t.reflectionSteps > 0; // copies are expensive on phones, only for tiers that use them
            var so = new SerializedObject(asset); so.FindProperty("m_SoftShadowsSupported").boolValue = t.softShadows > 0; so.FindProperty("m_SoftShadowQuality").intValue = Mathf.Max(1, t.softShadows);
            so.FindProperty("m_ReflectionProbeBoxProjection").boolValue = true;
            var list = so.FindProperty("m_RendererDataList"); list.arraySize = 2; list.GetArrayElementAtIndex(0).objectReferenceValue = main; list.GetArrayElementAtIndex(1).objectReferenceValue = plain;
            so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(asset);
            return asset;
        }

        /// <summary>The approved base look: pleasant contrast, not washed out, no pure black areas. Numbers come from EffectSettings.</summary>
        public static VolumeProfile Look(EffectSettings fx)
        {
            var p = Asset<VolumeProfile>(Settings + "/Look.asset");
            T Get<T>() where T : VolumeComponent { if (p.TryGet(out T c)) return c; c = p.Add<T>(true); AssetDatabase.AddObjectToAsset(c, p); return c; }
            Get<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var color = Get<ColorAdjustments>(); color.contrast.Override(fx.contrast); color.saturation.Override(fx.saturation); color.postExposure.Override(fx.exposure);
            var tint = Get<SplitToning>(); tint.shadows.Override(fx.shadowTint); tint.highlights.Override(fx.highlightTint); tint.balance.Override(0f);
            var bloom = Get<Bloom>(); bloom.intensity.Override(fx.bloomIntensity); bloom.threshold.Override(fx.bloomThreshold); bloom.scatter.Override(fx.bloomScatter);
            Get<Vignette>().intensity.Override(fx.vignette);
            Get<DepthOfField>().active = false; Get<MotionBlur>().active = false; // GraphicsDirector turns them on for a moment
            EditorUtility.SetDirty(p); foreach (var c in p.components) EditorUtility.SetDirty(c);
            return p;
        }

        static void BuildScene(Tuning tuning, VolumeProfile look, EffectSettings fx)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Camera", typeof(Camera), typeof(AudioListener)) { tag = "MainCamera" };
            var cam = camGo.GetComponent<Camera>(); cam.nearClipPlane = 0.2f; cam.farClipPlane = DrawMath.FogEnd(FogDensity); // what fog has swallowed is not drawn
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(0.72f, 0.84f, 0.88f);
            camGo.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing = true;
            var sun = new GameObject("Sun").AddComponent<Light>(); sun.type = LightType.Directional; sun.shadows = LightShadows.Soft; sun.transform.rotation = Quaternion.Euler(48f, 150f, 0f);
            var volume = new GameObject("Look").AddComponent<Volume>(); volume.isGlobal = true; volume.sharedProfile = look;
            AddGraphics(fx, volume, sun);
            var game = new GameObject("Game").AddComponent<GameDirector>(); game.tuning = tuning; game.cam = cam;
            RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = new Color(0.55f, 0.65f, 0.75f); RenderSettings.ambientEquatorColor = new Color(0.45f, 0.48f, 0.5f); RenderSettings.ambientGroundColor = new Color(0.3f, 0.28f, 0.25f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.ExponentialSquared; RenderSettings.fogDensity = FogDensity; RenderSettings.fogColor = cam.backgroundColor;
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) }.Concat(EditorBuildSettings.scenes.Where(s => s.path != ScenePath && File.Exists(s.path))).ToArray(); // other scenes stay
        }

        public static GraphicsDirector AddGraphics(EffectSettings fx, Volume volume, Light sun)
        {
            var g = new GameObject("Graphics").AddComponent<GraphicsDirector>(); g.settings = fx; g.volume = volume; g.sun = sun; return g;
        }
    }
}
