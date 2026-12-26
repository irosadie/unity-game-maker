using UnityEngine;

namespace __NS__.Core
{
    /// <summary>
    /// Tempat yang dipakai satu kendaraan, diukur sepanjang dan melintang jalan. Benda kinematik tidak pernah saling
    /// menabrak di fisika Unity, jadi mobil lain memakai ini sebelum bergerak supaya tidak saling menembus.
    /// </summary>
    public readonly struct Footprint
    {
        const float Margin = 0.15f;
        public readonly float along, across; readonly float halfLength, halfWidth;

        /// <param name="yawDegrees">Seberapa miring kendaraan terhadap jalan; yang miring memakan lebar lebih banyak.</param>
        public Footprint(float along, float across, float length, float width, float yawDegrees = 0f)
        {
            float sin = Mathf.Abs(Mathf.Sin(yawDegrees * Mathf.Deg2Rad)), cos = Mathf.Abs(Mathf.Cos(yawDegrees * Mathf.Deg2Rad));
            this.along = along; this.across = across;
            halfLength = (length * cos + width * sin) / 2f; halfWidth = (width * cos + length * sin) / 2f;
        }

        public bool SharesLane(in Footprint o) => Mathf.Abs(across - o.across) < halfWidth + o.halfWidth + Margin;
        public float GapTo(in Footprint o) => Mathf.Abs(along - o.along) - halfLength - o.halfLength;
        public float Overlap(in Footprint o) =>
            Mathf.Max(0f, halfLength + o.halfLength + Margin - Mathf.Abs(along - o.along)) * Mathf.Max(0f, halfWidth + o.halfWidth + Margin - Mathf.Abs(across - o.across));
        /// <summary>Pindah dari before ke sini membuat tumpang tindih bertambah. Menjauh selalu boleh, supaya yang terlanjur menempel bisa lepas.</summary>
        public bool PushesInto(in Footprint o, in Footprint before) => Overlap(o) > before.Overlap(o) + 1e-4f;
    }
}
