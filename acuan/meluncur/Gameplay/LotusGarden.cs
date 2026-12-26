using System.Collections.Generic;
using Acuan.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Acuan.Gameplay
{
    /// <summary>Menggambar hamparan teratai sasaran. Daun yang terlindas papan tenggelam dan menyibak, jadi tidak pernah menghalangi.</summary>
    public sealed class LotusGarden : MonoBehaviour
    {
        const float ViewAhead = 420f, ViewBehind = 45f;
        static readonly int Push = Shader.PropertyToID("_SluLotusPush");
        static readonly string[] Names = { "teratai_daun", "teratai_hias", "teratai_putih", "teratai_mekar", "teratai_mekar_putih" };

        sealed class Batch { public Mesh near, far; public readonly List<Matrix4x4> items = new List<Matrix4x4>(); public Matrix4x4[] close, distant; public float range; }

        readonly List<Batch> batches = new List<Batch>();
        PlayerController player;
        RenderParams look;
        Material ring;
        Mesh ringMesh;
        GameObject marker;
        float centreZ, radius;

        public void Build(LotusPlan plan, PlayerController owner)
        {
            player = owner; centreZ = plan.Centre.z; radius = plan.Radius;
            look = new RenderParams(Resources.Load<Material>("World/Scan/teratai"))
            {
                worldBounds = new Bounds(plan.Centre, new Vector3(radius * 2f + 8f, 12f, radius * 2f + 8f)),
                shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true,
                lightProbeUsage = LightProbeUsage.Off, reflectionProbeUsage = ReflectionProbeUsage.Off
            };
            for (int i = 0; i < Names.Length; i++)
                batches.Add(new Batch { near = Resources.Load<Mesh>("World/Scan/" + Names[i] + "_0"), far = Resources.Load<Mesh>("World/Scan/" + Names[i] + "_1"), range = i == 0 ? 26f : i < 3 ? 34f : 60f });
            foreach (var s in plan.Spots) batches[(int)s.kind].items.Add(Matrix4x4.TRS(s.position, Quaternion.Euler(0f, s.yaw, 0f), Vector3.one * s.scale));
            foreach (var b in batches) { b.close = new Matrix4x4[b.items.Count]; b.distant = new Matrix4x4[b.items.Count]; }

            // Cincin cahaya tipis di kolam tengah: titik nilai tertinggi.
            ring = new Material(Resources.Load<Shader>("AcuanTargetRing"));
            ringMesh = NaturalMeshes.Foam(0f, 1.2f, LotusPlan.Pool - 0.6f);
            marker = new GameObject("Cincin sasaran");
            marker.transform.SetParent(transform, false); marker.transform.position = plan.Centre + Vector3.up * 0.06f;
            marker.AddComponent<MeshFilter>().sharedMesh = ringMesh;
            var r = marker.AddComponent<MeshRenderer>(); r.sharedMaterial = ring; r.shadowCastingMode = ShadowCastingMode.Off;
        }

        void LateUpdate()
        {
            if (player == null) return;
            var s = player.State;
            float ahead = centreZ - s.position.z;
            bool on = ahead < ViewAhead + radius && ahead > -ViewBehind - radius;
            if (marker.activeSelf != on) marker.SetActive(on);
            Shader.SetGlobalVector(Push, on ? new Vector4(s.position.x, s.position.y, s.position.z, 1f) : Vector4.zero);
            if (!on) return;
            var cam = Camera.main; if (cam == null) return;
            Vector3 eye = cam.transform.position;
            foreach (var b in batches)
            {
                int n = 0, f = 0; float reach = b.range * b.range;
                foreach (var m in b.items)
                {
                    float dx = m.m03 - eye.x, dy = m.m13 - eye.y, dz = m.m23 - eye.z;
                    if (dz < -8f) continue; // kamera selalu menghadap ke depan
                    if (dx * dx + dy * dy + dz * dz < reach) b.close[n++] = m; else b.distant[f++] = m;
                }
                if (n > 0) Graphics.RenderMeshInstanced(look, b.near, 0, b.close, n);
                if (f > 0) Graphics.RenderMeshInstanced(look, b.far, 0, b.distant, f);
            }
        }

        void OnDestroy()
        {
            Shader.SetGlobalVector(Push, Vector4.zero);
            Destroy(ring); Destroy(ringMesh);
        }
    }
}
