#if UNITY_IOS && !UNITY_EDITOR
using System.Runtime.InteropServices;

namespace Acuan.Feedback
{
    /// <summary>Jembatan ke Plugins/iOS/AcuanHaptics.mm.</summary>
    sealed class IosHaptics : IHapticDevice
    {
        [DllImport("__Internal")] static extern void AcuanHapticPrepare();
        [DllImport("__Internal")] static extern void AcuanHapticPlay(int kind);
        [DllImport("__Internal")] static extern void AcuanHapticRumble(float strength);
        [DllImport("__Internal")] static extern void AcuanHapticStop();

        public IosHaptics() => AcuanHapticPrepare();
        public void Play(Haptic h) => AcuanHapticPlay((int)h);
        public void Rumble(float strength) => AcuanHapticRumble(strength);
        public void Stop() => AcuanHapticStop();
        public void Dispose() => AcuanHapticStop();
    }
}
#endif
