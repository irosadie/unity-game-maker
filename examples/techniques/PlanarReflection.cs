using System.Collections.Generic;
using Example.Core;
using Example.Gameplay;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Example.Techniques
{
    /// <summary>
    /// A true mirror for one flat surface: shows objects that are outside the screen. It draws the scene a second time, so use it for one pond, not for every wet floor.
    /// The mirrored camera is an ordinary camera placed below the surface with its picture flipped left to right (the shader flips it back),
    /// so no reversed culling is needed. Sample _PlanarReflection at (1 - screen.x, screen.y).
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public sealed class PlanarReflection : MonoBehaviour, IAuditSource
    {
        public LayerMask layers = ~0; [Tooltip("Metres from the camera beyond which the pond uses the reflection probe")] public float range = 60f;
        Camera mirror; RenderTexture picture; Renderer surface; MaterialPropertyBlock block;
        static readonly int Picture = Shader.PropertyToID("_PlanarReflection"), Amount = Shader.PropertyToID("_PlanarAmount");

        void Awake() { surface = GetComponent<Renderer>(); block = new MaterialPropertyBlock(); }
        void OnDisable() { if (mirror != null) mirror.enabled = false; }
        void OnDestroy() { if (picture != null) picture.Release(); if (mirror != null) Destroy(mirror.gameObject); }

        /// <summary>For the audit: a point seen in the mirror must sit where its mirror image, p - 2 (n.p + D) n, would be drawn.</summary>
        public IEnumerable<AuditFact> Facts()
        {
            var main = Camera.main; if (mirror == null || !mirror.enabled || main == null) yield break; float level = transform.position.y, worst = 0f; int used = 0; Vector3 up = Vector3.up, middle = surface.bounds.center;
            for (int i = 0; i < 27; i++)
            {
                var p = middle + new Vector3((i % 3 - 1) * 2f, 0.5f + i / 3 % 3, (i / 9 - 1) * 2f); if (!GraphicsMath.Project(main.transform.position, main.transform.rotation, main.fieldOfView, main.aspect, GraphicsMath.Mirror(p, up, -level), out var want)) continue;
                var got = mirror.WorldToViewportPoint(p); worst = Mathf.Max(worst, Vector2.Distance(new Vector2(1f - got.x, got.y), want) * main.pixelWidth); used++;
            }
            if (used == 0) yield break; const string file = "Assets/Game/Techniques/PlanarReflection.cs";
            yield return new AuditFact { code = "L8", label = "mirrored points on the screen", actual = worst, tolerance = 1f, unit = "px off", source = file, calculation = $"{used} points mirrored in y = {level:0.##} with p - 2(n.p + D)n", impact = "the reflection is shifted", fix = "mirror position and direction of the camera in the same plane" };
            var twice = GraphicsMath.Mirror(mirror.transform.position, up, -level); yield return new AuditFact { code = "L8", label = "mirrored camera, mirrored back", actual = Vector3.Distance(twice, main.transform.position), tolerance = 0.001f, unit = "m", source = file, calculation = "mirroring twice gives the starting position", impact = "the reflection swims", fix = "copy the camera after it has moved (LateUpdate order)" };
        }

        void LateUpdate()
        {
            var main = Camera.main; var g = GraphicsDirector.Instance; int size = g != null ? g.Tier.planarSize : 512;
            bool on = main != null && size > 0 && Effects.IsOn(Effect.PlanarReflection) && surface.isVisible && main.transform.position.y > transform.position.y && Vector3.Distance(main.transform.position, surface.bounds.ClosestPoint(main.transform.position)) < range;
            if (mirror != null) mirror.enabled = on;
            block.SetFloat(Amount, on ? 1f : 0f); if (!on) { surface.SetPropertyBlock(block); return; }

            int height = Mathf.Max(64, Mathf.RoundToInt(size / main.aspect));
            if (picture == null || picture.width != size || picture.height != height)
            {
                if (picture != null) { if (mirror != null) mirror.targetTexture = null; picture.Release(); }
                picture = new RenderTexture(size, height, 24, RenderTextureFormat.DefaultHDR) { name = "PlanarReflection" };
            }
            if (mirror == null)
            {
                mirror = new GameObject("MirrorCamera").AddComponent<Camera>(); mirror.enabled = true; mirror.depth = main.depth - 10;
                var data = mirror.gameObject.AddComponent<UniversalAdditionalCameraData>(); data.renderPostProcessing = false; data.SetRenderer(1); // the plain renderer: no ambient occlusion
                data.requiresColorOption = data.requiresDepthOption = CameraOverrideOption.Off;
            }
            mirror.targetTexture = picture; mirror.cullingMask = layers & ~(1 << gameObject.layer); mirror.clearFlags = main.clearFlags; mirror.backgroundColor = main.backgroundColor;
            mirror.fieldOfView = main.fieldOfView; mirror.aspect = main.aspect; mirror.nearClipPlane = main.nearClipPlane; mirror.farClipPlane = main.farClipPlane;

            float level = transform.position.y; Vector3 p = main.transform.position, f = main.transform.forward, u = main.transform.up;
            mirror.transform.SetPositionAndRotation(new Vector3(p.x, 2f * level - p.y, p.z), Quaternion.LookRotation(new Vector3(f.x, -f.y, f.z), new Vector3(u.x, -u.y, u.z)));
            mirror.ResetProjectionMatrix(); // then cut away everything below the water, or the pond floor would show in the mirror
            Vector3 point = mirror.worldToCameraMatrix.MultiplyPoint(new Vector3(0f, level + 0.02f, 0f)), normal = mirror.worldToCameraMatrix.MultiplyVector(Vector3.up).normalized;
            mirror.projectionMatrix = mirror.CalculateObliqueMatrix(new Vector4(normal.x, normal.y, normal.z, -Vector3.Dot(point, normal)));
            block.SetTexture(Picture, picture); surface.SetPropertyBlock(block);
        }
    }
}
