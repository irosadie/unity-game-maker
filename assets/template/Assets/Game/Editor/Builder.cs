using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace __NS__.EditorTools
{
    public static class Builder
    {
        /// <summary>The test APK ends in .dev, so it installs next to the Play Store version and never overwrites its progress.</summary>
        [MenuItem("Game/Build Android (test APK)")] public static void Android()
        {
            var android = UnityEditor.Build.NamedBuildTarget.Android; string id = PlayerSettings.GetApplicationIdentifier(android);
            try
            {
                PlayerSettings.SetApplicationIdentifier(android, id + ".dev"); EditorUserBuildSettings.buildAppBundle = false;
                Build(BuildTarget.Android, "Builds/__NS__.apk", BuildOptions.None, false);
            }
            finally { PlayerSettings.SetApplicationIdentifier(android, id); AssetDatabase.SaveAssets(); }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }
        [MenuItem("Game/Build Mac")] public static void Mac() => Build(BuildTarget.StandaloneOSX, "Builds/__NS__.app", BuildOptions.None);
        /// <summary>Fast development build for screenshots.</summary>
        public static void MacDev() => Build(BuildTarget.StandaloneOSX, "Builds/Dev.app", BuildOptions.Development);

        /// <summary>
        /// File for Google Play. The key is read from the environment variables GAME_KEYSTORE, GAME_KEYSTORE_PASS, GAME_KEY_ALIAS,
        /// GAME_KEY_PASS; missing ones come from keystore/release.properties (ignored by git): storeFile, storePassword,
        /// keyAlias, keyPassword. GAME_VERSION_CODE when needed.
        /// </summary>
        public static void Aab()
        {
            const string file = "keystore/release.properties";
            var saved = (System.IO.File.Exists(file) ? System.IO.File.ReadAllLines(file) : new string[0])
                .Where(l => !l.TrimStart().StartsWith("#")).Select(l => l.Split(new[] { '=' }, 2)).Where(p => p.Length == 2).ToDictionary(p => p[0].Trim(), p => p[1].Trim());
            string Env(string n) => Environment.GetEnvironmentVariable(n);
            string Key(string n, string property) => !string.IsNullOrEmpty(Env(n)) ? Env(n) : saved.TryGetValue(property, out var v) ? v : null;
            string store = Key("GAME_KEYSTORE", "storeFile"), storePass = Key("GAME_KEYSTORE_PASS", "storePassword"), alias = Key("GAME_KEY_ALIAS", "keyAlias"), pass = Key("GAME_KEY_PASS", "keyPassword");
            if (!ProjectSetup.HasIcon) { Stop("the icon is still the Unity logo, add " + ProjectSetup.IconPath + " and run setup"); return; }
            if (new[] { store, storePass, alias, pass }.Any(string.IsNullOrEmpty)) { Stop("no release key given; the Play Store rejects debug keys"); return; }
            if (!System.IO.File.Exists(store)) { Stop("key file not found; restore it from a backup, do not create a new one"); return; }
            PlayerSettings.Android.useCustomKeystore = true;
            PlayerSettings.Android.keystoreName = System.IO.Path.GetFullPath(store); PlayerSettings.Android.keystorePass = storePass;
            PlayerSettings.Android.keyaliasName = alias; PlayerSettings.Android.keyaliasPass = pass;
            if (int.TryParse(Env("GAME_VERSION_CODE"), out int code)) PlayerSettings.Android.bundleVersionCode = code;
            EditorUserBuildSettings.buildAppBundle = true;
            try { Build(BuildTarget.Android, "Builds/__NS__.aab", BuildOptions.None, false); }
            finally { PlayerSettings.Android.keystorePass = PlayerSettings.Android.keyaliasPass = ""; PlayerSettings.Android.useCustomKeystore = false; PlayerSettings.Android.keystoreName = ""; PlayerSettings.Android.keyaliasName = ""; EditorUserBuildSettings.buildAppBundle = false; AssetDatabase.SaveAssets(); }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool ok;
        static void Stop(string why) { Debug.LogError("GAME BUILD cancelled: " + why); if (Application.isBatchMode) EditorApplication.Exit(1); }

        static void Build(BuildTarget target, string path, BuildOptions options, bool exit = true)
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                target = target, locationPathName = path, options = options
            });
            var s = report.summary; ok = s.result == BuildResult.Succeeded;
            long size = System.IO.File.Exists(path) ? new System.IO.FileInfo(path).Length : 0;
            Debug.Log($"GAME BUILD {s.result} {path}{(size > 0 ? $" {size / 1048576f:0.0} MB" : "")}, {s.totalErrors} errors, {s.totalTime.TotalSeconds:0} s");
            if (exit && Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
