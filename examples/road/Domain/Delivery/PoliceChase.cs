using System;

namespace Example.Domain.Delivery
{
    public enum ChaseOutcome
    {
        None,

        /// <summary>The driver pulled over.</summary>
        Fined,

        /// <summary>The driver ran and was caught.</summary>
        Caught,

        Escaped
    }

    /// <summary>
    /// What happens between running a red light and settling it with the police (PRD 4.6). Flat out with the turbo
    /// nobody is caught, a slow runaway always is, and in between the dice decide.
    /// </summary>
    public sealed class PoliceChase
    {
        public const int Fine = 25;
        public const int CaughtFine = 2 * Fine;
        public const float FineSeconds = 20f;
        public const float CaughtSeconds = 60f;

        /// <summary>This fast with the turbo on gets away for certain.</summary>
        public const float SureKmh = 100f;

        /// <summary>Fast enough to try one's luck with the dice.</summary>
        public const float DiceKmh = 75f;

        public const float DecideAfter = 8f; // Time to read the banner and choose: brake, or floor it.

        private const float StoppedKmh = 3f;
        private const float StoppedFor = 1f;
        private const float LongestSeconds = 20f; // A driver who keeps braking gets a verdict anyway.

        private readonly Func<int> _die;
        private float _elapsed;
        private float _running;
        private float _stopped;
        private float _best;

        /// <param name="die">Throws one die, 1 to 6. Chance, unless a test says otherwise.</param>
        public PoliceChase(Func<int> die = null)
        {
            if (die == null)
            {
                var random = new Random();
                die = () => random.Next(1, 7);
            }
            _die = die;
        }

        public bool Active { get; private set; }

        /// <summary>Until the police make up their mind.</summary>
        public float SecondsLeft => Math.Max(0f, DecideAfter - _running);

        public void Begin()
        {
            Active = true;
            _elapsed = _running = _stopped = _best = 0f;
        }

        public ChaseOutcome Tick(float seconds, float speedKmh, bool turbo, bool braking)
        {
            if (!Active) return ChaseOutcome.None;
            _elapsed += seconds;
            _stopped = speedKmh < StoppedKmh ? _stopped + seconds : 0f;
            if (_stopped >= StoppedFor) return End(ChaseOutcome.Fined);
            if (turbo && speedKmh >= SureKmh) return End(ChaseOutcome.Escaped);

            _best = Math.Max(_best, speedKmh);
            // Somebody braking is on the way to the side of the road, not running: the police wait.
            if (!braking) _running += seconds;
            if (_running < DecideAfter && _elapsed < LongestSeconds) return ChaseOutcome.None;
            if (braking) return End(ChaseOutcome.Fined);
            if (_best < DiceKmh) return End(ChaseOutcome.Caught);
            // One die each, unseen: the driver's first, and the driver wins a tie.
            var driver = _die();
            return End(driver >= _die() ? ChaseOutcome.Escaped : ChaseOutcome.Caught);
        }

        /// <summary>The delivery ended before the chase did.</summary>
        public ChaseOutcome Settle()
        {
            return Active ? End(ChaseOutcome.Fined) : ChaseOutcome.None;
        }

        private ChaseOutcome End(ChaseOutcome outcome)
        {
            Active = false;
            return outcome;
        }
    }
}
