using System;
using System.Collections.Generic;
using UnityEngine;

namespace Example.Core.Art
{
    /// <summary>
    /// Builds smooth organic meshes from signed distance functions (surface nets). Shapes are merged with
    /// Sdf.Smooth so the joins of body, cheeks and ears look like clay, not glued-on spheres.
    /// Colours are written to vertex colours and used by the Example/Toon shader.
    /// </summary>
    public static class SdfMesher
    {
        /// <param name="resolution">Number of cells along the longest side. 24-32 small objects, 48-64 main characters.</param>
        public static Mesh Build(string name, Bounds bounds, int resolution, Func<Vector3, float> sdf, Func<Vector3, Vector3, Color> color)
        {
            float cell = Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y, bounds.size.z)) / resolution;
            int nx = Mathf.CeilToInt(bounds.size.x / cell) + 3, ny = Mathf.CeilToInt(bounds.size.y / cell) + 3, nz = Mathf.CeilToInt(bounds.size.z / cell) + 3;
            Vector3 origin = bounds.min - Vector3.one * cell;
            var field = new float[nx * ny * nz];
            int Id(int x, int y, int z) => x + nx * (y + ny * z);
            for (int z = 0; z < nz; z++) for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++)
                field[Id(x, y, z)] = sdf(origin + new Vector3(x, y, z) * cell);

            var index = new int[field.Length];
            var verts = new List<Vector3>();
            for (int z = 0; z < nz - 1; z++) for (int y = 0; y < ny - 1; y++) for (int x = 0; x < nx - 1; x++)
            {
                index[Id(x, y, z)] = -1;
                Vector3 sum = Vector3.zero; int count = 0;
                for (int e = 0; e < 12; e++)
                {
                    Vector3Int a = EdgeA[e], b = EdgeB[e];
                    float fa = field[Id(x + a.x, y + a.y, z + a.z)], fb = field[Id(x + b.x, y + b.y, z + b.z)];
                    if (fa < 0f == fb < 0f) continue;
                    sum += Vector3.Lerp(a, b, fa / (fa - fb)); count++;
                }
                if (count == 0) continue;
                index[Id(x, y, z)] = verts.Count;
                verts.Add(origin + (new Vector3(x, y, z) + sum / count) * cell);
            }

            var tris = new List<int>();
            void Quad(int a, int b, int c, int d, bool flip)
            {
                if (a < 0 || b < 0 || c < 0 || d < 0) return;
                if (flip) { tris.Add(a); tris.Add(c); tris.Add(b); tris.Add(a); tris.Add(d); tris.Add(c); }
                else { tris.Add(a); tris.Add(b); tris.Add(c); tris.Add(a); tris.Add(c); tris.Add(d); }
            }
            for (int z = 1; z < nz - 1; z++) for (int y = 1; y < ny - 1; y++) for (int x = 1; x < nx - 1; x++)
            {
                bool inside = field[Id(x, y, z)] < 0f;
                if (inside != field[Id(x + 1, y, z)] < 0f) Quad(index[Id(x, y - 1, z - 1)], index[Id(x, y, z - 1)], index[Id(x, y, z)], index[Id(x, y - 1, z)], !inside);
                if (inside != field[Id(x, y + 1, z)] < 0f) Quad(index[Id(x - 1, y, z - 1)], index[Id(x - 1, y, z)], index[Id(x, y, z)], index[Id(x, y, z - 1)], !inside);
                if (inside != field[Id(x, y, z + 1)] < 0f) Quad(index[Id(x - 1, y - 1, z)], index[Id(x, y - 1, z)], index[Id(x, y, z)], index[Id(x - 1, y, z)], !inside);
            }

            var normals = new Vector3[verts.Count]; var colors = new Color[verts.Count];
            float h = cell * 0.5f;
            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 p = verts[i];
                Vector3 g = new Vector3(
                    sdf(p + Vector3.right * h) - sdf(p - Vector3.right * h),
                    sdf(p + Vector3.up * h) - sdf(p - Vector3.up * h),
                    sdf(p + Vector3.forward * h) - sdf(p - Vector3.forward * h));
                normals[i] = g.sqrMagnitude > 1e-12f ? g.normalized : Vector3.up;
                verts[i] = p - normals[i] * Mathf.Clamp(sdf(p), -cell * 0.5f, cell * 0.5f); // pull onto the true surface
                colors[i] = color(verts[i], normals[i]);
            }
            var mesh = new Mesh { name = name };
            if (verts.Count > 65000) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.SetVertices(verts); mesh.SetNormals(normals); mesh.SetColors(colors); mesh.SetTriangles(tris, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        static readonly Vector3Int[] EdgeA =
        {
            new Vector3Int(0,0,0), new Vector3Int(0,1,0), new Vector3Int(0,0,1), new Vector3Int(0,1,1),
            new Vector3Int(0,0,0), new Vector3Int(1,0,0), new Vector3Int(0,0,1), new Vector3Int(1,0,1),
            new Vector3Int(0,0,0), new Vector3Int(1,0,0), new Vector3Int(0,1,0), new Vector3Int(1,1,0)
        };
        static readonly Vector3Int[] EdgeB =
        {
            new Vector3Int(1,0,0), new Vector3Int(1,1,0), new Vector3Int(1,0,1), new Vector3Int(1,1,1),
            new Vector3Int(0,1,0), new Vector3Int(1,1,0), new Vector3Int(0,1,1), new Vector3Int(1,1,1),
            new Vector3Int(0,0,1), new Vector3Int(1,0,1), new Vector3Int(0,1,1), new Vector3Int(1,1,1)
        };
    }

    /// <summary>Base shapes. Negative = inside.</summary>
    public static class Sdf
    {
        public static float Sphere(Vector3 p, Vector3 c, float r) => (p - c).magnitude - r;
        public static float Ellipsoid(Vector3 p, Vector3 c, Vector3 r)
        {
            p -= c;
            var a = new Vector3(p.x / r.x, p.y / r.y, p.z / r.z);
            var b = new Vector3(a.x / r.x, a.y / r.y, a.z / r.z);
            float k0 = a.magnitude, k1 = b.magnitude;
            return k1 < 1e-5f ? -Mathf.Min(r.x, Mathf.Min(r.y, r.z)) : k0 * (k0 - 1f) / k1;
        }
        /// <summary>Capsule with a different radius at each end.</summary>
        public static float Capsule(Vector3 p, Vector3 a, Vector3 b, float ra, float rb)
        {
            Vector3 ab = b - a; float t = Mathf.Clamp01(Vector3.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
            return (p - (a + ab * t)).magnitude - Mathf.Lerp(ra, rb, t);
        }
        public static float RoundBox(Vector3 p, Vector3 c, Vector3 half, float r)
        {
            p -= c; var q = new Vector3(Mathf.Abs(p.x), Mathf.Abs(p.y), Mathf.Abs(p.z)) - half + Vector3.one * r;
            return Vector3.Max(q, Vector3.zero).magnitude + Mathf.Min(0f, Mathf.Max(q.x, Mathf.Max(q.y, q.z))) - r;
        }
        /// <summary>Smooth union; k = melt width in metres.</summary>
        public static float Smooth(float a, float b, float k)
        {
            float h = Mathf.Max(0f, k - Mathf.Abs(a - b)) / k;
            return Mathf.Min(a, b) - h * h * k * 0.25f;
        }
        public static float Cut(float a, float b, float k) => -Smooth(-a, b, k);
        public static Vector3 MirrorX(Vector3 p) => new Vector3(Mathf.Abs(p.x), p.y, p.z);
    }
}
