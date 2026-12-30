using System;
using UnityEngine;

namespace __NS__.Core
{
    /// <summary>
    /// What the numbers should be, written from the textbook formulas and never copied from the engine, so the audit compares two independent sources.
    /// Metres, seconds, radians unless the name says otherwise. Colours are linear.
    /// </summary>
    public static class GraphicsMath
    {
        // ---------- targets and tolerances of the audit ----------
        public const float TexelsPerMeter = 512f, TexelTolerance = 0.25f, FrameMs = 1000f / 60f, FootSlideMeters = 0.02f, BoneWeightTolerance = 0.001f, MotionTolerance = 0.01f, ShadowGapMeters = 0.05f, MemoryPerFrame = 1024f;

        // ---------- materials ----------
        /// <summary>n = 2c - 1, not yet normalised: its length tells whether the picture was decoded correctly.</summary>
        public static Vector3 DecodeNormal(Color c) => new Vector3(2f * c.r - 1f, 2f * c.g - 1f, 2f * c.b - 1f);
        public static float Alpha(float perceptualRoughness) => perceptualRoughness * perceptualRoughness;
        public static float Fresnel(float f0, float cos) => f0 + (1f - f0) * Mathf.Pow(1f - Mathf.Clamp01(cos), 5f);
        /// <summary>Light through a thin surface; view and light both point away from the surface.</summary>
        public static float Translucency(Vector3 view, Vector3 light, float power) => Mathf.Pow(Mathf.Max(0f, Vector3.Dot(view.normalized, -light.normalized)), power);

        /// <summary>Texture pixels per metre of one mesh, weighted by area. 0 when it has no usable uv.</summary>
        public static float TexelDensity(Mesh mesh, Matrix4x4 toWorld, Vector2 tiling, int width, int height)
        {
            var v = mesh.vertices; var uv = mesh.uv; if (uv.Length != v.Length) return 0f;
            double world = 0, pixels = 0; var t = mesh.triangles;
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = toWorld.MultiplyPoint3x4(v[t[i]]), b = toWorld.MultiplyPoint3x4(v[t[i + 1]]), c = toWorld.MultiplyPoint3x4(v[t[i + 2]]); Vector2 p = uv[t[i]], q = uv[t[i + 1]] - p, r = uv[t[i + 2]] - p;
                world += Vector3.Cross(b - a, c - a).magnitude * 0.5; pixels += Math.Abs((double)q.x * r.y - (double)q.y * r.x) * 0.5 * Math.Abs(tiling.x * tiling.y) * width * height;
            }
            return world > 1e-9 ? (float)Math.Sqrt(pixels / world) : 0f;
        }

        /// <summary>
        /// Which way green points in a normal map. A real surface has slopes without curl: d(slopeX)/dy = d(slopeY)/dx. With green the wrong way round that only holds after flipping it.
        /// Returns the curl as read divided by the curl after flipping: below 1 = OpenGL (Unity), above 1 = DirectX.
        /// </summary>
        public static float GreenDirection(Color[] pixels, int width, int height)
        {
            double asRead = 0, flipped = 0;
            Vector2 Slope(int x, int y) { var n = DecodeNormal(pixels[y * width + x]); float z = Mathf.Max(n.z, 0.15f); return new Vector2(-n.x / z, -n.y / z); }
            for (int y = 1; y < height - 1; y += 2) for (int x = 1; x < width - 1; x += 2)
            {
                float a = Slope(x, y + 1).x - Slope(x, y - 1).x, b = Slope(x + 1, y).y - Slope(x - 1, y).y; asRead += (a - b) * (a - b); flipped += (a + b) * (a + b);
            }
            return (float)(asRead / Math.Max(flipped, 1e-12));
        }

