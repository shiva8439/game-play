using SlotMachine.Core;
using UnityEditor;
using UnityEngine;

namespace SlotMachine.EditorTools
{
    /// <summary>
    /// Edit-mode self test for the pay-table / wild rules. Run via the
    /// "Slot Machine/Run Rule Self-Test" menu item — logs PASS/FAIL per case.
    /// </summary>
    public static class RuleSelfTest
    {
        private const int Bet = 100;

        [MenuItem("Slot Machine/Run Rule Self-Test")]
        public static void Run()
        {
            int failures = 0;

            failures += Check("7-7-7",        Pay(Seven, Seven, Seven),        100 * Bet);
            failures += Check("BAR-BAR-BAR",  Pay(Bar, Bar, Bar),              50 * Bet);
            failures += Check("DIA-DIA-DIA",  Pay(Diamond, Diamond, Diamond),  25 * Bet);
            failures += Check("ORB-ORB-ORB",  Pay(Orb, Orb, Orb),              10 * Bet);
            failures += Check("WILD-WILD-WILD jackpot", Pay(Wild, Wild, Wild), 500 * Bet);

            failures += Check("7-WILD-7",     Pay(Seven, Wild, Seven),        100 * Bet);
            failures += Check("BAR-WILD-BAR", Pay(Bar, Wild, Bar),            50 * Bet);
            failures += Check("DIA-WILD-DIA", Pay(Diamond, Wild, Diamond),    25 * Bet);
            failures += Check("ORB-WILD-ORB", Pay(Orb, Wild, Orb),            10 * Bet);
            failures += Check("WILD-WILD-7 as 7x3",  Pay(Wild, Wild, Seven),  100 * Bet);
            failures += Check("WILD-WILD-BAR as BARx3", Pay(Wild, Wild, Bar), 50 * Bet);

            failures += Check("7-BAR-DIA mixed",   Pay(Seven, Bar, Diamond),   0);
            failures += Check("BAR-WILD-DIA mixed", Pay(Bar, Wild, Diamond),   0);
            failures += Check("WILD-BAR-DIA mixed", Pay(Wild, Bar, Diamond),   0); // reported bug
            failures += Check("BAR-WILD-7 mixed",   Pay(Bar, Wild, Seven),     0);
            failures += Check("WILD-7-BAR mixed",   Pay(Wild, Seven, Bar),     0);
            failures += Check("B-B-B no credit win", Pay(Bonus, Bonus, Bonus), 0);
            failures += Check("WILD-B-B no bonus win", Pay(Wild, Bonus, Bonus), 0);
            failures += Check("B-WILD-B no bonus win", Pay(Bonus, Wild, Bonus), 0);

            // Free-spin payouts pay double.
            failures += Check("7-7-7 free spin x2",
                GameManager.EvaluatePayout(new[] { Seven, Seven, Seven }, Bet, true),
                200 * Bet);

            if (failures == 0)
            {
                Debug.Log("[RuleSelfTest] ALL TESTS PASSED");
            }
            else
            {
                Debug.LogError($"[RuleSelfTest] {failures} test(s) FAILED");
            }
        }

        private static int Pay(SymbolType a, SymbolType b, SymbolType c)
        {
            return GameManager.EvaluatePayout(new[] { a, b, c }, Bet, false);
        }

        private static int Check(string name, int actual, int expected)
        {
            bool pass = actual == expected;
            Debug.Log($"[RuleSelfTest] {(pass ? "PASS" : "FAIL")} {name}: " +
                      $"expected {expected}, got {actual}");
            return pass ? 0 : 1;
        }

        // Local aliases keep the test table readable.
        private const SymbolType Seven = SymbolType.Seven;
        private const SymbolType Bar = SymbolType.Bar;
        private const SymbolType Diamond = SymbolType.Diamond;
        private const SymbolType Orb = SymbolType.Orb;
        private const SymbolType Wild = SymbolType.Wild;
        private const SymbolType Bonus = SymbolType.Bonus;
    }
}
