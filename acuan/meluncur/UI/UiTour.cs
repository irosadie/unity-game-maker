#if UNITY_EDITOR || DEVELOPMENT_BUILD
using System;
using System.Collections;
using System.IO;
using Acuan.Core;
using Acuan.Meta;
using UnityEngine;
using UnityEngine.UI;

namespace Acuan.UI
{
    /// <summary>
    /// Alat potret layar, hanya di build pengembangan:
    ///   --ui NAMA            buka satu layar (dipakai bersama --capture dan --home)
    ///   --ui-tour DIR        potret semua layar dalam dua bahasa, periksa teks terpotong dan area sentuh, lalu keluar
    ///   --ui-test            menekan tombol dengan jari buatan dan memeriksa alurnya
    ///   --ui-only a,b        batasi tour     --ui-save new|mid|rich     --ui-lang id|en
    /// </summary>
    sealed class UiTour : MonoBehaviour
    {
        UiRoot ui;
        static readonly string[] All =
        {
            "home", "map", "map2", "map3", "card", "locked", "wardrobe", "wardrobe_board", "wardrobe_canopy", "wardrobe_hat", "wardrobe_packs", "upgrades", "daily", "album",
            "settings", "settings2", "erase", "consent", "simad", "hud", "hud_combo", "hud_kitten", "hud_guide", "hint_steer", "hint_hold", "hint_release", "hint_dive", "hint_swoop", "pause", "results", "results_first", "results_max"
        };

        public void Begin(UiRoot root)
        {
            ui = root;
            if (MetaBootstrap.Arg("--ui-tour") != null) { Time.captureFramerate = 60; StartCoroutine(Tour(MetaBootstrap.Arg("--ui-tour"))); }
            else if (MetaBootstrap.Arg("--ui") != null) StartCoroutine(Single(MetaBootstrap.Arg("--ui")));
            else if (Array.IndexOf(Environment.GetCommandLineArgs(), "--ui-test") >= 0) gameObject.AddComponent<UiTouchTest>().Begin(ui);
            else enabled = false;
        }

        IEnumerator Single(string name)
        {
            for (int i = 0; i < 6; i++) yield return null;
            Show(name);
        }

        IEnumerator Tour(string dir)
        {
            Directory.CreateDirectory(dir);
            string only = MetaBootstrap.Arg("--ui-only");
            for (int i = 0; i < 5; i++) yield return null;
            int problems = 0;
            foreach (string lang in (MetaBootstrap.Arg("--ui-lang") ?? "id,en").Split(','))
            {
                ui.Meta.SetLanguage(lang);
                foreach (string name in only != null ? only.Split(',') : All)
                {
                    bool mission = name.StartsWith("hud") || name.StartsWith("hint") || name == "pause" || name.StartsWith("results");
                    if (mission) ui.Flow.StartMission("w1_m01"); else ui.Flow.GoHome();
                    yield return null; yield return null;
                    Show(name);
                    for (int i = 0; i < (name.StartsWith("results") ? 110 : name == "hint_steer" ? 75 : name.StartsWith("hint") ? 40 : 45); i++) yield return null;
                    problems += Audit(lang + "/" + name);
                    yield return new WaitForEndOfFrame();
                    var tex = ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(dir, name + "_" + lang + ".png"), tex.EncodeToPNG());
                    Destroy(tex);
                }
            }
            Debug.Log("CAPTURE UI selesai, masalah: " + problems);
            Application.Quit();
        }

