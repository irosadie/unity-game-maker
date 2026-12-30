using System.Collections.Generic;
using Example.Core.Platform;
using Example.Domain.Delivery;
using Example.Gameplay.Input;
using Example.Gameplay.Pickups;
using Example.Gameplay.Road;
using Example.Gameplay.Vehicle;
using UnityEngine;

namespace Example.Gameplay.Delivery
{
    /// <summary>Feeds Unity physics, time and pickups into a <see cref="DeliverySession"/>.</summary>
    public sealed class DeliveryRunner : MonoBehaviour
    {
        private const float SettleSeconds = 0.5f;
        private const float ArrivalMeters = 18f;
        private const float ArrivalSpeedKmh = 3f;
        private const float FullCrashKmh = 65f; // A hit this fast is as bad as it gets.
        private const float FullBumpKmh = 70f; // Taking a speed bump this fast is as bad as a jolt gets.
        private const float LongestStepMeters = 5f; // Further than this in one step is being moved, not driving.
        private const float CrashAgainSeconds = 1.5f; // One accident is counted once.
        private const float RecoverAfterSeconds = 2f;
        private const float MaxMetersFromRoad = 30f;

        [SerializeField] private VehicleController vehicle;
        [SerializeField] private RoadTrack track;
        [SerializeField] private CargoView cargoView;
        [SerializeField] private PickupTrail pickups;
        [SerializeField] private DeliveryAudio sounds;
        [SerializeField] private RoadRules rules;

        private DeliverySession _session;
        private TurboTank _turbo;
        private DriveTelemetry _telemetry;
        private FuelTank _fuel;
        private IDrivingInput _input;
        private IHaptics _haptics;
        private RouteMap _map;
        private IReadOnlyList<float> _bumps;
        private float _previousDistance = float.MaxValue;
        private RoadCursor _cursor;
        private float _elapsed;
        private float _nextCrashAt;
        private float _settledAt;
        private float _strandedSeconds;
        private bool _held;

        private bool IsRunning => _session is { Status: DeliveryStatus.EnRoute };

        /// <summary>Where the vehicle is along the road.</summary>
        public float Distance => _cursor?.Distance ?? 0f;

        /// <summary>Stops the clock and the rules while something else has the driver's attention.</summary>
        public void Hold()
        {
            _held = true;
            vehicle.ControlsEnabled = false;
            vehicle.TurboActive = false;
        }

        public void Release()
        {
            _held = false;
            vehicle.ControlsEnabled = IsRunning;
            SettleSuspension();
        }

        public void Begin(DeliverySession session, TurboTank turbo, DriveTelemetry telemetry, FuelTank fuel, IDrivingInput input, IHaptics haptics, RouteMap map, IReadOnlyList<float> bumps)
        {
            _session = session;
            _turbo = turbo;
            _telemetry = telemetry;
            _fuel = fuel;
            _input = input;
            _haptics = haptics;
            _map = map;
            _bumps = bumps;
            _cursor = new RoadCursor(track);
            pickups.Collected += OnCollected;
            vehicle.Crashed += OnCrashed;
            SettleSuspension();
            cargoView.Begin(session.Cargo);
            rules.Begin(session, turbo, telemetry, fuel);
        }

        private void OnDestroy()
        {
            pickups.Collected -= OnCollected;
            if (vehicle) vehicle.Crashed -= OnCrashed;
        }

        private void Update()
        {
            if (_input == null) return;
            sounds.HornHeld = _input.HornHeld && IsRunning && !_held && Time.timeScale > 0f;
            if (IsRunning && !_held && _input.TurboPressed && !vehicle.Halted && _turbo.TryUse())
            {
                _session.Tally.TurbosUsed++;
                _haptics.Play(HapticStrength.Light);
            }
        }

