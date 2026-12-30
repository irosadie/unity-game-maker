using System;

namespace Example.Domain.Delivery
{
    public enum DeliveryStatus
    {
        EnRoute,
        Delivered,
        Failed
    }

    /// <summary>The rules of one delivery in progress. Knows nothing about Unity.</summary>
    public sealed class DeliverySession
    {
        /// <summary>One real minute equals nine in-game minutes (PRD 4.2).</summary>
        private const double GameMinutesPerRealSecond = 9d / 60d;

        private const float OneStarRatio = 0.70f;
        private const float TwoStarRatio = 0.85f;
        private const float ThreeStarRatio = 0.95f;
        private const float RatioTolerance = 0.0001f;
        private const int CoinsPerStar = 25;

        private double _elapsedMinutes;
        private double _excusedMinutes;

        public DeliverySession(DeliveryMission mission, float suspensionQuality = 1f, Func<int> die = null)
        {
            Mission = mission ?? throw new ArgumentNullException(nameof(mission));
            Cargo = new CargoCondition(mission.ParcelCount, suspensionQuality, die);
        }

        public event Action Changed;

        public DeliveryMission Mission { get; }

        /// <summary>What happened on the way, besides the cargo and the clock.</summary>
        public RunTally Tally { get; } = new();

        /// <summary>How long the run has taken in real seconds, delays included.</summary>
        public float RealSeconds => (float)(_elapsedMinutes / GameMinutesPerRealSecond);
        public CargoCondition Cargo { get; }
        public DeliveryStatus Status { get; private set; } = DeliveryStatus.EnRoute;
        public int Stars { get; private set; }
        public bool HasViolation { get; private set; }

        /// <summary>Coins picked up on the road.</summary>
        public int Coins { get; private set; }

        /// <summary>Coins earned by this delivery: those picked up plus a bonus for each star.</summary>
        public int Reward => Status == DeliveryStatus.Delivered ? Coins + Stars * CoinsPerStar : 0;

        /// <summary>The rating the player would get by arriving right now.</summary>
        public int StarsNow => Status == DeliveryStatus.EnRoute ? CalculateStars() : Stars;

        /// <summary>Current in-game time, in minutes since midnight.</summary>
        public double Now => Mission.DepartAt + _elapsedMinutes;

        /// <summary>When the depot expects the cargo, including what bad weather has added.</summary>
        public int TargetAt => Math.Min(Mission.TargetAt + (int)_excusedMinutes, Mission.SafeUntil);

        public void Tick(float realSeconds)
        {
            if (Status != DeliveryStatus.EnRoute || realSeconds <= 0f) return;

            _elapsedMinutes += realSeconds * GameMinutesPerRealSecond;
            FailIfLost();
            Changed?.Invoke();
        }

        /// <summary>The vehicle hit something, or was jolted hard.</summary>
        /// <param name="severity">How hard, 0 to 1.</param>
        /// <returns>How many parcels it spilled.</returns>
        public int Crash(float severity)
        {
            if (Status != DeliveryStatus.EnRoute) return 0;
            var spilled = Cargo.ApplyCrash(severity);
            FailIfLost();
            Changed?.Invoke();
            return spilled;
        }

        // Neither condition can be recovered from, so there is no point driving on.
        private void FailIfLost()
        {
            if (Now > Mission.SafeUntil || !HasRatio(OneStarRatio)) Status = DeliveryStatus.Failed;
        }

        public void RegisterViolation()
        {
            if (Status != DeliveryStatus.EnRoute || HasViolation) return;
            HasViolation = true;
            Changed?.Invoke();
        }

        public void CollectCoin() => AddCoins(1);

        /// <summary>Negative to pay a fine or a tow. Never goes below zero.</summary>
        public void AddCoins(int amount)
        {
            if (Status != DeliveryStatus.EnRoute) return;
            Coins = Math.Max(0, Coins + amount);
            Changed?.Invoke();
        }

        /// <summary>Time lost standing still, on top of the time driven.</summary>
        public void Delay(float realSeconds)
        {
            if (Status != DeliveryStatus.EnRoute || realSeconds <= 0f) return;
            _elapsedMinutes += realSeconds * GameMinutesPerRealSecond;
            Changed?.Invoke();
        }

        /// <summary>The depot forgives time that bad weather costs, but cargo safety does not move.</summary>
        public void Excuse(float realSeconds)
        {
            if (Status != DeliveryStatus.EnRoute || realSeconds <= 0f) return;
            _excusedMinutes += realSeconds * GameMinutesPerRealSecond;
            Changed?.Invoke();
        }

        public void Arrive()
        {
            if (Status != DeliveryStatus.EnRoute) return;
            Status = DeliveryStatus.Delivered;
            Stars = CalculateStars();
            Changed?.Invoke();
        }

        private int CalculateStars()
        {
            if (Now > TargetAt || !HasRatio(TwoStarRatio)) return 1;
            return HasRatio(ThreeStarRatio) && !HasViolation ? 3 : 2;
        }

        private bool HasRatio(float required) => Cargo.IntactRatio + RatioTolerance >= required;
    }
}
