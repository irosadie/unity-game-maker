namespace Example.Domain.Delivery
{
    /// <summary>What one run-in with the police cost, for showing it to the driver.</summary>
    public readonly struct Ticket
    {
        public Ticket(bool fled, int fine, int coinsBefore, int coinsAfter, double timeBefore, double timeAfter, int targetAt, bool excused = false, int lettersLeft = 0)
        {
            Excused = excused;
            LettersLeft = lettersLeft;
            Fled = fled;
            Fine = fine;
            CoinsBefore = coinsBefore;
            CoinsAfter = coinsAfter;
            MinutesLeftBefore = targetAt - (int)timeBefore;
            MinutesLeftAfter = targetAt - (int)timeAfter;
        }

        /// <summary>The driver ran and had to be caught.</summary>
        public bool Fled { get; }
        public int Fine { get; }

        /// <summary>The driver showed an emergency letter: no fine and no time lost.</summary>
        public bool Excused { get; }
        public int LettersLeft { get; }
        public int CoinsBefore { get; }

        /// <summary>Never below zero, however large the fine.</summary>
        public int CoinsAfter { get; }

        /// <summary>Game minutes until the school expects the food; negative once late.</summary>
        public int MinutesLeftBefore { get; }
        public int MinutesLeftAfter { get; }
        public int MinutesLost => MinutesLeftBefore - MinutesLeftAfter;
    }
}
