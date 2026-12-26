using Acuan.Core;
using UnityEngine;

namespace Acuan.Feedback
{
    static class FeedbackModule
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Register() => Modules.CreateFeedback = host => host.AddComponent<FeedbackRoot>();
    }

    /// <summary>
    /// Penerima semua kejadian permainan. Meneruskannya ke suara, musik, efek, dan getar (PRD bagian 10).
    /// Urutan jalan setelah kamera dan karakter supaya posisi ujung kanopi dan kamera sudah final.
    /// </summary>
    [DefaultExecutionOrder(60)]
    public sealed class FeedbackRoot : MonoBehaviour, IFeedback
    {
        SoundDirector sound;
        MusicDirector music;
        VfxDirector vfx;
        HapticDirector haptics;
        UiTapSound taps;
        IGlideReadout readout;
        GameScreen screen;
        bool reduced;

        void Awake()
        {
            DontDestroyOnLoad(gameObject);
            sound = new SoundDirector(transform);
            music = new MusicDirector(transform, this);
            vfx = new VfxDirector(transform);
            haptics = new HapticDirector();
            taps = new UiTapSound();
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (FeedbackProbe.Active != null) FeedbackProbe.Active.Attach(this);
#endif
            ApplySettings();

            GameEvents.MissionStarted += OnMission;
            GameEvents.MissionFinished += OnFinished;
            GameEvents.Launched += OnLaunched;
            GameEvents.CanopyOpened += OnCanopy;
            GameEvents.DiveStarted += OnDive;
            GameEvents.SwoopStarted += OnSwoop;
            GameEvents.Landed += OnLanded;
            GameEvents.FishCollected += OnFish;
            GameEvents.KittenFound += OnKitten;
            GameEvents.ComboChanged += OnCombo;
            GameEvents.GuideChanged += OnGuide;
            GameEvents.LandmarkSeen += OnLandmark;
            GameEvents.ScreenChanged += OnScreen;
            GameEvents.SettingsChanged += ApplySettings;
        }

        void OnDestroy()
        {
            GameEvents.MissionStarted -= OnMission;
            GameEvents.MissionFinished -= OnFinished;
            GameEvents.Launched -= OnLaunched;
            GameEvents.CanopyOpened -= OnCanopy;
            GameEvents.DiveStarted -= OnDive;
            GameEvents.SwoopStarted -= OnSwoop;
            GameEvents.Landed -= OnLanded;
            GameEvents.FishCollected -= OnFish;
            GameEvents.KittenFound -= OnKitten;
            GameEvents.ComboChanged -= OnCombo;
            GameEvents.GuideChanged -= OnGuide;
            GameEvents.LandmarkSeen -= OnLandmark;
            GameEvents.ScreenChanged -= OnScreen;
            GameEvents.SettingsChanged -= ApplySettings;
            music.Dispose(); vfx.Dispose(); haptics.Dispose();
        }

        internal bool Live => readout != null && screen == GameScreen.Playing;
        internal GlideState State => readout?.State ?? default;

        static string TrailId()
        {
#if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (FeedbackProbe.Active?.Trail != null) return FeedbackProbe.Active.Trail;
#endif
            return Modules.Meta?.Loadout.trail;
        }

        // ---------- IFeedback ----------
        public void Bind(IGlideReadout source, ICharacterView character, IRouteSurface route, Camera camera)
        {
            readout = source;
            sound.ResetMission();
            vfx.Bind(source, character, route, camera, TrailId());
        }

        public void Unbind()
        {
            readout = null;
            vfx.Unbind(); sound.ResetMission(); haptics.Stop();
        }

        void ApplySettings()
        {
            var meta = Modules.Meta;
            float sfx = meta?.SfxVolume ?? 1f, mus = meta?.MusicVolume ?? 1f;
            reduced = meta != null && meta.ReducedMotion;
            sound.Volume = sfx; music.Volume = mus;
            haptics.Enabled = meta == null || meta.HapticsOn;
            #if DEVELOPMENT_BUILD || UNITY_EDITOR
            if (FeedbackProbe.Active != null) reduced |= FeedbackProbe.Active.Reduced;
#endif
            vfx.SetOptions(reduced, TrailId());
        }

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        void LateUpdate()
        {
            if (FeedbackProbe.Active == null) { Step(); return; }
            FeedbackProbe.Active.BeginMeasure(); Step(); FeedbackProbe.Active.EndMeasure();
        }
#else
        void LateUpdate() => Step();
#endif

        void Step()
        {
            // Suara tetap berjalan saat jeda (timeScale 0) supaya bisa meredup halus.
            float real = Time.captureFramerate > 0 ? 1f / Time.captureFramerate : Mathf.Min(Time.unscaledDeltaTime, 0.1f);
            GlideState state = State;
            bool live = readout != null, paused = screen == GameScreen.Paused;
            sound.Tick(real, Time.deltaTime, live, paused, screen == GameScreen.Home, state);
            music.Tick(real, live, paused, screen, state, live ? readout.Combo : 0, live ? readout.Progress : 0f);
            if (live && !paused) { vfx.Tick(Time.deltaTime, state); haptics.Tick(Time.deltaTime, state); }
            if (taps.Clicked()) { sound.Play(Sfx.Tick, 0.9f); haptics.Tap(); }
        }

        /// <summary>Kejadian dari pemajuan cepat (perekam) terjadi jauh dari pemain yang terlihat; abaikan.</summary>
        bool Near(Vector3 p) => readout != null && (p - readout.State.position).sqrMagnitude < 900f;

        void OnMission(MissionDefinition m) => music.PlayWorld(m.world);

        void OnScreen(GameScreen s)
        {
            screen = s;
            if (s == GameScreen.Home) music.PlayHome();
        }

        void OnLaunched(Vector3 p, float speed)
        {
            if (!Near(p)) return;
            sound.Launched(speed); vfx.Launched(p, readout.State, speed); haptics.Launched();
        }

        void OnCanopy() { if (readout == null) return; sound.Canopy(); vfx.Canopy(); haptics.Canopy(); }
        void OnDive() { if (readout == null) return; sound.Dive(); vfx.Dive(); haptics.DiveStart(); }
        void OnSwoop(float speed) { if (readout == null) return; sound.Swoop(speed); music.Bloom(speed); vfx.Swoop(); haptics.Swoop(); }

        void OnLanded(LandingEvent e)
        {
            if (!Near(e.position)) return;
            sound.Landed(e); vfx.Landed(e); haptics.Landed(e.kind);
            if (e.kind == LandingKind.Splash) music.Duck(0.45f, 0.9f);
        }

        void OnFish(Vector3 p, int streak) { sound.Fish(streak); vfx.Fish(p, streak); haptics.Fish(); }
        void OnKitten(string id, Vector3 p, bool secret) { sound.Kitten(); music.Duck(0.4f, 1.6f); vfx.Kitten(p, secret); haptics.Kitten(); }
        void OnCombo(int combo) { sound.Combo(combo); if (combo > 0) vfx.Combo(combo); }
        void OnGuide(int level, Vector3 dir) => vfx.Guide(level);
        void OnLandmark(Vector3 p) => music.Bloom(32f);

        void OnFinished(MissionResult r)
        {
            if (readout == null) return;
            sound.Finished(); music.Duck(0.16f, 4.2f); vfx.Finished(readout.State); haptics.Finished();
        }
    }
}
