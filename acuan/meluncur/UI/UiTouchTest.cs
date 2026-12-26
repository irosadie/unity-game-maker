#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Acuan.Core;
using Acuan.Meta;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Phase = UnityEngine.InputSystem.TouchPhase;

namespace Acuan.UI
{
    /// <summary>Uji alur dengan jari buatan lewat Input System, melewati jalur yang sama dengan sentuhan di ponsel.</summary>
    sealed class UiTouchTest : MonoBehaviour
    {
        UiRoot ui; Touchscreen finger; int failed;

        public void Begin(UiRoot root) { ui = root; StartCoroutine(Run()); }

        IEnumerator Tap(string button)
        {
            UiButton target = null;
            foreach (var b in ui.Current.Root.GetComponentsInChildren<UiButton>()) if (b.name == button) target = b;
            if (target == null) { failed++; Debug.Log("CAPTURE KETUK gagal, tidak ada tombol: " + button); yield break; }
            Vector2 at = RectTransformUtility.WorldToScreenPoint(null, target.transform.position);
            yield return Drag(at, at);
            // Jeda nyata, karena tombol menolak ketukan ganda berdasarkan waktu nyata.
            yield return new WaitForSecondsRealtime(0.3f);
            yield return Wait(20);
        }

        IEnumerator Drag(Vector2 from, Vector2 to)
        {
            void Send(Vector2 p, Phase phase) => InputSystem.QueueStateEvent(finger, new TouchState { touchId = 1, phase = phase, position = p });
            Send(from, Phase.Began); yield return Wait(2);
            for (int i = 1; i <= 8 && from != to; i++) { Send(Vector2.Lerp(from, to, i / 8f), Phase.Moved); yield return null; }
            Send(to, Phase.Ended); yield return Wait(2);
        }

        void Check(string what, bool ok) { if (!ok) failed++; Debug.Log($"CAPTURE UJI {(ok ? "lulus" : "GAGAL")}: {what}"); }
        static IEnumerator Wait(int frames) { for (int i = 0; i < frames; i++) yield return null; }
        float ScrollY => ui.Current.Root.GetComponentInChildren<ScrollRect>().content.anchoredPosition.y;

        void Finish(string mission, int fish)
        {
            var r = new MissionResult { missionId = mission, duration = 80f, fishCollected = fish, maxCombo = 4 };
            ui.ShowResults(r, ui.Meta.CompleteMission(r));
        }

        /// <summary>Selisih draw call dan alokasi per frame dengan dan tanpa HUD.</summary>
        IEnumerator Measure()
        {
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count");
            using var gc = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame");
            for (int pass = 0; pass < 2; pass++)
            {
                ui.enabled = pass == 0; ui.GetComponent<Canvas>().enabled = pass == 0;
                yield return Wait(5);
                long d = 0, g = 0; for (int i = 0; i < 60; i++) { yield return null; d += draws.LastValue; g += gc.LastValue; }
                Debug.Log($"CAPTURE UKUR {(pass == 0 ? "dengan" : "tanpa")} HUD: draw call {d / 60f:0.0}, alokasi {g / 60f:0} B/frame (perekam sah: {gc.Valid})");
            }
            ui.enabled = true; ui.GetComponent<Canvas>().enabled = true;
        }

