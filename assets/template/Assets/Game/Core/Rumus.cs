using System.Collections.Generic;
using UnityEngine;

namespace __NS__.Core
{
    /// <summary>
    /// Rumus yang dipakai berulang. Satuan: meter, detik, derajat bila namanya berakhiran Degrees, selain itu radian.
    /// Penurunan dan jebakannya ada di references/matematika.md pada skill unity-game-maker.
    /// </summary>
    public static class Rumus
    {
        // ---------- Penghalusan ----------

        /// <summary>Bagian selisih yang ditutup dalam dt. Hasilnya sama di 30, 60, dan 120 fps. rate = per detik.</summary>
        public static float Blend(float rate, float dt) => 1f - Mathf.Exp(-rate * dt);
        public static float Damp(float from, float to, float rate, float dt) => Mathf.Lerp(from, to, Blend(rate, dt));

        // ---------- Lompatan ----------

        /// <summary>Laju ke atas supaya puncaknya tepat setinggi height.</summary>
        public static float JumpSpeed(float height, float gravity) => Mathf.Sqrt(2f * gravity * Mathf.Max(0f, height));
        /// <summary>Lama di udara. drop positif bila mendarat lebih rendah dari titik lompat.</summary>
        public static float AirTime(float up, float gravity, float drop = 0f)
        {
            float root = up * up + 2f * gravity * drop;
            return root < 0f ? 0f : (up + Mathf.Sqrt(root)) / gravity; // 0 = tidak pernah sampai setinggi itu
        }

        // ---------- Mengerem ----------

        public static float StoppingDistance(float speed, float deceleration, float reaction = 0f) => speed * reaction + speed * speed / (2f * deceleration);
        /// <summary>Laju tertinggi yang masih bisa turun ke endSpeed dalam jarak distance.</summary>
        public static float SafeSpeed(float distance, float deceleration, float endSpeed = 0f) =>
            Mathf.Sqrt(endSpeed * endSpeed + 2f * deceleration * Mathf.Max(0f, distance));
        /// <summary>Laju tertinggi di tikungan berjari-jari radius dengan percepatan samping sideways.</summary>
        public static float CornerSpeed(float radius, float sideways) => Mathf.Sqrt(Mathf.Max(0f, radius * sideways));

        // ---------- Setir ----------

        /// <summary>Sudut roda untuk kelengkungan (1/jari-jari) di poros belakang.</summary>
        public static float WheelDegrees(float wheelbase, float curvature) => Mathf.Atan(wheelbase * curvature) * Mathf.Rad2Deg;
        /// <summary>Sudut roda kiri dan kanan (Ackermann). Positif = belok kanan; roda dalam selalu lebih tajam.</summary>
        public static (float left, float right) Ackermann(float steerDegrees, float wheelbase, float track)
        {
            if (Mathf.Abs(steerDegrees) < 0.01f) return (0f, 0f);
            float radius = wheelbase / Mathf.Tan(steerDegrees * Mathf.Deg2Rad); // bertanda
            return (Mathf.Atan(wheelbase / (radius + track / 2f)) * Mathf.Rad2Deg, Mathf.Atan(wheelbase / (radius - track / 2f)) * Mathf.Rad2Deg);
        }

        /// <summary>
        /// Kelengkungan untuk kembali ke jalur. side = meter ke kanan jalur, heading = radian selisih arah ke kanan,
        /// direction = +1 maju, -1 mundur, settle = jarak (m) sampai menempel lagi.
        /// </summary>
        public static float FollowCurvature(float path, float side, float heading, int direction, float settle)
        {
            float w = 4f / settle; // redaman kritis: k = w^2 dan 2w
            return path - w * w * side - 2f * w * direction * heading;
        }

        /// <summary>
        /// Sudut roda terbesar (derajat) yang masih sanggup diikuti ban: v^2 x kelengkungan = sideways. Untuk tombol dan
        /// sentuhan yang hanya kenal mati-hidup, supaya setir penuh tidak liar saat kencang dan tidak kaku saat pelan.
        /// </summary>
        public static float SteerLimit(float wheelbase, float speed, float sideways, float maxDegrees) =>
            Mathf.Min(maxDegrees, WheelDegrees(wheelbase, sideways / Mathf.Max(1f, speed * speed)));
        /// <summary>Laju putar badan (radian/detik) bila ban tidak selip.</summary>
        public static float TurnRate(float wheelbase, float speed, float steerDegrees) => speed / wheelbase * Mathf.Tan(steerDegrees * Mathf.Deg2Rad);
        /// <summary>Kelengkungan busur dari kendaraan (di titik nol, menghadap z) menuju titik di ruang kendaraan.</summary>
        public static float AimCurvature(Vector3 local) => 2f * local.x / Mathf.Max(1f, local.x * local.x + local.z * local.z);

        // ---------- Motor roda dua ----------

        /// <summary>
        /// Laju putar terbesar (radian/detik) motor. Saat pelan dibatasi putaran terkecil (tightest, jari-jari dalam meter),
        /// saat kencang oleh tarikan samping yang sanggup ditahan ban (sideways, m/dtk2). Tidak bisa berputar di tempat.
        /// </summary>
        public static float BikeTurnRate(float speed, float sideways, float tightest) => speed < 0.01f ? 0f : Mathf.Min(speed / tightest, sideways / speed);
        /// <summary>Kemiringan badan yang menyeimbangkan tikungan. turnRate dalam radian/detik.</summary>
        public static float LeanDegrees(float speed, float turnRate) => Mathf.Atan(speed * turnRate / 9.81f) * Mathf.Rad2Deg;

        // ---------- Lalu lintas ----------

