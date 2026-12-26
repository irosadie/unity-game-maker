using Example.Gameplay.Road;
using UnityEngine;

namespace Example.Gameplay.World
{
    /// <summary>Distance from any point on the map to the road, precomputed on a grid.</summary>
    internal sealed class RoadField
    {
        public const float Far = 125f;
        private const float Cell = 2f;

        private readonly float[] _distance;
        private readonly float[] _along;
        private readonly int _columns;
        private readonly int _rows;

        public RoadField(RoadTrack track, float margin)
        {
            var bounds = new Bounds(track.Point(0).position, Vector3.zero);
            for (var i = 0; i < track.PointCount; i += 5) bounds.Encapsulate(track.Point(i).position);
            Area = new Rect(bounds.min.x - margin, bounds.min.z - margin, bounds.size.x + 2f * margin, bounds.size.z + 2f * margin);
            _columns = Mathf.CeilToInt(Area.width / Cell) + 2;
            _rows = Mathf.CeilToInt(Area.height / Cell) + 2;
            _distance = new float[_columns * _rows];
            _along = new float[_distance.Length];
            System.Array.Fill(_distance, Far * Far);

            // Every fourth point is 1.6 m apart: precise enough next to a road 8 m wide.
            var reach = Mathf.CeilToInt(Far / Cell);
            for (var i = 0; i < track.PointCount; i += 4)
            {
                var p = track.Point(i).position;
                int cx = Mathf.RoundToInt((p.x - Area.xMin) / Cell), cz = Mathf.RoundToInt((p.z - Area.yMin) / Cell);
                for (var z = Mathf.Max(0, cz - reach); z < Mathf.Min(_rows, cz + reach); z++)
                for (var x = Mathf.Max(0, cx - reach); x < Mathf.Min(_columns, cx + reach); x++)
                {
                    float dx = Area.xMin + x * Cell - p.x, dz = Area.yMin + z * Cell - p.z;
                    var square = dx * dx + dz * dz;
                    var index = z * _columns + x;
                    if (square >= _distance[index]) continue;
                    _distance[index] = square;
                    _along[index] = i * RoadTrack.Step;
                }
            }
            for (var i = 0; i < _distance.Length; i++) _distance[i] = Mathf.Sqrt(_distance[i]);
        }

        public Rect Area { get; }

        /// <summary>Distance to the road center, at most <see cref="Far"/>.</summary>
        public float Distance(float x, float z)
        {
            float gx = Mathf.Clamp((x - Area.xMin) / Cell, 0f, _columns - 1.01f), gz = Mathf.Clamp((z - Area.yMin) / Cell, 0f, _rows - 1.01f);
            int ix = (int)gx, iz = (int)gz, i = iz * _columns + ix;
            return Mathf.Lerp(Mathf.Lerp(_distance[i], _distance[i + 1], gx - ix), Mathf.Lerp(_distance[i + _columns], _distance[i + _columns + 1], gx - ix), gz - iz);
        }

        /// <summary>Distance along the road of the closest point.</summary>
        public float Along(float x, float z)
        {
            var ix = Mathf.Clamp(Mathf.RoundToInt((x - Area.xMin) / Cell), 0, _columns - 1);
            var iz = Mathf.Clamp(Mathf.RoundToInt((z - Area.yMin) / Cell), 0, _rows - 1);
            return _along[iz * _columns + ix];
        }
    }
}
