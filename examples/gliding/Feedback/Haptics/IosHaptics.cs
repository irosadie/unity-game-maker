#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;

namespace Example.Feedback
{
    /// <summary>Bridge to Plugins/iOS/ExampleHaptics.mm.</summary>
    sealed class IosHaptics : IHapticDevice
    {
        [DllImport("__Internal")] static extern void ExampleHapticPrepare();
        [DllImport("__Internal")] static extern void ExampleHapticPlay(int kind);
        [DllImport("__Internal")] static extern void ExampleHapticRumble(float strength);
        [DllImport("__Internal")] static extern void ExampleHapticStop();

        public IosHaptics() => ExampleHapticPrepare();
        public void Play(Haptic h) => ExampleHapticPlay((int)h);
        public void Rumble(float strength) => ExampleHapticRumble(strength);
        public void Stop() => ExampleHapticStop();
        public void Dispose() => ExampleHapticStop();
    }
}
#endif
