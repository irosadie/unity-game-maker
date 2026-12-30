using System;
using UnityEngine;

namespace Example.Core
{
    /// <summary>Combo chain (PRD section 10). A splash cuts it in half, it does not reset it.</summary>
    public sealed class ComboTracker
    {
        const float GemWindow = 1.6f;
        const int GemPerCombo = 5;
        float sinceGem = 99f;
        int gemInChain;

        public int Value { get; private set; }
        public int Max { get; private set; }
        /// <summary>Index of the gems in the current string, for the note pitch.</summary>
        public int GemStreak { get; private set; }
        public event Action<int> Changed;

        public void Tick(float dt)
        {
            sinceGem += dt;
            if (sinceGem > GemWindow) { GemStreak = 0; gemInChain = 0; }
        }

        public int AddGem()
        {
            int streak = sinceGem <= GemWindow ? GemStreak : 0;
            sinceGem = 0f;
            GemStreak = streak + 1;
            if (++gemInChain >= GemPerCombo) { gemInChain = 0; Set(Value + 1); }
            return streak;
        }

        public void AddLanding(LandingKind kind)
        {
            if (kind == LandingKind.Smooth) Set(Value + 1);
            else if (kind == LandingKind.Splash) Set(Value / 2);
        }

        /// <summary>Gem bonus, at most 50%.</summary>
        public static float Bonus(int maxCombo) => Mathf.Min(0.5f, maxCombo * 0.025f);

        void Set(int value)
        {
            if (value == Value) return;
            Value = value; Max = Mathf.Max(Max, value);
            Changed?.Invoke(value);
        }
    }
}
