namespace SlotMachine.Core
{
    /// <summary>
    /// Every symbol that can appear on a reel.
    /// </summary>
    public enum SymbolType
    {
        Seven,    // Highest paying regular symbol.
        Bar,      // Classic "BAR" symbol.
        Diamond,  // Mid paying symbol.
        Orb,      // Lowest paying regular symbol.
        Wild,     // Substitutes for any regular symbol; triple Wild is the jackpot.
        Bonus     // Three Bonus symbols trigger the free spins feature.
    }
}
