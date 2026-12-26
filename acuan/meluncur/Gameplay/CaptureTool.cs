using System;
using System.Collections;
using System.IO;
using System.Linq;
using Acuan.Core;
using Unity.Collections;
using UnityEngine;

namespace Acuan.Gameplay
{
    /// <summary>
    /// Perekam untuk pemeriksaan visual. Jalankan game dengan:
    ///   --capture DIR [--mission w1_m01] [--from Z] [--times 2,8,20] [--home] [--until-results] [--fps 30 --seconds 20]
    /// Game bermain sendiri dengan waktu tetap, menyimpan PNG, lalu keluar.
    /// Untuk video: --no-hud (tanpa tombol dan tulisan), --jpg, --audio (audio.f32: stereo float, selaras dengan bingkai).
    /// </summary>
    public sealed class CaptureTool : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            string dir = Arg("--capture");
            if (dir == null) { if (Has("--autoplay")) GameDirector.Autoplay = true; return; }
            GameDirector.Autoplay = true;
            Time.captureFramerate = 60;
            var tool = new GameObject("CaptureTool").AddComponent<CaptureTool>();
            DontDestroyOnLoad(tool.gameObject);
            tool.dir = dir; Directory.CreateDirectory(dir);
        }

        public static bool Active => Arg("--capture") != null;
        string dir;
        FileStream audio;

        /// <summary>Dengan AudioRenderer, suara dihitung per bingkai permainan, bukan mengikuti jam dinding.</summary>
        void Update()
        {
            if (audio == null) return;
            int channels = AudioSettings.speakerMode == AudioSpeakerMode.Mono ? 1 : 2;
            using var buffer = new NativeArray<float>(AudioRenderer.GetSampleCountForCaptureFrame() * channels, Allocator.Temp);
            AudioRenderer.Render(buffer);
            var bytes = new byte[buffer.Length * 4];
            Buffer.BlockCopy(buffer.ToArray(), 0, bytes, 0, bytes.Length);
            audio.Write(bytes, 0, bytes.Length);
        }

        void LateUpdate()
        {
            if (!Has("--no-hud")) return;
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) canvas.enabled = false;
        }

        static string[] Args => Environment.GetCommandLineArgs();
        static bool Has(string n) => Args.Contains(n);
        static string Arg(string n) { int i = Array.IndexOf(Args, n); return i >= 0 && i + 1 < Args.Length ? Args[i + 1] : null; }

        IEnumerator Start()
        {
            while (GameDirector.Instance == null || GameDirector.Instance.Screen == GameScreen.Boot) yield return null;
            var game = GameDirector.Instance;
            if (Has("--home")) game.GoHome();
            else if (Arg("--mission") != null) game.StartMission(Arg("--mission"));
            yield return null;
            if (Arg("--from") != null) { game.FastForward(float.Parse(Arg("--from"))); yield return null; }

            float t0 = Time.time;
            if (Arg("--fps") != null)
            {
                // Catatan momen (detik video) untuk memilih potongan: combo, ikan, lompatan, pendaratan.
                void Note(string what) => Debug.Log(string.Format(System.Globalization.CultureInfo.InvariantCulture, "EV {0:0.00} {1}", Time.time - t0, what));
                GameEvents.ComboChanged += c => Note("combo " + c);
                GameEvents.FishCollected += (_, streak) => Note("fish " + streak);
                GameEvents.Launched += (_, speed) => Note("launch " + Mathf.RoundToInt(speed));
                GameEvents.Landed += e => Note("land " + e.kind);
                int step = Mathf.Max(1, 60 / int.Parse(Arg("--fps")));
                float seconds = float.Parse(Arg("--seconds") ?? "20");
                if (Has("--audio"))
                {
                    audio = File.Create(Path.Combine(dir, "audio.f32"));
                    Debug.Log($"CAPTURE audio rate={AudioSettings.outputSampleRate} mode={AudioSettings.speakerMode}");
                    AudioRenderer.Start();
                }
                for (int f = 0; Time.time - t0 < seconds; f++) { if (f % step == 0) yield return Shot($"f{f / step:00000}"); else yield return null; }
                if (audio != null) { AudioRenderer.Stop(); audio.Dispose(); audio = null; }
            }
            else
            {
                foreach (var part in (Arg("--times") ?? "1,6,14,24,36,50").Split(','))
                {
                    float at = float.Parse(part, System.Globalization.CultureInfo.InvariantCulture);
                    while (Time.time - t0 < at) yield return null;
                    var s = game.Player != null ? game.Player.State : default;
                    Debug.Log($"CAPTURE t={at} z={s.position.z:0} alt={s.altitude:0.0} v={s.speed:0.0} mode={s.mode}");
                    yield return Shot($"t{at:000.0}");
                }
                if (Has("--until-results"))
                {
                    float limit = Time.time + 300f;
                    while (game.Screen != GameScreen.Results && Time.time < limit) yield return null;
                    for (float w = 0; w < 1.6f; w += Time.deltaTime) yield return null;
                    Debug.Log($"CAPTURE results pemain={game.Player.State.position} kamera={Camera.main.transform.position} arah={Camera.main.transform.forward} panjang={game.Route.Length}");
                    yield return Shot("results");
                }
            }
            Debug.Log("CAPTURE DONE");
            Application.Quit();
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            var tex = ScreenCapture.CaptureScreenshotAsTexture();
            bool jpg = Has("--jpg");
            File.WriteAllBytes(Path.Combine(dir, name + (jpg ? ".jpg" : ".png")), jpg ? tex.EncodeToJPG(95) : tex.EncodeToPNG());
            Destroy(tex);
        }
    }
}
