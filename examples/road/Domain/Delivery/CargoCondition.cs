using System;

namespace Example.Domain.Delivery
{
    /// <summary>Tracks how much of the load survives the drive (PRD 4.1).</summary>
    public sealed class CargoCondition
    {
        /// <summary>A hit or jolt weaker than this, out of 1, only rattles the load.</summary>
        public const float SpillSeverity = 0.4f;

        private const float LossAtWorst = 0.25f; // So that one hit does not end the delivery.
        private const int SpillsFrom = 4; // On the die: a hard hit spills on a 4, 5 or 6.

        private readonly float _suspensionQuality;
        private float _condition = 1f;

        /// <param name="die">Throws one die, 1 to 6. Chance, unless a test says otherwise.</param>
        public CargoCondition(int parcelCount, float suspensionQuality, Func<int> die = null)
        {
            if (parcelCount <= 0) throw new ArgumentOutOfRangeException(nameof(parcelCount));
            if (!(suspensionQuality > 0f)) throw new ArgumentOutOfRangeException(nameof(suspensionQuality));
            TotalParcels = parcelCount;
            _suspensionQuality = suspensionQuality;
            if (die == null)
            {
                var random = new Random();
                die = () => random.Next(1, 7);
            }
            Die = die;
        }

        public Func<int> Die { get; set; }

        /// <summary>Divides what a crash spills, on top of the suspension: a stronger bumper.</summary>
        public float Protection { get; set; } = 1f;

        public int TotalParcels { get; }
        public int IntactParcels => (int)Math.Round(TotalParcels * _condition, MidpointRounding.AwayFromZero);

        /// <summary>Based on whole parcels so the rating always matches the number the player sees.</summary>
        public float IntactRatio => (float)IntactParcels / TotalParcels;

        /// <param name="severity">How hard the hit was, 0 to 1.</param>
        /// <returns>How many parcels it spilled: none, or a share that goes with how hard it was.</returns>
        public int ApplyCrash(float severity)
        {
            if (severity < SpillSeverity || Die() < SpillsFrom) return 0;
            var before = IntactParcels;
            var loss = Math.Min(severity, 1f) * LossAtWorst / (_suspensionQuality * Protection);
            _condition = Math.Max(0f, _condition - loss);
            return before - IntactParcels;
        }
    }
}
