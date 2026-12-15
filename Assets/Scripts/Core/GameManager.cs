using System;
using SlotMachine.Core;
using UnityEngine;

namespace SlotMachine.Core
{
    /// <summary>
    /// Owns all game state and rules: credits, bet size, free spins, and win
    /// evaluation. It is intentionally UI-agnostic — the UI asks it to start a
    /// spin, receives a <see cref="SpinOutcome"/>, animates the reels, then
    /// calls <see cref="CompleteSpin"/> once the reels have stopped so the
    /// payout can be credited at the dramatic moment.
    /// </summary>
    public sealed class GameManager : MonoBehaviour
    {
        public const int StartingBalance = 1000;
        public const int ReelCount = 3;
        public const int FreeSpinsAwarded = 10;
        public const int FreeSpinMultiplier = 2;

        private static readonly int[] BetOptions = { 5, 10, 25, 50, 100 };

        private readonly GameRng _rng = new GameRng();
        private SpinOutcome _pendingOutcome;

        public int Balance { get; private set; } = StartingBalance;
        public int Bet { get; private set; } = BetOptions[1];
        public int FreeSpinsRemaining { get; private set; }
        public bool IsBusy { get; private set; }

        /// <summary>Raised whenever balance or bet changes so the UI can refresh.</summary>
        public event Action<int, int> FundsChanged;

        /// <summary>Raised whenever the free-spin counter changes.</summary>
        public event Action<int> FreeSpinsChanged;

        /// <summary>Raised when a started spin settles (reels stopped, payout credited).</summary>
        public event Action<SpinOutcome> SpinSettled;

        /// <summary>
        /// Attempts to begin a spin. Returns false when a spin is already in
        /// progress or the player cannot afford the bet. On success the bet is
        /// deducted immediately (or a free spin is consumed) and the outcome —
        /// including which symbols the reels must land on — is returned.
        /// </summary>
        public bool TryStartSpin(out SpinOutcome outcome)
        {
            outcome = null;
            if (IsBusy)
            {
                return false;
            }

            bool usedFreeSpin = FreeSpinsRemaining > 0;
            if (!usedFreeSpin)
            {
                if (Balance < Bet)
                {
                    return false;
                }
                Balance -= Bet;
            }
            else
            {
                FreeSpinsRemaining--;
                FreeSpinsChanged?.Invoke(FreeSpinsRemaining);
            }

            outcome = EvaluateSpin(usedFreeSpin);
            _pendingOutcome = outcome;
            IsBusy = true;
            FundsChanged?.Invoke(Balance, Bet);
            return true;
        }

        /// <summary>
        /// Called by the UI once every reel has finished its animation.
        /// Credits the pending payout and notifies listeners.
        /// </summary>
        public void CompleteSpin()
        {
            if (_pendingOutcome == null)
            {
                return;
            }

            Balance += _pendingOutcome.Payout;
            IsBusy = false;

            var settled = _pendingOutcome;
            _pendingOutcome = null;

            FundsChanged?.Invoke(Balance, Bet);
            SpinSettled?.Invoke(settled);
        }

        /// <summary>Restores credits to the starting balance (arcade-style reset).</summary>
        public void ResetBalance()
        {
            Balance = StartingBalance;
            FundsChanged?.Invoke(Balance, Bet);
        }

        /// <summary>Cycles the bet through the configured bet options.</summary>
        public void CycleBet(int direction)
        {
            int index = Array.IndexOf(BetOptions, Bet);
            index = Mathf.Clamp(index + direction, 0, BetOptions.Length - 1);
            Bet = BetOptions[index];
            FundsChanged?.Invoke(Balance, Bet);
        }

        /// <summary>
        /// Rolls the three reel symbols and applies the pay-table.
        ///
        /// Win rules:
        ///  - Three BONUS symbols award free spins (retriggerable).
        ///  - Otherwise, WILD substitutes for any regular symbol; a line wins
        ///    when every non-wild symbol is the same.
        ///  - Three WILDs pay the jackpot multiplier.
        ///  - Free-spin wins pay <see cref="FreeSpinMultiplier"/> times normal.
        /// </summary>
        private SpinOutcome EvaluateSpin(bool usedFreeSpin)
        {
            SymbolType[] symbols = new SymbolType[ReelCount];
            for (int i = 0; i < ReelCount; i++)
            {
                symbols[i] = _rng.PickWeightedSymbol();
            }

            // --- Bonus feature: three BONUS symbols trigger free spins. ---
            bool triggeredBonus = symbols[0] == SymbolType.Bonus
                               && symbols[1] == SymbolType.Bonus
                               && symbols[2] == SymbolType.Bonus;
            if (triggeredBonus)
            {
                FreeSpinsRemaining += FreeSpinsAwarded;
                FreeSpinsChanged?.Invoke(FreeSpinsRemaining);
            }

            int payout = triggeredBonus ? 0 : EvaluatePayout(symbols, Bet, usedFreeSpin);
            return new SpinOutcome(symbols, Bet, payout, usedFreeSpin, triggeredBonus);
        }

        /// <summary>
        /// Computes the credit payout for a set of landed centre-line symbols.
        /// Returns 0 for a losing line. Static and public so the rules can be
        /// verified by editor self-tests without spinning up a GameManager.
        /// </summary>
        public static int EvaluatePayout(SymbolType[] symbols, int betAmount, bool usedFreeSpin)
        {
            // Triple Wild is the jackpot.
            if (symbols[0] == SymbolType.Wild && symbols[1] == SymbolType.Wild && symbols[2] == SymbolType.Wild)
            {
                return ApplyMultiplier(betAmount, SymbolConfig.GetTriplePayout(SymbolType.Wild), usedFreeSpin);
            }

            // Collect the non-wild symbols. Only WILD substitutes — a BONUS
            // symbol counts as its own symbol, so e.g. Seven/Seven/Bonus is
            // a losing line (the all-Bonus case was handled earlier).
            SymbolType? winningSymbol = null;
            foreach (var symbol in symbols)
            {
                if (symbol == SymbolType.Wild)
                {
                    continue;
                }

                if (winningSymbol == null)
                {
                    winningSymbol = symbol;
                }
                else if (winningSymbol != symbol)
                {
                    return 0; // Mixed symbols — no win.
                }
            }

            // All Wilds (but not three? handled above) or Wild+Bonus mixes
            // with no regular symbol cannot form a winning line.
            if (winningSymbol == null)
            {
                return 0;
            }

            return ApplyMultiplier(betAmount, SymbolConfig.GetTriplePayout(winningSymbol.Value), usedFreeSpin);
        }

        /// <summary>Applies the free-spin payout multiplier.</summary>
        private static int ApplyMultiplier(int bet, int symbolMultiplier, bool usedFreeSpin)
        {
            int payout = bet * symbolMultiplier;
            return usedFreeSpin ? payout * FreeSpinMultiplier : payout;
        }
    }
}
