using System.Collections.Generic;
using UnityEngine;

namespace Acuan.Feedback
{
    /// <summary>Selaput air terlempar: mahkota (Byur), sepasang sayap (mendarat), dan tirai (lepas landas).</summary>
    public sealed class WaterSheets
    {
        public enum Kind { Crown, Wings, Curtain }
        const int PerKind = 2;
        static readonly int AgeId = Shader.PropertyToID("_Age"), LifeId = Shader.PropertyToID("_Life"), PowerId = Shader.PropertyToID("_Power"),
            SizeId = Shader.PropertyToID("_Size"), DriftId = Shader.PropertyToID("_Drift"), TintId = Shader.PropertyToID("_Tint");

        struct Sheet { public GameObject go; public Material material; public float age, life; }

        readonly Mesh[] meshes = new Mesh[3];
        readonly Sheet[] sheets = new Sheet[3 * PerKind];
        readonly int[] next = new int[3];

        public WaterSheets(Transform host)
        {
            meshes[0] = Crown(); meshes[1] = Wings(); meshes[2] = Curtain();
            for (int i = 0; i < sheets.Length; i++)
            {
                var m = new Material(Fx.Load("Sheet"));
                sheets[i] = new Sheet { material = m, go = Fx.Renderer(((Kind)(i / PerKind)).ToString(), host, meshes[i / PerKind], m), age = 99f };
                sheets[i].go.SetActive(false);
            }
        }

        public void Play(Kind kind, Vector3 position, float yaw, float size, float power, float life, Vector3 drift, float alpha = 1f)
        {
            int k = (int)kind, i = k * PerKind + next[k]; next[k] = (next[k] + 1) % PerKind;
            ref var s = ref sheets[i];
            s.age = 0f; s.life = life; s.go.SetActive(true);
            s.go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var m = s.material;
            m.SetFloat(AgeId, 0f); m.SetFloat(LifeId, life); m.SetFloat(PowerId, power); m.SetFloat(SizeId, size);
            m.SetVector(DriftId, drift); m.SetColor(TintId, new Color(1f, 1f, 1f, alpha));
        }

        public void Tick(float dt)
        {
            for (int i = 0; i < sheets.Length; i++)
            {
                ref var s = ref sheets[i];
                if (!s.go.activeSelf) continue;
                s.age += dt;
                if (s.age >= s.life) s.go.SetActive(false); else s.material.SetFloat(AgeId, s.age);
            }
        }

        public void Reset() { foreach (var s in sheets) s.go.SetActive(false); }
        public void Dispose() { foreach (var m in meshes) Object.Destroy(m); foreach (var s in sheets) Object.Destroy(s.material); }

        /// <summary>Titik awal, kecepatan, dan kepekatan (meruncing di tepi) untuk koordinat (u, v).</summary>
        delegate float Shape(float u, float v, out Vector3 p, out Vector3 vel);

        static void Strip(List<Vector3> p, List<Vector3> n, List<Vector3> t, List<int> tri, int nu, int nv, float uScale, float uShift, Shape shape)
        {
            int start = p.Count;
            for (int i = 0; i <= nu; i++)
                for (int j = 0; j <= nv; j++)
                {
                    float u = i / (float)nu, v = j / (float)nv;
                    float solid = shape(u, v, out var a, out var b); p.Add(a); n.Add(b); t.Add(new Vector3(u * uScale + uShift, v, solid));
                    if (i == nu || j == nv) continue;
                    int k = start + i * (nv + 1) + j;
                    tri.Add(k); tri.Add(k + 1); tri.Add(k + nv + 1); tri.Add(k + 1); tri.Add(k + nv + 2); tri.Add(k + nv + 1);
                }
        }

        static Mesh Bake(string name, System.Action<List<Vector3>, List<Vector3>, List<Vector3>, List<int>> build)
        {
            var p = new List<Vector3>(); var n = new List<Vector3>();
            var t = new List<Vector3>(); var tri = new List<int>();
            build(p, n, t, tri);
            var m = new Mesh { name = name }; m.SetVertices(p); m.SetNormals(n); m.SetUVs(0, t); m.SetTriangles(tri, 0);
            m.bounds = new Bounds(Vector3.zero, Vector3.one * 60f); m.UploadMeshData(true); return m;
        }

        // Tinggi v memetakan kecepatan: pangkal menempel di air, ujung terlempar paling jauh.
        static Mesh Crown() => Bake("Mahkota", (p, n, t, tri) =>
        {
            for (int layer = 0; layer < 2; layer++)
            {
                float outw = layer == 0 ? 0.62f : 0.30f, up = layer == 0 ? 0.92f : 1.22f, r0 = layer == 0 ? 0.9f : 0.5f;
                Strip(p, n, t, tri, 44, 7, 3f, layer * 0.37f, (float u, float v, out Vector3 a, out Vector3 b) =>
                {
                    float ang = u * Mathf.PI * 2f; var d = new Vector3(Mathf.Cos(ang), 0f, Mathf.Sin(ang));
                    float jag = 1f + 0.16f * Mathf.Sin(ang * 5f + layer) + 0.10f * Mathf.Sin(ang * 9f + 2f);
                    a = d * r0; b = d * (outw * (0.35f + 0.65f * v)) + Vector3.up * (up * v * jag); return 1f;
                });
            }
        });

        static Mesh Wings() => Bake("Sayap", (p, n, t, tri) =>
        {
            for (int side = -1; side <= 1; side += 2)
                for (int layer = 0; layer < 2; layer++)
                {
                    int sd = side, ly = layer;
                    Strip(p, n, t, tri, 22, 7, 1.7f, ly * 0.41f, (float u, float v, out Vector3 a, out Vector3 b) =>
                    {
                        // u: 0 = haluan, 1 = buritan. Sayap paling tinggi sedikit di belakang tengah.
                        float env = Mathf.Pow(Mathf.Sin(Mathf.PI * Mathf.Clamp01(u * 0.92f + 0.04f)), 0.8f);
                        a = new Vector3(sd * (0.34f + 0.12f * u), 0f, Mathf.Lerp(1.3f, -1.7f, u));
                        b = new Vector3(sd * (0.30f + 0.95f * v) * (0.55f + 0.45f * env) * (ly == 0 ? 1f : 0.62f), v * env * (ly == 0 ? 0.80f : 1.15f), -0.25f * u);
                        return Mathf.SmoothStep(0f, 1f, u * 5f) * Mathf.SmoothStep(0f, 1f, (1f - u) * 3f);
                    });
                }
        });

        static Mesh Curtain() => Bake("Tirai", (p, n, t, tri) =>
        {
            for (int layer = 0; layer < 3; layer++)
            {
                int ly = layer;
                Strip(p, n, t, tri, 18, 8, 1.3f, ly * 0.29f, (float u, float v, out Vector3 a, out Vector3 b) =>
                {
                    float s = u * 2f - 1f;
                    a = new Vector3(s * (0.62f + 0.25f * ly), 0f, -0.55f * ly - 0.25f * s * s);
                    // Tertarik ke arah papan: ujung atas ikut maju dan naik, pinggir membuka ke samping.
                    b = new Vector3(s * (0.10f + 0.42f * v), v * (0.98f - 0.17f * ly) * (1f - 0.35f * s * s), v * (0.55f - 0.22f * ly));
                    return Mathf.SmoothStep(0f, 1f, (1f - Mathf.Abs(s)) * 4f);
                });
            }
        });
    }
}