        // FixedUpdate stops when timeScale is 0, so pausing also stops the delivery clock.
        private void FixedUpdate()
        {
            if (_session == null || _held) return;
            if (!IsRunning)
            {
                Report();
                return;
            }

            var seconds = Time.fixedDeltaTime;
            _elapsed += seconds;
            _turbo.Tick(seconds);
            vehicle.TurboActive = _turbo.Active && !vehicle.Halted;

            if (_input.HornHeld) rules.Honk();
            _session.Tick(seconds);
            Report();
            var bumpMeters = CrossBumps();
            rules.Tick(seconds, _cursor.Distance, _cursor.Offset, track.SafeKmh(_cursor.Distance), bumpMeters);
            if (Mathf.Abs(track.FinishDistance - _cursor.Distance) < ArrivalMeters && vehicle.SpeedKmh < ArrivalSpeedKmh)
            {
                rules.Arriving();
                _session.Arrive();
            }
            RecoverIfStranded(seconds);

            if (!IsRunning) Finish();
        }

        // A speed bump taken fast shakes the load. Returns how far the next one is.
        private float CrossBumps()
        {
            var here = _cursor.Distance;
            var next = float.MaxValue;
            foreach (var bump in _bumps)
            {
                if (bump > here) next = Mathf.Min(next, bump - here);
                else if (_previousDistance < bump && here - _previousDistance < LongestStepMeters) Crash(vehicle.SpeedKmh / FullBumpKmh);
            }
            _previousDistance = here;
            return next;
        }

        private void Report()
        {
            _cursor.Update(vehicle.Body.position);
            var surface = vehicle.CurrentSurface;
            rules.Mark(_map, _cursor.Distance);
            _telemetry.Report(vehicle.SpeedKmh, Mathf.Max(0f, track.FinishDistance - _cursor.Distance), track.FinishDistance, surface ? surface.DisplayName : string.Empty);
        }

        private void Finish()
        {
            vehicle.ControlsEnabled = false;
            vehicle.TurboActive = false;
            rules.End();
            sounds.PlayResult(_session.Status == DeliveryStatus.Delivered);
        }

        private void OnCollected(PickupKind kind)
        {
            if (!IsRunning) return;
            if (kind == PickupKind.Coin)
            {
                _session.CollectCoin();
                _session.Tally.CoinsPicked++;
                sounds.PlayCoin();
            }
            else if (kind == PickupKind.Fuel)
            {
                _fuel.Add(FuelTank.CanAmount);
                sounds.PlayFuel();
            }
            else
            {
                _turbo.Add();
                sounds.PlayTurboPickup();
            }
        }

        private void OnCrashed(float kmh) => Crash(kmh / FullCrashKmh);

        private void Crash(float severity)
        {
            if (!IsRunning || _held || _elapsed < _settledAt || _elapsed < _nextCrashAt) return;
            if (severity < CargoCondition.SpillSeverity) return;
            _nextCrashAt = _elapsed + CrashAgainSeconds;
            var spilled = _session.Crash(severity);
            rules.Jolted(spilled);
            _haptics.Play(spilled > 0 ? HapticStrength.Heavy : HapticStrength.Light);
            if (spilled > 0) sounds.PlayParcelFall();
            else sounds.PlayWarning();
            if (!IsRunning) Finish();
        }

        private void RecoverIfStranded(float seconds)
        {
            var road = track.PoseAt(_cursor.Distance);
            var stranded = vehicle.transform.up.y < 0.3f ||
                           (vehicle.Body.position - road.position).sqrMagnitude > MaxMetersFromRoad * MaxMetersFromRoad;
            _strandedSeconds = stranded ? _strandedSeconds + seconds : 0f;
            if (_strandedSeconds < RecoverAfterSeconds) return;

            _strandedSeconds = 0f;
            if (vehicle.transform.up.y < 0.3f) Crash(1f); // Rolled over.
            road = track.PoseAt(_cursor.Distance, track.LaneOffset(true));
            road.position += Vector3.up * 0.3f;
            vehicle.Teleport(road);
            SettleSuspension();
        }

        // Being placed on the road is not a bump: ignore it until the suspension has taken the weight.
        private void SettleSuspension()
        {
            _settledAt = _elapsed + SettleSeconds;
        }
    }
}
