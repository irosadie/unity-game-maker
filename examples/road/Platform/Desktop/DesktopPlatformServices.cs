using Example.Core.Platform;

namespace Example.Platform.Desktop
{
    /// <summary>Windows, macOS, Linux and the Unity Editor.</summary>
    public sealed class DesktopPlatformServices : IPlatformServices
    {
        public IHaptics Haptics { get; } = new NoHaptics();
        public IOnlineIdentity Identity { get; } = new NoOnlineIdentity();
        public bool UsesTouchControls => false;
        public int TargetFrameRate => -1; // Leave pacing to VSync.

        private sealed class NoHaptics : IHaptics
        {
            public void Play(HapticStrength strength) { }
        }
    }
}
