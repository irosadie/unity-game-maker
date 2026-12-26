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
    /// Perekam dari game asli: bermain sendiri dengan waktu tetap, menyimpan gambar, lalu keluar.
    ///   --capture DIR [--level ID] [--from Z] [--times 1,3,6]        foto pada detik tertentu
    ///   --fps 60 --seconds 20 [--jpg] [--audio]                      bingkai video (audio.f32 = stereo float)
    /// Tanpa suara di pengeras kecuali --audio diminta; --senyap mematikan suara saat bermain biasa.
    /// Setiap foto juga memeriksa tulisan yang saling menimpa dan mencatatnya sebagai "CAPTURE TUMPANG".
    ///   --no-hud                                                     tanpa tombol dan tulisan
    ///   --cam samping,tinggi,z,arah,tunduk                           kamera diam, samping dihitung dari tengah jalur
    /// </summary>
    public sealed class CaptureTool : MonoBehaviour
    {
        static bool muted;
        string dir; FileStream audio;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Install()
        {
            string dir = Arg("--capture");
            muted = Has("--senyap") || dir != null && !Has("--audio");
            if (muted) AudioListener.volume = 0f;
            if (dir == null) { if (Has("--autoplay")) GameDirector.Autoplay = true; return; }
            GameDirector.Autoplay = true; Time.captureFramerate = 60;
            var tool = new GameObject("CaptureTool").AddComponent<CaptureTool>(); DontDestroyOnLoad(tool.gameObject);
            tool.dir = dir; Directory.CreateDirectory(dir);
        }

        static string[] Args => Environment.GetCommandLineArgs();
        static bool Has(string n) => Args.Contains(n);
        static string Arg(string n) { int i = Array.IndexOf(Args, n); return i >= 0 && i + 1 < Args.Length ? Args[i + 1] : null; }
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
            if (muted) AudioListener.volume = 0f; // pengaturan game boleh mengubahnya, foto tetap senyap
            if (Has("--no-hud")) foreach (var c in FindObjectsByType<Canvas>(FindObjectsSortMode.None)) c.enabled = false;
        }

        IEnumerator Start()
        {
            while (GameDirector.Instance == null || GameDirector.Instance.Screen == GameScreen.Boot) yield return null;
            var game = GameDirector.Instance;
            if (Arg("--level") != null) game.StartLevel(Arg("--level"));
            yield return null;
            if (Arg("--from") != null) { game.FastForward(Number(Arg("--from"))); yield return null; }
            var route = new Route(LevelCatalog.Get(Arg("--level") ?? LevelCatalog.All[0].id));
            if (Arg("--cam") != null) StartCoroutine(FixedCamera(route, Array.ConvertAll(Arg("--cam").Split(','), Number)));

            float t0 = Time.time;
            if (Arg("--fps") != null)
            {
                // Catatan momen (detik video) untuk memilih potongan promo. Tambahkan kejadian lain di sini.
                GameEvents.Boosted += () => Debug.Log(string.Format(CultureInfo.InvariantCulture, "EV {0:0.00} boost", Time.time - t0));
                int step = Mathf.Max(1, 60 / int.Parse(Arg("--fps"))); float seconds = Number(Arg("--seconds") ?? "20");
                if (Has("--audio")) { audio = File.Create(Path.Combine(dir, "audio.f32")); Debug.Log($"CAPTURE audio rate={AudioSettings.outputSampleRate} mode={AudioSettings.speakerMode}"); AudioRenderer.Start(); }
                for (int f = 0; Time.time - t0 < seconds; f++) { if (f % step == 0) yield return Shot($"f{f / step:00000}"); else yield return null; }
                if (audio != null) { AudioRenderer.Stop(); audio.Dispose(); audio = null; }
            }
            else foreach (var part in (Arg("--times") ?? "1,4,8").Split(','))
            {
                float at = Number(part); while (Time.time - t0 < at) yield return null;
                var s = game.Motor.State; Debug.Log(string.Format(CultureInfo.InvariantCulture, "CAPTURE t={0} z={1:0} v={2:0.0} layar={3}", at, s.position.z, s.speed, game.Screen));
                yield return Shot($"t{at:000.0}");
            }
            Debug.Log("CAPTURE DONE"); Application.Quit();
        }

        IEnumerator FixedCamera(Route route, float[] c)
        {
            while (true)
            {
                yield return new WaitForEndOfFrame(); // menang atas kamera pengikut mulai bingkai berikutnya
                GameDirector.Instance.enabled = false;
                var cam = GameDirector.Instance.cam; cam.fieldOfView = 62f;
                cam.transform.SetPositionAndRotation(new Vector3(route.CenterX(c[2]) + c[0], c[1], c[2]), Quaternion.Euler(c[4], c[3], 0f));
            }
        }

        IEnumerator Shot(string name)
        {
            yield return new WaitForEndOfFrame();
            if (Arg("--fps") == null) foreach (string clash in TextOverlap.Find()) Debug.Log($"CAPTURE TUMPANG {name}: {clash}");
            var tex = ScreenCapture.CaptureScreenshotAsTexture(); bool jpg = Has("--jpg");
            File.WriteAllBytes(Path.Combine(dir, name + (jpg ? ".jpg" : ".png")), jpg ? tex.EncodeToJPG(95) : tex.EncodeToPNG()); Destroy(tex);
        }
    }
}