        /// <summary>
        /// Percepatan mobil yang mengikuti mobil di depannya (IDM). gap = celah bumper ke bumper, leadSpeed = laju yang di depan.
        /// Benda diam atau garis stop = mobil depan berlaju 0. Tidak ada di depan: gap = float.PositiveInfinity.
        /// </summary>
        public static float FollowAcceleration(float speed, float cruise, float gap, float leadSpeed, float accelerate = 1.5f, float brake = 2.6f, float headway = 1.15f, float standstill = 1.5f)
        {
            float free = 1f - Mathf.Pow(speed / Mathf.Max(0.3f, cruise), 4f);
            if (float.IsPositiveInfinity(gap)) return accelerate * free;
            float want = standstill + Mathf.Max(0f, speed * headway + speed * (speed - leadSpeed) / (2f * Mathf.Sqrt(accelerate * brake)));
            float ratio = want / Mathf.Max(0.2f, gap);
            return Mathf.Max(-8f, accelerate * (free - ratio * ratio));
        }

        // ---------- Jalur ----------

        /// <summary>
        /// Garis mulus yang melewati semua titik (Catmull-Rom sentripetal) untuk jalan yang berkelok bebas. Aman untuk titik
        /// yang jaraknya tidak rata; versi biasa membuat simpul di sana. Untuk jari-jari yang pasti, pakai Rounded.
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

        /// <summary>Pose setelah menempuh distance di busur berkelengkungan tetap; curvature positif = kanan, distance negatif = mundur.</summary>
        public static Pose Along(Pose from, float curvature, float distance)
        {
            float yaw = from.rotation.eulerAngles.y * Mathf.Deg2Rad, turn = curvature * distance;
            // Tali busur: tetap teliti untuk busur sangat landai, tempat (cos - cos) / kelengkungan kehilangan angka penting.
            float half = turn / 2f, chord = distance * (Mathf.Abs(half) < 1e-3f ? 1f - half * half / 6f : Mathf.Sin(half) / half);
            var offset = new Vector3(Mathf.Sin(yaw + half), 0f, Mathf.Cos(yaw + half)) * chord;
            return new Pose(from.position + offset, Quaternion.Euler(0f, (yaw + turn) * Mathf.Rad2Deg, 0f));
        }

        /// <summary>
        /// Mengganti sudut garis patah (bidang datar) dengan busur lingkaran sejati berjari-jari radius.
        /// Bila kakinya terlalu pendek, jari-jari di sudut itu mengecil supaya dua busur tidak bertumpuk.
        /// </summary>
        public static List<Vector3> Rounded(IReadOnlyList<Vector3> corners, float radius, float step = 1f)
        {
            var points = new List<Vector3> { corners[0] };
            for (int i = 1; i < corners.Count - 1; i++)
            {
                Vector3 into = corners[i] - corners[i - 1], away = corners[i + 1] - corners[i];
                float bend = Vector3.SignedAngle(into, away, Vector3.up) * Mathf.Deg2Rad, tan = Mathf.Tan(Mathf.Abs(bend) / 2f);
                if (tan < 0.01f || tan > 100f) { points.Add(corners[i]); continue; } // lurus, atau berbalik arah
                float cut = Mathf.Min(radius * tan, Mathf.Min(into.magnitude, away.magnitude) * 0.5f), r = cut / tan;
                var start = new Pose(corners[i] - into.normalized * cut, Quaternion.LookRotation(into));
                float length = r * Mathf.Abs(bend); int count = Mathf.Max(2, Mathf.CeilToInt(length / step));
                for (int k = 0; k <= count; k++) points.Add(Along(start, Mathf.Sign(bend) / r, length * k / count).position);
            }
            points.Add(corners[corners.Count - 1]);
            return points;
        }

        /// <summary>Titik berjarak sama sepanjang garis; ujungnya selalu ikut.</summary>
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

        /// <summary>Tinggi bukit di titik u (0..1) sepanjang kakinya; kedua ujungnya mendatar. Terjalnya paling besar pi x height / panjang.</summary>
        public static float Hill(float u, float height) { float s = Mathf.Sin(Mathf.PI * Mathf.Clamp01(u)); return height * s * s; }

        // ---------- Kamera ----------

        public static float HorizontalFov(float verticalDegrees, float aspect) =>
            2f * Mathf.Atan(Mathf.Tan(verticalDegrees * Mathf.Deg2Rad / 2f) * aspect) * Mathf.Rad2Deg;
        public static float VerticalFov(float horizontalDegrees, float aspect) => HorizontalFov(horizontalDegrees, 1f / aspect);
        /// <summary>Jarak kamera supaya benda berukuran size mengisi bagian fill (0..1) dari sudut pandang itu.</summary>
        public static float FramingDistance(float size, float fovDegrees, float fill = 1f) => size / (2f * fill * Mathf.Tan(fovDegrees * Mathf.Deg2Rad / 2f));

        // ---------- Acak ----------

        /// <summary>Angka yang sama di semua HP untuk teks yang sama (FNV-1a). Untuk misi harian: teksnya tanggal. Jangan GetHashCode, nilainya boleh berubah.</summary>
        public static uint StableHash(string text)
        {
            uint hash = 2166136261u;
            foreach (char c in text) hash = unchecked((hash ^ c) * 16777619u);
            return hash;
        }

        // ---------- Input ----------

        /// <summary>Zona mati lalu kurva halus: 0 di dead, 1 di full, exponent di atas 1 = halus di tengah.</summary>
        public static float Curve(float value, float dead, float full, float exponent) =>
            Mathf.Sign(value) * Mathf.Pow(Mathf.InverseLerp(dead, full, Mathf.Abs(value)), exponent);
    }
}