        void Show(string name)
        {
            var d = ui.Meta.Data; var m1 = MissionCatalog.All[0];
            switch (name)
            {
                case "map": ui.Open(Page.Map); break;
                case "map2": ui.Open(Page.Map); ui.PageAs<MapScreen>().FocusWorld(2); break;
                case "map3": ui.Open(Page.Map); ui.PageAs<MapScreen>().FocusWorld(3); break;
                case "card": ui.Open(Page.Map); var s = ui.Meta.Suggested(); ui.OpenSheet(() => new MissionSheet(s.world, s.index, s, ui.Meta.LockOf(s))); break;
                case "locked": ui.Open(Page.Map); var z = ui.Meta.Def("w3_m01"); ui.OpenSheet(() => new MissionSheet(3, 1, z, ui.Meta.LockOf(3, 1))); break;
                case "wardrobe": Wardrobe(0); break;
                case "wardrobe_board": Wardrobe(1); break;
                case "wardrobe_canopy": Wardrobe(2); break;
                case "wardrobe_hat": Wardrobe(3); break;
                case "wardrobe_packs": Wardrobe(5); break;
                case "upgrades": ui.Open(Page.Tools); break;
                case "album": ui.Open(Page.Album); break;
                case "daily": ui.OpenSheet(() => new DailySheet()); break;
                case "settings": ui.Open(Page.Settings); break;
                case "settings2": ui.Open(Page.Settings); ui.Current.Root.GetComponentInChildren<ScrollRect>().verticalNormalizedPosition = 0f; break;
                case "erase": ui.Open(Page.Settings); ui.OpenSheet(() => new ConfirmSheet(Str.EraseAsk, Str.EraseInfo, Str.EraseYes, () => { })); break;
                case "consent": ui.OpenSheet(() => new ConsentSheet(null)); break;
                case "simad": ui.OpenSheet(() => new SimSheet(Str.SimAd, _ => { })); break;
                case "hud_combo": ui.PageAs<HudScreen>()?.Demo("combo"); break;
                case "hud_kitten": ui.PageAs<HudScreen>()?.Demo("kitten"); break;
                case "hud_guide": ui.PageAs<HudScreen>()?.Demo("guide"); break;
                // Langsung ke UI, bukan lewat Gameplay, supaya waktu permainan (dan perekam) tidak berhenti.
                case "pause": ui.ShowPause(true); break;
                case "results": Results(m1.id, 46, 6, true, false); break;
                case "results_first": d.missions.RemoveAll(m => m.id == m1.id); Results(m1.id, 38, 1, false, false); break;
                case "results_max": Results(m1.id, 1888, 20, true, true); break;
                default: if (name.StartsWith("hint_")) ui.PageAs<HudScreen>()?.Demo(name.Substring(5)); break;
            }
        }

        void Wardrobe(int tab) { ui.Open(Page.Wardrobe); ui.PageAs<WardrobeScreen>().Tab = tab; ui.Open(Page.Wardrobe); }

        void Results(string id, int fish, int combo, bool optional, bool secret)
        {
            var r = new MissionResult { missionId = id, duration = 84f, fishCollected = fish, fishTotal = 70, maxCombo = combo, smoothLandings = 3, optionalDone = optional, secretFound = secret, airTime = 30f };
            ui.ShowResults(r, ui.Meta.CompleteMission(r));
        }

        /// <summary>Mencari teks yang keluar dari kotaknya, huruf terlalu kecil, dan area sentuh di bawah 48 dp.</summary>
        int Audit(string where)
        {
            int bad = 0;
            foreach (var t in ui.GetComponentsInChildren<Text>())
            {
                if (t.text.Length == 0) continue;
                var size = t.rectTransform.rect.size;
                bool wide = t.horizontalOverflow == HorizontalWrapMode.Overflow && t.preferredWidth > size.x + 3f, tall = t.preferredHeight > size.y + 12f;
                bool split = t.horizontalOverflow == HorizontalWrapMode.Wrap && Kit.LongestWord(t) > size.x + 0.5f;
                if (wide || tall || split || t.fontSize < 30) { bad++; Debug.Log($"CAPTURE TEKS {where}: \"{t.text}\" ukuran={t.fontSize} perlu={t.preferredWidth:0}x{t.preferredHeight:0} kotak={size.x:0}x{size.y:0}"); }
            }
            float dp = 360f / Mathf.Min(Screen.width, Screen.height) * ui.GetComponent<Canvas>().scaleFactor;
            if (Screen.width > 700) dp = ui.GetComponent<Canvas>().scaleFactor / 2f; // tablet 320 dpi
            foreach (var b in ui.GetComponentsInChildren<UiButton>())
            {
                var g = b.Hit != null ? (Graphic)b.Hit : b.GetComponent<Graphic>();
                var pad = g.raycastPadding; var size = g.rectTransform.rect.size - new Vector2(pad.x + pad.z, pad.y + pad.w);
                if (size.x * dp < 47.5f || size.y * dp < 47.5f) { bad++; Debug.Log($"CAPTURE SENTUH {where}: {b.name} {size.x * dp:0}x{size.y * dp:0} dp"); }
            }
            return bad;
        }
    }
}
#endif
