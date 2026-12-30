using System;
using System.Collections.Generic;
using __NS__.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace __NS__.Gameplay
{
    /// <summary>Applies the quality tier, the effect switches and the camera moments (focus, speed). The game never touches the pipeline itself.</summary>
    public sealed class GraphicsDirector : MonoBehaviour, IAuditSource
    {
        const string Key = "graphics.quality", AutoKey = "graphics.auto";
        public static GraphicsDirector Instance { get; private set; }
        /// <summary>Set by the recorder: pictures must not change because the Mac was busy.</summary>
        public static QualityTier? Forced;

        public EffectSettings settings;
        public Volume volume;
        public Light sun;
        /// <summary>What the player chose, Auto included.</summary>
        public QualityTier Choice { get; private set; }
        /// <summary>What is really shown.</summary>
        public QualityTier Active { get; private set; }
        public TierSettings Tier => settings.Get(Active);
        /// <summary>Other systems (plants, particles, reflections) rebuild themselves here.</summary>
        public event Action Changed;
        public readonly FrameStats Frames = new FrameStats(600);

        AutoQuality auto; readonly FrameTiming[] timing = new FrameTiming[1];
        Bloom bloom; ColorAdjustments color; Tonemapping tone; Vignette vignette; SplitToning tint; DepthOfField focus; MotionBlur motion;
        float focusDistance, focusAmount, speed; bool focusing, skyHidden, frozen, detailed, wide;

        void Awake()
        {
            Instance = this; var p = volume.profile; // a copy, so playing in the Editor does not change the asset
            p.TryGet(out bloom); p.TryGet(out color); p.TryGet(out tone); p.TryGet(out vignette); p.TryGet(out tint); p.TryGet(out focus); p.TryGet(out motion);
            Choice = Forced ?? (QualityTier)PlayerPrefs.GetInt(Key, (int)QualityTier.Auto);
            StartAuto(); Show(Choice == QualityTier.Auto ? auto.Tier : Choice);
            Effects.Changed += Refresh;
        }
        void OnDestroy() { Effects.Changed -= Refresh; if (sun != null) Occlusion(true); if (detailed) FullDetail(false); }

        void StartAuto()
        {
            int guess = (int)AutoQuality.Guess(Application.isMobilePlatform, SystemInfo.systemMemorySize, SystemInfo.graphicsMemorySize);
            auto = new AutoQuality((QualityTier)Mathf.Clamp(PlayerPrefs.GetInt(AutoKey, guess), 0, 3), settings.targetFps); // starts where the last session settled
        }

        /// <summary>For the Settings screen. Applies at once and is remembered.</summary>
        public void Choose(QualityTier tier)
        {
            Choice = tier; PlayerPrefs.SetInt(Key, (int)tier); PlayerPrefs.Save();
            if (tier == QualityTier.Auto) { PlayerPrefs.DeleteKey(AutoKey); StartAuto(); tier = auto.Tier; }
            Show(tier);
        }

        void Show(QualityTier tier)
        {
            Active = tier; QualitySettings.SetQualityLevel((int)tier, true); QualitySettings.vSyncCount = 0;
            Debug.Log($"GAME QUALITY {Choice} -> {tier}"); Refresh();
        }

        void Refresh()
        {
            var t = Tier;
            Shader.SetGlobalFloat("_ReflectionSteps", Effects.IsOn(Effect.ScreenSpaceReflection) ? t.reflectionSteps : 0f);
            if (sun != null) sun.shadows = !Effects.IsOn(Effect.ShadowMap) ? LightShadows.None : t.softShadows > 0 ? LightShadows.Soft : LightShadows.Hard;
            Occlusion(Effects.IsOn(Effect.AmbientOcclusion));
            bloom.active = Effects.IsOn(Effect.Bloom); bloom.maxIterations.Override(t.bloomIterations); bloom.downscale.Override(Active == QualityTier.Low ? BloomDownscaleMode.Quarter : BloomDownscaleMode.Half);
            color.active = tint.active = vignette.active = Effects.IsOn(Effect.ColorGrade); // tone mapping stays, or bright light would simply be cut off
            // Switches that only the debug panel and the recorder use.
            bool sky = Effects.IsOn(Effect.SkyDome), move = Effects.IsOn(Effect.SkeletalAnimation); var cam = Camera.main;
            if (cam != null && (skyHidden || !sky)) { if (!sky && cam.clearFlags == CameraClearFlags.Skybox) { cam.clearFlags = CameraClearFlags.SolidColor; skyHidden = true; } else if (sky) { cam.clearFlags = CameraClearFlags.Skybox; skyHidden = false; } }
            if (frozen || !move) { foreach (var a in FindObjectsByType<Animator>(FindObjectsSortMode.None)) a.speed = move ? 1f : 0f; frozen = !move; }
            bool full = !Effects.IsOn(Effect.LevelOfDetail); if (full || detailed) FullDetail(full); // again after a change of tier, which brings its own numbers
            if (cam != null && wide != !Effects.IsOn(Effect.FrustumCulling)) { wide = !wide; if (wide) cam.cullingMatrix = Matrix4x4.Ortho(-9999f, 9999f, -9999f, 9999f, -9999f, 9999f); else cam.ResetCullingMatrix(); } // off = the camera "sees" everything in all directions
            Frames.Clear(); Changed?.Invoke();
        }

        /// <summary>Every model at full detail and nothing hidden by distance, to measure what level of detail saves. Handed back afterwards: in the Editor these are project settings.</summary>
        void FullDetail(bool on) { detailed = on; QualitySettings.lodBias = on ? 1000f : Tier.lodBias; QualitySettings.meshLodThreshold = on ? 0f : Tier.MeshLod; }

        void Occlusion(bool on)
        {
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset asset)) return;
            foreach (var data in asset.rendererDataList) if (data != null) foreach (var f in data.rendererFeatures) if (f is ScreenSpaceAmbientOcclusion && f.isActive != on) f.SetActive(on);
        }

        /// <summary>Blurs everything but this distance, for a pickup or a close look. Call Unfocus when the moment is over.</summary>
        public void Focus(float distance) { focusing = true; focusDistance = distance; }
        public void Unfocus() => focusing = false;
        /// <summary>0 = walking or slower, no blur at all. 1 = full speed.</summary>
        public void Speed(float amount) => speed = Mathf.Clamp01(amount);

        void Update()
        {
            Moments();
            float ms = Time.unscaledDeltaTime * 1000f; Frames.Add(ms);
            if (Choice != QualityTier.Auto || Time.captureFramerate > 0) return;
            FrameTimingManager.CaptureFrameTimings(); float busy = 0f;
            if (FrameTimingManager.GetLatestTimings(1, timing) > 0 && timing[0].gpuFrameTime > 0) busy = (float)Math.Max(timing[0].gpuFrameTime, Math.Max(timing[0].cpuMainThreadFrameTime, timing[0].cpuRenderThreadFrameTime));
            bool playing = GameDirector.Instance != null && GameDirector.Instance.Screen == GameScreen.Playing;
            if (!auto.Tick(ms, busy, !playing)) return;
            PlayerPrefs.SetInt(AutoKey, (int)auto.Tier); PlayerPrefs.Save(); Show(auto.Tier);
        }

        /// <summary>For the maths audit: what the camera effects really show at this moment.</summary>
        public IEnumerable<AuditFact> Facts()
        {
            const string file = "Assets/Game/Gameplay/GraphicsDirector.cs";
            yield return new AuditFact { code = "K2", label = "motion blur while not running", actual = speed <= 0.01f && motion.active ? motion.intensity.value : 0f, unit = "intensity", source = file, calculation = "movement 0 x shutter = 0", impact = "a blurred picture while standing still", fix = "motion.active only above walking speed" };
            yield return new AuditFact { code = "K2", label = "shutter at full speed", actual = settings.motionBlurAtFullSpeed * 360f, expected = 360f, atMost = true, unit = "degrees", source = "Assets/Game/Core/EffectSettings.cs", calculation = $"intensity {settings.motionBlurAtFullSpeed} x 360; URP blurs movement per frame x intensity", impact = "trails longer than the movement", fix = "motionBlurAtFullSpeed at most 1" };
            if (!focus.active) yield break;
            bool bokeh = focus.mode.value == DepthOfFieldMode.Bokeh; float f = focus.focalLength.value / 1000f, a = f / focus.aperture.value;
            yield return new AuditFact { code = "K1", label = bokeh ? "bokeh blur at the focus distance" : "gaussian blur at the focus distance (fixed range, a simplification)", actual = bokeh ? GraphicsMath.CircleOfConfusion(a, f, focusDistance, focus.focusDistance.value) * 1000f : Mathf.Max(0f, focusDistance - focus.gaussianStart.value), tolerance = 0.001f, unit = bokeh ? "mm" : "m", source = file, calculation = $"focus {focusDistance:0.##} m, " + (bokeh ? $"lens {f * 1000f:0} mm f/{focus.aperture.value:0.#}" : $"blur starts at {focus.gaussianStart.value:0.##} m"), impact = "the thing you look at is blurred", fix = "focus distance = distance to the object" };
        }

        void Moments()
        {
            var t = Tier; focusAmount = Mathf.MoveTowards(focusAmount, focusing ? 1f : 0f, Time.deltaTime / settings.focusBlend);
            focus.active = focusAmount > 0.01f && t.depthOfField > 0 && Effects.IsOn(Effect.DepthOfField); // inactive costs nothing
            if (focus.active)
            {
                bool bokeh = t.depthOfField == 2; focus.mode.Override(bokeh ? DepthOfFieldMode.Bokeh : DepthOfFieldMode.Gaussian);
                focus.gaussianStart.Override(focusDistance + settings.focusRange); focus.gaussianEnd.Override(focusDistance + settings.focusRange * Mathf.Lerp(12f, 4f, focusAmount)); focus.gaussianMaxRadius.Override(Mathf.Lerp(0.5f, 1.2f, focusAmount));
                focus.focusDistance.Override(focusDistance); focus.focalLength.Override(Mathf.Lerp(20f, 90f, focusAmount)); focus.aperture.Override(4f);
            }
            motion.active = speed > 0.01f && t.motionBlur > 0 && Effects.IsOn(Effect.MotionBlur);
            if (motion.active) { motion.mode.Override(MotionBlurMode.CameraOnly); motion.quality.Override(t.motionBlur > 1 ? MotionBlurQuality.Medium : MotionBlurQuality.Low); motion.intensity.Override(speed * settings.motionBlurAtFullSpeed); }
        }
    }
}
