using UnityEngine;

namespace __NS__.Core
{
    /// <summary>
    /// The space one vehicle occupies, measured along and across the road. Kinematic bodies never collide with
    /// each other in Unity physics, so other cars check this before moving to avoid passing through one another.
    /// </summary>
    public readonly struct Footprint
    {
        const float Margin = 0.15f;
        public readonly float along, across; readonly float halfLength, halfWidth;

        /// <param name="yawDegrees">How far the vehicle is turned relative to the road; an angled one takes up more width.</param>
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
        /// <summary>Moving from before to here increases the overlap. Moving away is always allowed, so vehicles already touching can separate.</summary>
        public bool PushesInto(in Footprint o, in Footprint before) => Overlap(o) > before.Overlap(o) + 1e-4f;
    }
}
