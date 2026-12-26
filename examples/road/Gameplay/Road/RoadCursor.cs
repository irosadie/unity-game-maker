using UnityEngine;

namespace Example.Gameplay.Road
{
    /// <summary>
    /// Follows one moving object and answers where it is on the road. Searches near the previous
    /// answer, so use one cursor per object and update it regularly.
    /// </summary>
    public sealed class RoadCursor
    {
        private const float SearchMeters = 30f;

        private readonly RoadTrack _track;
        private int _index;

        public RoadCursor(RoadTrack track) => _track = track;

        public float Distance { get; private set; }

        /// <summary>Meters to the right of the road center.</summary>
        public float Offset { get; private set; }

        public void Update(Vector3 position)
        {
            var window = Mathf.RoundToInt(SearchMeters / RoadTrack.Step);
            var best = float.MaxValue;
            var bestIndex = _index;
            for (var i = Mathf.Max(0, _index - window); i <= Mathf.Min(_track.PointCount - 1, _index + window); i++)
            {
                var away = _track.Point(i).position - position;
                var distance = away.x * away.x + away.z * away.z; // The road's points are flat, hills or no hills.
                if (distance >= best) continue;
                best = distance;
                bestIndex = i;
            }

            _index = bestIndex;
            var pose = _track.Point(bestIndex);
            var local = position - pose.position;
            Distance = bestIndex * RoadTrack.Step + Mathf.Clamp(Vector3.Dot(local, pose.forward), -RoadTrack.Step, RoadTrack.Step);
            Offset = Vector3.Dot(local, pose.right);
        }
    }
}