        IEnumerator Run()
        {
            Time.captureFramerate = 60;
            finger = InputSystem.AddDevice<Touchscreen>();
            yield return Wait(30);
            var flow = ui.Flow; var meta = ui.Meta;
            flow.GoHome(); yield return Wait(40);
            Check("beranda terbuka", ui.Current is HomeScreen);
            yield return Tap("map"); Check("peta terbuka", ui.Current is MapScreen);
            float before = ScrollY;
            yield return Drag(new Vector2(Screen.width * 0.06f, Screen.height * 0.3f), new Vector2(Screen.width * 0.06f, Screen.height * 0.6f)); yield return Wait(10);
            Check("peta bisa digulir", Mathf.Abs(ScrollY - before) > 50f);
            ui.Open(Page.Map); yield return Wait(30);
            var next = meta.Suggested(); yield return Tap(next.id); Check("kartu misi terbuka", ui.Current is MissionSheet);
            yield return Tap("close"); Check("kartu tertutup", ui.Current is MapScreen);
            yield return Tap("back"); Check("kembali ke beranda", ui.Current is HomeScreen);

            yield return Tap("tools"); int fish = meta.Fish, level = meta.Level(Upgrade.Magnet); yield return Tap(L.Num(meta.NextCost(Upgrade.Magnet)));
            Check("beli alat", meta.Level(Upgrade.Magnet) == level + 1 && meta.Fish < fish);
            yield return Tap("back"); yield return Tap("hanger"); Check("lemari terbuka", ui.Current is WardrobeScreen);
            yield return Tap("tab1"); yield return Tap("ikan"); yield return Tap(Str.Wear); Check("papan ikan dipakai", meta.Loadout.board == "ikan");
            yield return Tap("tab2"); yield return Tap("stroberi"); yield return Tap(Str.Buy(150)); Check("kanopi stroberi dibeli", meta.Loadout.canopy == "stroberi");
            yield return Tap("senja"); yield return Tap("back"); Check("yang hanya dicoba tidak tersimpan", meta.Loadout.canopy == "stroberi" && ui.Current is HomeScreen);
            yield return Tap("gear"); yield return Tap("en"); Check("bahasa Inggris", !L.Indonesian && ui.Current is SettingsScreen);
            yield return Tap("id"); yield return Tap("back"); Check("kembali dari pengaturan", L.Indonesian && ui.Current is HomeScreen);
            yield return Tap("letter"); Check("surat harian", ui.Current is DailySheet); yield return Tap("close");

            yield return Tap("meluncur"); Check("HUD tampil", ui.Current is HudScreen);
            yield return Tap("pause"); Check("jeda menghentikan waktu", ui.Current is PauseScreen && Time.timeScale == 0f);
            yield return Tap(Str.Settings); Check("pengaturan di atas jeda", ui.Current is SettingsScreen);
            yield return Tap("back"); Check("kembali ke jeda", ui.Current is PauseScreen);
            yield return Tap(Str.Resume); Check("lanjut", ui.Current is HudScreen && Time.timeScale == 1f);

            yield return Measure();
            meta.Set(s => s.consent = Consent.Unasked);
            Finish(next.id, 40); yield return Wait(10);
            fish = meta.Fish; int total = meta.Data.doubleAmount;
            yield return Tap(Str.DoubleIt(total)); Check("lembar simulasi iklan", ui.Current is SimSheet); yield return Tap(Str.SimOk);
            Check("hadiah ganda dibayar sekali", meta.Fish == fish + total && ui.Current is ResultsScreen);
            yield return Tap(Str.Dock); Check("persetujuan muncul saat meninggalkan hasil", ui.Current is ConsentSheet);
            yield return Tap(Str.ConsentNo); Check("lalu dermaga", ui.Current is HomeScreen && !meta.NeedsConsent);

            int objects = 0; bool steady = true;
            for (int i = 0; i < 12 && steady; i++)
            {
                flow.StartMission("w1_m01"); yield return Wait(6); flow.SetPaused(true); yield return Wait(4); flow.RestartMission(); yield return Wait(6);
                Finish("w1_m01", 10); yield return Wait(4); flow.GoHome(); yield return Wait(60);
                int n = ui.GetComponentsInChildren<Transform>(true).Length;
                if (i == 1) objects = n; else if (i > 1 && n != objects) { steady = false; Debug.Log($"CAPTURE objek {objects} menjadi {n}"); }
            }
            Check("12 putaran tanpa objek tertinggal", steady);
            Debug.Log("CAPTURE UJI SELESAI, gagal: " + failed);
            Application.Quit();
        }
    }
}
#endif
