using System;
using System.Collections;
using System.Globalization;
using System.IO;
using System.Linq;
using __NS__.Core;
using Unity.Collections;
using UnityEngine;

namespace __NS__.Gameplay
{
    /// <summary>
    /// Recorder built from the real game: plays by itself on a fixed clock, saves images, then quits.
    ///   --capture DIR [--level ID] [--from Z] [--times 1,3,6]        photos at the given seconds
    ///   --fps 60 --seconds 20 [--jpg] [--audio]                      video frames (audio.f32 = stereo float)
    /// No speaker output unless --audio is requested; --silent mutes a normal play session.
    /// Every photo is also checked for overlapping text, which is logged as "CAPTURE OVERLAP".
    ///   --quality low|medium|high|xhigh                              picture tier, High when not given; Auto never runs in captures
    ///   --off 12,Bloom                                             switches techniques off, for before/after pictures (numbers as in CHECKLIST.md)
    ///   --measure 20                                                 no pictures: plays on the real clock without a frame cap and logs "FPS" and "LOAD" (draw calls, triangles, memory)
    ///   --scene NAME                                                 another scene of the build, for example a photo booth; it needs no GameDirector
    ///   --panel                                                      opens the debug panel
    ///   --no-hud                                                     without buttons and text
    ///   --cam side,height,z,heading,pitch                            fixed camera, side is measured from the route center
    /// </summary>
    public sealed class CaptureTool : MonoBehaviour
    {
        static bool muted;
        string dir; FileStream audio;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            string dir = Arg("--capture");
            try
            {
                if (Arg("--quality") != null) GraphicsDirector.Forced = (QualityTier)Enum.Parse(typeof(QualityTier), Arg("--quality"), true);
                else if (dir != null) GraphicsDirector.Forced = QualityTier.High;
                foreach (string name in (Arg("--off") ?? "").Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)) Effects.Set(Effects.Parse(name), false);
            }
            catch (ArgumentException e) { Debug.Log("CAPTURE ERROR " + e.Message); Application.Quit(1); return; } // a typo must not look like proof
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            EffectsPanel.Open = Has("--panel");
#endif
            muted = Has("--silent") || dir != null && !Has("--audio");
            if (muted) AudioListener.volume = 0f;
            if (dir == null) { if (Has("--autoplay")) GameDirector.Autoplay = true; return; }
            GameDirector.Autoplay = true; if (Arg("--measure") == null) Time.captureFramerate = 60;
            var tool = new GameObject("CaptureTool").AddComponent<CaptureTool>(); DontDestroyOnLoad(tool.gameObject);
            tool.dir = dir; Directory.CreateDirectory(dir);
        }

        static readonly string[] Args = Environment.GetCommandLineArgs(); // read once: every call makes a new array
        static bool Has(string n) => Args.Contains(n);
        internal static string Arg(string n) { int i = Array.IndexOf(Args, n); return i >= 0 && i + 1 < Args.Length ? Args[i + 1] : null; }
        static float Number(string s) => float.Parse(s, CultureInfo.InvariantCulture);

        void Update()
        {
            if (audio == null) return;
            int channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
            using var buffer = new NativeArray<float>(AudioRenderer.GetSampleCountForCaptureFrame() * channels, Allocator.Temp);
            AudioRenderer.Render(buffer);
            var bytes = new byte[buffer.Length * 4]; Buffer.BlockCopy(buffer.ToArray(), 0, bytes, 0, bytes.Length); audio.Write(bytes, 0, bytes.Length);
        }

        void LateUpdate()
        {
            if (muted) AudioListener.volume = 0f; // game settings may change it, photos stay silent
            if (Has("--no-hud")) foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;
        }

        IEnumerator Start()
        {
            if (Arg("--scene") != null) { yield return UnityEngine.SceneManagement.SceneManager.LoadSceneAsync(Arg("--scene")); yield return null; }
            else while (GameDirector.Instance == null || GameDirector.Instance.Screen == GameScreen.Boot) yield return null;
            var game = GameDirector.Instance;
            if (game == null) { yield return Arg("--measure") != null ? Measure() : Photos(null); Debug.Log("CAPTURE DONE"); Application.Quit(); yield break; }
            if (Arg("--level") != null) game.StartLevel(Arg("--level"));
            yield return null;
            if (Arg("--from") != null) { game.FastForward(Number(Arg("--from"))); yield return null; }
            var route = new Route(LevelCatalog.Get(Arg("--level") ?? LevelCatalog.All[0].id));
            if (Arg("--cam") != null) StartCoroutine(FixedCamera(route, Array.ConvertAll(Arg("--cam").Split(','), Number)));

            if (Arg("--measure") != null) { yield return Measure(); Debug.Log("CAPTURE DONE"); Application.Quit(); yield break; }
            float t0 = Time.time;
            if (Arg("--fps") != null)
            {
                // Moment log (video seconds) for picking promo clips. Add other events here.
                GameEvents.Boosted += () => Debug.Log(string.Format(CultureInfo.InvariantCulture, "EV {0:0.00} boost", Time.time - t0));
                int step = Mathf.Max(1, 60 / int.Parse(Arg("--fps"))); float seconds = Number(Arg("--seconds") ?? "20");
                if (Has("--audio")) { audio = File.Create(Path.Combine(dir, "audio.f32")); Debug.Log($"CAPTURE audio rate={AudioSettings.outputSampleRate} mode={AudioSettings.speakerMode}"); AudioRenderer.Start(); }
                for (int f = 0; Time.time - t0 < seconds; f++) { if (f % step == 0) yield return Shot($"f{f / step:00000}"); else yield return null; }
                if (audio != null) { AudioRenderer.Stop(); audio.Dispose(); audio = null; }
            }
            else yield return Photos(game);
            Debug.Log("CAPTURE DONE"); Application.Quit();
        }

        IEnumerator Photos(GameDirector game)
        {
            float t0 = Time.time;
            foreach (var part in (Arg("--times") ?? "1,4,8").Split(','))
            {
                float at = Number(part); while (Time.time - t0 < at) yield return null;
                if (game != null) { var s = game.Motor.State; Debug.Log(string.Format(CultureInfo.InvariantCulture, "CAPTURE t={0} z={1:0} v={2:0.0} screen={3}", at, s.position.z, s.speed, game.Screen)); }
                yield return Shot($"t{at:000.0}");
            }
        }

        /// <summary>Measured, not estimated: real clock, no cap, first two seconds ignored. Only says something about the machine it ran on.</summary>
        IEnumerator Measure()
        {
            Application.targetFrameRate = -1; QualitySettings.vSyncCount = 0; float seconds = Number(Arg("--measure"));
            yield return new WaitForSecondsRealtime(2f);
            using var load = new RenderLoad(); int late = ScenePool.MadeLate;
            var stats = new FrameStats(200000); for (float end = Time.realtimeSinceStartup + seconds; Time.realtimeSinceStartup < end;) { yield return null; stats.Add(Time.unscaledDeltaTime * 1000f); load.Add(); }
            var r = stats.Read(); var g = GraphicsDirector.Instance;
            Debug.Log(string.Format(CultureInfo.InvariantCulture, "FPS quality={0} average={1:0.0} fps ({2:0.00} ms) slowest-1%={3:0.00} ms worst={4:0.00} ms frames={5} size={6}x{7} device={8}",
                g != null ? g.Active.ToString() : "?", 1000f / r.average, r.average, r.p99, r.worst, stats.Count, UnityEngine.Screen.width, UnityEngine.Screen.height, SystemInfo.graphicsDeviceName));
            Debug.Log($"LOAD {load.Line()} made-while-playing={ScenePool.MadeLate - late}");
        }

        IEnumerator FixedCamera(Route route, float[] c)
        {
            while (true)
            {
                yield return new WaitForEndOfFrame(); // wins over the follow camera from the next frame on
                GameDirector.Instance.enabled = false;
                var cam = GameDirector.Instance.cam; cam.fieldOfView = 62f;
                cam.transform.SetPositionAndRotation(new Vector3(route.CenterX(c[2]) + c[0], c[1], c[2]), Quaternion.Euler(c[4], c[3], 0f));
            }
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            if (Arg("--fps") == null) foreach (string clash in TextOverlap.Find()) Debug.Log($"CAPTURE OVERLAP {name}: {clash}");
            var tex = ScreenCapture.CaptureScreenshotAsTexture(); bool jpg = Has("--jpg");
            File.WriteAllBytes(Path.Combine(dir, name + (jpg ? ".jpg" : ".png")), jpg ? tex.EncodeToJPG(95) : tex.EncodeToPNG()); Destroy(tex);
        }
    }
}
