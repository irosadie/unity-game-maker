using System.Collections.Generic;
using Example.Domain.Delivery;
using Example.Gameplay.Road;
using Example.Gameplay.Traffic;
using Example.Gameplay.Vehicle;
using Example.Gameplay.World;
using UnityEngine;

namespace Example.Gameplay.Input
{
    /// <summary>
    /// Easy mode: the vehicle follows the road, keeps rolling and keeps its distance by itself. The player moves it
    /// sideways, but never off the road, brakes for trouble and asks for more speed. Without assistance it passes input through.
    /// </summary>
    public sealed class DrivingAssist : IDrivingInput
    {
        private const float SidewaysMetersPerSecond = 3.2f;
        private const float MaxLeadMeters = 1.5f;
        private const float InputThreshold = 0.05f;
        private const float StopDeceleration = 1.8f;
        private const float EdgeMeters = 1.1f;
        private const float FollowMeters = 6f;
        private const float FollowDeceleration = 2.6f;
        private const float LookMeters = 90f;
        private const float LightDeceleration = 2.1f;
        private const float LightMarginMeters = 3f; // The brakes take a moment to bite; the nose stays behind the line.
        private const float FrontMeters = 2.3f;
        private const float BumpKmh = 20f;
        private const float BumpDeceleration = 2f;
        private const float RelaxedPace = 0.85f; // Left alone it takes its time; holding the gas is what earns the stars.

        private readonly IDrivingInput _player;
        private readonly VehicleController _vehicle;
        private readonly RoadTrack _track;
        private readonly TrafficLights _lights;
        private readonly WeatherSystem _weather;
        private readonly RoadCursor _cursor;
        private float _offset;
        private readonly IReadOnlyList<float> _bumps;

        public DrivingAssist(IDrivingInput player, VehicleController vehicle, RoadTrack track, TrafficLights lights = null, WeatherSystem weather = null, IReadOnlyList<float> bumps = null)
        {
            _bumps = bumps;
            _weather = weather;
            _lights = lights;
            _player = player;
            _vehicle = vehicle;
            _track = track;
            _cursor = new RoadCursor(track);
            _offset = track.LaneOffset(true);
        }

        public bool Enabled { get; set; }

        public bool TurboPressed => _player.TurboPressed;
        public bool HornHeld => _player.HornHeld;

        public float Steer
        {
            get
            {
                if (!Enabled) return _player.Steer;

                _cursor.Update(_vehicle.Body.position);
                var wish = _player.Steer;
                if (Mathf.Abs(wish) > InputThreshold)
                {
                    // Stays close to the vehicle, so letting go of the button ends the move.
                    var limit = _track.Width / 2f - EdgeMeters;
                    _offset = Mathf.Clamp(_offset + wish * SidewaysMetersPerSecond * Time.fixedDeltaTime, _cursor.Offset - MaxLeadMeters, _cursor.Offset + MaxLeadMeters);
                    _offset = Mathf.Clamp(_offset, -limit, limit);
                }

                var lookAhead = 5.5f + _vehicle.SpeedKmh * 0.13f;
                var target = _track.PoseAt(_cursor.Distance + lookAhead, _offset).position;
                var local = _vehicle.transform.InverseTransformPoint(target);
                return _vehicle.SteerTowards(local);
            }
        }

        public float Throttle
        {
            get
            {
                if (!Enabled || _player.Throttle > InputThreshold) return _player.Throttle;
                return _player.Brake > InputThreshold ? 0f : Mathf.Clamp01((CruiseKmh() - _vehicle.SpeedKmh) / 8f) * 0.75f;
            }
        }

        public float Brake
        {
            get
            {
                if (!Enabled || _player.Brake > InputThreshold || _player.Throttle > InputThreshold) return _player.Brake;
                var excess = _vehicle.SpeedKmh - CruiseKmh();
                // Weaker brakes on a wet road need the pedal pressed further.
                return excess > 2f || Remaining < 3f || CruiseKmh() < 1f && _vehicle.SpeedKmh < 2f ? Mathf.Clamp(excess / 25f, 0.08f, 0.45f) / _vehicle.Braking : 0f;
            }
        }

        private float Remaining => _track.FinishDistance - _cursor.Distance;

        private float CruiseKmh()
        {
            var surface = _vehicle.CurrentSurface;
            var stopping = Mathf.Sqrt(2f * StopDeceleration * _vehicle.Braking * Mathf.Max(0f, Remaining - 2f)) * 3.6f;
            var cruise = (surface ? surface.CruiseKmh : 25f) * RelaxedPace;
            if (_weather) cruise = Mathf.Min(cruise * _weather.Pace, _weather.WaterLimitKmh(_cursor.Distance + FrontMeters, _cursor.Offset));
            return Mathf.Min(cruise, stopping, FollowKmh(), LightKmh(), _track.SafeKmh(_cursor.Distance), SpeedBumpKmh());
        }

        // Slow enough over a speed bump that the parcels do not feel it.
        private float SpeedBumpKmh()
        {
            var limit = float.MaxValue;
            if (_bumps == null) return limit;
            const float slow = BumpKmh / 3.6f;
            foreach (var bump in _bumps)
            {
                var ahead = bump - _cursor.Distance;
                if (ahead < -1f) continue;
                limit = Mathf.Min(limit, Mathf.Sqrt(slow * slow + 2f * BumpDeceleration * _vehicle.Braking * Mathf.Max(0f, ahead - 4f)) * 3.6f);
            }
            return limit;
        }

        // Stops at the line on red. A yellow light that is too close to stop for is driven through.
        private float LightKmh()
        {
            if (!_lights || !_lights.TryGetStop(_cursor.Distance + FrontMeters, true, out var meters, out var color)) return float.MaxValue;
            var speed = _vehicle.SpeedKmh / 3.6f;
            if (color == LightColor.Yellow && meters < speed * speed / (2f * 3f)) return float.MaxValue;
            return Mathf.Sqrt(2f * LightDeceleration * _vehicle.Braking * Mathf.Max(0f, meters - LightMarginMeters)) * 3.6f;
        }

        // Fast enough to close up to the vehicle ahead, slow enough not to hit it.
        private float FollowKmh()
        {
            var car = _vehicle.transform;
            var from = car.position + car.up + car.forward * 2.5f;
            if (!Physics.SphereCast(from, 0.7f, car.forward, out var hit, LookMeters) || !hit.rigidbody || !hit.rigidbody.TryGetComponent<TrafficVehicle>(out var ahead))
                return float.MaxValue;
            var speed = ahead.Forward ? ahead.SpeedKmh / 3.6f : 0f;
            return Mathf.Sqrt(speed * speed + 2f * FollowDeceleration * _vehicle.Braking * Mathf.Max(0f, hit.distance - FollowMeters)) * 3.6f;
        }
    }
}
