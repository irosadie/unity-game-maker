using System.Collections.Generic;
using UnityEngine;

namespace Acuan.Core
{
    public enum LotusKind { Pads, Pink, White, BigPink, BigWhite }

    public struct LotusSpot
    {
        public LotusKind kind;
        public Vector3 position;
        public float yaw, scale;
        public float Reach => LotusPlan.Reach(kind) * scale;
    }

    /// <summary>
    /// Hamparan teratai di sasaran mendarat. Di tengahnya ada kolam terbuka, dan tiga jalur air
    /// mengikuti arah sungai supaya pemain selalu bisa berselancar menembusnya.
    /// </summary>
    public sealed class LotusPlan
    {
        /// <summary>Setengah lebar jalur utama, setengah lebar jalur samping, dan jari-jari kolam tengah.</summary>
        public const float MainLane = 5.5f, SideLane = 3.5f, Pool = 8.5f;
        /// <summary>Hamparan lebih lebar dari lingkaran nilai supaya terbaca sebagai kebun, bukan garis.</summary>
        public const float Spread = 1.4f;

        public readonly List<LotusSpot> Spots = new List<LotusSpot>();
        public readonly Vector3 Centre;
        /// <summary>Jari-jari hamparan (bukan jari-jari nilai).</summary>
        public readonly float Radius;
        readonly RouteProfile route;
        readonly float side;

        /// <summary>Jari-jari terluar rumpun pada skala 1.</summary>
        public static float Reach(LotusKind k) => k == LotusKind.Pads ? 1.85f : k == LotusKind.Pink || k == LotusKind.White ? 2.15f : 2.9f;

        public LotusPlan(RouteProfile route)
        {
            this.route = route;
            var target = route.Mission.target;
            Centre = route.SpotPosition(target); Radius = target.radius * Spread; side = Radius * 0.62f;
            var rng = new System.Random(route.Mission.seed + 417);
            float Next(float a, float b) => a + (b - a) * (float)rng.NextDouble();

            // Bunga besar mengelilingi kolam tengah sebagai penanda sasaran.
            for (int i = 0; i < 14; i++)
            {
                float a = (i + 0.5f) * Mathf.PI / 7f;
                Try(i % 2 == 0 ? LotusKind.BigPink : LotusKind.BigWhite, Mathf.Cos(a) * (Pool + 3.2f), Mathf.Sin(a) * (Pool + 3.2f), Next(0f, 360f), Next(0.95f, 1.1f), 0.85f);
            }
            // Dari yang besar ke yang kecil, supaya daun mengisi sela-selanya.
            Scatter(900, 0.8f, 1.2f, 1.45f, k => k < 0.6f ? LotusKind.BigPink : LotusKind.BigWhite);
            Scatter(2200, 0.8f, 1.25f, 1.05f, k => k < 0.65f ? LotusKind.Pink : LotusKind.White);
            Scatter(4500, 0.7f, 1.3f, 0.7f, k => LotusKind.Pads);
            Scatter(5000, 0.35f, 0.65f, 0.68f, k => LotusKind.Pads);

            void Scatter(int tries, float small, float large, float gap, System.Func<float, LotusKind> pick)
            {
                for (int i = 0; i < tries; i++)
                {
                    float a = Next(0f, Mathf.PI * 2f), r = Mathf.Sqrt(Next(0f, 1f)), yaw = Next(0f, 360f), scale = Next(small, large);
                    var kind = pick(Next(0f, 1f));
                    // Makin ke tepi makin jarang, supaya hamparan tidak berakhir seperti lingkaran potongan.
                    if (Next(0f, 1f) < Mathf.InverseLerp(0.8f, 1.03f, r)) continue;
                    Try(kind, Mathf.Cos(a) * r * Radius, Mathf.Sin(a) * r * Radius, yaw, scale, gap);
                }
            }
        }

        void Try(LotusKind kind, float x, float z, float yaw, float scale, float gap)
        {
            var spot = new LotusSpot { kind = kind, yaw = yaw, scale = scale, position = new Vector3(Centre.x + x, 0f, Centre.z + z) };
            if (Clearance(spot.position.x, spot.position.z) < spot.Reach) return;
            foreach (var other in Spots)
            {
                float room = (other.Reach + spot.Reach) * gap, dx = other.position.x - spot.position.x, dz = other.position.z - spot.position.z;
                if (dx * dx + dz * dz < room * room) return;
            }
            if (Mathf.Abs(spot.position.x - route.CenterX(spot.position.z)) > route.HalfWidth(spot.position.z) - 1f || !route.IsWater(spot.position.x, spot.position.z)) return;
            // Selisih tinggi kecil mencegah dua daun yang bertumpuk saling berkedip.
            spot.position.y = route.WaterHeight(spot.position.z) + 0.02f + Spots.Count % 7 * 0.006f;
            Spots.Add(spot);
        }

        /// <summary>Garis tengah jalur air: 0 utama, -1 kiri, 1 kanan.</summary>
        public float LaneX(int lane, float z)
        {
            float along = z - Centre.z, x = Centre.x + route.CenterX(z) - route.CenterX(Centre.z);
            return lane == 0 ? x + 2.5f * Mathf.Sin(along * 0.13f) : x + lane * (side + 1.6f * Mathf.Sin(along * 0.16f + lane));
        }

        /// <summary>Jarak ke jalur atau kolam terdekat. Nol atau kurang berarti air terbuka.</summary>
        public float Clearance(float x, float z)
        {
            float free = Vector2.Distance(new Vector2(x, z), new Vector2(Centre.x, Centre.z)) - Pool;
            // Jalur berkelok, jadi jaraknya diperiksa di beberapa titik sekitar.
            for (int k = -4; k <= 4; k++)
                for (int lane = -1; lane <= 1; lane++)
                {
                    float at = z + k * 0.75f, dx = x - LaneX(lane, at), dz = z - at;
                    free = Mathf.Min(free, Mathf.Sqrt(dx * dx + dz * dz) - (lane == 0 ? MainLane : SideLane));
                }
            return free;
        }
    }
}
