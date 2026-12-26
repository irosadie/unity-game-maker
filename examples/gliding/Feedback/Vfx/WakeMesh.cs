using Example.Core;
using UnityEngine;

namespace Example.Feedback
{
    /// <summary>
    /// V-shaped foam trail. Trail points are planted in the world every ~0.45 m, then widen with age and
    /// stick to the water height. One mesh, one draw call; the arrays are reused every frame.
    /// </summary>
    public sealed class WakeMesh
    {
        const int Max = 190, Across = 13;
        const float Spacing = 0.45f, Life = 6.5f, Bow = 0.95f;
        static readonly float[] Lateral = { -1.32f, -1.12f, -0.98f, -0.84f, -0.6f, -0.3f, 0f, 0.3f, 0.6f, 0.84f, 0.98f, 1.12f, 1.32f };

        struct Point { public float x, z, y, slope, rx, rz, born, s, arm, core, spread; }

        readonly Point[] ring = new Point[Max];
        readonly Vector3[] verts = new Vector3[Max * Across];
        readonly Vector4[] a = new Vector4[Max * Across], b = new Vector4[Max * Across];
        readonly Mesh mesh; readonly GameObject go; readonly Material material;
        IRouteSurface route;
        int count, newest; float clock, travelled, boost; bool wasOn; Vector3 last;

        public WakeMesh(Transform host)
        {
            mesh = new Mesh { name = "Foam trail" }; mesh.MarkDynamic();
            var tri = new int[(Max - 1) * (Across - 1) * 6]; int k = 0;
            for (int i = 0; i < Max - 1; i++)
                for (int j = 0; j < Across - 1; j++)
                {
                    int p = i * Across + j;
                    tri[k++] = p; tri[k++] = p + 1; tri[k++] = p + Across; tri[k++] = p + 1; tri[k++] = p + Across + 1; tri[k++] = p + Across;
                }
            mesh.SetVertices(verts); mesh.SetUVs(0, a); mesh.SetUVs(1, b); mesh.SetTriangles(tri, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f);
            material = new Material(Resources.Load<Material>("Feedback/Materials/Wake")); material.SetFloat("_Life", Life);
            go = Fx.Renderer("Foam trail", host, mesh, material);
        }

        public void Bind(IRouteSurface surface) { route = surface; Reset(); }
        public void Reset() { count = 0; travelled = 0f; boost = 0f; wasOn = false; go.SetActive(false); }

        public void SetStyle(TrailStyle style)
        {
            material.SetFloat("_Rainbow", style == TrailStyle.Rainbow ? 1f : 0f);
            Color tint = Color.white, edge = Color.white, aqua = new Color(0.60f, 0.89f, 0.92f);
            if (style == TrailStyle.Petals) { tint = new Color(1f, 0.93f, 0.95f); edge = new Color(1f, 0.80f, 0.87f); aqua = new Color(0.86f, 0.80f, 0.90f); }
            if (style == TrailStyle.Stars) { tint = new Color(1f, 1f, 0.97f); edge = new Color(1f, 0.965f, 0.84f); aqua = new Color(0.64f, 0.82f, 0.97f); }
            material.SetColor("_Tint", tint); material.SetColor("_Edge", edge); material.SetColor("_Aqua", aqua);
        }

        /// <summary>Smooth landing: the V arms widen and whiten for a moment, becoming two foam wings.</summary>
        public void Burst(float amount) => boost = Mathf.Max(boost, amount);

