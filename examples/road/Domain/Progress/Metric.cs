namespace Example.Domain.Progress
{
    /// <summary>
    /// Everything that is counted about a player. Saved by name, so members must not be renamed.
    /// </summary>
    public enum Metric
    {
        Deliveries,
        ParcelsDelivered,
        CleanDeliveries,
        OnTimeDeliveries,
        ThreeStarDeliveries,
        RainDeliveries,

        /// <summary>Delivered without a spill after going fast over bad road.</summary>
        RoughCleanDeliveries,

        /// <summary>Delivered without a spill after going through a storm.</summary>
        StormCleanDeliveries,

        /// <summary>On time with next to nothing to spare.</summary>
        LastMinuteDeliveries,
        RedLightStops,
        NearMisses,
        Escapes,
        PulledOver,
        CoinsPicked,
        TurbosUsed,

        /// <summary>The most coins picked up on a single run.</summary>
        BestCoinsInRun,

        /// <summary>Deliveries in a row without running a light, now.</summary>
        CalmStreak,
        BestCalmStreak,

        // Worked out from the rest of the save, never stored as counts.
        TotalStars,
        LevelsDelivered,
        ItemsBought,
        PaintsBought,
        UpgradesBought
    }
}
