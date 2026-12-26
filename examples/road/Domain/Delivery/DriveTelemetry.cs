using System;

namespace Example.Domain.Delivery
{
    /// <summary>Something the driver should be told about right now.</summary>
    public enum Notice
    {
        None,
        RedLightAhead,
        Courtesy,
        Chased,
        Fined,
        Caught,
        Escaped,
        NearMiss,
        FuelLow,
        OutOfFuel,
        Towed,
        Excused,
        FloodAhead,
        TurnedClear,
        TurnedHot,
        TurnedRain,
        TurnedStorm,
        TurnedFog,
        BendAhead,
        BumpAhead,
        Spilled,
        Shaken
    }

    /// <summary>What the driver needs to see that is not part of the delivery rules.</summary>
    public sealed class DriveTelemetry
    {
        public event Action Changed;

        public float SpeedKmh { get; private set; }
        public float RemainingMeters { get; private set; }

        /// <summary>Part of the route already driven, 0 to 1.</summary>
        public float Progress { get; private set; }

        public string SurfaceName { get; private set; } = string.Empty;
        public Notice Notice { get; private set; }

        /// <summary>A number that belongs to the notice, such as how far behind the police are.</summary>
        public int NoticeValue { get; private set; }

        public void Announce(Notice notice, int value = 0)
        {
            if (notice == Notice && value == NoticeValue) return;
            Notice = notice;
            NoticeValue = value;
            Changed?.Invoke();
        }

        public void Report(float speedKmh, float remainingMeters, float routeMeters, string surfaceName)
        {
            SpeedKmh = speedKmh;
            RemainingMeters = remainingMeters;
            Progress = routeMeters > 0f ? Math.Clamp(1f - remainingMeters / routeMeters, 0f, 1f) : 0f;
            SurfaceName = surfaceName;
            Changed?.Invoke();
        }
    }
}
