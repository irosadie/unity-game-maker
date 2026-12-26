#if UNITY_ANDROID
using System;
using UnityEngine;

namespace Example.Feedback
{
    /// <summary>VibrationEffect (API 26+). Effects are created once and reused; without amplitude control, only the duration differs.</summary>
    sealed class AndroidHaptics : IHapticDevice
    {
        const int RumbleSteps = 6;
        readonly AndroidJavaObject vibrator;
        readonly AndroidJavaObject[] effects = new AndroidJavaObject[Enum.GetValues(typeof(Haptic)).Length];
        readonly AndroidJavaObject[] rumble = new AndroidJavaObject[RumbleSteps];
        readonly bool available;

        public AndroidHaptics()
        {
            int sdk; using (var v = new AndroidJavaClass("android.os.Build$VERSION")) sdk = v.GetStatic<int>("SDK_INT");
            if (sdk < 26) return;
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            {
                if (activity == null) return;
                if (sdk >= 31) { using var manager = activity.Call<AndroidJavaObject>("getSystemService", "vibrator_manager"); vibrator = manager?.Call<AndroidJavaObject>("getDefaultVibrator"); }
                else vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
            }
            if (vibrator == null || !vibrator.Call<bool>("hasVibrator")) return;
            bool amp = vibrator.Call<bool>("hasAmplitudeControl");

            using var effect = new AndroidJavaClass("android.os.VibrationEffect");
            // (ms, amplitude 1-255; -1 = device default)
            AndroidJavaObject One(long ms, int a) => effect.CallStatic<AndroidJavaObject>("createOneShot", ms, amp ? a : -1);
            AndroidJavaObject Wave(long[] ms, int[] a, long[] plain) => amp
                ? effect.CallStatic<AndroidJavaObject>("createWaveform", ms, a, -1)
                : effect.CallStatic<AndroidJavaObject>("createWaveform", plain, -1);
            effects[(int)Haptic.Selection] = One(8, 50);
            effects[(int)Haptic.VeryLight] = One(amp ? 10 : 6, 42);
            effects[(int)Haptic.Light] = One(amp ? 18 : 12, 95);
            effects[(int)Haptic.Medium] = One(amp ? 28 : 22, 160);
            effects[(int)Haptic.Heavy] = One(amp ? 65 : 55, 255);
            effects[(int)Haptic.SoftLong] = Wave(new long[] { 30, 50, 60, 70, 80 }, new[] { 90, 70, 48, 28, 12 }, new long[] { 0, 32 });
            effects[(int)Haptic.DoubleKnock] = Wave(new long[] { 40, 110, 60 }, new[] { 170, 0, 230 }, new long[] { 0, 30, 120, 45 });
            effects[(int)Haptic.DoubleLight] = Wave(new long[] { 16, 70, 22 }, new[] { 90, 0, 130 }, new long[] { 0, 12, 75, 16 });
            for (int i = 0; i < RumbleSteps; i++) rumble[i] = One(amp ? 14 + i * 4 : 5 + i * 2, 22 + i * 22);
            available = true;
        }

        public void Play(Haptic h) => Send(effects[(int)h]);
        public void Rumble(float strength) => Send(rumble[Mathf.Clamp((int)(strength * RumbleSteps), 0, RumbleSteps - 1)]);
        void Send(AndroidJavaObject e) { if (available && e != null) vibrator.Call("vibrate", e); }
        public void Stop() { if (available) vibrator.Call("cancel"); }
        public void Dispose()
        {
            Stop();
            foreach (var e in effects) e?.Dispose();
            foreach (var e in rumble) e?.Dispose();
            vibrator?.Dispose();
        }
    }
}
#endif
