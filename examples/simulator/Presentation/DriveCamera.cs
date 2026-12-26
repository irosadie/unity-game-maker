using UnityEngine;
using UnityEngine.Rendering;

namespace Example
{
    public enum CameraView { Cockpit, Chase, Overhead }

    [RequireComponent(typeof(Camera))]
    public sealed class DriveCamera : MonoBehaviour
    {
        const int DriverLayer = 7;
        const int ExteriorLayer = 8;
        static readonly float[] MirrorAspect = { 1.55f, 3.4f, 1.55f };
        readonly RenderTexture[] textures = new RenderTexture[3];
        readonly Camera[] mirrors = new Camera[3];
        Camera main;
        VehicleRig rig;
        DriverControls controls;
        float viewYaw;
        float viewPitch;
        float chaseYaw;
        int frame;
        public CameraView View { get; private set; }
        public bool Menu { get; set; }
        public int EnlargedMirror { get; private set; } = -1;
        public float CockpitFov { get; set; } = 69;
        public bool CameraShake { get; set; } = true;

        public void Initialize(VehicleRig vehicle, DriverControls driver)
        {
            main = GetComponent<Camera>();
            rig = vehicle;
            controls = driver;
            bool mobile = Application.isMobilePlatform;
            for (int i = 0; i < mirrors.Length; i++)
            {
                var target = new RenderTexture(mobile ? 288 : 512, mobile ? 144 : 256, 16, RenderTextureFormat.ARGB32)
                {
                    name = "Mirror " + (i + 1),
                    useMipMap = false,
                    antiAliasing = 1
                };
                var go = new GameObject(target.name);
                go.transform.SetParent(transform, false);
                Camera mirror = go.AddComponent<Camera>();
                mirror.CopyFrom(main);
                mirror.enabled = false;
                mirror.targetTexture = target;
                mirror.orthographic = false;
                mirror.aspect = MirrorAspect[i];
                mirror.fieldOfView = i == 1 ? 24 : 40;
                mirror.nearClipPlane = .09f;
                mirror.farClipPlane = mobile ? 82 : 125;
                mirror.cullingMask &= ~(1 << DriverLayer);
                mirror.allowMSAA = false;
                mirror.allowHDR = false;
                textures[i] = target;
                mirrors[i] = mirror;
                rig.ShowMirror(i, target);
            }

            SetView(CameraView.Cockpit);
        }

        public RenderTexture MirrorTexture(int index) => textures[index];

        public void ToggleMirror(int index) => EnlargedMirror = EnlargedMirror == index ? -1 : index;
        public void SetView(CameraView view)
        {
            View = view;
            EnlargedMirror = -1;
            viewYaw = viewPitch = chaseYaw = 0;
        }

        public void Cycle() => SetView((CameraView)(((int)View + 1) % 3));

        void LateUpdate()
        {
            if (!rig) return;
            Vector3 position;
            Quaternion rotation;
            bool inside = View == CameraView.Cockpit && !Menu;
            float dt = Time.unscaledDeltaTime;
            Vector3 center = rig.transform.position;
            main.orthographic = View == CameraView.Overhead && !Menu;
            main.cullingMask = inside ? ~(1 << ExteriorLayer) : ~0;

            if (Menu)
            {
                // Low three-quarter view with the car on the uncovered right side of the menu.
                float angle = -4 + Mathf.Sin(Time.unscaledTime * .16f) * 7;
                Vector3 offset = Quaternion.Euler(0, rig.transform.eulerAngles.y + angle, 0) * new Vector3(3.1f, 1.22f, 4.5f);
                position = center + offset;
                rotation = Quaternion.LookRotation(center + Vector3.up * .72f - position) * Quaternion.Euler(0, -15.5f, 0);
                main.fieldOfView = 40;
            }
            else if (inside)
            {
                float blend = 1 - Mathf.Exp(-dt * 11);
                viewYaw = Mathf.Lerp(viewYaw, controls.Look.x * 107, blend);
                viewPitch = Mathf.Lerp(viewPitch, -controls.Look.y * 22, blend);
                float jitter = CameraShake && rig.EngineRunning ? Mathf.Sin(Time.time * 42) * rig.Bite * .006f : 0;
                position = rig.cabinEye.position + rig.transform.up * jitter;
                rotation = Quaternion.Euler(0, rig.transform.eulerAngles.y, 0) *
                    Quaternion.Euler(Mathf.DeltaAngle(0, rig.transform.eulerAngles.x) * .52f + 4 + viewPitch,
                        viewYaw, Mathf.DeltaAngle(0, rig.transform.eulerAngles.z) * .34f);
                main.fieldOfView = CockpitFov;
            }
            else if (main.orthographic)
            {
                position = center + Vector3.up * 13;
                rotation = Quaternion.Euler(90, 0, 0);
                main.orthographicSize = 8.3f;
            }
            else
            {
                chaseYaw += controls.Look.x * dt * 97;
                Quaternion orbit = Quaternion.Euler(0, rig.transform.eulerAngles.y + chaseYaw, 0);
                Vector3 focus = center + Vector3.up * 1.06f;
                Vector3 offset = orbit * new Vector3(0, 2.85f + controls.Look.y, -6.8f);
                position = focus + offset;
                if (Physics.SphereCast(focus + offset.normalized * 1.8f, .18f, offset.normalized, out RaycastHit hit,
                        offset.magnitude - 1.8f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                    position = focus + offset.normalized * (hit.distance + 1.63f);
                rotation = Quaternion.LookRotation(focus + orbit * Vector3.forward * 2.1f - position);
                main.fieldOfView = 61;
            }
            transform.SetPositionAndRotation(position, rotation);

            if (inside && Time.timeScale > 0 && SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null)
            {
                int mirror = EnlargedMirror >= 0 && frame % 2 == 0 ? EnlargedMirror : frame % mirrors.Length;
                frame++;
                Transform anchor = rig.mirrorAnchors[mirror];
                mirrors[mirror].transform.SetPositionAndRotation(anchor.position, anchor.rotation);
                var request = new RenderPipeline.StandardRequest { destination = textures[mirror] };
                if (RenderPipeline.SupportsRenderRequest(mirrors[mirror], request))
                    RenderPipeline.SubmitRenderRequest(mirrors[mirror], request);
                else
                    mirrors[mirror].Render();
            }
        }

        void OnDestroy()
        {
            foreach (RenderTexture target in textures)
                if (target) Destroy(target);
        }
    }
}
