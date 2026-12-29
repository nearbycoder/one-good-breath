using System.Collections.Generic;
namespace OGB.Rules
{
    /// <summary>Written by tests/bot/run.sh retime. Do not edit by hand: change the plan in tests/bot/Retime.cs instead.</summary>
    public static class Prices
    {
        public static readonly double[] Light = { 1.1e3, 4.9e3, 4e4, 1.8e5, 4.6e5 };
        public static readonly double[] Open = { 0, 3.7e3, 1.4e7, 3.7e9, 1.6e12 };
        public static readonly double[] Remelt = { 2, 2.6, 3.15, 4.1, 6 };
        public static readonly double[] Gather = { 0, 3.6e1, 5.1e2, 3.9e3, 0, 1.2e5, 0, 1.4e8, 0, 3.6e10, 0, 2.5e14 };
        public static readonly Dictionary<string, double[]> Of = new()
        {
            { "block", new double[] { 6.9e1 } },
            { "jacks", new double[] { 3.9e3 } },
            { "paddle", new double[] { 4.4e4 } },
            { "optic", new double[] { 1e5 } },
            { "longdrop", new double[] { 2.7e6 } },
            { "twin", new double[] { 2.6e10 } },
            { "cane", new double[] { 3.8e2 } },
            { "murrine", new double[] { 1.6e6 } },
            { "leaf", new double[] { 1.3e8 } },
            { "thread", new double[] { 7.3e9 } },
            { "crackle", new double[] { 8.4e10 } },
            { "chair", new double[] { 4.8e2, 2.7e5, 9.2e8 } },
            { "gloves", new double[] { 2.2e3, 1.9e6, 1.7e11, 7.1e12 } },
            { "tweezers", new double[] { 8.5e5 } },
            { "mallet", new double[] { 8.5e5 } },
            { "furnace", new double[] { 1.9e1, 2.9e2, 2.8e3, 7.3e4, 5.3e7, 1.1e9, 3.2e12, 5.9e13 } },
            { "glory", new double[] { 2.5e6 } },
            { "annealer", new double[] { 5.5e5, 8.4e8, 2.6e11, 1.5e14, 3.4e15 } },
            { "coal", new double[] { 3.6e2, 1e6, 8.1e9, 8e12 } },
            { "skylight", new double[] { 7.8e8 } },
            { "hood", new double[] { 7.8e8 } },
            { "lungs", new double[] { 1.8e2, 9.8e4, 4e8, 2.1e11, 4e12, 2.7e15 } },
            { "cheeks", new double[] { 1.8e3 } },
            { "whistle", new double[] { 3.5e3, 6.7e8, 3.9e12 } },
            { "overtone", new double[] { 2.4e9 } },
            { "bellows", new double[] { 1.5e13 } },
            { "chorus", new double[] { 2.3e11 } },
            { "amber", new double[] { 1.4e3 } },
            { "cobalt", new double[] { 2.7e6 } },
            { "ruby", new double[] { 6.6e8 } },
            { "sea", new double[] { 4e5 } },
            { "vaseline", new double[] { 1e9 } },
            { "moon", new double[] { 4.7e11 } },
            { "frit", new double[] { 6.4e5, 1.4e9, 3.4e12, 8.3e14, 3.4e15 } },
            { "mix", new double[] { 3.2e11 } },
            { "book", new double[] { 3e6, 2.9e12, 6.5e15 } },
            { "wick", new double[] { 4.7e2 } },
            { "juno", new double[] { 8e3 } },
            { "twins", new double[] { 1.1e6 } },
            { "vicar", new double[] { 2.6e6 } },
            { "ines", new double[] { 6.4e8 } },
            { "osei", new double[] { 1.4e11 } },
            { "teach", new double[] { 1.7e6, 7.1e8, 2.8e11, 5e12, 1.1e14, 5e15 } },
            { "copybook", new double[] { 6.6e4 } },
            { "cart", new double[] { 1e5, 9.8e8, 4.3e12, 1.6e14 } },
            { "bell", new double[] { 9.5e3, 8.5e9 } },
            { "lamplighter", new double[] { 6.7e8 } },
            { "song", new double[] { 1.9e6, 1.8e9, 2.7e12, 2.9e15 } },
        };
    }
}
