using System;
using System.Collections.Generic;
using Example.Core;
using UnityEngine;

namespace Example.Techniques
{
    /// <summary>
    /// Flat pictures of trees, hills and mountains that slide at different speeds: shift on the screen = focal length x camera movement / distance.
    /// A perspective camera already does exactly that when each card stands at its real distance, so nothing is moved then; extra movement would be wrong.
    /// An orthographic (2D) camera has no depth: there each card is moved to give the shift of its pretended distance.
    /// </summary>
    public sealed class ParallaxLayers : MonoBehaviour, IAuditSource
    {
        [Serializable] public struct Layer { public Transform card; [Tooltip("Pretended distance in metres, only used by an orthographic camera")] public float distance; }
        [Tooltip("Pretended distance to the playing field, orthographic camera only")] public float playDistance = 10f; public Layer[] layers; Vector3[] home; Vector3 start; Camera cam;
        void Start() { cam = Camera.main; start = cam.transform.position; home = Array.ConvertAll(layers, l => l.card.position); }

        Vector3 Moved() { var m = cam.transform.position - start; if (!cam.orthographic) m.y = 0f; return m; }
        void LateUpdate()
        {
            Vector3 moved = Moved(); bool on = Effects.IsOn(Effect.Parallax);
            for (int i = 0; i < layers.Length; i++)
            {
                float follow = !on ? 1f : cam.orthographic ? 1f - playDistance / Mathf.Max(layers[i].distance, 0.01f) : 0f; // off: the cards are stuck to the camera, like a painted sky
                layers[i].card.position = home[i] + moved * follow;
            }
        }

        public IEnumerable<AuditFact> Facts()
        {
            if (home == null || !Effects.IsOn(Effect.Parallax)) yield break; var moved = Moved();
            for (int i = 0; i < layers.Length; i++)
            {
                var shift = layers[i].card.position - home[i]; float seen = (moved - shift).magnitude, want = cam.orthographic ? GraphicsMath.ParallaxShift(playDistance, moved.magnitude, layers[i].distance) : moved.magnitude;
                yield return new AuditFact { code = "G5", label = layers[i].card.name + (cam.orthographic ? " slides (2D)" : " slides, no extra shift under a perspective camera"), actual = seen, expected = want, tolerance = 0.01f + want * 0.01f, unit = "m", source = "Assets/Game/Techniques/ParallaxLayers.cs", calculation = cam.orthographic ? $"{playDistance:0.#} x {moved.magnitude:0.##} / {layers[i].distance:0.#}" : $"camera moved {moved.magnitude:0.##} m, the perspective does the rest", impact = "backdrop slides at the wrong speed", fix = "move cards only for an orthographic camera" };
            }
        }
    }
}
