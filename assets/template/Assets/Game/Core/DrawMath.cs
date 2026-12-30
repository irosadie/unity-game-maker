using System;
using UnityEngine;

namespace __NS__.Core
{
    /// <summary>
    /// Formulas for drawing less: what the camera sees, when a simpler model is good enough, how many objects a pool needs, how large lightmaps get.
    /// Metres, seconds, degrees when the name says so. Derivations and pitfalls are in references/performance.md of the unity-game-maker skill.
    /// </summary>
    public static class DrawMath
    {
        static float Half(float verticalFovDegrees) => Mathf.Tan(verticalFovDegrees * 0.5f * Mathf.Deg2Rad);

        // ---------- frustum culling ----------
        /// <summary>Is a sphere (partly) in view? From the angles of the picture, without the engine's planes. A sphere near a corner may count as visible; it never hides one that is.</summary>
        public static bool SphereVisible(Vector3 eye, Quaternion look, float verticalFovDegrees, float aspect, float near, float far, Vector3 centre, float radius)
        {
            Vector3 p = Quaternion.Inverse(look) * (centre - eye); if (p.z + radius < near || p.z - radius > far) return false;
            float up = verticalFovDegrees * 0.5f * Mathf.Deg2Rad, side = Mathf.Atan(Half(verticalFovDegrees) * aspect);
            return Mathf.Abs(p.y) * Mathf.Cos(up) - p.z * Mathf.Sin(up) <= radius && Mathf.Abs(p.x) * Mathf.Cos(side) - p.z * Mathf.Sin(side) <= radius;
        }
        /// <summary>Share of evenly scattered surroundings that is in view: horizontal angle / 360.</summary>
        public static float ShareInView(float verticalFovDegrees, float aspect) => Mathf.Atan(Half(verticalFovDegrees) * aspect) * Mathf.Rad2Deg / 180f;
        /// <summary>Distance at which squared exponential fog leaves this share of an object. Beyond it nothing needs to be drawn.</summary>
        public static float FogEnd(float density, float left = 0.003f) => Mathf.Sqrt(-Mathf.Log(left)) / density;
        /// <summary>How far a shadow reaches. Objects this far outside the view must still exist, or their shadow pops in.</summary>
        public static float ShadowReach(float height, float sunElevationDegrees) => height / Mathf.Tan(Mathf.Max(1f, sunElevationDegrees) * Mathf.Deg2Rad);
        /// <summary>Most pieces of a long path that can be in view at once. Pieces do not start at the camera, hence + 1.</summary>
        public static int PiecesInView(float ahead, float behind, float pieceLength) => Mathf.CeilToInt((ahead + behind) / pieceLength) + 1;

        // ---------- level of detail ----------
        /// <summary>Height on screen, 1 = the whole picture. This is what LODGroup compares with its thresholds. size = LODGroup.size x the largest scale.</summary>
        public static float ScreenHeight(float size, float distance, float verticalFovDegrees, float lodBias = 1f) => size * lodBias / (2f * distance * Half(verticalFovDegrees));
        /// <summary>The same the other way round: where an object of this size reaches this height.</summary>
        public static float DistanceAtHeight(float size, float screenHeight, float verticalFovDegrees, float lodBias = 1f) => size * lodBias / (2f * screenHeight * Half(verticalFovDegrees));
        /// <summary>Pixels that a length covers. For a simplified model: length = the largest distance between its surface and the original.</summary>
        public static float Pixels(float length, float distance, float verticalFovDegrees, int screenHeight) => ScreenHeight(length, distance, verticalFovDegrees) * screenHeight;
        /// <summary>From here on a deviation of error metres is smaller than this many pixels, so the switch cannot be seen.</summary>
        public static float DistanceForError(float error, float pixels, float verticalFovDegrees, int screenHeight) => error * screenHeight / (2f * pixels * Half(verticalFovDegrees));
        /// <summary>Triangles worth drawing for a round object: its disc on screen, front and back. Smaller triangles than about 16 pixels cost the GPU more than they show.</summary>
        public static int TriangleBudget(float screenHeight, int pixelsHigh, float pixelsPerTriangle = 16f)
        {
            float d = Mathf.Min(screenHeight, 1f) * pixelsHigh; return Mathf.CeilToInt(2f * Mathf.PI * 0.25f * d * d / pixelsPerTriangle);
        }

        // ---------- pools ----------
        /// <summary>Objects alive at once = made per second x seconds they live, plus the largest burst.</summary>
        public static int PoolSize(float perSecond, float lifetime, int burst = 0) => Mathf.CeilToInt(perSecond * lifetime) + burst;
        /// <summary>Rows of objects at a fixed spacing that fit in a window which moves along the path.</summary>
        public static int RowsInWindow(float ahead, float behind, float spacing) => Mathf.FloorToInt((ahead + behind) / spacing) + 1;

        // ---------- baked light ----------
        public static float LightmapTexels(float area, float texelsPerMeter) => area * texelsPerMeter * texelsPerMeter;
        /// <summary>fill = share of a map that is really used; islands need space between them. 0.6 to 0.75 is normal.</summary>
        public static int LightmapCount(float texels, int size, float fill = 0.65f) => Mathf.CeilToInt(texels / ((float)size * size * fill));
        /// <summary>Size on the GPU. ASTC 6x6 = 3.56 bits per pixel (Android and iOS lightmaps), BC6H = 8 (Mac, PC). Mipmaps add a third.</summary>
        public static float Megabytes(int width, int height, float bitsPerPixel, bool mipmaps = true) => (float)((double)width * height * bitsPerPixel / 8.0 * (mipmaps ? 4.0 / 3.0 : 1.0) / 1048576.0);
    }
}
