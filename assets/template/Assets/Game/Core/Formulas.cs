using System.Collections.Generic;
using UnityEngine;

namespace __NS__.Core
{
    /// <summary>
    /// Formulas that get reused. Units: meters, seconds, degrees when the name ends in Degrees, radians otherwise.
    /// Derivations and pitfalls are in references/math.md of the unity-game-maker skill.
    /// </summary>
    public static class Formulas
    {
        // ---------- Smoothing ----------

        /// <summary>The share of the difference closed within dt. Same result at 30, 60, and 120 fps. rate = per second.</summary>
        public static float Blend(float rate, float dt) => 1f - Mathf.Exp(-rate * dt);
        public static float Damp(float from, float to, float rate, float dt) => Mathf.Lerp(from, to, Blend(rate, dt));

        // ---------- Jumping ----------

        /// <summary>Upward speed that makes the peak exactly height.</summary>
        public static float JumpSpeed(float height, float gravity) => Mathf.Sqrt(2f * gravity * Mathf.Max(0f, height));
        /// <summary>Time in the air. drop is positive when landing lower than the takeoff point.</summary>
        public static float AirTime(float up, float gravity, float drop = 0f)
        {
            float root = up * up + 2f * gravity * drop;
            return root < 0f ? 0f : (up + Mathf.Sqrt(root)) / gravity; // 0 = never gets that high
        }

        // ---------- Braking ----------

        public static float StoppingDistance(float speed, float deceleration, float reaction = 0f) => speed * reaction + speed * speed / (2f * deceleration);
        /// <summary>Highest speed that can still come down to endSpeed within distance.</summary>
        public static float SafeSpeed(float distance, float deceleration, float endSpeed = 0f) =>
            Mathf.Sqrt(endSpeed * endSpeed + 2f * deceleration * Mathf.Max(0f, distance));
        /// <summary>Highest speed through a turn of the given radius with sideways acceleration sideways.</summary>
        public static float CornerSpeed(float radius, float sideways) => Mathf.Sqrt(Mathf.Max(0f, radius * sideways));

        // ---------- Steering ----------

        /// <summary>Wheel angle for a curvature (1/radius) at the rear axle.</summary>
        public static float WheelDegrees(float wheelbase, float curvature) => Mathf.Atan(wheelbase * curvature) * Mathf.Rad2Deg;
        /// <summary>Left and right wheel angles (Ackermann). Positive = right turn; the inner wheel is always sharper.</summary>
        public static (float left, float right) Ackermann(float steerDegrees, float wheelbase, float track)
        {
            if (Mathf.Abs(steerDegrees) < 0.01f) return (0f, 0f);
            float radius = wheelbase / Mathf.Tan(steerDegrees * Mathf.Deg2Rad); // signed
            return (Mathf.Atan(wheelbase / (radius + track / 2f)) * Mathf.Rad2Deg, Mathf.Atan(wheelbase / (radius - track / 2f)) * Mathf.Rad2Deg);
        }

        /// <summary>
        /// Curvature that brings the vehicle back to the path. side = meters right of the path, heading = radians turned to the right of it,
        /// direction = +1 forward, -1 reverse, settle = distance (m) until it is back on the path.
        /// </summary>
        public static float FollowCurvature(float path, float side, float heading, int direction, float settle)
        {
            float w = 4f / settle; // critical damping: k = w^2 and 2w
            return path - w * w * side - 2f * w * direction * heading;
        }

        /// <summary>
        /// Largest wheel angle (degrees) the tires can still follow: v^2 x curvature = sideways. For buttons and
        /// touch, which only know on and off, so full steering is not wild at speed and not stiff when slow.
        /// </summary>
        public static float SteerLimit(float wheelbase, float speed, float sideways, float maxDegrees) =>
            Mathf.Min(maxDegrees, WheelDegrees(wheelbase, sideways / Mathf.Max(1f, speed * speed)));
        /// <summary>Body turn rate (radians/second) when the tires do not slip.</summary>
        public static float TurnRate(float wheelbase, float speed, float steerDegrees) => speed / wheelbase * Mathf.Tan(steerDegrees * Mathf.Deg2Rad);
        /// <summary>Curvature of the arc from the vehicle (at the origin, facing z) to a point in vehicle space.</summary>
        public static float AimCurvature(Vector3 local) => 2f * local.x / Mathf.Max(1f, local.x * local.x + local.z * local.z);

