using System;
using System.Collections.Generic;
using Example.Domain.Delivery;
using Example.Domain.Weather;
using Example.Gameplay.Police;
using Example.Gameplay.Road;
using Example.Gameplay.Traffic;
using Example.Gameplay.Vehicle;
using Example.Gameplay.World;
using UnityEngine;

namespace Example.Gameplay.Delivery
{
    /// <summary>
    /// What can go wrong on the way besides dropped cargo: running out of fuel, running a red light and
    /// the police who come after that; also what the weather changes about them. Driven by <see cref="DeliveryRunner"/>.
    /// </summary>
    public sealed class RoadRules : MonoBehaviour
    {
        private const float FrontMeters = 2.3f; // From the vehicle's middle to its nose.
        private const float LightWarningSeconds = 6f; // Yellow, then room to brake gently.
        private const float MinTriggerMeters = 35f;
        private const float LightSightMeters = 90f;
        private const float RunningKmh = 3f;
        private const float WaitingMeters = 9f;
        private const float ReverseLockMeters = 25f;
        private const float PoliceStartMeters = 11f; // Close enough to be seen in the chase view.
        private const float ChaseBrakeLimit = 0.38f; // Pulling over must not throw the parcels.
        private const float TowWaitSeconds = 3f;
        private const float TowDelaySeconds = 60f;
        private const int TowPrice = 20;
        private const float TowedLevel = 0.5f;
        private const int CourtesyCoins = 5;
        private const float RoughCruiseKmh = 50f; // Every surface but smooth asphalt is slower than this.
        private const float FastOnRoughKmh = 60f;
        private const float BendWarningKmh = 12f; // Over the comfortable speed by this much.
        private const float BumpWarningMeters = 40f;
        private const float BumpWarningKmh = 28f;
        private const float WaterWarningMeters = 45f;
        private const float WaterWarningKmh = 25f;
        private const int EscapeCoins = 15;

        // Passing another car with less than this much air between the two, fast and without touching it.
        private const float NearMissMeters = 0.9f;
        private const float NearMissKmh = 25f;
        private const float BodiesHalfWidth = 1.8f; // Half the player's width plus half a car's.
        private const int NearMissCoins = 3;
        private const float NoBonusAfterTouchSeconds = 1.5f;

        [SerializeField] private VehicleController vehicle;
        [SerializeField] private TrafficLights lights;
        [SerializeField] private PoliceCar police;
        [SerializeField] private FollowCamera followCamera;
        [SerializeField] private DeliveryAudio sounds;
        [SerializeField] private WeatherSystem weather;
        [SerializeField] private TrafficSystem traffic;

        private readonly PoliceChase _chase = new();
        private DeliverySession _session;
        private TurboTank _turbo;
        private DriveTelemetry _telemetry;
        private FuelTank _fuel;
        private bool[] _waited;
        private bool[] _ran;
        private float _previousFront;
        private float _emptySeconds;
        private Notice _message;
        private int _messageValue;
        private float _messageSeconds;
        private bool _warnedLow;
        private readonly Dictionary<TrafficVehicle, float> _ahead = new();
        private float _sinceTouch = float.MaxValue;

        /// <summary>Hands over one emergency letter, if the driver has one. Set by the composition root.</summary>
        public Func<bool> ShowLetter { get; set; }

        /// <summary>Letters still in the glove box after the last one shown.</summary>
        public Func<int> LettersLeft { get; set; }

        /// <summary>The police have written the driver up.</summary>
        public event Action<Ticket> Ticketed;

        public void Begin(DeliverySession session, TurboTank turbo, DriveTelemetry telemetry, FuelTank fuel)
        {
            _session = session;
            _turbo = turbo;
            _telemetry = telemetry;
            _fuel = fuel;
            _waited = new bool[lights.Count];
            _ran = new bool[lights.Count];
            _previousFront = float.MaxValue;
            weather.Model.Changed += OnWeatherChanged;
            vehicle.Crashed += OnTouched;
            if (weather.Model.Kind != WeatherKind.Clear) OnWeatherChanged();
        }

        private void OnDestroy()
        {
            if (weather && weather.Model != null) weather.Model.Changed -= OnWeatherChanged;
            if (vehicle) vehicle.Crashed -= OnTouched;
        }

        private void OnWeatherChanged()
        {
            Show(weather.Model.Kind switch
            {
                WeatherKind.Hot => Notice.TurnedHot,
                WeatherKind.Rain => Notice.TurnedRain,
                WeatherKind.Storm => Notice.TurnedStorm,
                WeatherKind.Fog => Notice.TurnedFog,
                _ => Notice.TurnedClear
            });
        }

