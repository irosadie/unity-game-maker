using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace __NS__.EditorTools
{
    public static class Builder
    {
        /// <summary>APK uji berakhiran .dev, jadi terpasang di samping versi Play Store dan tidak pernah menimpa progresnya.</summary>
        [MenuItem("Game/Build Android (APK uji)")] public static void Android()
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
        /// <summary>Build pengembangan cepat untuk tangkapan layar.</summary>
        public static void MacDev() => Build(BuildTarget.StandaloneOSX, "Builds/Dev.app", BuildOptions.Development);

        /// <summary>
        /// Berkas untuk Google Play. Kunci dibaca dari variabel lingkungan GAME_KEYSTORE, GAME_KEYSTORE_PASS, GAME_KEY_ALIAS,
        /// GAME_KEY_PASS; yang tidak ada diambil dari keystore/release.properties (diabaikan git): storeFile, storePassword,
        /// keyAlias, keyPassword. GAME_VERSION_CODE bila perlu.
        /// </summary>
        public static void Aab()
        {
            const string file = "keystore/release.properties";
            var saved = (System.IO.File.Exists(file) ? System.IO.File.ReadAllLines(file) : new string[0])
                .Where(l => !l.TrimStart().StartsWith("#")).Select(l => l.Split(new[] { '=' }, 2)).Where(p => p.Length == 2).ToDictionary(p => p[0].Trim(), p => p[1].Trim());
            string Env(string n) => Environment.GetEnvironmentVariable(n);
            string Key(string n, string property) => !string.IsNullOrEmpty(Env(n)) ? Env(n) : saved.TryGetValue(property, out var v) ? v : null;
            string store = Key("GAME_KEYSTORE", "storeFile"), storePass = Key("GAME_KEYSTORE_PASS", "storePassword"), alias = Key("GAME_KEY_ALIAS", "keyAlias"), pass = Key("GAME_KEY_PASS", "keyPassword");
            if (!ProjectSetup.HasIcon) { Stop("ikon masih logo Unity, isi " + ProjectSetup.IconPath + " lalu jalankan setup"); return; }
            if (new[] { store, storePass, alias, pass }.Any(string.IsNullOrEmpty)) { Stop("kunci rilis belum diberikan; Play Store menolak kunci debug"); return; }
            if (!System.IO.File.Exists(store)) { Stop("berkas kunci tidak ditemukan; pulihkan dari cadangan, jangan membuat yang baru"); return; }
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
        static void Stop(string why) { Debug.LogError("GAME BUILD dibatalkan: " + why); if (Application.isBatchMode) EditorApplication.Exit(1); }

        static void Build(BuildTarget target, string path, BuildOptions options, bool exit = true)
        {
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                target = target, locationPathName = path, options = options
            });
            var s = report.summary; ok = s.result == BuildResult.Succeeded;
            long size = System.IO.File.Exists(path) ? new System.IO.FileInfo(path).Length : 0;
            Debug.Log($"GAME BUILD {s.result} {path}{(size > 0 ? $" {size / 1048576f:0.0} MB" : "")}, {s.totalErrors} error, {s.totalTime.TotalSeconds:0} dtk");
            if (exit && Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }
    }
}
