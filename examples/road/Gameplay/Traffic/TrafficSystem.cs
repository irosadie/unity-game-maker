using System.Collections.Generic;
using Example.Domain.Delivery;
using Example.Gameplay.Levels;
using Example.Gameplay.Police;
using Example.Gameplay.Road;
using Example.Gameplay.Vehicle;
using Example.Gameplay.World;
using UnityEngine;

namespace Example.Gameplay.Traffic
{
    /// <summary>Keeps a few vehicles on the road around the player, oncoming and in the same direction.</summary>
    public sealed class TrafficSystem : MonoBehaviour
    {
        private const float BehindMeters = 45f;
        private const float AheadMeters = 230f;
        private const float LaneHalfWidth = 1.9f;
        private const float PatienceSeconds = 1.5f;
        private const float ClearMeters = 0.5f;
        private const float QueueMeters = 4f;
        private const float CrossingRoomMeters = 10f; // Left for a car that cuts across in front.
        private const float PlayerLength = 4.2f;

        // Cars that leave their lane: now and then, and only every other one without proper warning.
        private const float FirstTurnSeconds = 15f;
        private const float DawdlePatience = 8f;
        private const float ShoulderOffset = 5.2f;
        private const float DrivingKmh = 4f;
        private const float SummonMeters = 100f; // Small on screen, and soon caught up with.

        // Who hears the horn: whoever is in the way, not too far ahead.
        private const float HonkMeters = 55f;
        private const float HonkWidth = 2.5f;
        private const float PassedMeters = 6f;

        // How far ahead of a siren drivers make room. Oncoming ones close in faster.
        private const float YieldMeters = 55f;
        private const float OncomingYieldMeters = 100f;
        private const float YieldBehindMeters = 6f;

        [SerializeField] private RoadTrack track;
        [SerializeField] private VehicleController player;
        [SerializeField] private TrafficLights lights;
        [SerializeField] private PoliceCar police;
        [SerializeField] private WeatherSystem weather;
        [SerializeField] private TrafficVehicle[] prefabs;

        private readonly List<TrafficVehicle> _vehicles = new();
        private int oncoming;
        private int sameDirection;
        private int seed;
        private float BetweenTurnSeconds;
        private int MaxTurns;
        private System.Random _random;
        private RoadCursor _player;
        private float _turnIn = FirstTurnSeconds;
        private int _turns;
        private float _dawdled; // How long somebody has been slow, waiting for the chance to turn.
        private Vector2? _closed;

        public IReadOnlyList<TrafficVehicle> Vehicles => _vehicles;

        /// <summary>Call before the scene wakes up.</summary>
        public void Use(LevelLayout level)
        {
            oncoming = level.Oncoming;
            sameDirection = level.SameDirection;
            seed = level.TrafficSeed;
            BetweenTurnSeconds = level.TurnEverySeconds;
            MaxTurns = level.MaxTurns;
        }

        private Footprint PlayerFootprint
        {
            get
            {
                var road = track.PoseAt(_player.Distance);
                var yaw = Vector3.Angle(road.forward, Vector3.ProjectOnPlane(player.transform.forward, road.up));
                return new Footprint(_player.Distance, _player.Offset, PlayerLength, yaw);
            }
        }

        /// <summary>Whether moving would push <paramref name="self"/> into another vehicle, the player included.</summary>
        public bool Blocks(Component self, in Footprint from, in Footprint to)
        {
            foreach (var other in _vehicles)
                if (other != self && other.gameObject.activeSelf && to.PushesInto(other.Footprint, from)) return true;
            if (police != self && police.Present && to.PushesInto(police.Footprint, from)) return true;
            return to.PushesInto(PlayerFootprint, from);
        }

        public bool IsOccupied(Component self, in Footprint spot)
        {
            foreach (var other in _vehicles)
                if (other != self && other.gameObject.activeSelf && spot.Overlaps(other.Footprint)) return true;
            if (police != self && police.Present && spot.Overlaps(police.Footprint)) return true;
            return spot.Overlaps(PlayerFootprint);
        }

