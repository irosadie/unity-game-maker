#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using __NS__.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace __NS__.Gameplay
{
    /// <summary>
    /// The part of the maths audit that needs the running game (tools/unity.sh audit starts it three times). Only reads and logs; test builds only.
    ///   --audit 30 | --audit 120     the same scripted input at that frame rate, logs where the player ends up
    ///   --audit live                 real clock: CPU and GPU time, particle counts, sliding feet, broken colours, and the values of every IAuditSource
    /// </summary>
    public sealed class AuditRun : MonoBehaviour
    {
        const float Warm = 2f, Seconds = 6f; string mode;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            string mode = CaptureTool.Arg("--audit"); if (mode == null) return;
            AudioListener.volume = 0f; if (CaptureTool.Arg("--quality") == null) GraphicsDirector.Forced = QualityTier.High;
            if (int.TryParse(mode, out int rate)) { Time.captureFramerate = rate; GameDirector.Script = Script; }
            var run = new GameObject("AuditRun").AddComponent<AuditRun>(); DontDestroyOnLoad(run.gameObject); run.mode = mode;
        }

        /// <summary>Changes only every half second, so 30 and 120 fps receive exactly the same input.</summary>
        static ControlInput Script(float t) { int i = Mathf.FloorToInt(t * 2f + 1e-3f); return new ControlInput { steer = new[] { 0f, 0.8f, -0.5f, 0f, -1f, 0.6f }[i % 6], hold = i % 4 > 0 }; }

        IEnumerator Start()
        {
            string scene = CaptureTool.Arg("--scene"); if (scene != null) { yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(scene); yield return null; }
            yield return mode == "live" ? Live() : Motion(); Debug.Log("AUDIT DONE"); Application.Quit();
        }

        IEnumerator Motion()
        {
            var game = GameDirector.Instance; if (game == null) yield break; while (game.Screen != GameScreen.Playing) yield return null;
            float path = 0f, time = game.Played; var last = game.Shown;
            while (true) // stops at exactly the same game time in both runs, between two frames if necessary
            {
                yield return null; float now = game.Played; var at = game.Shown; if (now >= Seconds) { at = Vector3.Lerp(last, at, Mathf.InverseLerp(time, now, Seconds)); path += Vector3.Distance(last, at); last = at; break; }
                path += Vector3.Distance(last, at); last = at; time = now;
            }
            Debug.Log(string.Format(CultureInfo.InvariantCulture, "AUDITPOS\t{0}\t{1:R}\t{2:R}\t{3:R}\t{4:R}", mode, last.x, last.y, last.z, path));
        }

        IEnumerator Live()
        {
            GameDirector.Autoplay = true; Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0; yield return new WaitForSecondsRealtime(Warm);
            var systems = FindObjectsByType<ParticleSystem>(FindObjectsSortMode.None).Where(p => p.isPlaying && p.main.loop && p.emission.enabled && p.emission.burstCount == 0 && p.emission.rateOverDistance.constantMax <= 0f && p.emission.rateOverTime.constantMax > 0f).ToArray(); var alive = new double[systems.Length];
            var feet = new List<(Transform bone, Animator body, FootSlide slide)>();
            foreach (var a in FindObjectsByType<Animator>(FindObjectsSortMode.None)) foreach (var t in a.GetComponentsInChildren<Transform>()) { string n = t.name.ToLowerInvariant(); if (n.EndsWith("foot") || n.EndsWith("foot.l") || n.EndsWith("foot.r") || n.EndsWith("foot_l") || n.EndsWith("foot_r")) feet.Add((t, a, new FootSlide())); }
            var one = new FrameTiming[1]; using var load = new RenderLoad(); int late = ScenePool.MadeLate; double gpu = 0, main = 0, render = 0, frame = 0; int timed = 0, gpuTimed = 0, frames = 0;
            for (float end = Time.realtimeSinceStartup + Seconds; Time.realtimeSinceStartup < end;)
            {
                FrameTimingManager.CaptureFrameTimings(); yield return null; frames++; load.Add(); frame += Time.unscaledDeltaTime * 1000.0;
                if (FrameTimingManager.GetLatestTimings(1, one) > 0) { timed++; main += one[0].cpuMainThreadFrameTime; render += one[0].cpuRenderThreadFrameTime; if (one[0].gpuFrameTime > 0) { gpu += one[0].gpuFrameTime; gpuTimed++; } }
                for (int i = 0; i < systems.Length; i++) if (systems[i] != null) alive[i] += systems[i].particleCount;
                foreach (var f in feet) if (f.bone != null) f.slide.Add(f.bone.position, Mathf.Max(Time.deltaTime, 1e-4f));
            }

            string device = $"measured on {SystemInfo.graphicsDeviceName}, {UnityEngine.Screen.width}x{UnityEngine.Screen.height}, tier {(GraphicsDirector.Instance != null ? GraphicsDirector.Instance.Active.ToString() : "?")}";
            void Time_(string label, double sum, int n) { if (n > 0) Log(new AuditFact { code = "K7", label = label, actual = (float)(sum / n), expected = GraphicsMath.FrameMs, atMost = true, unit = "ms", source = device, calculation = $"1000 / 60 = 16.67 ms, {n} frames", impact = "below 60 fps", fix = "switch techniques off one by one in the debug panel to find the heavy one" }); else Debug.Log($"AUDIT\tK7\tUNVERIFIED\t{label}\t\t\t\t{device}\tthe device gives no such timing\t"); }
            Time_("whole frame", frame, frames); Time_("CPU main thread", main, timed); Time_("CPU render thread", render, timed); Time_("GPU", gpu, gpuTimed);
            for (int i = 0; i < systems.Length; i++)
            {
                var p = systems[i]; var r = p.emission.rateOverTime; var l = p.main.startLifetime; float Mean(ParticleSystem.MinMaxCurve c) => c.mode == ParticleSystemCurveMode.TwoConstants ? (c.constantMin + c.constantMax) * 0.5f : c.constant;
                float want = GraphicsMath.ExpectedParticles(Mean(r), Mean(l)); Log(new AuditFact { code = "G3", label = p.name + " alive", actual = (float)(alive[i] / frames), expected = want, tolerance = Mathf.Max(3f, want * 0.2f), unit = "particles", source = "ParticleSystem " + p.name, calculation = $"{Mean(r):0.##}/s x {Mean(l):0.##} s", impact = "fewer or more particles than designed", fix = $"maxParticles is {p.main.maxParticles}; raise it or lower the rate" });
            }
            foreach (var f in feet) if (f.slide.Steps > 0) Log(new AuditFact { code = "G2", label = $"{f.body.name}/{f.bone.name} slides while standing", actual = f.slide.Worst * 100f, expected = GraphicsMath.FootSlideMeters * 100f, atMost = true, unit = "cm", source = "Animator " + f.body.name, calculation = $"{f.slide.Steps} steps measured", impact = "the character skates", fix = "animation speed = movement speed / the clip's own speed" });

            foreach (var f in DrawFacts.Live(Camera.main, load, ScenePool.MadeLate - late)) Log(f);
            Colours(); var g = GraphicsDirector.Instance; if (g != null) { g.Focus(3f); yield return new WaitForSecondsRealtime(1f); }
            yield return new WaitForEndOfFrame(); // after LateUpdate, or a mirror is compared with a camera that has already moved on
            foreach (var m in FindObjectsByType<MonoBehaviour>(FindObjectsInactive.Exclude, FindObjectsSortMode.None)) if (m is IAuditSource s) foreach (var f in s.Facts()) Log(f);
            if (g != null) g.Unfocus();
        }

        /// <summary>Draws one frame with all post-processing into a float picture and looks for values that are not a colour.</summary>
        static void Colours()
        {
            var cam = Camera.main; if (cam == null) return; var rt = new RenderTexture(480, 270, 24, RenderTextureFormat.ARGBFloat); var request = new RenderPipeline.StandardRequest { destination = rt };
            if (!RenderPipeline.SupportsRenderRequest(cam, request)) return; RenderPipeline.SubmitRenderRequest(cam, request);
            RenderTexture.active = rt; var t = new Texture2D(480, 270, TextureFormat.RGBAFloat, false, true); t.ReadPixels(new Rect(0, 0, 480, 270), 0, 0); RenderTexture.active = null; int bad = 0; float sum = 0f;
            foreach (var c in t.GetPixels()) { sum += c.g; for (int k = 0; k < 3; k++) if (float.IsNaN(c[k]) || float.IsInfinity(c[k]) || c[k] < 0f) { bad++; break; } }
            if (sum <= 0f) Debug.Log("AUDIT\tK4\tUNVERIFIED\tfinal picture\t\t\t\tMain camera\tthe test picture came out black\t");
            else Log(new AuditFact { code = "K4", label = "NaN, infinite or negative pixels in the final picture", actual = bad, unit = "pixels", source = "Main camera", calculation = "480 x 270 float picture after colour grading", impact = "black or flickering squares, spread by the bloom", fix = "clamp the input of Sqrt, pow, normalize or a division in the shader" });
            rt.Release(); Destroy(rt); Destroy(t);
        }
        static void Log(AuditFact f) => Debug.Log(f.Line());
    }
}
#endif
