using System;
using UnityEngine;

namespace __NS__.Core
{
    /// <summary>What the player picks in Settings. Auto is the default.</summary>
    public enum QualityTier { Auto = -1, Low = 0, Medium = 1, High = 2, XHigh = 3 }

    /// <summary>What one tier costs. Tiers only change the picture, never the rules: obstacles, coins and view distance of anything that matters stay the same.</summary>
    [Serializable]
    public struct TierSettings
    {
        public float renderScale; public int msaa;
        public float shadowDistance; public int shadowResolution, shadowCascades;
        [Tooltip("0 = hard, 1 = low, 2 = medium, 3 = high")] public int softShadows;
        public bool ambientOcclusion;
        [Tooltip("Ray steps on wet floors, 0 = reflection probe only")] public int reflectionSteps;
        [Tooltip("Pixels of the planar reflection, 0 = reflection probe only")] public int planarSize;
        [Tooltip("0 = off, 1 = gaussian, 2 = bokeh")] public int depthOfField;
        [Tooltip("0 = off, 1 = low, 2 = medium")] public int motionBlur;
        public int bloomIterations; public int textureMipLimit;
        [Tooltip("LODGroup: higher = detailed models are kept longer. Also moves the distance at which a group hides its object")] public float lodBias;
        [Tooltip("Mesh LOD, which ignores lodBias: higher = simpler models sooner")] public float meshLodThreshold;
        [Tooltip("Share of plants and particles that is drawn")] public float detailDensity;
        /// <summary>Settings saved before this number existed hold 0; then Unity's default.</summary>
        public float MeshLod => meshLodThreshold > 0f ? meshLodThreshold : 1f;
    }

    /// <summary>Every effect number in one place. After changing a tier run "tools/unity.sh setup": the pipeline assets are made from this file.</summary>
    [CreateAssetMenu(menuName = "Game/Effect Settings")]
    public sealed class EffectSettings : ScriptableObject
    {
        [Header("Quality tiers: Low, Medium, High, XHigh")]
        public TierSettings[] tiers =
        {
            new TierSettings { renderScale = 0.7f, msaa = 1, shadowDistance = 40f, shadowResolution = 1024, shadowCascades = 1, softShadows = 0, bloomIterations = 3, textureMipLimit = 1, lodBias = 0.7f, meshLodThreshold = 3f, detailDensity = 0.4f },
            new TierSettings { renderScale = 0.85f, msaa = 2, shadowDistance = 75f, shadowResolution = 2048, shadowCascades = 2, softShadows = 1, planarSize = 256, depthOfField = 1, bloomIterations = 4, lodBias = 1f, meshLodThreshold = 1.5f, detailDensity = 0.7f },
            new TierSettings { renderScale = 1f, msaa = 4, shadowDistance = 130f, shadowResolution = 2048, shadowCascades = 2, softShadows = 2, ambientOcclusion = true, reflectionSteps = 24, planarSize = 512, depthOfField = 1, motionBlur = 1, bloomIterations = 6, lodBias = 1.4f, meshLodThreshold = 1f, detailDensity = 1f },
            new TierSettings { renderScale = 1f, msaa = 4, shadowDistance = 160f, shadowResolution = 4096, shadowCascades = 4, softShadows = 3, ambientOcclusion = true, reflectionSteps = 48, planarSize = 1024, depthOfField = 2, motionBlur = 2, bloomIterations = 7, lodBias = 2f, meshLodThreshold = 0.5f, detailDensity = 1f },
        };
        public int targetFps = 60;

        [Header("Look, the same on every tier")]
        public float exposure = 0.28f; public float contrast = 22f, saturation = 22f, vignette = 0.2f;
        public Color shadowTint = new Color(0.5f, 0.5f, 0.5f), highlightTint = new Color(0.5f, 0.5f, 0.5f);
        public float bloomIntensity = 0.35f, bloomThreshold = 0.95f, bloomScatter = 0.62f;

        [Header("Ambient occlusion: soft, no black outlines, and only on indirect light (last number 0)")]
        public float occlusionIntensity = 1.5f; public float occlusionRadius = 0.3f, occlusionOnDirectLight = 0f;

        [Header("Camera moments")]
        public float focusBlend = 0.35f; public float focusRange = 2.5f;
        [Range(0f, 1f)] public float motionBlurAtFullSpeed = 0.25f;

        public TierSettings Get(QualityTier tier) => tiers[Mathf.Clamp((int)tier, 0, tiers.Length - 1)];
    }
}