        /// <summary>Free meters ahead of the spot in its lane, and how fast whatever ends them moves forward.</summary>
        public float FreeAhead(Component self, in Footprint spot, out float speed)
        {
            var free = float.MaxValue;
            var found = 0f;
            foreach (var other in _vehicles)
                if (other != self && other.gameObject.activeSelf)
                    Consider(spot, other.Footprint, (other.Forward ? other.SpeedKmh : -other.SpeedKmh) / 3.6f);
            Consider(spot, PlayerFootprint, player.SpeedKmh / 3.6f);
            speed = found;
            return free;

            void Consider(in Footprint from, in Footprint other, float itsSpeed)
            {
                if (other.Distance <= from.Distance || !from.InLineWith(other) || from.GapTo(other) >= free) return;
                free = from.GapTo(other);
                found = itsSpeed;
            }
        }

        /// <summary>Call while the player honks: cars in the way ahead pull over.</summary>
        public void Honk()
        {
            foreach (var vehicle in _vehicles)
            {
                if (!vehicle.gameObject.activeSelf || vehicle.Turning) continue;
                var ahead = vehicle.Distance - _player.Distance;
                if (ahead > 0f && ahead < HonkMeters && Mathf.Abs(vehicle.Offset - _player.Offset) < HonkWidth) vehicle.StepAside();
            }
        }

        private void Start()
        {
            _random = new System.Random(seed);
            _player = new RoadCursor(track);
            for (var i = 0; i < oncoming + sameDirection; i++)
            {
                var vehicle = Instantiate(prefabs[i % prefabs.Length], transform);
                _vehicles.Add(vehicle);
                var forward = i >= oncoming;
                Send(vehicle, forward ? 95f + 160f * (i - oncoming) : 110f + 62f * i, forward);
            }
        }

        private void FixedUpdate()
        {
            _player.Update(player.Body.position);
            foreach (var vehicle in _vehicles)
            {
                if (!vehicle.gameObject.activeSelf)
                {
                    Respawn(vehicle);
                    continue;
                }

                var gap = Gap(vehicle);
                MakeWay(vehicle);
                Yield(vehicle);
                // Once the one who honked is past, back onto the road.
                var past = (_player.Distance - vehicle.Distance) * (vehicle.Forward ? 1f : -1f) > PassedMeters;
                vehicle.Resume(vehicle.Forward && past ? float.MaxValue : Time.fixedDeltaTime);
                vehicle.Drive(track, gap, Time.fixedDeltaTime, weather.Pace, this);
                var ahead = vehicle.Distance - _player.Distance;
                var passed = ahead < -BehindMeters || ahead > AheadMeters + 60f;
                if (passed || vehicle.Distance < 8f || vehicle.Distance > track.Length - 8f) vehicle.gameObject.SetActive(false);
            }
            ScheduleTurn();
        }

        private void ScheduleTurn()
        {
            foreach (var vehicle in _vehicles) vehicle.Dawdling = false;
            if (_turns >= MaxTurns || player.SpeedKmh < DrivingKmh) return;
            _turnIn -= Time.fixedDeltaTime;
            if (_turnIn > 0f || police.Present) return;

            // Every second one is the sudden kind: across the road to the right.
            // If the road never clears for that, an ordinary turn has to do, and failing that none at all.
            var sudden = _turns % 2 == 1 && _dawdled < DawdlePatience;
            if (_dawdled >= 2f * DawdlePatience)
            {
                _dawdled = 0f;
                _turnIn = BetweenTurnSeconds;
                return;
            }
            foreach (var vehicle in _vehicles)
            {
                if (!CanTurn(vehicle, sudden)) continue;
                vehicle.Turn(sudden ? ShoulderOffset : -ShoulderOffset, sudden);
                _turns++;
                _turnIn = BetweenTurnSeconds;
                _dawdled = 0f;
                return;
            }
            // Someone further up slows down, as drivers do before turning off, until the player is close.
            foreach (var vehicle in _vehicles)
            {
                var ahead = vehicle.Distance - _player.Distance;
                if (!vehicle.Forward || !vehicle.gameObject.activeSelf || vehicle.Turning || ahead < 0f || ahead > SummonMeters + 50f) continue;
                // Not where it may not turn anyway, or the player is held up for nothing.
                vehicle.Dawdling = !lights.NearCrossing(vehicle.Distance, 50f) && vehicle.Distance < track.FinishDistance - 80f;
                if (vehicle.Dawdling) _dawdled += Time.fixedDeltaTime;
                return;
            }
            Summon();
        }

