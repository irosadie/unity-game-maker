namespace Example.Domain.Delivery
{
    /// <summary>What is being said at the driver's window.</summary>
    public enum TicketLine
    {
        None,

        /// <summary>The officer says what the driver did.</summary>
        Greeting,

        /// <summary>The driver explains himself.</summary>
        Excuse,

        /// <summary>The officer writes him up all the same.</summary>
        Verdict
    }
}
