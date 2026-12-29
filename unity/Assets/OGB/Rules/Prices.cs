using System.Collections.Generic;
namespace OGB.Rules
{
    /// <summary>Written by tests/bot/run.sh retime. Do not edit by hand: change the plan in tests/bot/Retime.cs instead.</summary>
    public static class Prices
    {
        public static readonly double[] Light = { 1.2e3, 6e3, 4.8e4, 2.3e5, 5.6e5 };
        public static readonly double[] Open = { 0, 3.7e3, 1.4e7, 3.7e9, 1.6e12 };
        public static readonly double[] Remelt = { 2, 2.6, 3.15, 4.1, 6 };
        public static readonly double[] Gather = { 0, 4e1, 5.4e2, 2.9e3, 0, 1.3e5, 0, 1.7e8, 0, 3.4e10, 0, 2.7e14 };
        public static readonly Dictionary<string, double[]> Of = new()
        {
            { "block", new double[] { 6.1e1 } },
            { "jacks", new double[] { 2.7e3 } },
            { "paddle", new double[] { 4.1e4 } },
            { "optic", new double[] { 1e5 } },
            { "longdrop", new double[] { 2.9e6 } },
            { "twin", new double[] { 2.3e10 } },
            { "cane", new double[] { 3.6e2 } },
            { "murrine", new double[] { 1.9e6 } },
            { "leaf", new double[] { 1.6e8 } },
            { "thread", new double[] { 6.4e9 } },
            { "crackle", new double[] { 6e10 } },
            { "chair", new double[] { 5.2e2, 2.6e5, 9.3e8 } },
            { "gloves", new double[] { 1.5e3, 1.9e6, 1.2e11, 9.3e12 } },
            { "tweezers", new double[] { 1e6 } },
            { "mallet", new double[] { 1e6 } },
            { "furnace", new double[] { 1.9e1, 2.6e2, 1.9e3, 7e4, 5.8e7, 1e9, 2.1e12, 2.7e13 } },
            { "glory", new double[] { 2.9e6 } },
            { "annealer", new double[] { 5.5e5, 8.8e8, 2.5e11, 5.6e13, 3.3e15 } },
            { "coal", new double[] { 2.5e2, 1.2e6, 6.7e9, 9.6e12 } },
            { "skylight", new double[] { 9e8 } },
            { "hood", new double[] { 9e8 } },
            { "lungs", new double[] { 1.3e2, 8.8e4, 3.5e8, 1.6e11, 3.1e12, 2.9e15 } },
            { "cheeks", new double[] { 1.5e3 } },
            { "whistle", new double[] { 2.5e3, 6.3e8, 2.9e12 } },
            { "overtone", new double[] { 1.6e9 } },
            { "bellows", new double[] { 1e13 } },
            { "chorus", new double[] { 2.3e11 } },
            { "amber", new double[] { 1.2e3 } },
            { "cobalt", new double[] { 3.3e6 } },
            { "ruby", new double[] { 6.9e8 } },
            { "sea", new double[] { 4e5 } },
            { "vaseline", new double[] { 9.2e8 } },
            { "moon", new double[] { 4.9e11 } },
            { "frit", new double[] { 9.3e5, 1.1e9, 2.4e12, 7.5e14, 3.2e15 } },
            { "mix", new double[] { 3.1e11 } },
            { "book", new double[] { 3.4e6, 1.9e12, 5.5e15 } },
            { "wick", new double[] { 5.3e2 } },
            { "juno", new double[] { 6.2e3 } },
            { "twins", new double[] { 1.2e6 } },
            { "vicar", new double[] { 2.8e6 } },
            { "ines", new double[] { 5.6e8 } },
            { "osei", new double[] { 9.6e10 } },
            { "teach", new double[] { 1.9e6, 7.4e8, 2.7e11, 4e12, 4.5e13, 3.9e15 } },
            { "copybook", new double[] { 6.7e4 } },
            { "cart", new double[] { 1.1e5, 9.6e8, 3.3e12, 8.2e13 } },
            { "bell", new double[] { 8.2e3, 6.4e9 } },
            { "lamplighter", new double[] { 7.7e8 } },
            { "song", new double[] { 2e6, 1.2e9, 1.8e12, 2.7e15 } },
        };
    }
}