        // Nobody to do the turning: a driver who is out of sight is moved up ahead, to be caught up with.
        private void Summon()
        {
            var distance = _player.Distance + SummonMeters;
            if (distance > track.FinishDistance - 100f || !IsFree(distance, true)) return;
            TrafficVehicle spare = null;
            foreach (var vehicle in _vehicles)
            {
                if (!vehicle.Forward) continue;
                var ahead = vehicle.Distance - _player.Distance;
                if (!vehicle.gameObject.activeSelf || ahead < -25f || ahead > SummonMeters + 50f) spare = vehicle;
            }
            if (!spare) return;
            Send(spare, distance, true);
            spare.gameObject.SetActive(true);
        }

        // Just ahead of the player and away from crossings and the school. Crossing to the right also
        // needs the other lane to be clear for a moment.
        private bool CanTurn(TrafficVehicle vehicle, bool across)
        {
            if (!vehicle.gameObject.activeSelf || !vehicle.Forward || vehicle.Turning || vehicle.Aside) return false;
            var ahead = vehicle.Distance - _player.Distance;
            if (ahead < 8f || ahead > 45f || vehicle.Distance > track.FinishDistance - 80f || lights.NearCrossing(vehicle.Distance, 50f)) return false;
            if (!across) return true;
            foreach (var other in _vehicles)
            {
                var coming = other.Distance - vehicle.Distance;
                if (!other.Forward && other.gameObject.activeSelf && coming > -8f && coming < 45f) return false;
            }
            return true;
        }

        private void Respawn(TrafficVehicle vehicle)
        {
            var distance = _player.Distance + AheadMeters * Mathf.Lerp(0.75f, 1f, (float)_random.NextDouble());
            // Nobody appears in view near the school, where the road ends.
            if (distance > track.Length - 12f || !IsFree(distance, vehicle.Forward)) return;
            if (police.Present && Mathf.Abs(police.Distance - distance) < 20f) return;
            Send(vehicle, distance, vehicle.Forward);
            vehicle.gameObject.SetActive(true);
        }

        private void Send(TrafficVehicle vehicle, float distance, bool forward)
        {
            var temper = Mathf.Lerp(forward ? 0.62f : 0.85f, forward ? 0.78f : 1.1f, (float)_random.NextDouble());
            vehicle.Spawn(track, distance, forward, temper);
        }

        private bool IsFree(float distance, bool forward)
        {
            foreach (var other in _vehicles)
                if (other.gameObject.activeSelf && other.Forward == forward && Mathf.Abs(other.Distance - distance) < 40f) return false;
            return true;
        }

        /// <summary>Takes the cars on a stretch off the road; they come back further ahead.</summary>
        public void Clear(float from, float to)
        {
            foreach (var vehicle in _vehicles)
                if (vehicle.Distance > from && vehicle.Distance < to) vehicle.gameObject.SetActive(false);
        }

        /// <summary>Keeps everybody off a stretch: whoever is on it disappears, and the rest wait outside.</summary>
        public void Close(float from, float to)
        {
            Clear(from, to);
            _closed = new Vector2(from, to);
        }

        public void Reopen() => _closed = null;

        private void Yield(TrafficVehicle vehicle)
        {
            var ahead = police.Present ? vehicle.Distance - police.Distance : float.MinValue;
            vehicle.Yielding = ahead > -YieldBehindMeters && ahead < (vehicle.Forward ? YieldMeters : OncomingYieldMeters);
        }

