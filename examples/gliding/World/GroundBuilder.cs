using System.Threading.Tasks;
using Example.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Example.World
{
    /// <summary>Builds the meshes for land, water, sea, sea of clouds and distant mountains from LandForm. Vertices are computed in parallel.</summary>
    public static class GroundBuilder
    {
        const int ChunkRows = 44;

        // ---------- land ----------
        struct Paint { public Color mud, sand, grassA, grassB, forest; public float sandTop, forestFrom; }
        static Paint Of(WorldLook l, int world) => new Paint { mud = WorldLook.Hex(l.mud), sand = WorldLook.Hex(l.sand), grassA = WorldLook.Hex(l.grassA), grassB = WorldLook.Hex(l.grassB), forest = WorldLook.Hex(l.forest), sandTop = world == WorldIds.SunsetBay ? 2.6f : world == WorldIds.CloudLake ? 0.9f : 1.1f, forestFrom = world == WorldIds.SunsetBay ? 60f : 22f };

        static Color32 Tint(in Paint p, float above, float off, float x, float z)
        {
            float n = Mathf.PerlinNoise(x * 0.055f + 50f, z * 0.055f + 50f), m = Mathf.PerlinNoise(x * 0.19f + 9f, z * 0.19f + 90f), a = above + (m - 0.5f) * 0.9f;
            Color c = Color.Lerp(p.grassA, p.grassB, Mathf.Clamp01(n * 1.7f - 0.35f)); c = Color.Lerp(c, p.forest, Mathf.SmoothStep(0f, 1f, (off - p.forestFrom + (n - 0.5f) * 24f) / 26f));
            c = Color.Lerp(p.sand, c, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(p.sandTop * 0.45f, p.sandTop, a))); c = Color.Lerp(p.mud, c, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(-0.1f, p.sandTop * 0.4f, a)));
            if (above < 0f) c *= Mathf.Lerp(1f, 0.55f, -above * 0.4f);
            c.a = Mathf.Lerp(0.72f, 1f, m); return c;
        }

        public static void Terrain(WorldParts parts, LandForm f, WorldLook look, Material mat)
        {
            var paint = Of(look, f.world); int cols = LandForm.Cols, chunks = Mathf.CeilToInt((f.rows - 1f) / ChunkRows);
            var v = new Vector3[chunks * 2][]; var n = new Vector3[chunks * 2][]; var c = new Color32[chunks * 2][];
            Parallel.For(0, chunks * 2, q =>
            {
                int side = q & 1, r0 = (q >> 1) * ChunkRows, rc = Mathf.Min(f.rows - 1, r0 + ChunkRows) - r0 + 1; var vv = v[q] = new Vector3[rc * cols]; var nn = n[q] = new Vector3[vv.Length]; var cc = c[q] = new Color32[vv.Length];
                for (int i = 0; i < rc; i++) for (int k = 0; k < cols; k++) { int e = i * cols + k; var p = f.Point(side, r0 + i, k); vv[e] = p; nn[e] = f.Normal(side, r0 + i, k); cc[e] = Tint(paint, p.y - f.level[r0 + i], LandForm.Off[k], p.x, p.z); }
            });
            var tri = new int[(ChunkRows) * (cols - 1) * 6];
            for (int q = 0; q < chunks * 2; q++)
            {
                int rc = v[q].Length / cols, side = q & 1, t = 0; if (rc < 2) continue;
                for (int i = 0; i < rc - 1; i++) for (int k = 0; k < cols - 1; k++) { int a = i * cols + k, b = a + 1, d = a + cols, e = d + 1; tri[t++] = a; tri[t++] = side == 0 ? b : d; tri[t++] = side == 0 ? d : b; tri[t++] = b; tri[t++] = side == 0 ? e : d; tri[t++] = side == 0 ? d : e; }
                var full = parts.Place("Land", Make(parts, v[q], n[q], c[q], tri, t), mat);
                if (rc == ChunkRows + 1) { Vector3[] v2 = Thin(v[q], cols), n2 = Thin(n[q], cols); var c2 = Thin(c[q], cols); parts.Steps(full, parts.Place("Far land", Make(parts, v2, n2, c2, tri, t / 2), mat), parts.Place("Very far land", Make(parts, Thin(v2, cols), Thin(n2, cols), Thin(c2, cols), tri, t / 4), mat), f.z[(q >> 1) * ChunkRows], f.z[(q >> 1) * ChunkRows + ChunkRows]); }
            }
            foreach (var isl in f.route.Mission.islands) Island(parts, f, isl, paint, mat);
        }

        static void Island(WorldParts parts, LandForm f, SpotDefinition isl, Paint paint, Material mat)
        {
            var r = f.route; float R = isl.radius * 1.5f; int s = Mathf.Clamp(Mathf.CeilToInt(R * 2f / 1.9f), 12, 70), w = s + 1; float cx = r.CenterX(isl.z) + isl.offset * r.HalfWidth(isl.z), step = R * 2f / s;
            var v = new Vector3[w * w]; var n = new Vector3[v.Length]; var c = new Color32[v.Length]; var tri = new int[s * s * 6];
            Parallel.For(0, w, i => { for (int k = 0; k < w; k++) { float x = cx - R + k * step, z = isl.z - R + i * step, d = 0.6f; int e = i * w + k; v[e] = new Vector3(x, r.TerrainHeight(x, z), z); n[e] = new Vector3(r.TerrainHeight(x - d, z) - r.TerrainHeight(x + d, z), 2f * d, r.TerrainHeight(x, z - d) - r.TerrainHeight(x, z + d)).normalized; c[e] = Tint(paint, v[e].y - r.WaterHeight(z) + r.Swell(z), 0f, x, z); } });
            int t = 0; for (int i = 0; i < s; i++) for (int k = 0; k < s; k++) { int a = i * w + k; tri[t++] = a; tri[t++] = a + w; tri[t++] = a + 1; tri[t++] = a + 1; tri[t++] = a + w; tri[t++] = a + w + 1; }
            parts.Place("Island", Make(parts, v, n, c, tri, t), mat);
        }
        /// <summary>Takes only the even rows; the first and last rows stay so the joins between chunks are tight.</summary>
        static T[] Thin<T>(T[] a, int cols) { int rows = (a.Length / cols + 1) / 2; var o = new T[rows * cols]; for (int i = 0; i < rows; i++) System.Array.Copy(a, i * 2 * cols, o, i * cols, cols); return o; }
        static Mesh Make(WorldParts parts, Vector3[] v, Vector3[] n, Color32[] c, int[] tri, int count)
        {
            var m = parts.Own(new Mesh { name = "Surface" }); m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetTriangles(tri, 0, count, 0); m.UploadMeshData(true); return m;
        }

        // ---------- water ----------
        const float SwiftRate = 2.6f; // speed multiplier in rapids
        // Number of water columns: dense only in chunks containing a waterfall lip. Elsewhere every row is flat, so the joins do not crack.
        const int WaterCols = 13, LipCols = 97;

        public static void Water(WorldParts parts, LandForm f, WorldLook look, WorldAssets assets, float until)
        {
            var r = f.route; int last = f.RowAt(until), rows = last + 1; float zMin = f.z[0], zMax = f.z[last];
            float W(int i) => f.half[i] + 13f + r.Swell(f.z[i]) * 2.2f;
            // Depth map: smooth water edges and foam that do not depend on mesh density.
            const int MW = 128; int mh = Mathf.Min(2048, Mathf.NextPowerOfTwo(Mathf.CeilToInt((zMax - zMin) / 2.2f))); var depth = new ushort[MW * mh];
            Parallel.For(0, mh, j =>
            {
                float z = Mathf.Lerp(zMin, zMax, (j + 0.5f) / mh); int i = Mathf.Min(rows - 2, f.RowAt(z)); float t = Mathf.InverseLerp(f.z[i], f.z[i + 1], z), c = Mathf.Lerp(f.center[i], f.center[i + 1], t), w = Mathf.Lerp(W(i), W(i + 1), t), wl = r.WaterHeight(z), lv = Mathf.Lerp(f.level[i], f.level[i + 1], t), h = Mathf.Lerp(f.half[i], f.half[i + 1], t);
                for (int k = 0; k < MW; k++) { float x = c + ((k + 0.5f) / MW * 2f - 1f) * w, off = Mathf.Abs(x - c) - h; depth[j * MW + k] = Mathf.FloatToHalf(wl - f.Height(x, z, off, x < c ? 0 : 1, lv)); }
            });
            var map = parts.Own(new Texture2D(MW, mh, TextureFormat.RHalf, false, true) { name = "Depth map", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear }); map.SetPixelData(depth, 0); map.Apply(false, true);
            var mat = parts.Own(new Material(assets.water)); look.PaintWater(mat); mat.SetTexture("_Map", map);

            var arc = new float[rows]; var falls = new float[rows]; var foot = new float[rows]; var swift = new float[rows]; var normal = new Vector3[rows]; float maxSwell = 0.6f; foreach (var s in r.Mission.segments) maxSwell = Mathf.Max(maxSwell, s.swell);
            for (int i = 0; i < rows; i++)
            {
                float z = f.z[i], d = 0.3f;
                float slope = (r.WaterHeight(z + d) - r.WaterHeight(z - d)) / (2f * d); normal[i] = new Vector3(0f, 1f, -slope).normalized; int a = Mathf.Max(0, i - 3), b = Mathf.Min(rows - 1, i + 3); float baseSlope = (f.level[a] - f.level[b]) / Mathf.Max(0.1f, f.z[b] - f.z[a]);
                falls[i] = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.06f, 1.1f, -slope)); swift[i] = Mathf.Clamp01(baseSlope * 11f + 0.05f);
                foreach (var fl in r.Falls) { float to = fl.z - z, after = z - fl.z - RouteProfile.FallsLength; if (to > 0f) swift[i] = Mathf.Max(swift[i], 1f - to / 45f); foot[i] = Mathf.Max(foot[i], after > -2f && after < 34f ? Mathf.Clamp01(1.15f - after / 34f) : 0f); if (after > 0f) swift[i] = Mathf.Max(swift[i], 1f - after / 60f); }
            }
            // Current length is measured in travel time: in rapids the distance is divided by the speed. The shader just shifts
            // everything at the same rate; a different rate per vertex would squash the texture more and more over time.
            for (int i = 1; i < rows; i++) arc[i] = arc[i - 1] + new Vector2(f.z[i] - f.z[i - 1], f.level[i] - f.level[i - 1]).magnitude / Mathf.Lerp(1f, SwiftRate, (swift[i] + swift[i - 1]) * 0.5f);
            int cr = ChunkRows, chunks = Mathf.CeilToInt((rows - 1f) / cr); var tri = new int[cr * (LipCols - 1) * 6];
            var streams = System.Array.ConvertAll(r.Falls, fl => new FallStream(r, fl.z));
            for (int q = 0; q < chunks; q++)
            {
                int r0 = q * cr, rc = Mathf.Min(rows - 1, r0 + cr) - r0 + 1; if (rc < 2) continue;
                FallStream lip = null; foreach (var st in streams) if (f.z[r0 + rc - 1] > st.lip - Effects.LipReach && f.z[r0] < st.lip + FallStream.Tail) lip = st;
                int cols = lip != null ? LipCols : WaterCols; var v = new Vector3[rc * cols]; var n = new Vector3[v.Length]; var c = new Color32[v.Length]; var uv = new Vector4[v.Length];
                for (int i = 0; i < rc; i++)
                {
                    int g = r0 + i; float z = f.z[g], w = W(g), half = f.half[g], crest = Mathf.Clamp01(r.Swell(z) / maxSwell) * Mathf.Clamp01(maxSwell * 0.45f);
                    for (int k = 0; k < cols; k++)
                    {
                        // Near the lip, the height and foam come from the point already shifted by its curve.
                        int e = i * cols + k, s0 = g; float across = k / (cols - 1f) * 2f - 1f, lat = across * w, shift = lip != null ? Effects.LipShift(lip.lip, z, lat, half) : 0f, zs = z + shift, u = 0f;
                        if (shift != 0f) { s0 = Mathf.Min(rows - 2, f.RowAt(zs)); u = Mathf.InverseLerp(f.z[s0], f.z[s0 + 1], zs); }
                        int s1 = Mathf.Min(rows - 1, s0 + 1); float L(float[] a) => Mathf.Lerp(a[s0], a[s1], u);
                        v[e] = new Vector3(f.center[g] + lat, r.WaterHeight(zs), z); float side = 0f, foam = 0f, split = 0f; if (lip != null) lip.Sample(v[e].x, v[e].y, z, out side, out foam, out split);
                        // n.x is not used for lighting; it carries the curtain split (see Water.shader).
                        n[e] = Vector3.Lerp(normal[s0], normal[s1], u).normalized; n[e].x = split; c[e] = new Color(L(falls), Mathf.Max(L(foot), foam), L(swift), crest);
                        uv[e] = new Vector4(across * 0.5f + 0.5f, (z - zMin) / (zMax - zMin), lat + side, L(arc));
                    }
                }
                int t = 0; for (int i = 0; i < rc - 1; i++) for (int k = 0; k < cols - 1; k++) { int a = i * cols + k; tri[t++] = a; tri[t++] = a + cols; tri[t++] = a + 1; tri[t++] = a + 1; tri[t++] = a + cols; tri[t++] = a + cols + 1; }
                var full = parts.Place("Water", Make(parts, v, n, c, tri, t, uv), mat);
                if (rc == cr + 1) { Vector3[] v2 = Thin(v, cols), n2 = Thin(n, cols); var c2 = Thin(c, cols); var uv2 = Thin(uv, cols); parts.Steps(full, parts.Place("Far water", Make(parts, v2, n2, c2, tri, t / 2, uv2), mat), parts.Place("Very far water", Make(parts, Thin(v2, cols), Thin(n2, cols), Thin(c2, cols), tri, t / 4, Thin(uv2, cols)), mat), f.z[r0], f.z[r0 + cr]); }
            }
        }
        static Mesh Make(WorldParts parts, Vector3[] v, Vector3[] n, Color32[] c, int[] tri, int count, Vector4[] uv)
        { var m = parts.Own(new Mesh { name = "Water" }); m.SetVertices(v); m.SetNormals(n); m.SetColors(c); m.SetUVs(0, uv); m.SetTriangles(tri, 0, count, 0); m.UploadMeshData(true); return m; }

        /// <summary>The open sea follows the camera at a fixed height.</summary>
        public static Transform Ocean(WorldParts parts, WorldLook look, WorldAssets assets)
        {
            const int A = 48; float[] rad = { 0f, 40f, 110f, 240f, 480f, 900f, 1550f }; var v = new Vector3[rad.Length * (A + 1)]; var n = new Vector3[v.Length]; var c = new Color32[v.Length]; var uv = new Vector4[v.Length]; var tri = new int[(rad.Length - 1) * A * 6]; int t = 0;
            for (int j = 0; j < rad.Length; j++) for (int k = 0; k <= A; k++) { int e = j * (A + 1) + k; float a = k * Mathf.PI * 2f / A; v[e] = new Vector3(Mathf.Cos(a) * rad[j], 0f, Mathf.Sin(a) * rad[j]); n[e] = Vector3.up; c[e] = new Color(0f, 0f, 0f, 0f); uv[e] = new Vector4(.5f, .5f, v[e].x, v[e].z); if (j < rad.Length - 1 && k < A) { tri[t++] = e; tri[t++] = e + 1; tri[t++] = e + A + 1; tri[t++] = e + 1; tri[t++] = e + A + 2; tri[t++] = e + A + 1; } }
            var map = parts.Own(new Texture2D(1, 1, TextureFormat.RHalf, false, true)); map.SetPixelData(new[] { Mathf.FloatToHalf(9f) }, 0); map.Apply(false, true); var mat = parts.Own(new Material(assets.water)); look.PaintWater(mat); mat.SetTexture("_Map", map);
            return parts.Place("Sea", Make(parts, v, n, c, tri, t, uv), mat).transform;
        }

        /// <summary>A sea of clouds on both sides of the valley, flowing down along the waterfalls.</summary>
        public static void CloudSea(WorldParts parts, LandForm f, Material mat, float raise)
        {
            float[] off = { 24f, 36f, 50f, 66f, 84f, 110f, 145f, 190f, 250f, 330f, 440f, 600f, 850f }; const float Step = 14f; float z0 = -160f, z1 = f.route.Length + 900f; int rows = Mathf.CeilToInt((z1 - z0) / Step) + 1, cols = off.Length, per = 24; var level = new float[rows];
            for (int i = 0; i < rows; i++) { float s = 0f; for (int k = -5; k <= 5; k++) s += Level(f, z0 + i * Step + k * 11f); level[i] = s / 11f + raise; }
            var tri = new int[per * (cols - 1) * 6];
            for (int side = 0; side < 2; side++) for (int q = 0; q * per < rows - 1; q++)
            {
                int rc = Mathf.Min(rows - 1, q * per + per) - q * per + 1; var v = new Vector3[rc * cols]; var c = new Color32[v.Length];
                for (int i = 0; i < rc; i++) for (int k = 0; k < cols; k++)
                {
                    float z = z0 + (q * per + i) * Step, zc = Mathf.Clamp(z, 0f, f.route.Length), sg = side == 0 ? -1f : 1f, x = f.route.CenterX(zc) + sg * (f.route.HalfWidth(zc) + off[k]), y = level[q * per + i] - 5f * Mathf.InverseLerp(80f, 24f, off[k]); int e = i * cols + k; v[e] = new Vector3(x, y, z);
                    float ground = off[k] < 290f && f.Sample(side, off[k], z, out var p, out _, out _) ? p.y : y - 40f; c[e] = new Color(Mathf.InverseLerp(24f, 120f, off[k]), 0f, 0f, Mathf.Clamp01((y - ground + 3f) / 13f) * Mathf.InverseLerp(22f, 44f, off[k]));
                }
                int t = 0; for (int i = 0; i < rc - 1; i++) for (int k = 0; k < cols - 1; k++) { int a = i * cols + k; tri[t++] = a; tri[t++] = a + cols; tri[t++] = a + 1; tri[t++] = a + 1; tri[t++] = a + cols; tri[t++] = a + cols + 1; }
                var m = Make(parts, v, v, c, tri, t); var b = m.bounds; b.Expand(new Vector3(0f, 40f, 0f)); m.bounds = b; parts.Place("Sea of clouds", m, mat);
            }
        }
        static float Level(LandForm f, float z) => f.route.WaterHeight(z) - f.route.Swell(z);

        // ---------- distant mountains ----------
        /// <summary>Three layers of silhouettes around the camera, split into eight sectors so those off screen are not drawn.</summary>
        public static Transform Backdrop(WorldParts parts, WorldLook look, int world, bool home, float seed, Material mat)
        {
            var root = new GameObject("Distant mountains").transform; root.SetParent(parts.root, false); const int Sectors = 8, Seg = 110; float[] radius = { 1180f, 900f, 640f }, melt = world == WorldIds.MorningRiver || home ? new[] { .66f, .44f, .2f } : world == WorldIds.CloudLake ? new[] { .56f, .34f, .14f } : new[] { .4f, .34f, .2f }; string[] tint = { look.ridgeFar, look.ridgeMid, look.ridgeNear };
            float P(float a, float b) => Mathf.PerlinNoise(a + 200f + seed, b + 60f);
            float Height(int layer, float deg)
            {
                float a = deg / 360f, wrap = Mathf.Min(1f, Mathf.Min(deg, 360f - deg) / 0.01f), n = P(a * 14f, layer * 9f), m = P(a * 44f, layer * 7f + 3f), fine = P(a * 420f, layer * 5f); float ahead = Mathf.Abs(Mathf.DeltaAngle(deg, look.sun.x)); wrap *= 1f;
                if (world == WorldIds.CloudLake && !home)
                {
                    float tower = 0f; for (int k = 0; k < 3; k++) { float cell = a * (30f + k * 13f) + layer * 3.3f + k * 0.37f, id = Mathf.Floor(cell), u = cell - id - .5f, h = Mathf.PerlinNoise(id * 7.31f + k * 31f + layer * 11f, 3.7f + seed), w = Mathf.Lerp(.2f, .46f, Mathf.PerlinNoise(id * 3.7f, 8.8f)); float prof = 1f - Mathf.Pow(Mathf.Clamp01(Mathf.Abs(u + (m - .5f) * .16f) / w), Mathf.Lerp(1.9f, 4.4f, h)); tower = Mathf.Max(tower, prof * Mathf.Clamp01(h * 2.3f - .62f)); }
                    return (-30f + tower * (210f - layer * 34f) + n * 26f + fine * 9f + m * 16f) * (layer == 0 ? 1.25f : 1f);
                }
                if (world == WorldIds.SunsetBay && !home)
                {
                    float gap = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(16f + layer * 9f, 40f + layer * 12f, ahead)); float volcano = layer == 0 ? 255f * Mathf.Pow(Mathf.Clamp01(1f - Mathf.Abs(Mathf.DeltaAngle(deg, look.sun.x + 29f)) / 21f), 1.9f) : 0f; if (volcano > 196f) volcano = 196f - (volcano - 196f) * .12f; volcano += volcano > 20f ? (m - .5f) * 16f : 0f;
                    return Mathf.Max(volcano, Mathf.Max(-45f, Mathf.Lerp(-160f, (n - .44f) * (420f - layer * 60f) + m * 14f, gap))) + fine * 3.5f;
                }
                float ridge = 1f - Mathf.Abs(P(a * 22f, layer * 13f) - .5f) * 2f; return 26f + n * (190f - layer * 42f) + ridge * 40f + m * 22f + fine * (6f + layer * 2f) - (home ? 40f : 0f);
            }
            for (int s = 0; s < Sectors; s++)
            {
                var v = new Vector3[3 * (Seg + 1) * 3]; var c = new Color32[v.Length]; var tri = new int[3 * Seg * 12]; int t = 0, e = 0;
                for (int layer = 0; layer < 3; layer++)
                {
                    Color top = WorldLook.Hex(tint[layer]);
                    for (int i = 0; i <= Seg; i++)
                    {
                        float deg = (s + i / (float)Seg) * 360f / Sectors, r = deg * Mathf.Deg2Rad, h = Height(layer, Mathf.Repeat(deg, 360f)) * radius[layer] / 900f; var d = new Vector3(Mathf.Sin(r), 0f, Mathf.Cos(r)) * radius[layer]; Color up = top, lo = top; up.a = melt[layer]; lo.a = Mathf.Lerp(melt[layer], 1f, .75f); if (world != WorldIds.MorningRiver && !home) { float sunk = 1f - Mathf.SmoothStep(0f, 1f, (h - 6f) / 34f); up.a = Mathf.Lerp(up.a, 1f, sunk); lo.a = Mathf.Lerp(lo.a, 1f, sunk); } /* sinking ridges melt into the horizon */ Color bot = top; bot.a = 1f;
                        v[e] = d + Vector3.up * h; c[e++] = up; v[e] = d + Vector3.up * Mathf.Min(h - 1f, 14f); c[e++] = lo; v[e] = d + Vector3.down * 260f; c[e++] = bot;
                        if (i < Seg) { int a = e - 3; for (int k = 0; k < 2; k++) { tri[t++] = a + k; tri[t++] = a + k + 3; tri[t++] = a + k + 1; tri[t++] = a + k + 1; tri[t++] = a + k + 3; tri[t++] = a + k + 4; } }
                    }
                }
                var m = parts.Own(new Mesh { name = "Distant mountains" }); m.SetVertices(v); m.SetColors(c); m.SetTriangles(tri, 0); m.UploadMeshData(true); parts.Place("Sector", m, mat, default, false, root);
            }
            return root;
        }
    }
}
