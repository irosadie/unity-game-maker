namespace Example.Gameplay.Input
{
    public interface IDrivingInput
    {
        /// <summary>-1 is full left, 1 is full right.</summary>
        float Steer { get; }
        float Throttle { get; }
        float Brake { get; }

        /// <summary>True in the frame the turbo is requested.</summary>
        bool TurboPressed { get; }

        bool HornHeld { get; }
    }
}
