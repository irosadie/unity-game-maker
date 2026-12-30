using System;
using UnityEngine;

namespace __NS__.Core
{
    /// <summary>The 22 techniques for the picture and 3 that draw less (23-25), numbered as in CHECKLIST.md (value + 1).</summary>
    public enum Effect
    {
        PhotoTexture, NormalMap, RoughnessMap, Translucency, AlphaCutout, CameraProjection,
        Hdri, SkyDome, ShadowMap, LightBaking, AmbientOcclusion,
        ScreenSpaceReflection, PlanarReflection,
        SkeletalAnimation, Particles, SpriteAnimation, Parallax,
        DepthOfField, MotionBlur, Bloom, ColorGrade, TextureMapping,
        FrustumCulling, LevelOfDetail, ObjectPooling
    }

    /// <summary>One switch per technique, for the debug panel and for before/after captures. Everything is on by default. Shaders read the float _Off_NAME.</summary>
    public static class Effects
    {
        public static readonly Effect[] All = (Effect[])Enum.GetValues(typeof(Effect));
        static readonly bool[] off = new bool[All.Length];
        public static event Action Changed;

        public static bool IsOn(Effect e) => !off[(int)e];
        public static void Set(Effect e, bool on)
        {
            off[(int)e] = !on; Shader.SetGlobalFloat("_Off_" + e, on ? 0f : 1f); Changed?.Invoke();
        }

        /// <summary>Reads "12,Bloom": numbers as in the checklist, or names. Unknown names throw, so a typo never looks like proof.</summary>
        public static Effect Parse(string text)
        {
            text = text.Trim();
            if (int.TryParse(text, out int n)) { if (n < 1 || n > All.Length) throw new ArgumentException("No effect number " + text); return (Effect)(n - 1); }
            if (Enum.TryParse(text, true, out Effect e) && Enum.IsDefined(typeof(Effect), e)) return e;
            throw new ArgumentException("No effect named " + text);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Changed = null; foreach (var e in All) Set(e, true); }
    }
}
