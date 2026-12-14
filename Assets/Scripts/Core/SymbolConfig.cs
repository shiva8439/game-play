using UnityEngine;

namespace SlotMachine.Core
{
    /// <summary>
    /// Static pay-table and presentation data for every <see cref="SymbolType"/>.
    /// Keeping this in one place makes balancing the game a single-file change.
    /// </summary>
    public static class SymbolConfig
    {
        /// <summary>Payout multiplier applied to the bet when all reels show this symbol.</summary>
        public static int GetTriplePayout(SymbolType symbol)
        {
            switch (symbol)
            {
                case SymbolType.Seven:   return 100;
                case SymbolType.Bar:     return 50;
                case SymbolType.Diamond: return 25;
                case SymbolType.Orb:     return 10;
                case SymbolType.Wild:    return 500; // Triple Wild = jackpot.
                default:                 return 0;   // Bonus pays via free spins, not credits.
            }
        }

        /// <summary>Relative probability weight used by the RNG when picking reel symbols.</summary>
        public static int GetWeight(SymbolType symbol)
        {
            switch (symbol)
            {
                case SymbolType.Seven:   return 14;
                case SymbolType.Bar:     return 18;
                case SymbolType.Diamond: return 20;
                case SymbolType.Orb:     return 24;
                case SymbolType.Wild:    return 16;
                case SymbolType.Bonus:   return 8;
                default:                 return 1;
            }
        }

        /// <summary>Glyph shown inside the reel tile.</summary>
        public static string GetGlyph(SymbolType symbol)
        {
            switch (symbol)
            {
                case SymbolType.Seven:   return "7";
                case SymbolType.Bar:     return "BAR";
                case SymbolType.Diamond: return "\u25C6"; // ◆
                case SymbolType.Orb:     return "\u25CF"; // ●
                case SymbolType.Wild:    return "\u2605"; // ★
                case SymbolType.Bonus:   return "B";
                default:                 return "?";
            }
        }

        /// <summary>Tile colour used for the symbol background.</summary>
        public static Color GetColor(SymbolType symbol)
        {
            switch (symbol)
            {
                case SymbolType.Seven:   return new Color(0.85f, 0.15f, 0.15f);
                case SymbolType.Bar:     return new Color(0.95f, 0.70f, 0.10f);
                case SymbolType.Diamond: return new Color(0.10f, 0.45f, 0.85f);
                case SymbolType.Orb:     return new Color(0.15f, 0.65f, 0.25f);
                case SymbolType.Wild:    return new Color(0.55f, 0.20f, 0.75f);
                case SymbolType.Bonus:   return new Color(0.90f, 0.45f, 0.05f);
                default:                 return Color.gray;
            }
        }
    }
}
