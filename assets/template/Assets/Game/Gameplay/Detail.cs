using __NS__.Core;
using UnityEngine;

namespace __NS__.Gameplay
{
    /// <summary>
    /// LODGroups described in metres instead of screen heights. Metres hold for lodBias 1 and this field of view; a tier with bias 1.4 switches 1.4 x further away.
    /// Dense single-material models (rocks, statues, scans) need none of this: turn on "Generate Mesh LODs" in their import settings. Never both on one object.
    /// </summary>
    public static class Detail
    {
        /// <summary>
        /// levels: the simplest one last, each with the distance up to which it is used. Infinity on the last = never hidden, which is a must for anything the player reacts to:
        /// quality tiers change lodBias, so a coin that hides at 100 m would hide at 70 m on Low.
        /// </summary>
        public static LODGroup Levels(GameObject root, float verticalFov, params (float until, Renderer[] parts)[] levels)
        {
            var group = root.TryGetComponent(out LODGroup g) ? g : root.AddComponent<LODGroup>(); var lods = new LOD[levels.Length];
            for (int i = 0; i < lods.Length; i++) lods[i] = new LOD((lods.Length - i) / (lods.Length + 1f), levels[i].parts);
            group.SetLODs(lods); group.RecalculateBounds(); // size is only known after the parts are in
            Vector3 s = root.transform.lossyScale; float size = group.size * Mathf.Max(Mathf.Abs(s.x), Mathf.Abs(s.y), Mathf.Abs(s.z)), above = 1f;
            for (int i = 0; i < lods.Length; i++)
            {
                float h = float.IsInfinity(levels[i].until) ? 0f : DrawMath.ScreenHeight(size, levels[i].until, verticalFov);
                above = lods[i].screenRelativeTransitionHeight = Mathf.Clamp(h, 0f, above - 0.0001f); // Unity wants them strictly falling
            }
            group.fadeMode = LODFadeMode.CrossFade; group.animateCrossFading = true; // half a second of dither, only while switching. Own shaders need LOD_FADE_CROSSFADE, as in Surface.shader
            group.SetLODs(lods); return group;
        }

        /// <summary>Decoration only: disappears beyond this distance.</summary>
        public static LODGroup HideBeyond(GameObject root, float metres, float verticalFov) => Levels(root, verticalFov, (metres, root.GetComponentsInChildren<Renderer>()));
    }
}