        // ---------- sky, light, reflections ----------
        /// <summary>Where a direction sits in a 2:1 sky picture. Unity's panorama runs the other way round, u = 0.5 - atan2(z, x) / 2pi; that is a convention, not an error.</summary>
        public static Vector2 SkyUv(Vector3 d) { d.Normalize(); return new Vector2(0.5f - Mathf.Atan2(d.z, d.x) / (2f * Mathf.PI), Mathf.Asin(Mathf.Clamp(d.y, -1f, 1f)) / Mathf.PI + 0.5f); }
        public static Vector3 SkyDirection(Vector2 uv)
        {
            float lat = (uv.y - 0.5f) * Mathf.PI, lon = (0.5f - uv.x) * 2f * Mathf.PI; return new Vector3(Mathf.Cos(lat) * Mathf.Cos(lon), Mathf.Sin(lat), Mathf.Cos(lat) * Mathf.Sin(lon));
        }
        /// <summary>Middle of the brightest part of the upper sky, weighted by brightness and by the area a pixel really covers.</summary>
        public static Vector3 SunInSky(Color[] px, int width, int height, out Color colour)
        {
            float top = 0f; for (int i = width * (height / 2); i < px.Length; i++) top = Mathf.Max(top, Mathf.Min(px[i].maxColorComponent, 60000f));
            Vector3 sum = Vector3.zero; Color light = Color.black;
            for (int y = height / 2; y < height; y++) for (int x = 0; x < width; x++)
            {
                var c = px[y * width + x]; if (c.maxColorComponent < top * 0.5f) continue;
                var d = SkyDirection(new Vector2((x + 0.5f) / width, (y + 0.5f) / height)); sum += d * (c.maxColorComponent * Mathf.Sqrt(Mathf.Max(0f, 1f - d.y * d.y))); light += c;
            }
            float m = Mathf.Max(light.maxColorComponent, 1e-5f); colour = new Color(light.r / m, light.g / m, light.b / m); return sum.normalized;
        }
        public static Vector3 Reflect(Vector3 d, Vector3 n) { n.Normalize(); return d - 2f * Vector3.Dot(d, n) * n; }
        /// <summary>Mirror image of a point in the plane dot(n, p) + d = 0.</summary>
        public static Vector3 Mirror(Vector3 p, Vector3 n, float d) { float l = n.magnitude; n /= l; d /= l; return p - 2f * (Vector3.Dot(n, p) + d) * n; }
        /// <summary>Width of a real soft shadow edge. A fixed filter does not follow this; that is a simplification, not an error.</summary>
        public static float Penumbra(float receiver, float blocker, float lightSize) => (receiver - blocker) / blocker * lightSize;
        /// <summary>Picture position of a world point for a projector or camera, from angles instead of matrices. False: behind it or outside the picture.</summary>
        public static bool Project(Vector3 at, Quaternion rotation, float verticalFov, float aspect, Vector3 world, out Vector2 uv)
        {
            Vector3 p = Quaternion.Inverse(rotation) * (world - at); uv = default; if (p.z <= 0f) return false;
            float half = Mathf.Tan(verticalFov * 0.5f * Mathf.Deg2Rad) * p.z; uv = new Vector2(p.x / (half * aspect), p.y / half) * 0.5f + new Vector2(0.5f, 0.5f);
            return uv.x >= 0f && uv.x <= 1f && uv.y >= 0f && uv.y <= 1f;
        }

        // ---------- motion ----------
        public static float ExpectedParticles(float rate, float lifetime) => rate * lifetime;
        public static int SpriteFrame(double seconds, double fps, int count) { long f = (long)Math.Floor(seconds * fps) % count; return (int)(f < 0 ? f + count : f); }
        /// <summary>How far a layer slides on the picture, in the units of the focal length.</summary>
        public static float ParallaxShift(float focal, float cameraMove, float distance) => focal * cameraMove / distance;
        public static float Smooth(float x, float target, float k, float dt) => Mathf.Lerp(x, target, 1f - Mathf.Exp(-k * dt));

        // ---------- camera and colour ----------
        /// <summary>Blur circle on the sensor, everything in metres. Zero exactly at the focus distance.</summary>
        public static float CircleOfConfusion(float aperture, float focal, float distance, float focus) => aperture * focal * Mathf.Abs(distance - focus) / distance / (focus - focal);
        public static float MotionBlurLength(float movePerFrame, float shutterDegrees) => movePerFrame * shutterDegrees / 360f;
        public static float BloomInput(float brightness, float threshold) => Mathf.Max(0f, brightness - threshold);
    }

    /// <summary>Measures how far a foot slides while it stands on the ground.</summary>
    public sealed class FootSlide
    {
        float lowest = float.MaxValue; Vector3 last, planted; bool any, down;
        public float Worst { get; private set; }
        public int Steps { get; private set; }
        public void Add(Vector3 foot, float dt)
        {
            lowest = Mathf.Min(lowest, foot.y); bool still = any && Mathf.Abs(foot.y - last.y) / dt < 0.15f, stands = still && foot.y < lowest + 0.02f;
            if (stands && !down) { planted = foot; Steps++; }
            if (stands) { var d = foot - planted; d.y = 0f; Worst = Mathf.Max(Worst, d.magnitude); }
            down = stands; last = foot; any = true;
        }
    }
}