        public void Tick(float dt, in GlideState s, bool on)
        {
            if (route == null) return;
            clock += dt; boost = Mathf.MoveTowards(boost, 0f, dt * 1.1f);
            float speed = Mathf.InverseLerp(4f, 26f, s.speed);
            Vector3 f = s.Forward, head = s.position + f * Bow;
            on = on && route.IsWater(head.x, head.z);
            if (on)
            {
                if (!wasOn) { Plant(head, f, s, 0f, 0f); Plant(head, f, s, 0f, 0f); last = head; }   // still anchor + moving tip
                float step = Vector3.Distance(new Vector3(head.x, 0f, head.z), new Vector3(last.x, 0f, last.z));
                // The newest point is always exactly at the bow; a new point is planted once the distance is enough.
                float turn = Mathf.Abs(s.steer) * speed;
                float arm = Mathf.Lerp(0.42f, 1f, speed) + turn * 0.25f + boost * 0.8f, core = Mathf.Lerp(0.45f, 1.05f, speed) + turn * 0.2f + boost * 0.3f;
                if (step >= Spacing) { travelled += step; last = head; Plant(head, f, s, arm, core); }
                else Set(newest, head, f, s, arm, core, travelled + step);
            }
            else if (wasOn && count > 0) { ring[newest].arm = 0f; ring[newest].core = 0f; }
            wasOn = on;

            while (count > 0 && clock - ring[Oldest].born > Life) count--;
            if (count < 2) { if (go.activeSelf) go.SetActive(false); return; }
            if (!go.activeSelf) go.SetActive(true);
            Build(s, on ? travelled + Vector3.Distance(new Vector3(head.x, 0f, head.z), new Vector3(last.x, 0f, last.z)) : travelled);
        }

        int Oldest => (newest - count + 1 + Max) % Max;

        void Plant(Vector3 p, Vector3 f, in GlideState s, float arm, float core)
        {
            newest = count == 0 ? 0 : (newest + 1) % Max; if (count < Max) count++;
            Set(newest, p, f, s, arm, core, travelled);
        }

        void Set(int i, Vector3 p, Vector3 f, in GlideState s, float arm, float core, float along)
        {
            float speed = Mathf.InverseLerp(4f, 26f, s.speed);
            ring[i] = new Point
            {
                x = p.x, z = p.z, y = route.WaterHeight(p.z), slope = (route.WaterHeight(p.z + 0.8f) - route.WaterHeight(p.z - 0.8f)) / 1.6f,
                rx = f.z, rz = -f.x, born = clock, s = along, arm = arm, core = core, spread = Mathf.Lerp(3.4f, 6.2f, speed) * (1f + boost * 0.45f)
            };
        }

        void Build(in GlideState s, float headS)
        {
            int first = Oldest;
            for (int i = 0; i < Max; i++)
            {
                ref readonly Point p = ref ring[(first + Mathf.Min(i, count - 1)) % Max];
                float age = clock - p.born, behind = headS - p.s;
                // At first it follows the curve of the board, then the V arms open and slow down.
                float hug = 0.10f + 0.44f * Mathf.Sqrt(Mathf.Clamp01(behind / 1.25f));
                float hw = hug + p.spread * (1f - Mathf.Exp(-Mathf.Max(0f, age - 0.05f) * 0.62f));
                float raise = 0.13f * p.arm * Mathf.Exp(-age * 1.1f) * Mathf.Clamp01(behind);
                float fade = Mathf.Clamp01(i * 0.25f);
                int k = i * Across;
                for (int j = 0; j < Across; j++)
                {
                    float x = Lateral[j] * (hw + 0.12f);
                    float dz = p.rz * x, ridge = Mathf.Abs(Mathf.Abs(Lateral[j]) - 0.98f) < 0.05f ? 1f : Mathf.Abs(Lateral[j]) == 0.84f ? 0.55f : 0f;
                    verts[k + j] = new Vector3(p.x + p.rx * x, p.y + p.slope * dz + 0.03f + raise * ridge, p.z + dz);
                    a[k + j] = new Vector4(x, p.s, hw, age);
                    b[k + j] = new Vector4(p.arm * fade, p.core * fade, behind, 0f);
                }
            }
            mesh.SetVertices(verts); mesh.SetUVs(0, a); mesh.SetUVs(1, b);
        }

        /// <summary>A random point on the young part of the trail, for petals and stars.</summary>
        public bool Sample(float minAge, float maxAge, out Vector3 point)
        {
            point = default; if (count < 4) return false;
            int back = Mathf.Min(count - 1, (int)(Random.Range(minAge, maxAge) * 24f));
            ref readonly Point p = ref ring[(newest - back + Max) % Max];
            float age = clock - p.born, x = (Random.value < 0.5f ? -1f : 1f) * (0.5f + p.spread * (1f - Mathf.Exp(-age * 0.62f))) * Random.Range(0.5f, 1f);
            point = new Vector3(p.x + p.rx * x, p.y + 0.12f, p.z + p.rz * x);
            return p.core > 0f;
        }

        public void Dispose() { Object.Destroy(mesh); Object.Destroy(material); }
    }
}
