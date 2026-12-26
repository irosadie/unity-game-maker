using System;
using UnityEngine;

namespace Example.Core
{
    /// <summary>Combo chain (PRD section 10). A splash cuts it in half, it does not reset it.</summary>
    public sealed class ComboTracker
    {
        const float FishWindow = 1.6f;
        const int FishPerCombo = 5;
        float sinceFish = 99f;
        int fishInChain;

        public int Value { get; private set; }
        public int Max { get; private set; }
        /// <summary>Index of the fish in the current string, for the note pitch.</summary>
        public int FishStreak { get; private set; }
        public event Action<int> Changed;

        public void Tick(float dt)
        {
            sinceFish += dt;
            if (sinceFish > FishWindow) { FishStreak = 0; fishInChain = 0; }
        }

        public int AddFish()
        {
            int streak = sinceFish <= FishWindow ? FishStreak : 0;
            sinceFish = 0f;
            FishStreak = streak + 1;
            if (++fishInChain >= FishPerCombo) { fishInChain = 0; Set(Value + 1); }
            return streak;
        }

        public void AddLanding(LandingKind kind)
        {
            if (kind == LandingKind.Smooth) Set(Value + 1);
            else if (kind == LandingKind.Splash) Set(Value / 2);
        }

        /// <summary>Fish bonus, at most 50%.</summary>
        public static float Bonus(int maxCombo) => Mathf.Min(0.5f, maxCombo * 0.025f);

        void Set(int value)
        {
            if (value == Value) return;
            Value = value; Max = Mathf.Max(Max, value);
            Changed?.Invoke(value);
        }
    }
}
