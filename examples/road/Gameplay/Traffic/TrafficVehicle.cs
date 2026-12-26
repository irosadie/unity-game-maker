using Example.Gameplay.Road;
using UnityEngine;

namespace Example.Gameplay.Traffic
{
    /// <summary>One vehicle that follows its lane. Kinematic: it can bump the player but is not pushed itself.</summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class TrafficVehicle : MonoBehaviour
    {
        private const float Acceleration = 2.2f;
        private const float Braking = 7f;
        private const float ReverseSpeed = 2.5f;
        private const float RoomMeters = 14f;
        private const float CreepSpeed = 12f / 3.6f;
        private const float BlinkSeconds = 0.35f;
        private const float MaxYaw = 38f;
        private const float DawdlePace = 0.5f;
        private const float YieldSpeed = 20f / 3.6f;
        private const float KerbMeters = 1.1f; // From a pulled over car's middle to the edge of the road.
        private const float AsideMeters = 0.4f; // Past the edge: a car that was honked at gets two wheels on the verge.
        private const float AsideSpeed = 14f / 3.6f;
        private const float AsideSeconds = 6f;

        [SerializeField] private Transform[] wheels;
        [SerializeField, Min(0.1f)] private float wheelRadius = 0.36f;
        [SerializeField, Min(1f)] private float length = 4.2f;
        [SerializeField] private GameObject leftSignal;
        [SerializeField] private GameObject rightSignal;

        private Rigidbody _body;
        private float _speed;
        private float _roll;
        private float _targetOffset;
        private float _signalledSeconds;
        private float _yaw;
        private bool _sudden;
        private int _signal; // -1 left, 1 right.
        private float _laneOffset;
        private float _kerbOffset;
        private float _asideOffset;
        private float _asideSeconds;

        public System.Collections.Generic.IReadOnlyList<Transform> Wheels => wheels;
        public float WheelRadius => wheelRadius;
        public float Distance { get; private set; }
        public bool Forward { get; private set; }
        public float Length => length;

        /// <summary>Backs off and waits, so whoever stands in the lane can get out of it.</summary>
        public bool GivingWay { get; set; }

        /// <summary>How long the player has been standing in the way.</summary>
        public float BlockedSeconds { get; set; }
        public float SpeedKmh => _speed * 3.6f;

        /// <summary>Meters to the right of the road center.</summary>
        public float Offset { get; private set; }

        public bool Turning { get; private set; }

        /// <summary>Still on its way across the given lane to the far side of the road.</summary>
        public bool CuttingAcross(float lane) => Turning && !Settled && _targetOffset > lane - 1f;

        /// <summary>Stopped halfway through a turn: somebody is in the way.</summary>
        public bool Stuck => Turning && !Settled && Mathf.Abs(_speed) < 0.3f;

        private bool Settled => Mathf.Abs(Offset - _targetOffset) < 0.1f;

        /// <summary>Pulls toward its edge of the road to let a siren through.</summary>
        public bool Yielding { get; set; }

        public Footprint Footprint => new(Distance, Offset, length, _yaw);

        /// <summary>Out of the way of somebody who honked.</summary>
        public bool Aside => _asideSeconds > 0f;

        /// <summary>Pulls over to the left and slows right down, for a while or until passed.</summary>
        public void StepAside()
        {
            _asideSeconds = AsideSeconds;
            _signal = -1;
        }

        /// <summary>Back to driving as usual, at once or when the time is up.</summary>
        public void Resume(float seconds = float.MaxValue)
        {
            if (!Aside) return;
            _asideSeconds -= seconds;
            if (!Aside && !Turning) _signal = 1;
        }

        /// <summary>Driving well below the normal pace.</summary>
        public bool Dawdling { get; set; }

        /// <summary>How much this driver differs from the normal speed of the road.</summary>
        public float Temper { get; private set; } = 1f;

        private void Awake() => _body = GetComponent<Rigidbody>();

        public void Spawn(RoadTrack track, float distance, bool forward, float temper)
        {
            Distance = distance;
            Forward = forward;
            Temper = temper;
            BlockedSeconds = 0f;
            GivingWay = false;
            Turning = false;
            Dawdling = false;
            Yielding = false;
            Offset = _targetOffset = _laneOffset = track.LaneOffset(forward);
            _kerbOffset = (forward ? -1f : 1f) * (track.Width / 2f - KerbMeters);
            _asideOffset = (forward ? -1f : 1f) * (track.Width / 2f + AsideMeters);
            _asideSeconds = 0f;
            _signal = 0;
            _yaw = 0f;
            ShowSignal(false);
            _speed = track.SurfaceAt(distance).CruiseKmh * temper / 3.6f;
            var pose = TargetPose(track);
            transform.SetPositionAndRotation(pose.position, pose.rotation);
            _body.position = pose.position;
            _body.rotation = pose.rotation;
        }

        /// <summary>
        /// Leaves the lane for the side of the road and stops there. A sudden driver gives hardly any
        /// warning, but the lamp always shows the way it goes.
        /// </summary>
        public void Turn(float offset, bool sudden)
        {
            Turning = true;
            _sudden = sudden;
            _targetOffset = offset;
            _signal = offset > Offset == Forward ? 1 : -1; // Seen from this driver's seat.
            _signalledSeconds = sudden ? -0.35f : -1.8f;
        }

        /// <param name="gap">Free meters ahead in this lane.</param>
        /// <param name="pace">Share of the normal speed that the weather allows.</param>
        /// <param name="space">Keeps this vehicle from moving into another one.</param>
        public void Drive(RoadTrack track, float gap, float seconds, float pace, TrafficSystem space)
        {
            // Slow enough to stop in the space that is left.
            var safe = Mathf.Sqrt(2f * 3.5f * Mathf.Max(0f, gap - 3f));
            var cruise = Mathf.Min(track.SurfaceAt(Distance).CruiseKmh * Temper * pace * (Dawdling ? DawdlePace : 1f), track.SafeKmh(Distance, Forward ? 30f : 0f));
            var wanted = Mathf.Min(cruise / 3.6f, safe);
            if (GivingWay) wanted = gap < RoomMeters ? -ReverseSpeed : 0f;
            if (Yielding && !Turning) wanted = Mathf.Min(wanted, YieldSpeed);
            if (Aside && !Turning) wanted = Mathf.Min(wanted, AsideSpeed);
            var braking = Braking;
            var offset = Offset;
            if (!Turning)
            {
                var home = Aside ? _asideOffset : Yielding ? _kerbOffset : _laneOffset;
                offset = Mathf.MoveTowards(Offset, home, Mathf.Min(Aside ? 2.4f : 1.6f, Mathf.Abs(_speed) * 0.5f) * seconds);
                if (!Aside && _signal > 0 && Mathf.Abs(offset - _laneOffset) < 0.1f) _signal = 0;
            }
            if (Turning)
            {
                _signalledSeconds += seconds;
                if (_signalledSeconds >= 0f)
                {
                    var arrived = Settled;
                    wanted = Mathf.Min(wanted, arrived ? 0f : CreepSpeed);
                    braking = _sudden ? 5f : 2.5f;
                    if (arrived) _signal = 0;
                    // A car cannot move sideways faster than its wheels carry it.
                    var sideways = Mathf.Min(_sudden ? 2.6f : 1.2f, _speed * 0.55f);
                    offset = Mathf.MoveTowards(Offset, _targetOffset, sideways * seconds);
                }
            }
            _speed = Mathf.MoveTowards(_speed, wanted, (wanted > _speed ? Acceleration : braking) * seconds);
            Advance(offset, seconds, space);

            var pose = TargetPose(track);
            _body.MovePosition(pose.position);
            _body.MoveRotation(pose.rotation);
        }

        // Sideways first, then along the road; neither if somebody is there.
        private void Advance(float offset, float seconds, TrafficSystem space)
        {
            if (offset != Offset && space.Blocks(this, Footprint, new Footprint(Distance, offset, length, _yaw))) offset = Offset;
            var lateral = (offset - Offset) / seconds;
            Offset = offset;

            var yaw = Mathf.MoveTowards(_yaw, Mathf.Clamp(Mathf.Atan2(lateral, Mathf.Max(_speed, 2f)) * Mathf.Rad2Deg, -MaxYaw, MaxYaw), 90f * seconds);
            if (!space.Blocks(this, Footprint, new Footprint(Distance, Offset, length, yaw))) _yaw = yaw;

            var distance = Distance + (Forward ? _speed : -_speed) * seconds;
            if (space.Blocks(this, Footprint, new Footprint(distance, Offset, length, _yaw))) _speed = 0f;
            else Distance = distance;
        }

        private void Update()
        {
            _roll = Mathf.Repeat(_roll + _speed * Time.deltaTime / wheelRadius * Mathf.Rad2Deg, 360f);
            foreach (var wheel in wheels) wheel.localRotation = Quaternion.Euler(_roll, 0f, 0f);
            ShowSignal(Mathf.Repeat(Time.time, BlinkSeconds * 2f) < BlinkSeconds);
        }

        private void ShowSignal(bool lit)
        {
            Show(leftSignal, lit && _signal < 0);
            Show(rightSignal, lit && _signal > 0);

            static void Show(GameObject lamp, bool on)
            {
                if (lamp && lamp.activeSelf != on) lamp.SetActive(on);
            }
        }

        private Pose TargetPose(RoadTrack track)
        {
            var pose = track.PoseAt(Distance, Offset);
            var bump = track.SurfaceAt(Distance).BumpHeight;
            var sway = (Mathf.PerlinNoise(Distance * 0.35f, 3f) - 0.5f) * bump;
            pose.position += Vector3.up * (sway * 0.5f);
            pose.rotation *= Quaternion.Euler(sway * 14f, (Forward ? 0f : 180f) + _yaw, (Mathf.PerlinNoise(Distance * 0.4f, 9f) - 0.5f) * bump * 22f);
            return pose;
        }
    }
}
