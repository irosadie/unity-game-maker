namespace Example.Domain.Delivery
{
    /// <summary>What is going on around the truck that the driver may have to be told about.</summary>
    public struct RoadSituation
    {
        public bool Chased;
        public bool OutOfFuel;

        /// <summary>A light that is not green is close ahead.</summary>
        public bool LightAhead;
        public bool Moving;
        public bool WaterAhead;
        public bool BumpAhead;
        public bool TooFastForBend;
        public bool FuelLow;

        /// <summary>Something that has just happened, or none.</summary>
        public Notice Message;
    }

    /// <summary>Chooses the one banner to show: first what asks for something right now, then news, then advice.</summary>
    public static class NoticeBoard
    {
        public static Notice Choose(in RoadSituation now)
        {
            if (now.Chased) return Notice.Chased;
            if (now.OutOfFuel) return Notice.OutOfFuel;
            // News about the weather or a bonus must not cover a light the driver still has to brake for.
            if (now.LightAhead && now.Moving) return Notice.RedLightAhead;
            if (now.Message != Notice.None) return now.Message;
            if (now.LightAhead) return Notice.RedLightAhead;
            if (now.WaterAhead) return Notice.FloodAhead;
            if (now.BumpAhead) return Notice.BumpAhead;
            if (now.TooFastForBend) return Notice.BendAhead;
            return now.FuelLow ? Notice.FuelLow : Notice.None;
        }
    }
}
