using System; using System.Collections.Generic; using System.IO; using System.Linq; using System.Text;
using OGB.Rules;

/// <summary>Writes docs/BALANCE.md from three real games, so the document can never disagree with the numbers.</summary>
static class Balance
{
    static string T(double t) => t < 0 ? "never" : t < 60 ? $"{t:0.0} s" : $"{(int)(t / 3600)}:{(int)(t / 60) % 60:00}:{(int)t % 60:00}";
    public static int Write(string path)
    {
        var all = new List<Run[]>(); foreach (uint seed in new uint[] { 7, 1234, 99 }) { var rs = new[] { new Run(Player.Careful, seed), new Run(Player.Sloppy, seed), new Run(Player.Idle, seed) }; System.Threading.Tasks.Parallel.ForEach(rs, r => r.Play()); all.Add(rs); }
        var b = new StringBuilder(); void L(string s = "") => b.Append(s).Append('\n'); string[] who = { "Careful", "Sloppy", "Nearly idle" };
        L("# Balance"); L(); L("Written by `tests/bot/run.sh balance`. The numbers come from three pretend players who play the real rules through `Step`, one thirtieth of a second at a time, from the first marble to the credits. Do not edit by hand."); L();
        L("- **Careful**: turns the pipe well, lets go within a tenth of the note, looks at the wall every 2 seconds, rests 8 seconds in every 100, chases orders, and tries odd combinations now and then."); L("- **Sloppy**: hardly turns, misses the note about half the time, looks at the wall every 15 seconds, rarely changes a dial."); L("- **Nearly idle**: plays for the first 12 minutes, then one minute in every four or five. Never turns the pipe."); L();
        L("## Milestones"); L(); L("Range over three seeds."); L(); L("| | Goal | " + string.Join(" | ", who) + " |"); L("| --- | --- | --- | --- | --- |");
        void M(string name, string goal, Func<Run, double> f) => L($"| {name} | {goal} | {string.Join(" | ", Enumerable.Range(0, 3).Select(i => { double lo = all.Min(a => f(a[i])), hi = all.Max(a => f(a[i])); return T(lo) == T(hi) ? T(lo) : $"{T(lo)} to {T(hi)}"; }))} |");
        M("First sale", "3 s", r => r.FirstSale); M("First upgrade", "under 30 s", r => r.FirstUp); M("Second dial", "2 min", r => r.SecondDial); M("First person", "8 min", r => r.FirstPerson); for (int p = 1; p < 5; p++) { int k = p; M(Data.PlaceNames[p] + " opens", p == 1 ? "15 min" : "", r => r.PlaceAt[k]); }
        for (int m = 0; m < 4; m++) { int k = m; M($"Re-melt {m + 1}", m == 0 ? "35 to 50 min" : "", r => r.Melts.Count > k ? r.Melts[k] : -1); } M("Credits", "3.2 to 4 h, under 6 h, under 10 h", r => r.Ended);
        M("Longest wait for something to buy or do", "4 min", r => r.LongestGap); M("The same, not counting trips coming back", "", r => r.NewGap);
        L(); L("The last row is the weak spot: late in the Observatory and the Crater there can be a stretch where nothing on the wall is affordable and only trips, orders, styles and the light move."); L(); L("Back to the old income after each re-melt, as a share of the time the run before it took (goal: under a third):"); L(); L("| | " + string.Join(" | ", who) + " |"); L("| --- | --- | --- | --- |");
        for (int m = 0; m < 4; m++) L($"| Re-melt {m + 1} | " + string.Join(" | ", Enumerable.Range(0, 3).Select(i => string.Join(", ", all.Select(a => a[i]).Where(r => r.Reruns.Count > m && r.Melts.Count > m).Select(r => $"{r.Reruns[m] / (r.Melts[m] - (m > 0 ? r.Melts[m - 1] : 0)):P0}".Replace(" ", ""))))) + " |");
        L(); L("## What the dials are worth"); L(); L("Per second at the pipe, same good hands, bottles, everything owned, against Free, Plain, Clear. Each dial on its own; they multiply."); L(); Dials.Table(b);
        L("## The rules behind it"); L();
        L("- A piece is worth its kind's base × size^1.7 × evenness × thinness × daring × shape × skin × colour × furnace × hearts, then × (1 + 0.12 per link of the chain). The first of each named style pays ×5, an order ×3 (×5 with a clear heart)."); L("- Light is the 0.27 power of value, so a ten times better piece gives not quite twice the light. Everybody finishes a place; good glass finishes it sooner. People's pieces give half as much light again."); L("- Every heart adds 30% of the starting value to everything, for good. Levels taken into a re-melt come back at a tenth of the price; `BuyBack()` takes them all down at once."); L("- Returning something gives back exactly what was paid, and the price stays where it was, so nothing can be milked."); L("- Prices live in `Rules/Prices.cs` and are bent to the plan in `tests/bot/Retime.cs` by `tests/bot/run.sh retime`."); L();
        for (int i = 0; i < 3; i++) { L($"## {who[i]}: the whole evening"); L(); L("Seed 7. First times only: things bought back after a re-melt are left out."); L(); L("| Time | What | Glints left | Per second |"); L("| --- | --- | --- | --- |"); foreach (var (t, s, g, inc) in all[0][i].Story) L($"| {T(t)} | {s} | {Num.Short(g)} | {Num.Short(inc)} |"); L(); }
        int bad = 0; File.WriteAllText(path, b.ToString().TrimEnd() + "\n"); for (int k = 0; k < all.Count; k++) for (int i = 0; i < 3; i++) { all[k][i].Report(false); bad += Program.Judge(all[k][i], i); }
        Console.WriteLine(bad == 0 ? "BOT OK" : $"BOT FAILED: {bad}"); return bad == 0 ? 0 : 1;
    }
}