        // A player facing an oncoming driver stops them both, and easy mode would then wait forever.
        private void MakeWay(TrafficVehicle vehicle)
        {
            if (vehicle.Forward) return;
            if (HoldsUpATurn(vehicle))
            {
                vehicle.GivingWay = true;
                return;
            }
            var aside = Mathf.Abs(_player.Offset - track.LaneOffset(false));
            var gap = vehicle.Distance - _player.Distance - (PlayerLength + vehicle.Length) / 2f;
            if (vehicle.GivingWay || QueuedBehindReversing(vehicle))
            {
                vehicle.GivingWay = aside < LaneHalfWidth + ClearMeters && gap > -PlayerLength;
                return;
            }

            var faceToFace = aside < LaneHalfWidth && gap > -2f && gap < 6f && Mathf.Abs(vehicle.SpeedKmh) < 2f && player.SpeedKmh < 8f;
            vehicle.BlockedSeconds = faceToFace ? vehicle.BlockedSeconds + Time.fixedDeltaTime : 0f;
            vehicle.GivingWay = vehicle.BlockedSeconds > PatienceSeconds;
        }

        // Nose to nose with a driver halfway across: neither can go on unless this one backs off.
        private bool HoldsUpATurn(TrafficVehicle vehicle)
        {
            var mine = vehicle.Footprint;
            foreach (var other in _vehicles)
                if (other.Forward && other.gameObject.activeSelf && other.Stuck && other.Distance < vehicle.Distance &&
                    mine.InLineWith(other.Footprint) && mine.GapTo(other.Footprint) < QueueMeters) return true;
            return false;
        }

        // Whoever waits right behind a reversing driver has to back off too.
        private bool QueuedBehindReversing(TrafficVehicle vehicle)
        {
            foreach (var other in _vehicles)
            {
                if (other == vehicle || other.Forward || !other.GivingWay || !other.gameObject.activeSelf) continue;
                var ahead = vehicle.Distance - other.Distance;
                if (ahead > 0f && ahead - (other.Length + vehicle.Length) / 2f < QueueMeters) return true;
            }
            return false;
        }

        private float Gap(TrafficVehicle vehicle)
        {
            var direction = vehicle.Forward ? 1f : -1f;
            var gap = float.MaxValue;
            var mine = vehicle.Footprint;
            foreach (var other in _vehicles)
                // A driver cutting across leaves it to the oncoming ones to stop, or both would wait forever.
                if (other != vehicle && other.gameObject.activeSelf && !(vehicle.Turning && other.Forward != vehicle.Forward))
                {
                    // An oncoming driver stops well short of one cutting across, so that it can get over.
                    if (!vehicle.Forward && other.CuttingAcross(vehicle.Offset) && other.Distance < mine.Distance)
                        gap = Mathf.Min(gap, mine.GapTo(other.Footprint) - CrossingRoomMeters);
                    else Consider(other.Footprint);
                }
            Consider(PlayerFootprint);
            if (police.Present) Consider(police.Footprint);
            ConsiderLight();
            if (_closed is { } closed)
            {
                var edge = vehicle.Forward ? closed.x - mine.Distance : mine.Distance - closed.y;
                if (edge > -1f) gap = Mathf.Min(gap, edge);
            }
            return gap;

            // A red light is something to stop behind, like a car at the line.
            void ConsiderLight()
            {
                if (!lights.TryGetStop(vehicle.Distance + direction * vehicle.Length / 2f, vehicle.Forward, out var meters, out var color)) return;
                var speed = vehicle.SpeedKmh / 3.6f;
                if (color == LightColor.Yellow && meters < speed * speed / 7f) return;
                gap = Mathf.Min(gap, meters + 2.5f);
            }

            void Consider(in Footprint other)
            {
                if ((other.Distance - mine.Distance) * direction > 0f && mine.InLineWith(other))
                    gap = Mathf.Min(gap, mine.GapTo(other));
            }
        }
    }
}
