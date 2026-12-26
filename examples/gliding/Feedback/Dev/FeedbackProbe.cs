#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Example.Core;
using UnityEngine;

namespace Example.Feedback
{
    /// <summary>
    /// Inspection tool, only in development builds.
    ///   --fx splash@1.5,enough@3,smooth@4,kitten@5,guide@6,guide0@8,ground@9   triggers effects at given seconds
    ///   mission:w2_m01, restart, home, pause, resume                     can also be used in --fx for endurance tests
    ///   --trail petal   --reduced                                         forces a trail style / reduced motion
    ///   --audio FILE.wav [--audio-seconds 70]                             records the sound mix in real time (use with --autoplay, not --capture)
    /// </summary>
    sealed class FeedbackProbe : MonoBehaviour
    {
        public static FeedbackProbe Active { get; private set; }
        public string Trail { get; private set; }
        public bool Reduced { get; private set; }

        readonly List<(string name, float at)> cues = new List<(string, float)>();
        FeedbackRoot root; float clock;

        static string Arg(string n) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            bool reduced = Array.IndexOf(Environment.GetCommandLineArgs(), "--reduced") >= 0;
            string fx = Arg("--fx"), trail = Arg("--trail"), audio = Arg("--audio");
            if (fx == null && trail == null && audio == null && !reduced) return;
            var p = new GameObject("FeedbackProbe").AddComponent<FeedbackProbe>(); DontDestroyOnLoad(p.gameObject); Active = p;
            p.Trail = trail; p.Reduced = reduced;
            if (fx != null) foreach (var part in fx.Split(',')) { var q = part.Split('@'); p.cues.Add((q[0], float.Parse(q[1], CultureInfo.InvariantCulture))); }
            if (audio != null) p.gameObject.AddComponent<MixRecorder>().Path = audio;
        }

        public void Attach(FeedbackRoot r) { root = r; }

        void Update()
        {
            if (root == null) return;
            clock += Mathf.Min(Time.captureFramerate > 0 ? 1f / Time.captureFramerate : Time.unscaledDeltaTime, 0.1f);
            for (int i = cues.Count - 1; i >= 0; i--) if (clock >= cues[i].at) { Fire(cues[i].name); cues.RemoveAt(i); }
        }

