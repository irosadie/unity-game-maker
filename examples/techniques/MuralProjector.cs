using System.Collections.Generic;
using Example.Core;
using UnityEngine;

namespace Example.Techniques
{
    /// <summary>Projects a picture onto materials like a slide projector. Put it where the main camera stands: from there the picture has no distortion, even across a corner. From the side it stretches, which is normal for a projection.</summary>
    [ExecuteAlways]
    public sealed class MuralProjector : MonoBehaviour, IAuditSource
    {
        public Renderer[] walls; public Texture2D picture; [Range(5f, 120f)] public float fieldOfView = 30f;
        void OnEnable() => Apply();
        void OnValidate() => Apply();
        /// <summary>For the audit: clip = P V position, uv = clip.xy / clip.w / 2 + 1/2, against the same point worked out from angles.</summary>
        public IEnumerable<AuditFact> Facts()
        {
            if (walls == null || walls.Length == 0 || walls[0] == null || picture == null) yield break; var m = walls[0].sharedMaterial.GetMatrix("_ProjectorMatrix"); float aspect = picture.width / (float)picture.height, worst = 0f; int wrongSide = 0;
            for (int i = 0; i < 25; i++)
            {
                float a = (i % 5 - 2) * 0.2f, b = (i / 5 - 2) * 0.2f, half = Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad), z = 4f + i; var p = transform.position + transform.rotation * new Vector3(a * 2f * half * aspect * z, b * 2f * half * z, z);
                GraphicsMath.Project(transform.position, transform.rotation, fieldOfView, aspect, p, out var want); var clip = m * new Vector4(p.x, p.y, p.z, 1f); if (clip.w <= 0f) { wrongSide++; continue; } worst = Mathf.Max(worst, Vector2.Distance(new Vector2(clip.x, clip.y) / clip.w * 0.5f + Vector2.one * 0.5f, want) * picture.width);
            }
            yield return new AuditFact { code = "M7", label = "projected picture", actual = wrongSide > 0 ? float.NaN : worst, tolerance = 1f, unit = "px off", source = "Assets/Game/Techniques/MuralProjector.cs", calculation = $"25 points, {fieldOfView:0.#} degrees, {picture.width} px wide; {wrongSide} behind the lens", impact = "the mural is shifted or mirrored", fix = "matrix = projection x view, view looks along +Z" };
        }

        public void Apply()
        {
            if (walls == null || picture == null) return;
            var lens = Matrix4x4.Perspective(fieldOfView, picture.width / (float)picture.height, 0.1f, 100f);
            var view = Matrix4x4.Scale(new Vector3(1f, 1f, -1f)) * Matrix4x4.TRS(transform.position, transform.rotation, Vector3.one).inverse;
            foreach (var w in walls)
            {
                if (w == null || w.sharedMaterial == null) continue; var m = w.sharedMaterial; m.EnableKeyword("_PROJECTED"); m.SetFloat("_Projected", 1f); m.SetTexture("_Mural", picture);
                m.SetMatrix("_ProjectorMatrix", lens * view); m.SetVector("_ProjectorForward", transform.forward); // matrices are not saved in a material, so this runs again at start
            }
        }
    }
}
