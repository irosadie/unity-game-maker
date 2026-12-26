using Example.Gameplay.Input;
using Example.Gameplay.Road;
using Example.Gameplay.Vehicle;
using UnityEngine;

namespace Example.Gameplay.Police
{
    /// <summary>Drives the player's vehicle from its lane onto the shoulder and stops it there, gently.</summary>
    public sealed class PullOver : IDrivingInput
    {
        private const float Cruise = 6.4f;
        private const float Deceleration = 1.7f;
        private const float MergeAfter = 2f;
        private const float StraightBefore = 6f;

        private readonly VehicleController _vehicle;
        private readonly RoadTrack _track;
        private readonly RoadCursor _cursor;
        private readonly float _from, _to, _lane, _shoulder;

        public PullOver(VehicleController vehicle, RoadTrack track, float from, float to, float shoulder)
        {
            _vehicle = vehicle;
            _track = track;
            _cursor = new RoadCursor(track);
            _from = from;
            _to = to;
            _lane = track.LaneOffset(true);
            _shoulder = shoulder;
        }

        public float Distance => _cursor.Distance;
        public float Offset => _cursor.Offset;
        public bool Stopped { get; private set; }

        public float Steer { get; private set; }
        public float Throttle { get; private set; }
        public float Brake { get; private set; }
        public bool TurboPressed => false;
        public bool HornHeld => false;

        /// <summary>Call every physics step.</summary>
        public void Tick()
        {
            // The cursor searches near its last answer, so it has to be walked to where the vehicle starts.
            for (var i = 0; i < 60 && Mathf.Abs(_cursor.Distance - _from) > 60f; i++) _cursor.Update(_track.PoseAt(Mathf.MoveTowards(_cursor.Distance, _from, 25f)).position);
            _cursor.Update(_vehicle.Body.position);

            var speed = _vehicle.SpeedKmh / 3.6f;
            var left = _to - _cursor.Distance;
            var wanted = Mathf.Min(Cruise, Mathf.Sqrt(2f * Deceleration * Mathf.Max(0f, left - 0.2f)));
            Stopped |= left < 1.5f && speed < 0.25f;
            Throttle = Stopped || left < 0.4f ? 0f : Mathf.Clamp01((wanted - speed) * 0.5f);
            Brake = Stopped || left < 0.3f ? 0.7f : Mathf.Clamp((speed - wanted) * 0.35f, 0f, 0.6f) / _vehicle.Braking;

            var ahead = _cursor.Distance + 4.5f + speed * 0.5f;
            var offset = Mathf.Lerp(_lane, _shoulder, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(_from + MergeAfter, _to - StraightBefore, ahead)));
            var local = _vehicle.transform.InverseTransformPoint(_track.PoseAt(ahead, offset).position);
            Steer = Stopped ? 0f : _vehicle.SteerTowards(local);
        }
    }
}
