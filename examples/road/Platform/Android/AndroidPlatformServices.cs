using Example.Core.Platform;
using UnityEngine;
using UnityEngine.Android;

namespace Example.Platform.Android
{
    public sealed class AndroidPlatformServices : IPlatformServices
    {
        public IHaptics Haptics { get; } = new AndroidHaptics();
        public IOnlineIdentity Identity { get; } = new AndroidOnlineIdentity();
        public bool UsesTouchControls => true;
        public int TargetFrameRate => 60;

        /// <summary>Uses View haptics, which need no permission and respect the user's system setting.</summary>
        private sealed class AndroidHaptics : IHaptics
        {
            // android.view.HapticFeedbackConstants
            private const int LongPress = 0;
            private const int VirtualKey = 1;
            private const int ClockTick = 4;

            public void Play(HapticStrength strength)
            {
                var effect = strength switch
                {
                    HapticStrength.Heavy => LongPress,
                    HapticStrength.Medium => VirtualKey,
                    _ => ClockTick
                };

                AndroidApplication.InvokeOnUIThread(() =>
                {
                    using var window = AndroidApplication.currentActivity.Call<AndroidJavaObject>("getWindow");
                    using var view = window.Call<AndroidJavaObject>("getDecorView");
                    view.Call<bool>("performHapticFeedback", effect);
                });
            }
        }
    }
}
