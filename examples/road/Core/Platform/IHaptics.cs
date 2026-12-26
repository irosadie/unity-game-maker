namespace Example.Core.Platform
{
    public enum HapticStrength
    {
        Light,
        Medium,
        Heavy
    }

    public interface IHaptics
    {
        void Play(HapticStrength strength);
    }
}
