using Example.Core;
using UnityEngine;

namespace Example.Feedback
{
    /// <summary>Spreading ripples, player shadow and altitude ring. All in one mesh that follows the waves.</summary>
    public sealed class SurfaceDecals
    {
        const int Slots = 9, Around = 40, Rows = 6, PerSlot = Around * Rows;   // slots 0-1 are used by the shadow and the ring
        static readonly float[] Radii = { 0f, 0.34f, 0.62f, 0.80f, 0.92f, 1.04f };

        struct Ripple { public Vector3 center; public float yaw, age, life, from, to, stretch, alpha, seed, width; public bool on; }

        readonly Ripple[] ripples = new Ripple[Slots - 2];
        readonly Vector3[] verts = new Vector3[Slots * PerSlot];
        readonly Color[] colors = new Color[Slots * PerSlot];
        readonly Vector2[] uv = new Vector2[Slots * PerSlot];
        readonly Vector4[] info = new Vector4[Slots * PerSlot];
        readonly Vector2[] circle = new Vector2[Around];
        readonly bool[] used = new bool[Slots];
        readonly Mesh mesh; readonly GameObject go;
        IRouteSurface route; int next; float shadow;

        public SurfaceDecals(Transform host)
        {
            for (int i = 0; i < Around; i++) { float t = i * Mathf.PI * 2f / Around; circle[i] = new Vector2(Mathf.Cos(t), Mathf.Sin(t)); }
            var tri = new int[Slots * (Rows - 1) * Around * 6]; int k = 0;
            for (int s = 0; s < Slots; s++)
                for (int r = 0; r < Rows; r++)
                    for (int i = 0; i < Around; i++)
                    {
                        int at = s * PerSlot + r * Around + i; uv[at] = circle[i] * Radii[r];
                        if (r == Rows - 1) continue;
                        int nx = s * PerSlot + r * Around + (i + 1) % Around;
                        tri[k++] = at; tri[k++] = nx; tri[k++] = at + Around; tri[k++] = nx; tri[k++] = nx + Around; tri[k++] = at + Around;
                    }
            mesh = new Mesh { name = "Ripples" }; mesh.MarkDynamic();
            mesh.SetVertices(verts); mesh.SetUVs(0, uv); mesh.SetUVs(1, info); mesh.SetColors(colors); mesh.SetTriangles(tri, 0, false);
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * 1e5f);
            go = Fx.Renderer("Ripples", host, mesh, Fx.Load("Decal")); go.SetActive(false);
        }

        public void Bind(IRouteSurface surface) { route = surface; Reset(); }
        public void Reset()
        {
            for (int i = 0; i < ripples.Length; i++) ripples[i].on = false;
            for (int i = 0; i < Slots; i++) Clear(i);
            shadow = 0f; go.SetActive(false);
        }

        public void Ring(Vector3 center, float from, float to, float life, float alpha, float yaw = 0f, float stretch = 1f, float width = 0.035f)
        {
            ripples[next] = new Ripple { center = center, from = from, to = to, life = life, alpha = alpha, yaw = yaw, stretch = stretch, width = width, seed = Random.value, on = true };
            next = (next + 1) % ripples.Length;
        }

        public void Tick(float dt, in GlideState s)
        {
            if (route == null) return;
            bool any = false;
            shadow = Mathf.MoveTowards(shadow, s.Airborne && s.altitude > 0.7f ? 1f : 0f, dt * 5f);
            if (shadow > 0f)
            {
                any = true;
                float h = Mathf.Clamp(s.altitude, 0f, 60f), k = h / (h + 14f);
                // The shadow falls forward in proportion to height so it stays on screen, then merges under the board on landing.
                Vector3 under = s.position + s.Forward * (Mathf.Max(0f, Mathf.Min(h, 45f) - 2f) * 0.95f);
                // The higher you are: the shadow gets wider and fainter, the ring bigger. The ring closes onto the shadow near the water.
                Write(0, under, s.yaw, Mathf.Lerp(1.0f, 2.6f, k), 1.25f, new Color(0.04f, 0.12f, 0.20f, Mathf.Lerp(0.55f, 0.26f, k) * shadow), new Vector4(1f, 0f, Mathf.Lerp(0.25f, 0f, k), 0f), true);
                Write(1, under, s.yaw, 1.45f + h * 0.105f, 1f, new Color(1f, 0.98f, 0.92f, Mathf.Lerp(0.75f, 0.42f, k) * shadow * Mathf.InverseLerp(0.7f, 2.5f, h)), new Vector4(2f, 0f, Mathf.Lerp(0.055f, 0.028f, k), 0f), true);
            }
            else { Clear(0); Clear(1); }

            for (int i = 0; i < ripples.Length; i++)
            {
                ref var r = ref ripples[i];
                if (r.on && (r.age += dt) >= r.life) r.on = false;
                if (!r.on) { Clear(i + 2); continue; }
                any = true;
                float u = r.age / r.life, grow = 1f - (1f - u) * (1f - u);
                Write(i + 2, r.center, r.yaw, Mathf.Lerp(r.from, r.to, grow), r.stretch, new Color(1f, 1f, 1f, r.alpha * (1f - u) * Mathf.Clamp01(u * 14f)), new Vector4(0f, u, Mathf.Lerp(r.width * 2f, r.width, grow), r.seed), false);
            }
            if (any != go.activeSelf) go.SetActive(any);
            if (!any) return;
            mesh.SetVertices(verts); mesh.SetColors(colors); mesh.SetUVs(1, info);
        }

        void Write(int slot, Vector3 c, float yaw, float radius, float stretch, Color color, Vector4 p, bool ground)
        {
            float t = yaw * Mathf.Deg2Rad, fx = Mathf.Sin(t), fz = Mathf.Cos(t);
            int at = slot * PerSlot; used[slot] = true;
            for (int r = 0; r < Rows; r++)
                for (int i = 0; i < Around; i++, at++)
                {
                    float sx = circle[i].x * Radii[r] * radius, sz = circle[i].y * Radii[r] * radius * stretch;
                    float x = c.x + fz * sx + fx * sz, z = c.z - fx * sx + fz * sz;
                    verts[at] = new Vector3(x, (ground ? route.SurfaceHeight(x, z) : route.WaterHeight(z)) + 0.035f, z);
                    colors[at] = color; info[at] = p;
                }
        }

        void Clear(int slot)
        {
            if (!used[slot]) return;
            used[slot] = false; System.Array.Clear(verts, slot * PerSlot, PerSlot);
        }

        public void Dispose() => Object.Destroy(mesh);
    }
}