        static IGameFlow Flow { get { foreach (var m in FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None)) if (m is IGameFlow f) return f; return null; } }

        // ---------- cost ----------
        readonly System.Diagnostics.Stopwatch watch = new System.Diagnostics.Stopwatch();
        long before, allocated; int frames; double worst, last;
        Unity.Profiling.ProfilerRecorder draws, triangles; long maxDraws, maxTriangles;
        void OnEnable() { draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count"); triangles = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Triangles Count"); }
        void OnDisable() { draws.Dispose(); triangles.Dispose(); Report("done"); }
        public void BeginMeasure() { before = UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong(); last = watch.Elapsed.TotalMilliseconds; watch.Start(); }
        public void EndMeasure()
        {
            watch.Stop(); frames++; worst = Math.Max(worst, frames > 30 ? watch.Elapsed.TotalMilliseconds - last : 0);
            allocated += Math.Max(0, UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() - before);
            if (frames <= 30) return;
            maxDraws = Math.Max(maxDraws, draws.LastValue); maxTriangles = Math.Max(maxTriangles, triangles.LastValue);
            if (watch.Elapsed.TotalMilliseconds - last > 4) Debug.Log($"EXAMPLE COST spike {watch.Elapsed.TotalMilliseconds - last:0.0} ms at {clock:0.0} s, GC {GC.CollectionCount(0)}");
        }

        void Report(string at) => Debug.Log($"EXAMPLE COST {at}: {watch.Elapsed.TotalMilliseconds / Math.Max(1, frames):0.000} ms/frame (worst {worst:0.00}), allocations {allocated / Math.Max(1, frames)} B/frame, {frames} frames, draws {maxDraws}, triangles {maxTriangles}, " +
            $"meshes {Resources.FindObjectsOfTypeAll<Mesh>().Length}, materials {Resources.FindObjectsOfTypeAll<Material>().Length}, clips {Resources.FindObjectsOfTypeAll<AudioClip>().Length}, GO {FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None).Length}");

        void Fire(string name)
        {
            var s = root.State;
            if (name.StartsWith("mission:")) { Flow.StartMission(name.Substring(5)); Report(name); return; }
            switch (name)
            {
                case "restart": Flow.RestartMission(); Report(name); return;
                case "house": Flow.GoHome(); Report(name); return;
                case "pause": Flow.SetPaused(true); return;
                case "resume": Flow.SetPaused(false); return;
            }
            if (!root.Live) return;
            LandingEvent Land(LandingKind k, bool water = true) => new LandingEvent { kind = k, position = s.position, forward = s.Forward, speed = s.speed, onWater = water };
            switch (name)
            {
                case "smooth": GameEvents.RaiseLanded(Land(LandingKind.Smooth)); break;
                case "enough": GameEvents.RaiseLanded(Land(LandingKind.Okay)); break;
                case "splash": GameEvents.RaiseLanded(Land(LandingKind.Splash)); break;
                case "ground": GameEvents.RaiseLanded(Land(LandingKind.Okay, false)); break;
                case "cat": GameEvents.RaiseKittenFound("marmalade", s.position + s.Forward * 5f + Vector3.up, true); break;
                case "combo": GameEvents.RaiseComboChanged(5); break;
                case "guide": GameEvents.RaiseGuideChanged(1, s.Forward); break;
                case "guide0": GameEvents.RaiseGuideChanged(0, s.Forward); break;
            }
        }
    }

    /// <summary>Taps the AudioListener output and logs the time of every event.</summary>
    sealed class MixRecorder : MonoBehaviour
    {
        public string Path;
        Tap tap; float seconds; double origin; bool done;

        void Start()
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "--audio-seconds");
            seconds = i >= 0 ? float.Parse(a[i + 1], CultureInfo.InvariantCulture) : 70f;
            tap = FindFirstObjectByType<AudioListener>().gameObject.AddComponent<Tap>();
            origin = AudioSettings.dspTime;
            GameEvents.Launched += (p, v) => Note($"takeoff v={v:0}"); GameEvents.CanopyOpened += () => Note("canopy"); GameEvents.DiveStarted += () => Note("dive");
            GameEvents.SwoopStarted += v => Note($"swing v={v:0}"); GameEvents.Landed += e => Note($"landed {e.kind} v={e.speed:0}"); GameEvents.FishCollected += (p, n) => Note($"fish {n}");
            GameEvents.KittenFound += (n, p, b) => Note("kitten"); GameEvents.ComboChanged += c => Note($"combo {c}"); GameEvents.MissionFinished += r => Note("arrived"); GameEvents.ScreenChanged += s => Note("screen " + s);
        }

        void Note(string what) => Debug.Log($"EXAMPLE SOUND {AudioSettings.dspTime - origin:0.00} {what}");

        void Update()
        {
            if (done || AudioSettings.dspTime - origin < seconds) return;
            done = true; tap.Save(Path); Debug.Log("CAPTURE DONE audio"); Application.Quit();
        }

        sealed class Tap : MonoBehaviour
        {
            readonly List<float> data = new List<float>(48000 * 2 * 90); int channels = 2, rate;
            void Awake() => rate = AudioSettings.outputSampleRate;
            void OnAudioFilterRead(float[] d, int c) { channels = c; lock (data) data.AddRange(d); }
            public void Save(string path)
            {
                lock (data)
                {
                    Directory.CreateDirectory(System.IO.Path.GetDirectoryName(System.IO.Path.GetFullPath(path)));
                    using var w = new BinaryWriter(File.Create(path)); int bytes = data.Count * 2;
                    w.Write(0x46464952); w.Write(36 + bytes); w.Write(0x45564157); w.Write(0x20746d66); w.Write(16);
                    w.Write((short)1); w.Write((short)channels); w.Write(rate); w.Write(rate * channels * 2); w.Write((short)(channels * 2)); w.Write((short)16);
                    w.Write(0x61746164); w.Write(bytes);
                    foreach (float v in data) w.Write((short)Mathf.Clamp(Mathf.RoundToInt(v * 32767f), -32768, 32767));
                }
            }
        }
    }
}
#endif
