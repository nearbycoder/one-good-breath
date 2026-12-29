using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Text;
using OGB.Rules;

/// <summary>Bends Rules/Prices.cs until a careful player really gets each thing at the minute written here. Plays three games with today's prices, sees what
/// came early or late, moves those prices, and goes round again. Change the plan, run `tests/bot/run.sh retime`, then `tests/bot/run.sh`.</summary>
static class Retimer
{
    public const string Plan = @"
.33 furnace  .63 gather  .95 block  1.2 lungs  1.8 furnace  2.3 coal  3.1 cane  3.7 chair  4.5 wick  5.4 gather  6.2 amber  6.8 cheeks  7.6 gloves  8.5 furnace  9.3 whistle  10.1 jacks  10.9 gather  11.6 juno  12.3 bell  13.2 LIT
14 paddle  14.9 copybook  16 furnace  17.2 lungs  18.2 optic  19.3 cart  20.4 gather  21.6 chair  22.8 sea  24 annealer  25.2 frit  26.5 tweezers  27.8 coal  29 twins  30.3 murrine  31.6 teach  32.8 gloves  34 song  35.3 glory  36.5 vicar  37.8 cobalt  39 longdrop  40.2 book  42 LIT
45.5 furnace  47.5 leaf  49.5 gather  51.5 lungs  53.5 ines  55.5 whistle  57.5 ruby  59.5 teach  61.5 lamplighter  63.5 skylight  65.7 annealer  68 chair  70.3 vaseline  72.6 cart  75 furnace  77.3 frit  79.6 song  82 overtone  90 thread  92.5 coal  95 bell  98 LIT
100.5 twin  102.5 gather  104.5 crackle  106.5 osei  108.5 gloves  110.5 lungs  112.5 chorus  114.5 annealer  116.5 teach  118.5 mix  121 moon  127.5 song  130 book  132.5 furnace  135 frit  137.5 whistle  140 lungs  142.5 cart  145 teach  147.5 gloves  150 coal  152.5 LIT
154.5 bellows  156.5 furnace  158.5 teach  160.5 annealer  162.5 cart  165 gather  167.5 frit  173.5 song  176.5 lungs  179.5 annealer  185 frit  189 teach  193.5 book  201 LIT";
    static double Slope(double min) => min < 13 ? .5 : min < 42 ? .2 : .1;
    public static void Go(string path, int rounds)
    {
        var want = new List<(string id, int lv, double t)>(); var lit = new double[5]; int place = 0; var n = new Dictionary<string, int>(); var w = Plan.Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
        for (int i = 0; i + 1 < w.Length; i += 2)
        {
            double t = double.Parse(w[i], CultureInfo.InvariantCulture); string id = w[i + 1]; if (id == "LIT") { lit[place++] = t; continue; }
            int lv = n.TryGetValue(id, out int k) ? k : 0; if (id == "gather" && Data.GatherCost[lv + 1] == 0) lv++; n[id] = lv + 1; want.Add((id, lv, t));   // a new place brings its first gather with it
        }
        double bestScore = 1e99; string best = null; uint[] seeds = { 7, 1234, 99, 5 };
        for (int round = 0; round <= rounds; round++)
        {
            var runs = seeds.Select(s => new Run(Player.Careful, s)).ToArray(); System.Threading.Tasks.Parallel.ForEach(runs, r => r.Play());
            var late = new List<(string, double)>(); foreach (var (id, lv, t) in want) { double got = runs.Average(r => When(r, id, lv)) / 60; late.Add((id + (lv + 1), got - t)); }
            double miss = late.Average(x => Math.Abs(x.Item2)) * 8 + Math.Abs(runs.Average(r => r.Ended > 0 ? r.Ended : 6 * 3600) / 60 - lit[4] - 1.5) * 2 + runs.Average(r => r.NewGap) / 60;
            Console.WriteLine($"{round,2}: score {miss:0.0}  ends {string.Join(" ", runs.Select(r => (r.Ended / 60).ToString("0")))}  gaps {string.Join(" ", runs.Select(r => $"{r.NewGap / 60:0.0}@{r.NewGapAt / 60:0}"))}  lit {string.Join(" ", Enumerable.Range(0, 5).Select(i => (runs.Average(r => r.LitAt[i]) / 60).ToString("0")))}  off by {late.Average(x => Math.Abs(x.Item2)):0.0}  worst {string.Join(" ", late.OrderByDescending(x => Math.Abs(x.Item2)).Take(4).Select(x => $"{x.Item1}{x.Item2:+0;-0}"))}");
            if (miss < bestScore) { bestScore = miss; best = Text(); File.WriteAllText(path, best); }
            if (round == rounds) break;
            foreach (var (id, lv, t) in want)
            {
                double got = runs.Average(r => When(r, id, lv)) / 60, step = Math.Clamp((t - got) * Slope(t) * .35, -.35, .35) * (round > rounds / 2 ? .6 : 1); double[] a = id == "gather" ? Data.GatherCost : Data.Tuned[id]; int at = id == "gather" ? lv + 1 : lv;
                a[at] = Math.Max(id == "gather" || lv == 0 ? 1 : a[lv - 1] * 1.3, a[at] * Math.Exp(step)); if (id == "tweezers") Data.Tuned["mallet"][0] = a[0]; if (id == "skylight") Data.Tuned["hood"][0] = a[0];
            }
            for (int p = 0; p < 5; p++) { double open = runs.Average(r => r.PlaceAt[p]) / 60, got = runs.Average(r => r.LitAt[p] > 0 ? r.LitAt[p] : r.T) / 60; Data.LightNeed[p] *= Math.Clamp(Math.Pow(Math.Max(1, lit[p] - open) / Math.Max(1, got - open), .45), .8, 1.25); }
        }
        Console.WriteLine($"kept the best, score {bestScore:0.0}");
    }
    static double When(Run r, string id, int lv)
    {
        double A(string k) => r.At.TryGetValue(k + (lv + 1), out var t) ? t : r.T; if (id == "tweezers") return Math.Min(A(id), A("mallet")); if (id == "skylight") return Math.Min(A(id), A("hood")); return A(id);
    }
    static double Sig(double v) { if (v < 10) return Math.Max(1, Math.Round(v)); double e = Math.Pow(10, Math.Floor(Math.Log10(v)) - 1); return Math.Round(v / e) * e; }
    static string Text()
    {
        string D(double v) => v == 0 ? "0" : Sig(v).ToString(v < 10 ? "0.##" : "0.###e0", CultureInfo.InvariantCulture); string A(IEnumerable<double> a) => string.Join(", ", a.Select(D));
        var b = new StringBuilder("using System.Collections.Generic;\nnamespace OGB.Rules\n{\n    /// <summary>Written by tests/bot/run.sh retime. Do not edit by hand: change the plan in tests/bot/Retime.cs instead.</summary>\n    public static class Prices\n    {\n");
        b.Append($"        public static readonly double[] Light = {{ {A(Data.LightNeed)} }};\n        public static readonly double[] Open = {{ {A(Data.OpenCost)} }};\n        public static readonly double[] Remelt = {{ {string.Join(", ", Data.RemeltAt.Select(x => x.ToString("0.##", CultureInfo.InvariantCulture)))} }};\n        public static readonly double[] Gather = {{ {A(Data.GatherCost)} }};\n        public static readonly Dictionary<string, double[]> Of = new()\n        {{\n");
        foreach (var u in Data.Upgrades) if (u.Id != "gather") b.Append($"            {{ \"{u.Id}\", new double[] {{ {A(Data.Tuned[u.Id])} }} }},\n"); return b.Append("        };\n    }\n}\n").ToString();
    }
}

/// <summary>What each setting of the three dials is worth to the same good hands, per second at the pipe: nothing should be useless, nothing should be the only answer.</summary>
static class Dials
{
    static double Rate(GameRules g, Shape s, Skin k, Colour c, float aim)
    {
        g.SetShape(s); g.SetSkin(k); g.SetColour(c); g.SetMix(null); double v = 0, light = 0; float t = 0; int n = 0; var was = g.Last; bool blow = false;
        while (n < 7 && t < 200) { if (g.Blob.Phase == Phase.Ready) blow = true; if (g.Blob.Phase == Phase.Blowing && g.Blob.Sing >= aim) blow = false; g.Step(1 / 60f, blow, s == Shape.LongDrop ? 0 : 3.5f); if (n > 0) t += 1 / 60f; if (g.Last != was) { was = g.Last; if (n++ > 0) { v += g.Appraise(was, true); light++; } } } return v / t;
    }
    public static void Table(StringBuilder b)
    {
        var g = Unit.Rich(3); foreach (var id in new[] { "mallet", "tweezers", "skylight", "chair", "book", "book", "book" }) g.Refund(id); g.GoTo(Place.Bench); g.SetKind(Kind.Bottle); Rate(g, 0, 0, 0, 1); double one = Rate(g, 0, 0, 0, 1); string R(double v) => (v / one).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
        void Row(string name, IEnumerable<(string, double)> x) { var l = x.ToList(); b.Append($"**{name}**: {string.Join(", ", l.Select(y => $"{y.Item1} {R(y.Item2)}"))}.\n\n"); }
        Row("Shapes", Enumerable.Range(0, 7).Select(i => (Data.ShapeNames[i], Rate(g, (Shape)i, 0, 0, 1)))); Row("Skins", Enumerable.Range(0, 6).Select(i => (Data.SkinNames[i], Rate(g, 0, (Skin)i, 0, i == 5 ? .87f : 1)))); Row("Colours, with all the sand and frit", Enumerable.Range(0, 7).Select(i => (Data.ColourNames[i], Rate(g, 0, 0, (Colour)i, 1))));
        Row("Letting go at (1 is the note)", new[] { .5f, .75f, .9f, 1f, 1.2f, 1.33f }.Select(a => (a.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture), Rate(g, 0, 0, 0, a))).Append(("bursting", Rate(g, 0, 0, 0, 99))));
    }
    public static void Show()
    {
        foreach (var kind in new[] { Kind.Bottle, Kind.Float, Kind.Moon })
        {
            var g = Unit.Rich(3); foreach (var id in new[] { "mallet", "tweezers", "skylight", "chair" }) g.Refund(id); g.GoTo(Data.Kinds[(int)kind].Place); g.SetKind(kind); double b = Rate(g, Shape.Free, Skin.Plain, Colour.Clear, 1);
            Console.WriteLine($"{kind}: per second against Free, Plain, Clear at the moment"); Console.WriteLine("  shapes  " + string.Join("  ", Enumerable.Range(0, 7).Select(i => $"{(Shape)i} {Rate(g, (Shape)i, Skin.Plain, Colour.Clear, 1) / b:0.00}")));
            Console.WriteLine("  skins   " + string.Join("  ", Enumerable.Range(0, 6).Select(i => $"{(Skin)i} {Rate(g, Shape.Free, (Skin)i, Colour.Clear, i == 5 ? .87f : 1) / b:0.00}"))); Console.WriteLine("  colours " + string.Join("  ", Enumerable.Range(0, 7).Select(i => $"{(Colour)i} {Rate(g, Shape.Free, Skin.Plain, (Colour)i, 1) / b:0.00}")));
            Console.WriteLine($"  let go at .5 {Rate(g, 0, 0, 0, .5f) / b:0.00}  .75 {Rate(g, 0, 0, 0, .75f) / b:0.00}  .9 {Rate(g, 0, 0, 0, .9f) / b:0.00}  1.2 {Rate(g, 0, 0, 0, 1.2f) / b:0.00}  1.33 {Rate(g, 0, 0, 0, 1.33f) / b:0.00}  burst {Rate(g, 0, 0, 0, 99) / b:0.00}");
        }
    }
}