        // ---------- Two-wheelers ----------

        /// <summary>
        /// Largest turn rate (radians/second) of a motorbike. When slow it is limited by the tightest turn (tightest, a radius in meters),
        /// at speed by the sideways pull the tires can hold (sideways, m/s2). It cannot spin on the spot.
        /// </summary>
        public static float BikeTurnRate(float speed, float sideways, float tightest) => speed < 0.01f ? 0f : Mathf.Min(speed / tightest, sideways / speed);
        /// <summary>Body lean that balances the turn. turnRate in radians/second.</summary>
        public static float LeanDegrees(float speed, float turnRate) => Mathf.Atan(speed * turnRate / 9.81f) * Mathf.Rad2Deg;

        // ---------- Traffic ----------

        /// <summary>
        /// Acceleration of a car following the one ahead (IDM). gap = bumper-to-bumper gap, leadSpeed = speed of the car ahead.
        /// A still object or a stop line = a lead car at speed 0. Nothing ahead: gap = float.PositiveInfinity.
        /// </summary>
        public static float FollowAcceleration(float speed, float cruise, float gap, float leadSpeed, float accelerate = 1.5f, float brake = 2.6f, float headway = 1.15f, float standstill = 1.5f)
        {
            float free = 1f - Mathf.Pow(speed / Mathf.Max(0.3f, cruise), 4f);
            if (float.IsPositiveInfinity(gap)) return accelerate * free;
            float want = standstill + Mathf.Max(0f, speed * headway + speed * (speed - leadSpeed) / (2f * Mathf.Sqrt(accelerate * brake)));
            float ratio = want / Mathf.Max(0.2f, gap);
            return Mathf.Max(-8f, accelerate * (free - ratio * ratio));
        }

        // ---------- Paths ----------

        /// <summary>
        /// Smooth line through every point (centripetal Catmull-Rom) for freely winding roads. Safe for unevenly spaced
        /// points; the plain version makes loops there. When the radius must be exact, use Rounded.
        /// </summary>
        public static List<Vector3> Through(IReadOnlyList<Vector3> stops, int samples = 24)
        {
            if (stops.Count < 3) return new List<Vector3>(stops);
            var p = new List<Vector3> { stops[0] * 2f - stops[1] }; p.AddRange(stops); p.Add(stops[stops.Count - 1] * 2f - stops[stops.Count - 2]);
            float Knot(Vector3 a, Vector3 b) => Mathf.Max(0.01f, Mathf.Sqrt(Vector3.Distance(a, b)));
            var line = new List<Vector3>();
            for (int i = 1; i < p.Count - 2; i++)
            {
                float t1 = Knot(p[i - 1], p[i]), t2 = t1 + Knot(p[i], p[i + 1]), t3 = t2 + Knot(p[i + 1], p[i + 2]);
                for (int k = 0; k < samples; k++)
                {
                    float t = Mathf.Lerp(t1, t2, k / (float)samples);
                    Vector3 a1 = Vector3.LerpUnclamped(p[i - 1], p[i], t / t1), a2 = Vector3.LerpUnclamped(p[i], p[i + 1], (t - t1) / (t2 - t1)), a3 = Vector3.LerpUnclamped(p[i + 1], p[i + 2], (t - t2) / (t3 - t2));
                    Vector3 b1 = Vector3.LerpUnclamped(a1, a2, t / t2), b2 = Vector3.LerpUnclamped(a2, a3, (t - t1) / (t3 - t1));
                    line.Add(Vector3.LerpUnclamped(b1, b2, (t - t1) / (t2 - t1)));
                }
            }
            line.Add(stops[stops.Count - 1]);
            return line;
        }

