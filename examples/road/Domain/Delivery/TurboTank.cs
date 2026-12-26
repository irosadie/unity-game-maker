using System;

namespace Example.Domain.Delivery
{
    /// <summary>Short speed boosts collected on the road.</summary>
    public sealed class TurboTank
    {
        public const int MaxCharges = 3;
        public const float Seconds = 2.5f;

        private float _remaining;

        public TurboTank(int charges = 0) => Charges = Math.Clamp(charges, 0, MaxCharges);

        public event Action Changed;

        public int Charges { get; private set; }

        /// <summary>How long one charge lasts.</summary>
        public float Duration { get; set; } = Seconds;
        public bool Active => _remaining > 0f;

        public void Add()
        {
            if (Charges >= MaxCharges) return;
            Charges++;
            Changed?.Invoke();
        }

        /// <summary>Starts a boost. Returns false when empty or already running.</summary>
        public bool TryUse()
        {
            if (Active || Charges == 0) return false;
            Charges--;
            _remaining = Duration;
            Changed?.Invoke();
            return true;
        }

        public void Tick(float seconds) => _remaining = Math.Max(0f, _remaining - seconds);
    }
}
