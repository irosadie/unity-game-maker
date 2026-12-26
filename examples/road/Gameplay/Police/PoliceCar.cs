using Example.Gameplay.Characters;
using Example.Gameplay.Road;
using Example.Gameplay.Traffic;
using UnityEngine;

namespace Example.Gameplay.Police
{
    /// <summary>
    /// The patrol car. Follows the player, steering around whatever is on the road and waiting where
    /// there is no way through, then drives off or gives up.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public sealed class PoliceCar : MonoBehaviour
    {
        private enum Mode
        {
            Following,
            Parked,
            Leaving,
            GivingUp
        }

        private const float TopSpeed = 125f / 3.6f;
        private const float ChaseSpeed = 125f / 3.6f; // Stays on the tail: getting away is up to the turbo and the dice.
        private const float OvertakeSpeed = 130f / 3.6f;
        private const float Acceleration = 5f;
        private const float Braking = 10f;
        private const float KeepMeters = 9.5f;
        private const float BlinkSeconds = 0.16f;
        private const float MaxOffset = 3f;
        private const float SideSpeed = 3f;
        private const float DoorDegrees = 62f;
        private const float DoorSeconds = 0.7f;
        private const float MaxYaw = 9f;
        private const float NodPerAcceleration = 0.32f; // Degrees the nose dips for every m/s² of braking.

        [SerializeField] private RoadTrack track;
        [SerializeField] private TrafficSystem traffic;
        [SerializeField] private Transform[] wheels;
        [SerializeField, Min(0.1f)] private float wheelRadius = 0.36f;
        [SerializeField] private AudioSource siren;
        [SerializeField] private Transform body;
        [SerializeField] private Transform door;
        [SerializeField] private Actor officer;
        [SerializeField] private Vector3 seat = new(0.37f, 0.27f, -0.02f);

        [Header("Light bar")]
        [SerializeField] private Renderer redBar;
        [SerializeField] private Renderer blueBar;
        [SerializeField] private Material red;
        [SerializeField] private Material blue;
        [SerializeField] private Material redOff;
        [SerializeField] private Material blueOff;
        [SerializeField] private Light glow;

        private Mode _mode;
        private float _speed;
        private float _offset;
        private float _roll;
        private float _leftSeconds;
        private float _yaw;
        private float _movedFrom;
        private float _nod;
        private float _nodSpeed;
        private float _lastSpeed;
        private float _doorOpen;
        private Rigidbody _body;

        public bool Present => gameObject.activeSelf;
        public float Distance { get; private set; }
        public float Offset => _offset;
        public float Length => 4.2f;
        public float Speed => _speed;

        /// <summary>The man at the wheel, who gets out to write a ticket.</summary>
        public Actor Officer => officer;

        /// <summary>Whether the driver's door stands open.</summary>
        public bool DoorOpen { get; set; }

        public Footprint Footprint => new(Distance, _offset, Length);
        private Rigidbody Body => _body ? _body : _body = GetComponent<Rigidbody>();
        public System.Collections.Generic.IReadOnlyList<Transform> Wheels => wheels;
        public float WheelRadius => wheelRadius;

        public void Appear(float distance, float playerOffset, float playerKmh)
        {
            FindRoom(Mathf.Max(2f, distance), playerOffset);
            _speed = Mathf.Min(ChaseSpeed, playerKmh / 3.6f);
            _mode = Mode.Following;
            Place(Distance, _offset);
            siren.Play();
        }

        /// <summary>Takes its place behind the driver it is pulling over, lights on, standing or still rolling.</summary>
        public void Park(float distance, float offset, float kmh)
        {
            Place(distance, offset);
            _speed = _lastSpeed = kmh / 3.6f;
            _mode = Mode.Parked;
            if (kmh <= 0f) siren.Stop();
            else if (!siren.isPlaying) siren.Play();
        }

        public void Silence() => siren.Stop();

        /// <summary>Puts the officer back behind the wheel.</summary>
        public void SeatOfficer()
        {
            officer.Relax();
            officer.transform.SetParent(transform, false);
            officer.transform.SetLocalPositionAndRotation(seat, Quaternion.identity);
            officer.Play("Sit", 0f);
            DoorOpen = false;
            _doorOpen = 0f;
        }

        /// <summary>
        /// Follows a driver who is pulling over and stops behind. Call every physics step instead of <see cref="Drive"/>.
        /// </summary>
        /// <param name="ahead">Where the driver is along the road.</param>
        /// <param name="behind">How far to stay back, from middle to middle.</param>
        /// <param name="offset">The line to move over to.</param>
        public void Tail(float ahead, float speed, float behind, float offset, float seconds)
        {
            _mode = Mode.Parked;
            var gap = ahead - Distance - behind;
            var wanted = Mathf.Clamp(speed + gap * 0.9f, 0f, TopSpeed);
            if (gap < 0.05f && speed < 0.3f) wanted = 0f;
            _speed = Mathf.MoveTowards(_speed, wanted, (wanted > _speed ? Acceleration : Braking) * seconds);
            _offset = Mathf.MoveTowards(_offset, offset, _speed * 0.16f * seconds);
            Distance += _speed * seconds;
            Move(seconds);
        }

        /// <summary>Drives away once the matter is settled.</summary>
        public void Leave()
        {
            SeatOfficer();
            _mode = Mode.Leaving;
            _leftSeconds = 0f;
            siren.Stop();
        }

        public void GiveUp()
        {
            _mode = Mode.GivingUp;
            _leftSeconds = 0f;
            siren.Stop();
        }

        public void Hide()
        {
            siren.Stop();
            gameObject.SetActive(false);
        }

        private void Place(float distance, float offset)
        {
            Distance = distance;
            _offset = offset;
            gameObject.SetActive(true);
            SeatOfficer();
            _yaw = 0f;
            _movedFrom = offset;
            var pose = track.PoseAt(Distance, _offset);
            transform.SetPositionAndRotation(pose.position, pose.rotation);
            Body.position = pose.position;
            Body.rotation = pose.rotation;
        }

        /// <summary>Call every physics step while present.</summary>
        public void Drive(float playerDistance, float playerOffset, float playerKmh, float seconds)
        {
            var gap = playerDistance - Distance;
            var wanted = 0f;
            var target = BesideOffset(playerOffset);
            switch (_mode)
            {
                case Mode.Following:
                    // As fast as the player, plus whatever closes the gap to the chosen distance.
                    wanted = Mathf.Clamp(playerKmh / 3.6f + (gap - KeepMeters) * 0.8f, 0f, ChaseSpeed);
                    break;
                case Mode.Leaving:
                    _leftSeconds += seconds;
                    wanted = OvertakeSpeed;
                    target = 0f;
                    if (-gap > 90f || _leftSeconds > 9f || Distance > track.Length - 10f) Hide();
                    break;
                case Mode.GivingUp:
                    _leftSeconds += seconds;
                    if (gap > 80f || gap < -20f || _leftSeconds > 8f) Hide();
                    break;
            }

            if (!Present) return;

            var lane = ClearestLane(target, playerOffset);
            var free = traffic.FreeAhead(this, Footprint, out var theirSpeed);
            wanted = Mathf.Min(wanted, Mathf.Max(0f, theirSpeed) + Mathf.Sqrt(2f * 6f * Mathf.Max(0f, free - 1.5f)));
            _speed = Mathf.MoveTowards(_speed, wanted, (wanted > _speed ? Acceleration : Braking) * seconds);

            var offset = Mathf.MoveTowards(_offset, lane, SideSpeed * seconds);
            if (!traffic.Blocks(this, Footprint, new Footprint(Distance, offset, Length))) _offset = offset;
            var distance = Mathf.Min(Distance + _speed * seconds, track.Length - 6f);
            if (traffic.Blocks(this, Footprint, new Footprint(distance, _offset, Length))) _speed = 0f;
            else Distance = distance;

            Move(seconds);
        }

        // Points where it is going, so that changing lanes looks steered and not slid.
        private void Move(float seconds)
        {
            var forward = _speed * seconds;
            var yaw = forward > 0.005f ? Mathf.Clamp(Mathf.Atan2(_offset - _movedFrom, forward) * Mathf.Rad2Deg, -MaxYaw, MaxYaw) : _yaw;
            _movedFrom = _offset;
            _yaw = Mathf.Lerp(_yaw, yaw, 1f - Mathf.Exp(-5f * seconds));
            var pose = track.PoseAt(Distance, _offset);
            Body.MovePosition(pose.position);
            Body.MoveRotation(pose.rotation * Quaternion.Euler(0f, _yaw, 0f));
        }

        // The nose dips under braking and comes back up; the door swings.
        private void Settle(float seconds)
        {
            if (seconds <= 0f) return;
            var braking = (_lastSpeed - _speed) / seconds;
            _lastSpeed = _speed;
            _nod = Mathf.SmoothDamp(_nod, Mathf.Clamp(braking, -4f, 8f) * NodPerAcceleration, ref _nodSpeed, 0.16f);
            body.localRotation = Quaternion.Euler(_nod, 0f, 0f);
            _doorOpen = Mathf.MoveTowards(_doorOpen, DoorOpen ? 1f : 0f, seconds / DoorSeconds);
            door.localRotation = Quaternion.Euler(0f, -DoorDegrees * Mathf.SmoothStep(0f, 1f, _doorOpen), 0f);
        }

        // Next to the player's line, on the side that has room.
        private static float BesideOffset(float playerOffset) =>
            Mathf.Clamp(playerOffset > 0f ? playerOffset - 2.5f : playerOffset + 2.3f, -MaxOffset, MaxOffset);

        // The wanted line if the road ahead allows it, otherwise whichever goes furthest.
        private float ClearestLane(float wanted, float playerOffset)
        {
            var enough = 8f + _speed * 1.5f;
            var best = wanted;
            var bestFree = -1f;
            foreach (var lane in new[] { wanted, 0f, Mathf.Clamp(playerOffset, -MaxOffset, MaxOffset), -MaxOffset, MaxOffset })
            {
                var free = traffic.FreeAhead(this, new Footprint(Distance, lane, Length), out _);
                if (free >= enough) return lane;
                if (free <= bestFree) continue;
                best = lane;
                bestFree = free;
            }
            return best;
        }

        // Appears beside the player's line, or a little further back if that spot is taken.
        private void FindRoom(float distance, float playerOffset)
        {
            var lanes = new[] { BesideOffset(playerOffset), 0f, Mathf.Clamp(playerOffset, -MaxOffset, MaxOffset) };
            for (var back = 0f; back <= 18f; back += 3f)
            foreach (var lane in lanes)
            {
                Distance = Mathf.Max(2f, distance - back);
                _offset = lane;
                if (!traffic.IsOccupied(this, Footprint)) return;
            }
        }

        private void Update()
        {
            _roll = Mathf.Repeat(_roll + _speed * Time.deltaTime / wheelRadius * Mathf.Rad2Deg, 360f);
            foreach (var wheel in wheels) wheel.localRotation = Quaternion.Euler(_roll, 0f, 0f);

            var first = Mathf.Repeat(Time.time, BlinkSeconds * 2f) < BlinkSeconds;
            redBar.sharedMaterial = first ? red : redOff;
            blueBar.sharedMaterial = first ? blueOff : blue;
            glow.color = first ? new Color(1f, 0.08f, 0.05f) : new Color(0.10f, 0.25f, 1f);
            Settle(Time.deltaTime);
        }
    }
}
