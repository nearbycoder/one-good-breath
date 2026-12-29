using System.Collections.Generic;
namespace OGB.Rules
{
    /// <summary>Written by tests/bot/run.sh tune. Do not edit by hand: change the schedule in tests/bot/Tune.cs instead.</summary>
    public static class Prices
    {
        public static readonly double[] Light = { 9.9e2, 5e3, 4.7e4, 2e5, 5.7e5 };
        public static readonly double[] Open = { 0, 3.7e3, 1.4e7, 3.7e9, 1.6e12 };
        public static readonly double[] Remelt = { 2, 2.6, 3.15, 4.1, 6 };
        public static readonly double[] Gather = { 0, 6.6e1, 6.1e2, 4.7e3, 0, 1.2e5, 0, 1.9e8, 0, 3.5e10, 0, 3.2e14 };
        public static readonly Dictionary<string, double[]> Of = new()
        {
            { "block", new[] { 8.6e1 } },
            { "jacks", new[] { 4.2e3 } },
            { "paddle", new[] { 2.3e4 } },
            { "optic", new[] { 9.2e4 } },
            { "longdrop", new[] { 3.1e6 } },
            { "twin", new[] { 1.7e10 } },
            { "cane", new[] { 3e2 } },
            { "murrine", new[] { 1.3e6 } },
            { "leaf", new[] { 2.4e8 } },
            { "thread", new[] { 4.1e9 } },
            { "crackle", new[] { 3.7e10 } },
            { "chair", new[] { 3.7e2, 1.3e5, 1.8e9 } },
            { "gloves", new[] { 1.7e3, 1.8e6, 2.7e10, 1.7e13 } },
            { "tweezers", new[] { 9.8e5 } },
            { "mallet", new[] { 9.8e5 } },
            { "furnace", new[] { 1.7e1, 2.1e2, 3.3e3, 6.8e4, 4e7, 1.5e9, 1.9e12, 2.3e13 } },
            { "glory", new[] { 2.7e6 } },
            { "annealer", new[] { 9e4, 8e8, 9.8e10, 4e13, 2.5e15 } },
            { "coal", new[] { 2.1e2, 1.1e6, 4.3e9, 2.1e13 } },
            { "skylight", new[] { 2.9e9 } },
            { "hood", new[] { 2.9e9 } },
            { "lungs", new[] { 1.1e2, 2.4e4, 2e8, 3.5e10, 1.8e12, 1.9e15 } },
            { "cheeks", new[] { 1.7e3 } },
            { "whistle", new[] { 3.6e3, 3.7e8, 1.5e12 } },
            { "overtone", new[] { 3.2e9 } },
            { "bellows", new[] { 8e12 } },
            { "chorus", new[] { 1.4e11 } },
            { "amber", new[] { 1.2e3 } },
            { "cobalt", new[] { 3.7e6 } },
            { "ruby", new[] { 2.4e9 } },
            { "sea", new[] { 2.8e5 } },
            { "vaseline", new[] { 3e9 } },
            { "moon", new[] { 5.5e11 } },
            { "frit", new[] { 7e5, 3e9, 1.6e12, 9e14, 2.6e15 } },
            { "mix", new[] { 1.5e11 } },
            { "book", new[] { 2.6e6, 1e12, 5.5e15 } },
            { "wick", new[] { 4.2e2 } },
            { "juno", new[] { 3.9e4 } },
            { "twins", new[] { 1.8e6 } },
            { "vicar", new[] { 2.6e6 } },
            { "ines", new[] { 7.2e8 } },
            { "osei", new[] { 4.7e10 } },
            { "teach", new[] { 1.2e6, 2e8, 1.4e11, 1.1e12, 3.2e13, 3.7e15 } },
            { "copybook", new[] { 5e4 } },
            { "cart", new[] { 1.2e5, 1.4e9, 2.2e12, 2.9e13 } },
            { "bell", new[] { 9.1e3, 4.1e9 } },
            { "lamplighter", new[] { 1.9e9 } },
            { "song", new[] { 2.1e6, 3e9, 9.8e11, 1.4e15 } },
        };
    }
}
