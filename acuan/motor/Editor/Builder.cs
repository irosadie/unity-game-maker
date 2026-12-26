using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

namespace Acuan.EditorTools
{
    /// <summary>Build dari baris perintah. Mac hanya untuk pengujian otomatis cepat, Android untuk rilis.</summary>
    public static class Build
    {
        static readonly string[] Scenes = { "Assets/_Acuan/Scenes/Perbukitan.unity" };
        static void Common()
        {
            typeof(PlayerSettings).GetMethod("SetBatchingForPlatform", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.NonPublic).Invoke(null, new object[] { EditorUserBuildSettings.activeBuildTarget, 0, 0 }); PlayerSettings.productName = "ACUAN"; PlayerSettings.companyName = "ACUAN"; PlayerSettings.bundleVersion = "0.1.0"; PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation; PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true; PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false; PlayerSettings.SplashScreen.show = false; PlayerSettings.stripUnusedMeshComponents = false;
        }
        static void Icons()
        {
            const string R = "Assets/_Acuan/Art/Icon/"; foreach (var n in new[] { "ikon", "latar", "depan" }) { var im = (TextureImporter)AssetImporter.GetAtPath(R + n + ".png"); if (im.mipmapEnabled || im.textureCompression != TextureImporterCompression.Uncompressed) { im.mipmapEnabled = false; im.alphaIsTransparency = n == "depan"; im.textureCompression = TextureImporterCompression.Uncompressed; im.SaveAndReimport(); } }
            Texture2D T(string n) => AssetDatabase.LoadAssetAtPath<Texture2D>(R + n + ".png"); PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { T("ikon") }, IconKind.Any);
            var ad = PlayerSettings.GetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive); foreach (var i in ad) i.SetTextures(T("latar"), T("depan")); PlayerSettings.SetPlatformIcons(NamedBuildTarget.Android, UnityEditor.Android.AndroidPlatformIconKind.Adaptive, ad);
        }
        static void Finish(BuildReport r) { var s = r.summary; Debug.Log($"ACUAN build {s.result} {s.totalSize / 1048576f:F0} MB, {s.totalTime.TotalSeconds:F0} dtk, galat {s.totalErrors}, {s.outputPath}"); if (s.result != BuildResult.Succeeded) EditorApplication.Exit(2); }
        public static void Mac()
        {
            Common(); PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x); PlayerSettings.fullScreenMode = FullScreenMode.Windowed; PlayerSettings.defaultScreenWidth = 1280; PlayerSettings.defaultScreenHeight = 590; PlayerSettings.runInBackground = true;
            Finish(BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = Scenes, locationPathName = "Builds/Mac/ACUAN.app", target = BuildTarget.StandaloneOSX, options = BuildOptions.Development }));
        }
        /// <summary>APK pengujian (bertanda tangan debug). Argumen -dev menyalakan bot dan log.</summary>
        public static void Apk() { Android(false); }
        public static void Aab() { Android(true); }
        static void Android(bool aab)
        {
            Common(); Icons(); var t = NamedBuildTarget.Android; PlayerSettings.SetScriptingBackend(t, ScriptingImplementation.IL2CPP); PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; PlayerSettings.Android.minSdkVersion = (AndroidSdkVersions)26; PlayerSettings.Android.targetSdkVersion = (AndroidSdkVersions)36; PlayerSettings.SetApplicationIdentifier(t, "com.contoh.game"); PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { GraphicsDeviceType.OpenGLES3, GraphicsDeviceType.Vulkan }); PlayerSettings.Android.renderOutsideSafeArea = true; PlayerSettings.SetManagedStrippingLevel(t, ManagedStrippingLevel.Low);
            EditorUserBuildSettings.buildAppBundle = aab; bool dev = Environment.GetCommandLineArgs().Contains("-dev"); Finish(BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = Scenes, locationPathName = "Builds/ACUAN" + (dev ? "-dev" : "") + (aab ? ".aab" : ".apk"), target = BuildTarget.Android, options = dev ? BuildOptions.Development | BuildOptions.CompressWithLz4 : BuildOptions.CompressWithLz4HC }));
        }
        /// <summary>Satu kali buka Unity untuk NPC, peta, dan build Mac.</summary>
        public static void NpcMapMac() { AssetBaker.NpcOnly(); MapBuilder.Build(); Mac(); }
        public static void AllMac() { AssetBaker.BakeAll(); MapBuilder.Build(); PoseCheck.Run(); Mac(); }
        public static void AllApk() { AssetBaker.BakeAll(); MapBuilder.Build(); Apk(); }
        public static void ClipsMac() { AssetBaker.LinkClips(); PoseCheck.Run(); Mac(); }
        public static void MapMac() { MapBuilder.Build(); Mac(); }
    }
}
