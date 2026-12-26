namespace Example.Core.Platform
{
    /// <summary>
    /// Everything shared code may ask of the operating system. Each assembly under
    /// Scripts/Platform/ provides one implementation.
    /// </summary>
    public interface IPlatformServices
    {
        IHaptics Haptics { get; }

        IOnlineIdentity Identity { get; }

        /// <summary>True when on-screen driving controls must be shown.</summary>
        bool UsesTouchControls { get; }

        int TargetFrameRate { get; }
    }
}