        /// <param name="bendKmh">The comfortable speed for the bends just ahead.</param>
        public void Tick(float seconds, float distance, float offset, float bendKmh, float bumpMeters)
        {
            var speed = vehicle.SpeedKmh;
            _messageSeconds -= seconds;
            var redAhead = WatchLights(distance, speed);
            UpdateChase(seconds, distance, offset, speed);
            WatchNearMisses(seconds, distance, offset, speed);
            UpdateFuel(seconds, speed);
            _session.Excuse(seconds * (1f / weather.Pace - 1f));

            Observe(seconds, speed);

            vehicle.Halted = _fuel.Empty;
            vehicle.EngineOff = _fuel.Empty;
            vehicle.ReverseLocked = _chase.Active || redAhead >= 0f && redAhead < ReverseLockMeters;
            vehicle.BrakeLimit = _chase.Active ? ChaseBrakeLimit : 1f;
            followCamera.Pursuit = _chase.Active;
            Announce(distance, offset, redAhead, bendKmh, bumpMeters);
        }

        // What the achievements and the orders of the day want to know about the road.
        private void Observe(float seconds, float speed)
        {
            if (weather.Model.Kind is WeatherKind.Rain or WeatherKind.Storm) _session.Tally.DroveInRain = true;
            if (weather.Model.Kind == WeatherKind.Storm) _session.Tally.DroveInStorm = true;
            if (OnRoughRoad && speed >= FastOnRoughKmh) _session.Tally.FastOnRoughSeconds += seconds;
        }

        private bool OnRoughRoad => vehicle.CurrentSurface && vehicle.CurrentSurface.CruiseKmh < RoughCruiseKmh;

        public void Honk() => traffic.Honk();

        /// <summary>Puts the truck, the police and the colours of the lights on the small map.</summary>
        public void Mark(RouteMap map, float distance)
        {
            map.Move(distance, police && police.Present ? police.Distance : null);
            for (var i = 0; i < lights.Count; i++) map.SetLight(i, lights.Color(i) != LightColor.Green);
        }

        /// <summary>
        /// Reaching the depot in the middle of a chase ends it with the plain fine. Nobody pulled over, so it does not
        /// count as that, and no letter is spent: there is no time left to save with one.
        /// </summary>
        public void Arriving()
        {
            if (_chase.Settle() != ChaseOutcome.Fined) return;
            _session.Tally.FineOnArrival = PoliceChase.Fine;
            _session.AddCoins(-PoliceChase.Fine);
        }

        public void End()
        {
            police.Hide();
            followCamera.Pursuit = false;
            vehicle.Halted = false;
            vehicle.ReverseLocked = false;
            vehicle.BrakeLimit = 1f;
            _telemetry.Announce(Notice.None);
        }

        // Returns how far the vehicle's nose is from a light that wants it to stop, or -1.
        private float WatchLights(float distance, float speed)
        {
            var front = distance + FrontMeters;
            var redAhead = -1f;
            for (var i = 0; i < lights.Count; i++)
            {
                var line = lights.StopLine(i);
                var ahead = line - front;
                if (ahead > 0f && ahead < Mathf.Max(MinTriggerMeters, speed / 3.6f * LightWarningSeconds)) lights.Trigger(i);

                var color = lights.Color(i);
                if (color != LightColor.Green && ahead > -0.5f && ahead < LightSightMeters) redAhead = Mathf.Max(0f, ahead);
                lights.Await(i, color == LightColor.Red && ahead > -0.5f && ahead < LightSightMeters && speed > 1f);

                // Out of fuel the truck rolls to a stop by itself; the driver cannot be blamed for where.
                if (color == LightColor.Red && _previousFront < line && front >= line && speed > RunningKmh && !_fuel.Empty) RunLight(i, distance);
                else if (color == LightColor.Red && speed < 1f && ahead > -0.5f && ahead < WaitingMeters) _waited[i] = true;

                if (color == LightColor.Green && _waited[i] && !_ran[i])
                {
                    _waited[i] = false;
                    _session.Tally.RedLightStops++;
                    _session.AddCoins(CourtesyCoins);
                    _turbo.Add();
                    sounds.PlayCoin();
                    Show(Notice.Courtesy);
                }
            }
            _previousFront = front;
            return redAhead;
        }

        private void RunLight(int light, float distance)
        {
            _ran[light] = true;
            _session.RegisterViolation();
            if (_chase.Active) return;
            _chase.Begin();
            police.Appear(distance - PoliceStartMeters, 0f, vehicle.SpeedKmh);
            sounds.PlayWarning();
        }

