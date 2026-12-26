using System;
using System.Collections.Generic;
using Example.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Example.World
{
    /// <summary>Scatter rules for one kind of plant.</summary>
    public sealed class Species
    {
        public string mesh; public int lods = 3;
        /// <summary>Spacing between plants, distance from the water's edge, height above the water, and lowest slope (n.y).</summary>
        public float cell = 8f, offMin = 4f, offMax = 60f, aboveMin = 0.9f, aboveMax = 400f, flat = 0.6f, chance = 1f, scaleMin = 0.8f, scaleMax = 1.25f, sink = 0.2f, tilt = 0f, lean = 0f, patch = 0f;
        /// <summary>Distance limit of each detail level; the last one is the vanishing distance.</summary>
        public float d0 = 90f, d1 = 200f, d2 = 420f;
        public bool island, shadow, landmark;
        /// <summary>Chance is reduced in ridge gaps (worlds 2 and 3).</summary>
        public bool ridgeOnly;
        /// <summary>Photo-scan material name; the mesh comes from Resources/World/Scan.</summary>
        public string scan;
        /// <summary>Floats on the water surface instead of sticking to the ground.</summary>
        public bool floating;
    }

    /// <summary>
    /// Scatters plants once when a mission is built, then each frame picks the visible ones and draws them with
    /// GPU instancing: one draw call per kind and detail level. No GameObjects and no per-frame allocations.
    /// </summary>
    public sealed class Vegetation
    {
        const float ChunkLength = 40f; const int Batch = 500;
        struct Item { public Matrix4x4 m; public Vector3 p; public float reach; }
        sealed class Layer { public Species s; public Mesh[] meshes; public float[] radius; public Item[] items; public int[] start, size; public Matrix4x4[][] buffer; public int[] count; public RenderParams near, far; }
        readonly List<Layer> layers = new List<Layer>();
        readonly int chunks; readonly float z0; readonly Plane[] planes = new Plane[6];
        /// <summary>Plant triangle budget per frame. When exceeded, the detail distances shrink slowly, not the vanishing distance.</summary>
        const int Budget = 84000; float detail = 1f; int settle = 6;
        Camera camera;
        public int Total { get; private set; }
        public int Triangles { get; private set; }
        public float Detail => detail;

        public Vegetation(LandForm f, IReadOnlyList<Species> list, WorldAssets assets, IReadOnlyList<(Vector2 at, float r)> clear)
        {
            z0 = f.z[0]; float z1 = f.z[f.rows - 2]; chunks = Mathf.CeilToInt((z1 - z0) / ChunkLength); int seed = f.route.Mission.seed;
            for (int si = 0; si < list.Count; si++)
            {
                var s = list[si]; var l = new Layer { s = s, meshes = new Mesh[s.lods], radius = new float[s.lods], start = new int[chunks + 1], size = new int[s.lods], buffer = new Matrix4x4[s.lods][], count = new int[s.lods] };
                for (int i = 0; i < s.lods; i++) { l.meshes[i] = s.scan != null ? assets.Scan(s.mesh + "_" + i) : assets.Mesh(s.mesh + "_" + i); l.buffer[i] = new Matrix4x4[64]; l.size[i] = (int)l.meshes[i].GetIndexCount(0) / 3; }
                l.radius[0] = l.meshes[0].bounds.extents.magnitude; var found = new List<Item>(1024);
                for (int c = 0; c < chunks; c++)
                {
                    l.start[c] = found.Count; var rnd = new System.Random(seed * 7919 + c * 131 + si * 17); float R() => (float)rnd.NextDouble(); int nz = Mathf.Max(1, Mathf.RoundToInt(ChunkLength / s.cell)), no = Mathf.Max(1, Mathf.RoundToInt((s.offMax - s.offMin) / s.cell));
                    for (int side = 0; side < 2; side++) for (int i = 0; i < nz; i++) for (int k = 0; k < no; k++)
                    {
                        float zz = z0 + (c + (i + R()) / nz) * ChunkLength, off = Mathf.Lerp(s.offMin, s.offMax, (k + R()) / no), scale = Mathf.Lerp(s.scaleMin, s.scaleMax, R()), yaw = R() * 360f, luck = R(), ta = R() * 360f; if (luck > s.chance || zz > z1) continue;
                        if (s.patch > 0f && Mathf.PerlinNoise(zz * 0.045f + si * 9f + side * 50f, off * 0.05f + 3f) < s.patch) continue; if (s.ridgeOnly && f.Ridge(side, zz) < 0.55f) continue;
                        if (!f.Sample(side, off, zz, out var p, out var n, out float above)) continue;
                        if (s.floating)
                        {
                            // Only on calm water: not on land and not at a waterfall lip.
                            if (!f.route.IsWater(p.x, p.z) || Mathf.Abs(f.route.WaterHeight(p.z + 3f) - f.route.WaterHeight(p.z - 3f)) > .5f) continue;
                            p.y = f.route.WaterHeight(p.z) + .02f; n = Vector3.up; if (Blocked(clear, p)) continue;
                        }
                        else if (n.y < s.flat || above < s.aboveMin || above > s.aboveMax || Blocked(clear, p)) continue;
                        var rot = Quaternion.AngleAxis(yaw, Vector3.up); if (s.tilt > 0f) rot = Quaternion.AngleAxis(s.tilt * R(), new Vector3(Mathf.Cos(ta), 0f, Mathf.Sin(ta))) * rot; if (s.lean > 0f) rot = Quaternion.AngleAxis((side == 0 ? -1f : 1f) * s.lean * Mathf.Clamp01(1.4f - off / 22f) * R(), Vector3.forward) * rot;
                        p.y -= s.sink * scale + (1f - n.y) * l.radius[0] * 0.25f * scale; found.Add(new Item { m = Matrix4x4.TRS(p, rot, Vector3.one * scale), p = p, reach = s.lods == 3 && !s.landmark ? Mathf.Lerp(.5f, 1f, R()) : 1f });
                    }
                    if (s.island) foreach (var isl in f.route.Mission.islands) if (isl.z >= z0 + c * ChunkLength && isl.z < z0 + (c + 1) * ChunkLength) Island(f, isl, s, l, found, clear, new System.Random(seed + si * 41 + (int)isl.z));
                }
                l.start[chunks] = found.Count; l.items = found.ToArray(); Total += l.items.Length;
                var mat = s.scan != null ? assets.ScanMaterial(s.scan) : s.landmark ? assets.landmark : assets.plants; var bounds = new Bounds(Vector3.zero, Vector3.one * 20000f);
                l.near = new RenderParams(mat) { worldBounds = bounds, shadowCastingMode = s.shadow ? ShadowCastingMode.On : ShadowCastingMode.Off, receiveShadows = true, lightProbeUsage = LightProbeUsage.Off, reflectionProbeUsage = ReflectionProbeUsage.Off };
                l.far = l.near; l.far.shadowCastingMode = ShadowCastingMode.Off; layers.Add(l);
            }
        }

        static bool Blocked(IReadOnlyList<(Vector2 at, float r)> clear, Vector3 p) { for (int i = 0; i < clear.Count; i++) if ((new Vector2(p.x, p.z) - clear[i].at).sqrMagnitude < clear[i].r * clear[i].r) return true; return false; }

        static void Island(LandForm f, SpotDefinition isl, Species s, Layer l, List<Item> found, IReadOnlyList<(Vector2 at, float r)> clear, System.Random rnd)
        {
            var r = f.route; float R() => (float)rnd.NextDouble(); float cx = r.CenterX(isl.z) + isl.offset * r.HalfWidth(isl.z), rad = isl.radius; float cell = Mathf.Min(s.cell, 9f); int n = Mathf.CeilToInt(rad * rad * 3.4f / (cell * cell) * s.chance);
            for (int i = 0; i < n; i++)
            {
                float a = R() * 6.283f, q = Mathf.Sqrt(R()) * rad * 1.05f, x = cx + Mathf.Cos(a) * q, z = isl.z + Mathf.Sin(a) * q, y = r.TerrainHeight(x, z), above = y - r.WaterHeight(z) + r.Swell(z), sc = Mathf.Lerp(s.scaleMin, s.scaleMax, R()) * (l.radius[0] > 6f ? .78f : 1f), yaw = R() * 360f; var p = new Vector3(x, y, z);
                if (above < s.aboveMin || above > s.aboveMax || Blocked(clear, p)) continue; float slope = Mathf.Abs(r.TerrainHeight(x + 1f, z) - y) + Mathf.Abs(r.TerrainHeight(x, z + 1f) - y); if (slope > 1.3f) continue;
                p.y -= s.sink * sc + slope * 0.25f; found.Add(new Item { m = Matrix4x4.TRS(p, Quaternion.Euler(0f, yaw, 0f), Vector3.one * sc), p = p, reach = 1f });
            }
        }

        public void Draw(Vector3 cam)
        {
            if (camera == null) camera = Camera.main; if (camera == null) return;
            GeometryUtility.CalculateFrustumPlanes(camera, planes); int triangles = 0; float detail2 = detail * detail;
            for (int li = 0; li < layers.Count; li++)
            {
                var l = layers[li]; var s = l.s; int lods = s.lods; float dMax = lods == 1 ? s.d0 : lods == 2 ? s.d1 : s.d2, max2 = dMax * dMax, a2 = s.d0 * s.d0 * detail2, b2 = s.d1 * s.d1 * detail2, rad = l.radius[0] * 1.2f;
                int c0 = Mathf.Clamp((int)((cam.z - dMax - z0) / ChunkLength), 0, chunks), c1 = Mathf.Clamp((int)((cam.z + dMax - z0) / ChunkLength) + 1, 0, chunks); for (int i = 0; i < lods; i++) l.count[i] = 0;
                // From near to far so hidden pixels are rejected early.
                bool ahead = camera.transform.forward.z >= 0f;
                for (int q = c0; q < c1; q++)
                {
                    int c = ahead ? q : c1 - 1 - (q - c0);
                    for (int i = l.start[c], end = l.start[c + 1]; i < end; i++)
                    {
                        ref var it = ref l.items[i]; float dx = it.p.x - cam.x, dy = it.p.y - cam.y, dz = it.p.z - cam.z, d = dx * dx + dy * dy + dz * dz; float far2 = max2 * it.reach * it.reach; if (d > far2) continue; float r = s.shadow && d < 4900f ? rad + 14f : rad; bool seen = true;
                        for (int k = 0; k < 4; k++) if (planes[k].normal.x * it.p.x + planes[k].normal.y * it.p.y + planes[k].normal.z * it.p.z + planes[k].distance < -r) { seen = false; break; }
                        if (!seen) continue; int lod = d < a2 || lods == 1 ? 0 : d < b2 || lods == 2 ? 1 : 2; int n = l.count[lod]; var buf = l.buffer[lod]; if (n == buf.Length) { Array.Resize(ref buf, n * 2); l.buffer[lod] = buf; }
                        buf[n] = it.m; if (d > far2 * .74f) { float k = Mathf.Clamp01((1f - Mathf.Sqrt(d / far2)) / .14f); for (int e = 0; e < 12; e++) if ((e & 3) != 3) buf[n][e] *= k; }
                        l.count[lod] = n + 1;
                    }
                }
                for (int i = 0; i < lods; i++) triangles += l.count[i] * l.size[i];
                for (int i = 0; i < lods; i++) for (int from = 0; from < l.count[i]; from += Batch) Graphics.RenderMeshInstanced(i == 0 ? l.near : l.far, l.meshes[i], 0, l.buffer[i], Mathf.Min(Batch, l.count[i] - from), from);
            }
            Triangles = triangles; detail = Mathf.MoveTowards(detail, triangles > Budget ? .5f : triangles < Budget * .86f ? 1f : detail, settle-- > 0 ? .1f : Time.deltaTime * .12f);
        }
    }
}
