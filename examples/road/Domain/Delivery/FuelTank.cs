using System;

namespace Example.Domain.Delivery
{
    /// <summary>Fuel as a share of a full tank. Rough roads and turbo burn more (PRD 4.4).</summary>
    public sealed class FuelTank
    {
        public const float CanAmount = 0.2f;
        public const float LowLevel = 0.2f;

        private const float MetersPerTank = 3500f; // About the longest route; the cans on the way are the margin.
        private const float RoughFactor = 1.3f;
        private const float TurboFactor = 2f;

        public FuelTank(float level = 0.55f) => Level = Math.Clamp(level, 0f, 1f);

        public event Action Changed;

        /// <summary>How fast it empties compared with the tank the truck came with.</summary>
        public float Burn { get; set; } = 1f;

        public float Level { get; private set; }
        public bool Empty => Level <= 0f;
        public bool Low => Level < LowLevel;

        public void Drive(float meters, bool rough, bool turbo)
        {
            if (meters <= 0f || Empty) return;
            var used = Burn * meters / MetersPerTank * (rough ? RoughFactor : 1f) * (turbo ? TurboFactor : 1f);
            Set(Level - used);
        }

        public void Add(float amount) => Set(Level + Math.Max(0f, amount));

        private void Set(float level)
        {
            Level = Math.Clamp(level, 0f, 1f);
            Changed?.Invoke();
        }
    }
}
