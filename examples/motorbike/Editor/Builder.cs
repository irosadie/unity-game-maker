using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace Example.EditorTools
{
    /// <summary>Command-line builds. Mac is only for fast automated testing, Android for release.</summary>
    public static class Build
    {
        static readonly string[] Scenes = { "Assets/_Example/Scenes/Hills.unity" };
        static void Common()
        {
            typeof(PlayerSettings).GetMethod("SetBatchingForPlatform", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, new object[] { EditorUserBuildSettings.activeBuildTarget, 0, 0 }); PlayerSettings.productName = "EXAMPLE"; PlayerSettings.companyName = "EXAMPLE"; PlayerSettings.bundleVersion = "0.1.0"; PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation; PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true; PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false; PlayerSettings.SplashScreen.show = false; PlayerSettings.stripUnusedMeshComponents = false;
        }
        static void Icons()
        {
            const string R = "Assets/_Example/Art/Icon/"; foreach (var n in new[] { "icon", "background", "front" }) { var im = (TextureImporter)AssetImporter.GetAtPath(R + n + ".png"); if (im.mipmapEnabled || im.textureCompression != TextureImporterCompression.Uncompressed) { im.mipmapEnabled = false; im.alphaIsTransparency = n == "front"; im.textureCompression = TextureImporterCompression.Uncompressed; im.SaveAndReimport(); } }
            Texture2D T(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(R + n + ".png"); PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { T("icon") }, IconKind.Any);
            var ad = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive); foreach (var i in ad) i.SetTextures(T("background"), T("front")); PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive, ad);
        }
        static void Finish(BuildReport r) { var s = r.summary; Debug.Log($"EXAMPLE build {s.result} {s.totalSize / 1048576f:F0} MB, {s.totalTime.TotalSeconds:F0} s, errors {s.totalErrors}, {s.outputPath}"); if (s.result != BuildResult.Succeeded) EditorApplication.Exit(2); }
        public static void Mac()
        {
            Common(); PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x); PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 590; PlayerSettings.runInBackground = true;
            Finish(BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = Scenes, locationPathName = "Builds/Mac/EXAMPLE.app", target = BuildTarget.StandaloneOSX, options = BuildOptions.Development }));
        }
        /// <summary>Test APK (signed with the debug key). The -dev argument enables the bot and logs.</summary>
        public static void Apk() { Android(false); }
        public static void Aab() { Android(true); }
        static void Android(bool aab)
        {
            Common(); Icons(); var t = NamedBuildTarget.Android; PlayerSettings.SetScriptingBackend(t, ScriptingImplementation.IL2CPP); PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26; PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36; PlayerSettings.SetApplicationIdentifier(t, "com.example.game"); PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3, GraphicsDeviceType.Vulkan }); PlayerSettings.Android.renderOutsideSafeArea = true; PlayerSettings.SetManagedStrippingLevel(t, ManagedStrippingLevel.Low);
            EditorUserBuildSettings.buildAppBundle = aab; bool dev = Environment.GetCommandLineArgs().Contains("-dev"); Finish(BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = Scenes, locationPathName = "Builds/EXAMPLE" + (dev ? "-dev" : "") + (aab ? ".aab" : ".apk"), target = BuildTarget.Android, options = dev ? BuildOptions.Development | BuildOptions.CompressWithLz4 : BuildOptions.CompressWithLz4HC }));
        }
        /// <summary>One Unity launch for the NPCs, the map, and the Mac build.</summary>
        public static void NpcMapMac() { AssetBaker.NpcOnly(); MapBuilder.Build(); Mac(); }
        public static void AllMac() { AssetBaker.BakeAll(); MapBuilder.Build(); PoseCheck.Run(); Mac(); }
        public static void AllApk() { AssetBaker.BakeAll(); MapBuilder.Build(); Apk(); }
        public static void ClipsMac() { AssetBaker.LinkClips(); PoseCheck.Run(); Mac(); }
        public static void MapMac() { MapBuilder.Build(); Mac(); }
    }
}
