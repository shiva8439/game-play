using System;
using System.Collections.Generic;

namespace SlotMachine.Core
{
    /// <summary>
    /// Thin wrapper around <see cref="System.Random"/> that centralises all
    /// randomness used by the game. Every reel outcome and symbol pick flows
    /// through this class so the RNG behaviour is easy to audit or replace.
    /// </summary>
    public sealed class GameRng
    {
        private readonly Random _random;

        public GameRng(int seed = 0)
        {
            // Seed 0 means "pick a genuinely unpredictable seed".
            _random = seed == 0 ? new Random() : new Random(seed);
        }

        /// <summary>Returns a value in [0, 1).</summary>
        public double NextDouble() => _random.NextDouble();

        /// <summary>Returns a value in [minInclusive, maxExclusive).</summary>
        public int Next(int minInclusive, int maxExclusive)
        {
            return _random.Next(minInclusive, maxExclusive);
        }

        /// <summary>
        /// Picks a random symbol honouring the per-symbol probability weights
        /// defined in <see cref="SymbolConfig.GetWeight"/>.
        /// </summary>
        public SymbolType PickWeightedSymbol()
        {
            var values = (SymbolType[])Enum.GetValues(typeof(SymbolType));
            int totalWeight = 0;
            foreach (var symbol in values)
            {
                totalWeight += SymbolConfig.GetWeight(symbol);
            }

            int roll = _random.Next(totalWeight);
            foreach (var symbol in values)
            {
                roll -= SymbolConfig.GetWeight(symbol);
                if (roll < 0)
                {
                    return symbol;
                }
            }

            return values[values.Length - 1];
        }

        /// <summary>Builds a list of <paramref name="count"/> random symbols.</summary>
        public List<SymbolType> PickSymbols(int count)
        {
            var result = new List<SymbolType>(count);
            for (int i = 0; i < count; i++)
            {
                result.Add(PickWeightedSymbol());
            }
            return result;
        }
    }
}
