using System; using System.Collections.Generic; using System.Globalization; using System.IO; using System.Linq; using System.Text;
using OGB.Rules;

/// <summary>Writes Rules/Prices.cs. The schedule below says when a careful player should get each thing (minutes); a real run then finds
/// the price that makes it so, and how much light each place needs. Change the schedule, run `tests/bot/run.sh tune`, then `run.sh`.</summary>
sealed class Tuner
{
    const string Plan = @"
.33 furnace  .62 gather  1.05 lungs  1.65 block  2.35 chair  3 furnace  3.7 coal  4.4 cane  5 wick  5.8 gather  6.7 gloves  7.5 cheeks  8.2 amber  9 furnace  9.8 whistle  10.6 jacks  11.5 gather  12.4 bell  13 LIT  14.2 OPEN
15 lungs  15.8 paddle  16.7 juno  17.6 copybook  18.5 furnace  19.5 annealer  20.7 cart  21.9 optic  23.1 chair  24.3 gather  25.5 sea  26.7 frit  28 twins  29.3 coal  30.6 murrine  31.9 teach  33.2 mallet  34.5 cobalt  35.8 gloves  37.1 song  38.4 glory  39.8 book  41.2 vicar  42.6 longdrop  44 LIT  44.5 MELT
46.5 furnace  48.5 OPEN  49.5 lungs  51.5 leaf  53.5 teach  55.5 whistle  57.5 gather  59.5 ines  61.5 annealer  63.5 ruby  65.5 frit  67.5 hood  69.5 lamplighter  71.5 furnace  73.5 cart  75.5 song  77.5 thread  79.5 MELT  84 chair  86.5 vaseline  88.5 overtone  90.5 coal  92.5 bell  94 LIT  96.5 OPEN
98.5 twin  100.5 gloves  102.5 crackle  104.5 osei  106.5 lungs  108.5 gather  110.5 teach  112.5 chorus  114.5 annealer  116.5 mix  118.5 MELT  124 furnace  126 moon  128.5 frit  130.5 song  132.5 book  134.7 cart  137 lungs  139.2 whistle  141.3 teach  143 LIT  145.5 OPEN
147.3 bellows  149 coal  150.7 gloves  152.4 furnace  154 annealer  155.6 cart  157.2 teach  158.5 MELT  163 gather  165.5 frit  168 song  170.5 lungs  173 annealer  175.6 frit  178.3 book  181 teach  186 LIT";
    readonly List<(double t, string id)> plan = new(); int at; double lastT, smooth; readonly Dictionary<string, double[]> price = new(); public double Stretch;
    readonly double[] need = new double[5], open = new double[5]; readonly double[] gather = new double[12]; readonly List<double> melts = new() { 2 }; int melted;
    public Tuner(double stretch) { Stretch = stretch; var w = Plan.Split((char[])null, StringSplitOptions.RemoveEmptyEntries); for (int i = 0; i + 1 < w.Length; i += 2) { double t = double.Parse(w[i], CultureInfo.InvariantCulture); plan.Add(((t > 45 ? 45 + (t - 45) * stretch : t) * 60, w[i + 1])); } Data.Tuned.Clear(); foreach (var u in Data.Upgrades) Data.Tuned[u.Id] = price[u.Id] = Enumerable.Repeat(1e290, u.Max).ToArray(); for (int i = 0; i < 12; i++) Data.GatherCost[i] = gather[i] = 1e290; for (int i = 0; i < 5; i++) { Data.LightNeed[i] = 1e290; Data.OpenCost[i] = 1e290; } }
    public bool Shop(Run r)
    {
        var g = r.G; if (at >= plan.Count) { if (g.CanFinale) g.StartFinale(); return true; }
        foreach (var u in g.Upgrades) if (Data.PriceOf(u, Math.Min(g.Level(u.Id), u.Max - 1)) < 1e200 && g.CanBuy(u.Id)) { if (u.Id == "gather" && gather[g.Level("gather") + 1] > 1e200) continue; g.Buy(u.Id); }   // things known before, after a re-melt
        smooth = g.IncomePerSecond; var (t, id) = plan[at]; if (r.T < t) return true; double gap = Math.Max(15, r.T - lastT), cash = r.T < 200 ? g.Glints : Math.Min(g.Glints, Math.Max(smooth, 1e-9) * gap * 1.25);
        switch (id)
        {
            case "LIT": { int p = (int)g.Furthest; var raw = Raw(g)[p]; Data.LightNeed[p] = need[p] = Sig(raw, 2); for (int q = p + 1; q < 5; q++) if (Data.LightNeed[q] > 1e200) Data.LightNeed[q] = 1e280; g.GoTo(g.Place); r.Mark("LIT " + Data.PlaceNames[p] + " at " + Num.Short(need[p])); lastT = Math.Max(lastT, r.T - 45); break; }
            case "OPEN": { int p = (int)g.Furthest + 1; Data.OpenCost[p] = open[p] = Sig(Math.Max(1, cash * (p == 1 ? .16 : .4)), 2); if (!g.OpenNext()) { Console.WriteLine($"cannot open {p} at {r.T / 60:0.0}: light {g.LightOf(g.Furthest)}"); return true; } r.Mark("OPEN " + Data.PlaceNames[p] + " for " + Num.Short(open[p])); lastT = r.T; break; }
            case "MELT":
            {
                double sum = 0; var raw = Raw(g); for (int i = 0; i < 5; i++) sum += need[i] > 0 ? Math.Min(1, raw[i] / need[i]) : raw[i] > 0 ? -1e9 : 0; meltRaw.Add((melted, (int)g.Furthest, raw[(int)g.Furthest])); melted++;
                Data.RemeltAt[Math.Min(g.Remelts, Data.RemeltAt.Length - 1)] = 0; var ids = g.BestToMelt(); if (!Force(g, ids)) { Console.WriteLine("melt failed at " + r.T / 60); return true; } r.Mark("MELT hearts " + string.Join("", g.Hearts)); lastT = r.T; break;
            }
            default:
            {
                int lv = g.Level(id); double p = Sig(Math.Max(1, cash * (r.T < 3600 ? .97 : .86)), 2); var d = g.Def(id); double prev = lv > 0 && id != "gather" ? price[id][lv - 1] : 0; if (p < prev * 1.3) p = Sig(prev * 1.3, 2);
                if (id == "gather") gather[lv + 1] = Data.GatherCost[lv + 1] = p; else price[id][lv] = p; if (!g.Buy(id)) { string why = g.WhyNot(id); if (r.T > t + 200 || why == null || !why.Contains("sand") && !why.Contains("short")) { Console.WriteLine($"{r.T / 60:0.0} {id}: {why}"); if (r.T > t + 200) { at++; } } if (id == "gather") gather[lv + 1] = Data.GatherCost[lv + 1] = 1e290; else price[id][lv] = 1e290; return true; }
                r.Mark($"buy {id} {lv + 1} for {Num.Short(p)}"); lastT = r.T; break;
            }
        }
        at++; return true;
    }
    readonly List<(int n, int place, double raw)> meltRaw = new();
    static bool Force(GameRules g, List<int> ids) => g.Remelt(ids);
    static double[] Raw(GameRules g) => g.Save().Split('\n').First(l => l.StartsWith("light=")).Substring(6).Split(',').Select(x => double.Parse(x, CultureInfo.InvariantCulture)).ToArray();
    static double Sig(double v, int n) { if (v < 10) return Math.Max(1, Math.Round(v)); double e = Math.Pow(10, Math.Floor(Math.Log10(v)) - n + 1); return Math.Round(v / e) * e; }
    public void Write(string path)
    {
        string D(double v) => v > 1e200 ? "1e30" : v.ToString(v < 10 ? "0.##" : "0.###e0", CultureInfo.InvariantCulture); string A(IEnumerable<double> a) => string.Join(", ", a.Select(D));
        var at = meltRaw.Select(m => m.place + Math.Min(1, m.raw / need[m.place])).Select(x => Math.Floor(x * 20 + 1e-6) / 20).ToList(); if (at.Count > 0) at[0] = 2; at.Add(6);
        var b = new StringBuilder("using System.Collections.Generic;\nnamespace OGB.Rules\n{\n    /// <summary>Written by tests/bot/run.sh tune. Do not edit by hand: change the schedule in tests/bot/Tune.cs instead.</summary>\n    public static class Prices\n    {\n");
        b.Append($"        public static readonly double[] Light = {{ {A(need)} }};\n        public static readonly double[] Open = {{ {A(open)} }};\n        public static readonly double[] Remelt = {{ {A(at)} }};\n        public static readonly double[] Gather = {{ {A(gather.Select((x, i) => i == 0 || x > 1e200 ? 0 : x))} }};\n        public static readonly Dictionary<string, double[]> Of = new()\n        {{\n");
        if (price["tweezers"][0] > 1e200) price["tweezers"] = price["mallet"]; if (price["skylight"][0] > 1e200) price["skylight"] = price["hood"]; foreach (var u in Data.Upgrades) if (u.Id != "gather") b.Append($"            {{ \"{u.Id}\", new[] {{ {A(price[u.Id])}{(price[u.Id].All(x => x < 10) ? ".0" : "")} }} }},\n"); b.Append("        };\n    }\n}\n"); File.WriteAllText(path, b.ToString());
        foreach (var u in Data.Upgrades) if (u.Id != "gather" && price[u.Id].Any(x => x > 1e200)) Console.WriteLine("NOT SCHEDULED: " + u.Id + " " + string.Join(" ", price[u.Id].Select(D)));
    }
}
