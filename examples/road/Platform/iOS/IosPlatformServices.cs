using System.Runtime.InteropServices;
using Example.Core.Platform;

namespace Example.Platform.iOS
{
    public sealed class IosPlatformServices : IPlatformServices
    {
        public IHaptics Haptics { get; } = new IosHaptics();
        public IOnlineIdentity Identity { get; } = new NoOnlineIdentity();
        public bool UsesTouchControls => true;
        public int TargetFrameRate => 60;

        private sealed class IosHaptics : IHaptics
        {
            // Matches UIImpactFeedbackStyle: 0 light, 1 medium, 2 heavy.
            public void Play(HapticStrength strength) => ExamplePlayHaptic((int)strength);

            [DllImport("__Internal")]
            private static extern void ExamplePlayHaptic(int style);
        }
    }
}
