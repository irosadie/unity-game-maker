using System;
using UnityEngine;

namespace Acuan.Core
{
    /// <summary>Rantai kombo (PRD bagian 10). Byur memotong separuh, tidak menghapus.</summary>
    public sealed class ComboTracker
    {
        const float FishWindow = 1.6f;
        const int FishPerCombo = 5;
        float sinceFish = 99f;
        int fishInChain;

        public int Value { get; private set; }
        public int Max { get; private set; }
        /// <summary>Urutan ikan dalam rangkaian saat ini, untuk nada.</summary>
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

        /// <summary>Bonus ikan, maksimum 50%.</summary>
        public static float Bonus(int maxCombo) => Mathf.Min(0.5f, maxCombo * 0.025f);

        void Set(int value)
        {
            if (value == Value) return;
            Value = value; Max = Mathf.Max(Max, value);
            Changed?.Invoke(value);
        }
    }
}
