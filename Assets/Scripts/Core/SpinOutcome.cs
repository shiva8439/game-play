using System;

namespace SlotMachine.Core
{
    /// <summary>
    /// Immutable description of a single spin: the symbols the reels will land
    /// on, the credit payout, and which bonus features were involved.
    /// Produced by <see cref="GameManager"/> and consumed by the reel animation.
    /// </summary>
    public sealed class SpinOutcome
    {
        public SymbolType[] Symbols { get; }
        public int BetAmount { get; }
        public int Payout { get; }
        public bool UsedFreeSpin { get; }
        public bool TriggeredBonus { get; }

        public SpinOutcome(
            SymbolType[] symbols,
            int betAmount,
            int payout,
            bool usedFreeSpin,
            bool triggeredBonus)
        {
            Symbols = symbols;
            BetAmount = betAmount;
            Payout = payout;
            UsedFreeSpin = usedFreeSpin;
            TriggeredBonus = triggeredBonus;
        }

        /// <summary>Human readable summary used by the UI message line.</summary>
        public override string ToString()
        {
            if (TriggeredBonus)
            {
                return "BONUS! 10 FREE SPINS!";
            }
            if (Payout > 0)
            {
                return $"YOU WIN +{Payout}";
            }
            return "NO WIN - TRY AGAIN";
        }
    }
}
