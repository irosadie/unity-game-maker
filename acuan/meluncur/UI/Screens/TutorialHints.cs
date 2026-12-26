using Acuan.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Acuan.UI
{
    /// <summary>
    /// Petunjuk 60 detik pertama: jempol beranimasi dengan beberapa kata. Hanya muncul bila gerakannya
    /// belum dilakukan dalam 2 detik, dan tidak muncul lagi setelah semua langkah selesai.
    /// </summary>
    sealed class TutorialHints
    {
        enum Step { Steer, Hold, Release, Dive, Swoop, Done }
        const float Wait = 2f;

        readonly UiRoot ui; readonly IGlideReadout readout; readonly bool active, tap;
        readonly RectTransform root, thumb, ring, ring2; readonly CanvasGroup group; readonly Image ringImage, ringImage2; readonly Text caption;
        readonly Vector2 home;
        Step step; float waited, did, time, total; bool visible, wasShown, stopped, demo, released = true;

        public TutorialHints(UiRoot ui, Transform parent, MissionDefinition mission, IGlideReadout readout, float w, float h)
        {
            this.ui = ui; this.readout = readout; tap = ui.Meta.TapToHold;
            active = mission.id == "w1_m01" && !ui.Meta.Data.tutorialDone;
            root = Kit.Node(parent, "petunjuk", w * 0.5f - 380, h - 500f, 760, 440); root.gameObject.AddComponent<Canvas>();
            group = root.gameObject.AddComponent<CanvasGroup>(); group.alpha = 0f; group.blocksRaycasts = false;
            ringImage = Kit.Icon(root, "ring", Theme.Paper, 380, 130, 200); ring = ringImage.rectTransform;
            ringImage2 = Kit.Icon(root, "ring", Theme.Paper, 380, 130, 200); ring2 = ringImage2.rectTransform;
            thumb = Kit.Icon(root, "thumb", Color.white, 380, 200, 240).rectTransform; home = thumb.anchoredPosition;
            var pill = Kit.Card(root, "teks", 40, 340, 680, 100, 50, Theme.Ink, 0.2f);
            caption = Kit.Line(pill, "", 50, Theme.Paper, 24, 0, 632, 98, TextAnchor.MiddleCenter, true);
        }

        public void Stop() { stopped = true; group.alpha = 0f; }
        public void Close() { }

        public void Demo(string what)
        {
            demo = true;
            step = what == "steer" ? Step.Steer : what == "hold" ? Step.Hold : what == "release" ? Step.Release : what == "dive" ? Step.Dive : Step.Swoop;
            Show();
        }

        void Show()
        {
            visible = true; wasShown = true; time = 0f;
            caption.fontSize = 50;
            caption.text = step switch
            {
                Step.Steer => Str.HintSteer, Step.Hold => tap ? Str.HintTapHold : Str.HintHold, Step.Release => tap ? Str.HintTapRelease : Str.HintRelease,
                Step.Dive => tap ? Str.HintTapDive : Str.HintDive, _ => tap ? Str.HintTapSwoop : Str.HintSwoop
            };
            Kit.Fit(caption);
        }

        void Advance(Step next)
        {
            ui.Meta.Track("tutorial_step", ("step", step.ToString()), ("seconds", total), ("hint", wasShown));
            step = next; waited = did = 0f; visible = wasShown = false;
            if (step == Step.Done) ui.Meta.FinishTutorial();
        }

        public void Tick(float dt)
        {
            if (stopped) return;
            time += dt; total += dt;
            if (active && !demo && step != Step.Done) Watch(dt);
            group.alpha = Mathf.MoveTowards(group.alpha, visible ? 1f : 0f, dt * 5f);
            if (group.alpha > 0f) Animate();
        }

        void Watch(float dt)
        {
            var s = readout.State;
            bool ready = false, doing = false;
            switch (step)
            {
                case Step.Steer: ready = true; doing = Mathf.Abs(s.steer) > 0.25f; if (total > 7f) { Advance(Step.Hold); return; } break;
                case Step.Hold: ready = !s.Airborne; doing = s.diving && !s.Airborne; break;
                // Petunjuk lepas hanya masuk akal selama jari masih menahan.
                case Step.Release: ready = s.diving; if (!s.diving) { Advance(Step.Dive); return; } break;
                case Step.Dive: ready = s.mode == GlideMode.Glide && s.altitude > 14f; doing = s.Airborne && s.diving; break;
                case Step.Swoop: ready = s.diving; if (!s.diving) { Advance(Step.Done); return; } break;
            }
            // Sudah terbang sebelum langkah di air sempat dilakukan: lanjut ke langkah udara.
            if ((step == Step.Hold || step == Step.Release) && s.mode == GlideMode.Glide) { Advance(Step.Dive); return; }
            if (doing) { did += dt; if (did > 0.3f) { Advance(step + 1); return; } }
            if (!ready) { visible = false; return; }
            waited += dt;
            if (!visible && waited > Wait) Show();
        }

        /// <summary>Geser: jempol berayun. Tahan: menekan dengan cincin menyebar. Lepas: terangkat ke atas.</summary>
        void Animate()
        {
            Vector2 p = home; float scale = 1f, r = 0f, a = 0f, r2 = 0f, a2 = 0f;
            switch (step)
            {
                case Step.Steer: p.x += Mathf.Sin(time * 3.2f) * 190f; thumb.localRotation = Quaternion.Euler(0, 0, -Mathf.Cos(time * 3.2f) * 9f); a = 0.8f; r = 0.55f; break;
                case Step.Hold: case Step.Dive:
                {
                    float c = Mathf.Repeat(time, 1.8f); float press = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.25f, c));
                    scale = Mathf.Lerp(1.12f, 0.94f, press); p.y += Mathf.Lerp(34f, 0f, press);
                    float k = Mathf.InverseLerp(0.25f, 1.1f, c), k2 = Mathf.InverseLerp(0.6f, 1.6f, c);
                    r = Mathf.Lerp(0.5f, 1.5f, k); a = c < 0.25f ? 0f : 1f - k; r2 = Mathf.Lerp(0.5f, 1.5f, k2); a2 = c < 0.6f ? 0f : 1f - k2; break;
                }
                default:
                {
                    float c = Mathf.Repeat(time, 1.6f), lift = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 0.8f, c)) * (1f - Mathf.InverseLerp(1.4f, 1.6f, c));
                    scale = Mathf.Lerp(0.94f, 1.12f, lift); p.y += lift * 90f; r = Mathf.Lerp(0.55f, 1.1f, lift); a = 1f - lift; break;
                }
            }
            if (step != Step.Steer) thumb.localRotation = Quaternion.identity;
            thumb.anchoredPosition = p; thumb.localScale = Vector3.one * scale;
            Ring(ring, ringImage, r, a); Ring(ring2, ringImage2, r2, a2);
            if (step == Step.Steer) ring.anchoredPosition = new Vector2(p.x, ring.anchoredPosition.y);
            else ring.anchoredPosition = new Vector2(home.x, ring.anchoredPosition.y);
        }

        static void Ring(RectTransform t, Image i, float scale, float alpha) { t.localScale = Vector3.one * Mathf.Max(0.01f, scale); var c = i.color; c.a = alpha; i.color = c; }
    }
}
