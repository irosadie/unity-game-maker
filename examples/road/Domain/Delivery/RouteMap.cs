using System;
using System.Collections.Generic;

namespace Example.Domain.Delivery
{
    /// <summary>A point on the ground seen from above: x to the east, y to the north, in meters.</summary>
    public readonly struct MapPoint
    {
        public MapPoint(float x, float y)
        {
            X = x;
            Y = y;
        }

        public float X { get; }
        public float Y { get; }
    }

    /// <summary>The way to the school from above, and who is where on it. Positions are meters along the road.</summary>
    public sealed class RouteMap
    {
        private const float WorthDrawingMeters = 3f;

        private readonly MapPoint[] _road;
        private readonly float[] _lights;
        private readonly bool[] _stopping;

        /// <param name="road">Points evenly spaced along the road, the first at the start and the last at the school.</param>
        public RouteMap(IReadOnlyList<MapPoint> road, float routeMeters, IReadOnlyList<float> lights)
        {
            if (road == null || road.Count < 2) throw new ArgumentException("A route needs at least two points.", nameof(road));
            if (!(routeMeters > 0f)) throw new ArgumentOutOfRangeException(nameof(routeMeters));
            _road = new List<MapPoint>(road).ToArray();
            RouteMeters = routeMeters;
            _lights = lights == null ? Array.Empty<float>() : new List<float>(lights).ToArray();
            _stopping = new bool[_lights.Length];
        }

        public event Action Changed;

        public IReadOnlyList<MapPoint> Road => _road;
        public float RouteMeters { get; }
        public IReadOnlyList<float> Lights => _lights;
        public float PlayerMeters { get; private set; }

        /// <summary>Where the police car is, or null while there is none.</summary>
        public float? PoliceMeters { get; private set; }

        /// <summary>Whether the light is showing anything but green.</summary>
        public bool Stopping(int light) => _stopping[light];

        public MapPoint At(float meters)
        {
            var exact = Math.Clamp(meters / RouteMeters, 0f, 1f) * (_road.Length - 1);
            var index = Math.Min((int)exact, _road.Length - 2);
            MapPoint a = _road[index], b = _road[index + 1];
            var share = exact - index;
            return new MapPoint(a.X + (b.X - a.X) * share, a.Y + (b.Y - a.Y) * share);
        }

        public void Move(float playerMeters, float? policeMeters = null)
        {
            var moved = Math.Abs(playerMeters - PlayerMeters) >= WorthDrawingMeters ||
                        policeMeters.HasValue != PoliceMeters.HasValue ||
                        policeMeters.HasValue && Math.Abs(policeMeters.Value - PoliceMeters.Value) >= WorthDrawingMeters;
            if (!moved) return;
            PlayerMeters = playerMeters;
            PoliceMeters = policeMeters;
            Changed?.Invoke();
        }

        public void SetLight(int light, bool stopping)
        {
            if (_stopping[light] == stopping) return;
            _stopping[light] = stopping;
            Changed?.Invoke();
        }
    }
}