        /// <summary>Pose after travelling distance along an arc of constant curvature; positive curvature = right, negative distance = reverse.</summary>
        public static Pose Along(Pose from, float curvature, float distance)
        {
            float yaw = from.rotation.eulerAngles.y * Mathf.Deg2Rad, turn = curvature * distance;
            // Arc chord: stays accurate for very shallow arcs, where (cos - cos) / curvature loses significant digits.
            float half = turn / 2f, chord = distance * (Mathf.Abs(half) < 1e-3f ? 1f - half * half / 6f : Mathf.Sin(half) / half);
            var offset = new Vector3(Mathf.Sin(yaw + half), 0f, Mathf.Cos(yaw + half)) * chord;
            return new Pose(from.position + offset, Quaternion.Euler(0f, (yaw + turn) * Mathf.Rad2Deg, 0f));
        }

        /// <summary>
        /// Replaces the corners of a polyline (horizontal plane) with true circular arcs of the given radius.
        /// When a leg is too short, the radius at that corner shrinks so two arcs do not overlap.
        /// </summary>
        public static List<Vector3> Rounded(IReadOnlyList<Vector3> corners, float radius, float step = 1f)
        {
            var points = new List<Vector3> { corners[0] };
            for (int i = 1; i < corners.Count - 1; i++)
            {
                Vector3 into = corners[i] - corners[i - 1], away = corners[i + 1] - corners[i];
                float bend = Vector3.SignedAngle(into, away, Vector3.up) * Mathf.Deg2Rad, tan = Mathf.Tan(Mathf.Abs(bend) / 2f);
                if (tan < 0.01f || tan > 100f) { points.Add(corners[i]); continue; } // straight, or a reversal
                float cut = Mathf.Min(radius * tan, Mathf.Min(into.magnitude, away.magnitude) * 0.5f), r = cut / tan;
                var start = new Pose(corners[i] - into.normalized * cut, Quaternion.LookRotation(into));
                float length = r * Mathf.Abs(bend); int count = Mathf.Max(2, Mathf.CeilToInt(length / step));
                for (int k = 0; k <= count; k++) points.Add(Along(start, Mathf.Sign(bend) / r, length * k / count).position);
            }
            points.Add(corners[corners.Count - 1]);
            return points;
        }

        /// <summary>Evenly spaced points along the line; the end is always included.</summary>
        public static List<Vector3> Evenly(IReadOnlyList<Vector3> line, float spacing)
        {
            var points = new List<Vector3>(); float carry = 0f;
            for (int i = 1; i < line.Count; i++)
            {
                float length = Vector3.Distance(line[i - 1], line[i]);
                for (; carry < length; carry += spacing) points.Add(Vector3.Lerp(line[i - 1], line[i], carry / length));
                carry -= length;
            }
            points.Add(line[line.Count - 1]);
            return points;
        }

        /// <summary>Hill height at point u (0..1) along its foot; both ends are level. The steepest slope is pi x height / length.</summary>
        public static float Hill(float u, float height) { float s = Mathf.Sin(Mathf.PI * Mathf.Clamp01(u)); return height * s * s; }

        // ---------- Camera ----------

        public static float HorizontalFov(float verticalDegrees, float aspect) =>
            2f * Mathf.Atan(Mathf.Tan(verticalDegrees * Mathf.Deg2Rad / 2f) * aspect) * Mathf.Rad2Deg;
        public static float VerticalFov(float horizontalDegrees, float aspect) => HorizontalFov(horizontalDegrees, 1f / aspect);
        /// <summary>Camera distance that makes an object of the given size fill the fraction fill (0..1) of that field of view.</summary>
        public static float FramingDistance(float size, float fovDegrees, float fill = 1f) => size / (2f * fill * Mathf.Tan(fovDegrees * Mathf.Deg2Rad / 2f));

        // ---------- Random ----------

        /// <summary>The same number on every phone for the same text (FNV-1a). For daily missions the text is the date. Not GetHashCode, whose value may change.</summary>
        public static uint StableHash(string text)
        {
            uint hash = 2166136261u;
            foreach (char c in text) hash = unchecked((hash ^ c) * 16777619u);
            return hash;
        }

        // ---------- Input ----------

        /// <summary>Dead zone followed by a smooth curve: 0 at dead, 1 at full, exponent above 1 = finer near the center.</summary>
        public static float Curve(float value, float dead, float full, float exponent) =>
            Mathf.Sign(value) * Mathf.Pow(Mathf.InverseLerp(dead, full, Mathf.Abs(value)), exponent);
    }
}
