using Example.Core;
using UnityEngine;

namespace Example.Feedback
{
    /// <summary>Vibration following the table in PRD section 10. Devices without a vibration motor, or desktop: silent.</summary>
    public sealed class HapticDirector
    {
        const float FishGap = 0.07f;
        readonly IHapticDevice device = HapticDevice.Create();
        float fishClock, diveClock, diveTime;
        bool diving;

        public bool Enabled { get; set; } = true;

        public void Tap() => Fire(Haptic.Selection);
        public void Launched() => Fire(Haptic.Light);
        public void Canopy() => Fire(Haptic.Medium);
        public void Swoop() => Fire(Haptic.Light);
        public void Finished() => Fire(Haptic.DoubleKnock);
        public void Kitten() => Fire(Haptic.DoubleLight);
        public void Fish() { if (fishClock > 0f) return; fishClock = FishGap; Fire(Haptic.VeryLight); }
        public void Landed(LandingKind kind) => Fire(kind == LandingKind.Smooth ? Haptic.SoftLong : kind == LandingKind.Okay ? Haptic.Medium : Haptic.Heavy);
        public void DiveStart() { diving = true; diveTime = 0f; diveClock = 0f; }

        /// <summary>Diving: a soft pulse that gets stronger and faster as the dive goes on.</summary>
        public void Tick(float dt, in GlideState s)
        {
            fishClock -= dt;
            if (!diving) return;
            if (s.mode != GlideMode.Dive) { diving = false; return; }
            diveTime += dt; diveClock -= dt;
            if (diveClock > 0f) return;
            float k = Mathf.Clamp01(diveTime / 1.8f);
            diveClock = Mathf.Lerp(0.17f, 0.085f, k);
            if (Enabled) device.Rumble(k);
        }

        void Fire(Haptic h) { if (Enabled) device.Play(h); }
        public void Stop() { diving = false; device.Stop(); }
        public void Dispose() => device.Dispose();
    }

    public enum Haptic { Selection, VeryLight, Light, Medium, Heavy, SoftLong, DoubleKnock, DoubleLight }

    interface IHapticDevice
    {
        void Play(Haptic h);
        /// <summary>One pulse of a growing series, 0..1.</summary>
        void Rumble(float strength);
        void Stop();
        void Dispose();
    }

    static class HapticDevice
    {
        public static IHapticDevice Create()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try { return new AndroidHaptics(); }
            catch (System.Exception e) { Debug.LogWarning("Vibration not available: " + e.Message); return new NoHaptics(); }
#elif UNITY_IOS && !UNITY_EDITOR
            return new IosHaptics();
#else
            return new NoHaptics();
#endif
        }
    }

    sealed class NoHaptics : IHapticDevice
    {
        public void Play(Haptic h) { }
        public void Rumble(float strength) { }
        public void Stop() { }
        public void Dispose() { }
    }
}
