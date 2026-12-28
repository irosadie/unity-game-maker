using Example.Core;
using Example.Gameplay;
using UnityEngine;

namespace Example.Techniques
{
    /// <summary>The photo booth of the techniques: a fixed timeline, so every picture can be taken again. 0-2 s still, 2-5 s sideways (parallax), 5-8 s looking at a lantern (depth of field), 8-11 s running (motion blur), 11-14 s looking down at the pond (planar reflection of things outside the screen).</summary>
    public sealed class Courtyard : MonoBehaviour
    {
        public Camera cam; public Transform walker, lantern; public ParticleSystem[] particles;
        Vector3 cameraHome; Quaternion cameraAim;
        void Start()
        {
            cameraHome = cam.transform.position; cameraAim = cam.transform.rotation; Application.targetFrameRate = 60;
            GraphicsDirector.Instance.Changed += Density; Density();
        }
        void OnDestroy() { if (GraphicsDirector.Instance != null) GraphicsDirector.Instance.Changed -= Density; }
        void Density()
        {
            foreach (var p in particles) { p.gameObject.SetActive(Effects.IsOn(Effect.Particles)); var e = p.emission; e.rateOverTimeMultiplier = 14f * GraphicsDirector.Instance.Tier.detailDensity; }
        }
        void Update()
        {
            float t = Time.timeSinceLevelLoad; var g = GraphicsDirector.Instance; bool look = t > 5f && t < 8f, run = t > 8f && t < 11f;
            walker.position = new Vector3(Mathf.PingPong(t * 1.4f, 5f) - 2.5f, 0.9f, 0.5f);
            Vector3 at = cameraHome; Quaternion aim = cameraAim;
            if (t > 2f && t < 5f) at += Vector3.right * Mathf.Sin((t - 2f) / 3f * Mathf.PI) * 3f;
            if (look) { at = lantern.position + new Vector3(0.7f, 0.25f, -2.2f); aim = Quaternion.LookRotation(lantern.position - at); g.Focus(Vector3.Distance(at, lantern.position)); } else g.Unfocus();
            if (run) { at += new Vector3(Mathf.Sin(t * 2f) * 3f, 0f, (t - 8f) * 1.2f); aim = cameraAim * Quaternion.Euler(0f, Mathf.Sin(t * 3f) * 14f, 0f); }
            if (t > 11f) { at = new Vector3(9f, 1.7f, -1.6f); aim = Quaternion.LookRotation(new Vector3(10.2f, -0.05f, 3.4f) - at); }
            g.Speed(run ? 1f : 0f); cam.transform.SetPositionAndRotation(at, aim);
        }
    }
}
