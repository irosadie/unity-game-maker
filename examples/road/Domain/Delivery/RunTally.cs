namespace Example.Domain.Delivery
{
    /// <summary>What happened on one run, counted for achievements and the day's orders.</summary>
    public sealed class RunTally
    {
        public int RedLightStops { get; set; }
        public int NearMisses { get; set; }
        public int Escapes { get; set; }

        /// <summary>Times the driver pulled over for the police without trying to get away.</summary>
        public int PulledOver { get; set; }

        /// <summary>What the police took at the school gate from somebody who got there still being chased.</summary>
        public int FineOnArrival { get; set; }

        public int CoinsPicked { get; set; }
        public int TurbosUsed { get; set; }
        public bool DroveInRain { get; set; }
        public bool DroveInStorm { get; set; }

        /// <summary>Seconds at speed on anything worse than smooth asphalt.</summary>
        public float FastOnRoughSeconds { get; set; }
    }
}