        private void UpdateChase(float seconds, float distance, float offset, float speed)
        {
            if (!police.Present) return;
            police.Drive(distance, offset, speed, seconds);
            if (!_chase.Active) return;

            var outcome = _chase.Tick(seconds, speed, vehicle.TurboActive, vehicle.IsBraking);
            switch (outcome)
            {
                case ChaseOutcome.Fined:
                    _session.Tally.PulledOver++;
                    Settle(PoliceChase.Fine, PoliceChase.FineSeconds, Notice.Fined);
                    break;
                case ChaseOutcome.Caught:
                    Settle(PoliceChase.CaughtFine, PoliceChase.CaughtSeconds, Notice.Caught);
                    break;
                case ChaseOutcome.Escaped:
                    police.GiveUp();
                    _session.Tally.Escapes++;
                    _session.AddCoins(EscapeCoins);
                    sounds.PlayCoin();
                    Show(Notice.Escaped);
                    break;
            }
        }

        private void OnTouched(float kmh) => _sinceTouch = 0f;

        // A car the player has just got past, close and fast: a few coins and a word of praise.
        private void WatchNearMisses(float seconds, float distance, float offset, float speed)
        {
            _sinceTouch += seconds;
            foreach (var car in traffic.Vehicles)
            {
                if (!car.gameObject.activeSelf)
                {
                    _ahead.Remove(car);
                    continue;
                }

                var ahead = car.Distance - distance;
                var passed = _ahead.TryGetValue(car, out var before) && before > 0f && ahead <= 0f;
                _ahead[car] = ahead;
                if (!passed || speed < NearMissKmh || _sinceTouch < NoBonusAfterTouchSeconds) continue;

                var air = Mathf.Abs(car.Offset - offset) - BodiesHalfWidth;
                if (air <= 0.05f || air >= NearMissMeters) continue;
                _session.Tally.NearMisses++;
                _session.AddCoins(NearMissCoins);
                sounds.PlayCoin();
                Show(Notice.NearMiss);
            }
        }

        private void Settle(int fine, float delay, Notice notice)
        {
            var fled = notice == Notice.Caught;
            var coins = _session.Coins;
            var time = _session.Now;
            var excused = ShowLetter?.Invoke() == true;
            if (excused)
            {
                fine = 0;
                notice = Notice.Excused;
            }
            else
            {
                _session.AddCoins(-fine);
                _session.Delay(delay);
            }
            police.Silence();
            sounds.PlayWarning();
            Show(notice);
            Ticketed?.Invoke(new Ticket(fled, fine, coins, _session.Coins, time, _session.Now, _session.TargetAt, excused, excused ? LettersLeft?.Invoke() ?? 0 : 0));
        }

        /// <summary>The driver has the ticket: the police drive on.</summary>
        public void TicketClosed()
        {
            if (police.Present) police.Leave();
            // Being pulled over moved the vehicle; whatever line it crossed on the way is not a new offence.
            _previousFront = float.MaxValue;
        }

        private void UpdateFuel(float seconds, float speed)
        {
            // A chase is settled by driving alone: running dry in the middle would mean a fine and the tow truck for one thing.
            if (!_chase.Active) _fuel.Drive(speed / 3.6f * seconds * weather.FuelUse, OnRoughRoad, vehicle.TurboActive);

            if (_fuel.Low && !_warnedLow) sounds.PlayWarning();
            _warnedLow = _fuel.Low;

            if (!_fuel.Empty) return;
            if (speed >= RunningKmh) return;
            _emptySeconds += seconds;
            if (_emptySeconds < TowWaitSeconds) return;

            _emptySeconds = 0f;
            _fuel.Add(TowedLevel);
            _session.AddCoins(-TowPrice);
            _session.Delay(TowDelaySeconds);
            sounds.PlayFuel();
            Show(Notice.Towed);
        }

        /// <summary>The load has just taken a hard hit.</summary>
        /// <param name="spilled">How many parcels it cost; zero when luck held.</param>
        public void Jolted(int spilled) => Show(spilled > 0 ? Notice.Spilled : Notice.Shaken, spilled);

        private void Show(Notice message, int value = 0)
        {
            _messageValue = value;
            _message = message;
            _messageSeconds = 3.5f;
        }

        private void Announce(float distance, float offset, float redAhead, float bendKmh, float bumpMeters)
        {
            var speed = vehicle.SpeedKmh;
            var notice = NoticeBoard.Choose(new RoadSituation
            {
                Chased = _chase.Active,
                OutOfFuel = _fuel.Empty,
                LightAhead = redAhead >= 0f,
                Moving = speed > RunningKmh,
                WaterAhead = speed > WaterWarningKmh && weather.MetersToWater(distance, offset) < WaterWarningMeters,
                BumpAhead = speed > BumpWarningKmh && bumpMeters < BumpWarningMeters,
                TooFastForBend = speed > bendKmh + BendWarningKmh,
                FuelLow = _fuel.Low,
                Message = _messageSeconds > 0f ? _message : Notice.None
            });
            // For the police the number is the seconds until they decide.
            _telemetry.Announce(notice, notice == Notice.Chased ? Mathf.CeilToInt(_chase.SecondsLeft) : notice == _message ? _messageValue : 0);
        }
    }
}
