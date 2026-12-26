using UnityEngine;

namespace Example.Gameplay.Road
{
    /// <summary>The ground one vehicle covers, measured along and across the road.</summary>
    public readonly struct Footprint
    {
        // The body and most of the mirrors.
        private const float CarWidth = 1.75f;
        private const float Margin = 0.15f;

        public readonly float Distance;
        public readonly float Offset;
        private readonly float _halfLength;
        private readonly float _halfWidth;

        /// <param name="yaw">How far the vehicle is turned away from the road, in degrees.</param>
        public Footprint(float distance, float offset, float length, float yaw = 0f)
        {
            var sin = Mathf.Abs(Mathf.Sin(yaw * Mathf.Deg2Rad));
            var cos = Mathf.Abs(Mathf.Cos(yaw * Mathf.Deg2Rad));
            Distance = distance;
            Offset = offset;
            _halfLength = (length * cos + CarWidth * sin) / 2f;
            _halfWidth = (CarWidth * cos + length * sin) / 2f;
        }

        /// <summary>Whether the two share a lane, so that one can run into the other from behind.</summary>
        public bool InLineWith(in Footprint other) => Mathf.Abs(Offset - other.Offset) < _halfWidth + other._halfWidth + Margin;

        /// <summary>Free meters between the two along the road.</summary>
        public float GapTo(in Footprint other) => Mathf.Abs(Distance - other.Distance) - _halfLength - other._halfLength;

        public bool Overlaps(in Footprint other) => Overlap(other) > 0f;

        /// <summary>
        /// Whether moving here from <paramref name="from"/> pushes further into the other one. Moving
        /// apart is always allowed, so two that ended up together can get out again.
        /// </summary>
        public bool PushesInto(in Footprint other, in Footprint from) => Overlap(other) > from.Overlap(other) + 0.0001f;

        private float Overlap(in Footprint other) =>
            Mathf.Max(0f, _halfLength + other._halfLength + Margin - Mathf.Abs(Distance - other.Distance)) *
            Mathf.Max(0f, _halfWidth + other._halfWidth + Margin - Mathf.Abs(Offset - other.Offset));
    }
}
