#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System.Collections;
using Example.Core;
using Example.Meta;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.UI;
using Phase = UnityEngine.InputSystem.TouchPhase;

namespace Example.UI
{
    /// <summary>Tests the flow with a fake finger through the Input System, along the same path as touch on a phone.</summary>
    sealed class UiTouchTest : MonoBehaviour
    {
        UiRoot ui; Touchscreen finger; int failed;

        public void Begin(UiRoot root) { ui = root; StartCoroutine(Run()); }

        IEnumerator Tap(string button)
        {
            UiButton target = null;
            foreach (var b in ui.Current.Root.GetComponentsInChildren<UiButton>()) if (b.name == button) target = b;
            if (target == null) { failed++; Debug.Log("CAPTURE TAP failed, no such button: " + button); yield break; }
            Vector2 at = RectTransformUtility.WorldToScreenPoint(null, target.transform.position);
            yield return Drag(at, at);
            // A real delay, because buttons reject double taps based on real time.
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

        void Check(string what, bool ok) { if (!ok) failed++; Debug.Log($"CAPTURE TEST {(ok ? "passed" : "FAILED")}: {what}"); }
        static IEnumerator Wait(int frames) { for (int i = 0; i < frames; i++) yield return null; }
        float ScrollY => ui.Current.Root.GetComponentInChildren<ScrollRect>().content.anchoredPosition.y;

        void Finish(string mission, int fish)
        {
            var r = new MissionResult { missionId = mission, duration = 80f, fishCollected = fish, maxCombo = 4 };
            ui.ShowResults(r, ui.Meta.CompleteMission(r));
        }

        /// <summary>Difference in draw calls and allocations per frame with and without the HUD.</summary>
        IEnumerator Measure()
        {
            using var draws = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Render, "Draw Calls Count");
            using var gc = Unity.Profiling.ProfilerRecorder.StartNew(Unity.Profiling.ProfilerCategory.Memory, "GC Allocated In Frame");
            for (int pass = 0; pass < 2; pass++)
            {
                ui.enabled = pass == 0; ui.GetComponent<Canvas>().enabled = pass == 0;
                yield return Wait(5);
                long d = 0, g = 0; for (int i = 0; i < 60; i++) { yield return null; d += draws.LastValue; g += gc.LastValue; }
                Debug.Log($"CAPTURE MEASURE {(pass == 0 ? "withHud" : "withoutHud")} HUD: draw calls {d / 60f:0.0}, allocations {g / 60f:0} B/frame (recorder valid: {gc.Valid})");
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
            Check("home open", ui.Current is HomeScreen);
            yield return Tap("map"); Check("map open", ui.Current is MapScreen);
            float before = ScrollY;
            yield return Drag(new Vector2(Screen.width * 0.06f, Screen.height * 0.3f), new Vector2(Screen.width * 0.06f, Screen.height * 0.6f)); yield return Wait(10);
            Check("map scrolls", Mathf.Abs(ScrollY - before) > 50f);
            ui.Open(Page.Map); yield return Wait(30);
            var next = meta.Suggested(); yield return Tap(next.id); Check("mission card open", ui.Current is MissionSheet);
            yield return Tap("close"); Check("card closed", ui.Current is MapScreen);
            yield return Tap("back"); Check("back to home", ui.Current is HomeScreen);

            yield return Tap("tools"); int fish = meta.Fish, level = meta.Level(Upgrade.Magnet); yield return Tap(L.Num(meta.NextCost(Upgrade.Magnet)));
            Check("buy gear", meta.Level(Upgrade.Magnet) == level + 1 && meta.Fish < fish);
            yield return Tap("back"); yield return Tap("hanger"); Check("wardrobe open", ui.Current is WardrobeScreen);
            yield return Tap("tab1"); yield return Tap("fish"); yield return Tap(Str.Wear); Check("fish board equipped", meta.Loadout.board == "fish");
            yield return Tap("tab2"); yield return Tap("strawberry"); yield return Tap(Str.Buy(150)); Check("strawberry canopy bought", meta.Loadout.canopy == "strawberry");
            yield return Tap("sunset"); yield return Tap("back"); Check("items only tried on are not saved", meta.Loadout.canopy == "strawberry" && ui.Current is HomeScreen);
            yield return Tap("gear"); yield return Tap("en"); Check("English language", !L.Indonesian && ui.Current is SettingsScreen);
            yield return Tap("id"); yield return Tap("back"); Check("back from settings", L.Indonesian && ui.Current is HomeScreen);
            yield return Tap("letter"); Check("daily letter", ui.Current is DailySheet); yield return Tap("close");

            yield return Tap("glide"); Check("HUD visible", ui.Current is HudScreen);
            yield return Tap("pause"); Check("pause stops time", ui.Current is PauseScreen && Time.timeScale == 0f);
            yield return Tap(Str.Settings); Check("settings on top of pause", ui.Current is SettingsScreen);
            yield return Tap("back"); Check("back to pause", ui.Current is PauseScreen);
            yield return Tap(Str.Resume); Check("resume", ui.Current is HudScreen && Time.timeScale == 1f);

            yield return Measure();
            meta.Set(s => s.consent = Consent.Unasked);
            Finish(next.id, 40); yield return Wait(10);
            fish = meta.Fish; int total = meta.Data.doubleAmount;
            yield return Tap(Str.DoubleIt(total)); Check("ad simulation sheet", ui.Current is SimSheet); yield return Tap(Str.SimOk);
            Check("double reward paid once", meta.Fish == fish + total && ui.Current is ResultsScreen);
            yield return Tap(Str.Dock); Check("consent appears when leaving the result", ui.Current is ConsentSheet);
            yield return Tap(Str.ConsentNo); Check("then the pier", ui.Current is HomeScreen && !meta.NeedsConsent);

            int objects = 0; bool steady = true;
            for (int i = 0; i < 12 && steady; i++)
            {
                flow.StartMission("w1_m01"); yield return Wait(6); flow.SetPaused(true); yield return Wait(4); flow.RestartMission(); yield return Wait(6);
                Finish("w1_m01", 10); yield return Wait(4); flow.GoHome(); yield return Wait(60);
                int n = ui.GetComponentsInChildren<Transform>(true).Length;
                if (i == 1) objects = n; else if (i > 1 && n != objects) { steady = false; Debug.Log($"CAPTURE objects {objects} became {n}"); }
            }
            Check("12 rounds with no leftover objects", steady);
            Debug.Log("CAPTURE TEST DONE, failed: " + failed);
            Application.Quit();
        }
    }
}
#endif
