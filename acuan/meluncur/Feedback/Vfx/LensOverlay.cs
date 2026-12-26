using UnityEngine;

namespace Acuan.Feedback
{
    /// <summary>Tepi gelap dan garis angin saat menukik, serta tetes air di lensa setelah Byur. Dimatikan penuh bila tidak dipakai.</summary>
    public sealed class LensOverlay
    {
        static readonly int AmountId = Shader.PropertyToID("_Amount"), AspectId = Shader.PropertyToID("_Aspect"), LinesId = Shader.PropertyToID("_Lines"), CenterId = Shader.PropertyToID("_Center");
        readonly GameObject rush; readonly Material rushMaterial; readonly Mesh rushMesh;
        readonly LensWater water;
        float amount;
        public bool Reduced;

        public LensOverlay(Transform host)
        {
            rushMesh = Quads(1);
            rushMaterial = new Material(Fx.Load("Lens"));
            rush = Fx.Renderer("Garis angin layar", host, rushMesh, rushMaterial);
            rush.SetActive(false);
            water = new LensWater(host);
        }

        static Mesh Quads(int n)
        {
            var uv = new Vector2[n * 4]; var tri = new int[n * 6];
            for (int i = 0; i < n; i++)
            {
                int v = i * 4, t = i * 6;
                uv[v] = new Vector2(-1, -1); uv[v + 1] = new Vector2(-1, 1); uv[v + 2] = new Vector2(1, 1); uv[v + 3] = new Vector2(1, -1);
                tri[t] = v; tri[t + 1] = v + 1; tri[t + 2] = v + 2; tri[t + 3] = v; tri[t + 4] = v + 2; tri[t + 5] = v + 3;
            }
            var m = new Mesh { name = "Lapisan layar", vertices = new Vector3[n * 4], uv = uv, triangles = tri, bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f) };
            m.SetUVs(1, new Vector4[n * 4]); return m;
        }

        public void Splash(float strength) { if (!Reduced) water.Splash(strength); }

        public void Tick(float dt, float dive, Camera camera, Vector3 heading)
        {
            float aspect = camera != null ? camera.aspect : 0.46f;
            amount = Mathf.MoveTowards(amount, dive, dt * (dive > amount ? 2.2f : 3.2f));
            bool on = amount > 0.01f;
            if (rush.activeSelf != on) rush.SetActive(on);
            if (on)
            {
                rushMaterial.SetFloat(AmountId, amount * (Reduced ? 0.5f : 1f)); rushMaterial.SetFloat(LinesId, Reduced ? 0f : 1f); rushMaterial.SetFloat(AspectId, aspect);
                if (camera != null) { Vector3 v = camera.WorldToViewportPoint(heading); if (v.z > 0f) rushMaterial.SetVector(CenterId, new Vector4(Mathf.Clamp(v.x * 2f - 1f, -0.6f, 0.6f), Mathf.Clamp(v.y * 2f - 1f, -0.5f, 0.5f), 0f, 0f)); }
            }
            water.Tick(dt, camera);
        }

        public void Reset() { amount = 0f; rush.SetActive(false); water.Reset(); }
        public void Dispose() { Object.Destroy(rushMaterial); Object.Destroy(rushMesh); water.Dispose(); }
    }
}
