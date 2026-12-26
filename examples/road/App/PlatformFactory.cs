using Example.Core.Platform;

namespace Example.App
{
    /// <summary>
    /// The only file allowed to use platform #if. A missing implementation fails the build
    /// for that platform instead of failing at runtime.
    /// </summary>
    internal static class PlatformFactory
    {
        public static IPlatformServices Create() =>
#if UNITY_ANDROID && !UNITY_EDITOR
            new Platform.Android.AndroidPlatformServices();
#elif UNITY_IOS && !UNITY_EDITOR
            new Platform.iOS.IosPlatformServices();
#else
            new Platform.Desktop.DesktopPlatformServices();
#endif
    }
}
