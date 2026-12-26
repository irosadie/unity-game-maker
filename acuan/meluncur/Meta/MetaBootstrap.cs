using System;
using System.IO;
using System.Linq;
using Acuan.Core;
using UnityEngine;

namespace Acuan.Meta
{
    /// <summary>Memasang MetaService saat boot dan meneruskan kejadian permainan ke analitik.</summary>
    public sealed class MetaBootstrap : MonoBehaviour
    {
        static readonly string[] Args = Environment.GetCommandLineArgs();
        public static string Arg(string n) { int i = Array.IndexOf(Args, n); return i >= 0 && i + 1 < Args.Length ? Args[i + 1] : null; }

        /// <summary>Mode perekam: simpanan asli tidak pernah dibaca atau ditulis.</summary>
        public static bool Isolated => Args.Any(a => a == "--capture" || a == "--autoplay" || a == "--ui" || a == "--ui-tour" || a == "--ui-test" || a == "--ui-save");

        static readonly string Run = Guid.NewGuid().ToString("N").Substring(0, 8);
        static string IsolatedDir => Path.Combine(Application.temporaryCachePath, "rekam-" + Run);

        MetaService meta;
        string mission = "";
        float sampleTime; int sampleFrames, errors;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            string dir = Isolated ? IsolatedDir : Application.persistentDataPath;
            bool dev = Application.isEditor || Debug.isDebugBuild;
            var service = new MetaService(new SaveStore(dir), sink: new FileAnalyticsQueue(dir), simulatedPurchasesAllowed: dev);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
            service.Ads = new DevSimulatedAds();
            service.Store = new DevSimulatedStore();
            DevSaves.Apply(service, Arg("--ui-save"));
            if (Arg("--ui-lang") != null) service.SetLanguage(Arg("--ui-lang"));
#endif
            service.BeginSession();
            Modules.Meta = service;
            var go = new GameObject("Meta");
            DontDestroyOnLoad(go);
            go.AddComponent<MetaBootstrap>().meta = service;
        }

        void OnEnable()
        {
            GameEvents.MissionStarted += OnMission;
            GameEvents.GuideChanged += OnGuide;
            GameEvents.MissionFinished += OnFinished;
            Application.logMessageReceived += OnLog;
        }

        void OnDisable()
        {
            GameEvents.MissionStarted -= OnMission;
            GameEvents.GuideChanged -= OnGuide;
            GameEvents.MissionFinished -= OnFinished;
            Application.logMessageReceived -= OnLog;
        }

        void OnMission(MissionDefinition m) { mission = m.id; sampleTime = 0f; sampleFrames = 0; }
        void OnGuide(int level, Vector3 _) { if (level > 0) meta.Track("guide_shown", ("mission", mission), ("level", level), ("seconds", sampleTime)); }

        void OnFinished(MissionResult r)
        {
            if (sampleTime > 5f) meta.Track("performance_sample", ("mission", mission), ("fps", sampleFrames / sampleTime), ("device", SystemInfo.deviceModel));
            mission = "";
        }

        void OnLog(string message, string stack, LogType type)
        {
            if (type != LogType.Exception || errors++ >= 10) return;
            meta.Track("crash_log", ("message", message.Length > 200 ? message.Substring(0, 200) : message), ("mission", mission));
        }

        void Update() { if (mission.Length > 0 && Time.timeScale > 0f) { sampleTime += Time.unscaledDeltaTime; sampleFrames++; } }
        void OnApplicationPause(bool paused) { if (paused) meta.FlushAnalytics(); }
        void OnApplicationQuit()
        {
            meta.FlushAnalytics();
            if (!Isolated) return;
            try { Directory.Delete(IsolatedDir, true); } catch (IOException) { }
        }
    }
}
