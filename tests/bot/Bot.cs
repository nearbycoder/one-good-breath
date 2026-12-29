using System; using System.Collections.Generic; using System.Linq; using System.Text;
using OGB.Rules;

/// <summary>Somebody with hands, plays through the real Step API: how exact, how often, how long away.</summary>
sealed class Player
{
    public string Name; public float Turn, Err, Aim, Pause; public double BuyEvery, PlayFor, RestFor; public bool Dial, Trips; public double Limit, Settle = 60;   // seconds
    public static Player Careful => new() { Name = "careful", Turn = 5, Err = .09f, Aim = 1f, Pause = .2f, BuyEvery = 2, PlayFor = 100, RestFor = 8, Dial = true, Trips = true, Limit = 6 * 3600 };
    public static Player Sloppy => new() { Name = "sloppy", Turn = 1.6f, Err = .2f, Aim = 1.02f, Pause = .7f, BuyEvery = 15, PlayFor = 60, RestFor = 14, Dial = false, Trips = true, Limit = 9 * 3600 };
    public static Player Idle => new() { Name = "idle", Settle = 12 * 60, Turn = 0, Err = .16f, Aim = .98f, Pause = 1f, BuyEvery = 8, PlayFor = 60, RestFor = 200, Dial = false, Trips = true, Limit = 16 * 3600 };
}

sealed class Run
{
    public readonly GameRules G; readonly Player P; readonly Random rnd; public readonly List<string> Log = new(); public readonly List<string> Fail = new();
    public double T, LongestGap, GapAt, Ended = -1, NewGap, NewGapAt; double lastUseful, lastNew, nextBuy; public double FirstSale = -1, FirstUp = -1, SecondDial = -1, FirstPerson = -1, SquareAt = -1, FirstMelt = -1, WorstRerun; public int Bought; public readonly List<(double, string, double, double)> Story = new(); void Tell(string s) => Story.Add((T, s, G.Glints, G.IncomePerSecond)); public Dictionary<string, double> At = new();
    float aim = 1, wait; bool blow; double shiftEnd; bool resting; int perfect, made, burst; double peakBefore, meltAt; bool chasing; public readonly double[] PlaceAt = new double[5], LitAt = new double[5]; public List<double> Melts = new(), Reruns = new();
    readonly Dictionary<string, double> score = new(); public bool Verbose; double placeIncome;
    public Run(Player p, uint seed) { P = p; G = GameRules.New(seed); rnd = new Random((int)seed); shiftEnd = p.Settle; }
    string Clock(double t) => $"{(int)(t / 3600)}:{(int)(t / 60) % 60:00}:{(int)t % 60:00}";
    void Note(string s, bool useful = true) { if (useful) { double gap = T - lastUseful; if (gap > LongestGap) { LongestGap = gap; GapAt = lastUseful; } lastUseful = T; if (!s.StartsWith("trip")) { gap = T - lastNew; if (gap > NewGap) { NewGap = gap; NewGapAt = lastNew; } lastNew = T; } } Log.Add($"{Clock(T)}  {s,-46} ✦{Num.Short(G.Glints),-8} +{Num.Short(G.IncomePerSecond)}/s"); }

    public void Play()
    {
        const float h = 1 / 30f; NewAim();
        while (T < P.Limit)
        {
            T += h; bool rest = resting;
            if (T > shiftEnd) { resting = !resting; shiftEnd = T + (resting ? P.RestFor : P.PlayFor) * (.7 + .6 * rnd.NextDouble()); }
            var ph = G.Blob.Phase;
            if (G.Finale.On) { blow = !G.Finale.Ready; }
            else if (ph == Phase.Ready && !blow) { if (!rest) { wait -= h; if (wait <= 0) { blow = true; NewAim(); } } }
            else if (ph == Phase.Blowing && blow && G.Blob.Sing >= aim) { blow = false; wait = P.Pause * (float)(.6 + .8 * rnd.NextDouble()); }
            else if (ph == Phase.LettingGo || ph == Phase.Gathering) blow = false;
            float turn = G.Shape == Shape.LongDrop ? 0 : P.Turn * (float)(.8 + .4 * rnd.NextDouble()); G.Step(h, blow, rest ? 0 : turn);
            while (G.Events.Count > 0) See(G.Events.Dequeue());
            if (G.Ended && Ended < 0) { Ended = T; break; }
            if (!rest && T >= nextBuy) { nextBuy = T + P.BuyEvery; Shop(); }
            if (T >= nextTrail) { nextTrail = T + 10; trail.Enqueue(G.RunGlints); if (trail.Count > 30) trail.Dequeue(); }   // the income to get back to: the mean of the last five minutes
            if (chasing && G.IncomePerSecond >= peakBefore) { chasing = false; Reruns.Add(T - meltAt); }
            if (!double.IsFinite(G.Glints + G.TotalGlints + G.IncomePerSecond + G.Blob.R[14] + G.Blob.Y[27])) { Fail.Add("NaN at " + Clock(T)); break; }
        }
        double tail = T - lastUseful; if (tail > LongestGap) { LongestGap = tail; GapAt = lastUseful; } tail = T - lastNew; if (tail > NewGap) { NewGap = tail; NewGapAt = lastNew; }
    }
    void NewAim() { double g = Math.Sqrt(-2 * Math.Log(1 - rnd.NextDouble())) * Math.Cos(6.2831853 * rnd.NextDouble()); aim = P.Aim + (float)g * P.Err; if (G.Skin == Skin.Crackle && P.Dial) aim -= .2f; if (aim < .4f) aim = .4f; }
    void See(Ev e)
    {
        switch (e.Type)
        {
            case EvType.LetGo: case EvType.Burst: made++; if (e.A == 1) perfect++; if (e.Type == EvType.Burst) burst++; if (FirstSale < 0) FirstSale = T; Learn(e.P); break;
            case EvType.NewStyle: Note("style: " + G.Styles[e.A].Name); break;
            case EvType.Light: if (e.N >= 1 && e.B == 0) { LitAt[e.A] = T; Tell($"**{Data.PlaceNames[e.A]} is lit** ({G.Pieces:#,0} pieces)"); Note($"LIT {Data.PlaceNames[e.A]} ({G.Pieces} pieces)"); } else if (Math.Round(e.N * 100) % 25 == 0) Note($"light {Data.PlaceNames[e.A]} {e.N:P0}"); break;
            case EvType.TripBack: Note("trip back: " + Data.Routes[e.A].Name); int pick = 0; if (G.Trip != null && G.Trip.Finds[0].Contains("lamp")) pick = 1; if (G.Trip != null) G.TakeFind(pick); break;
            case EvType.FinaleBeat: Note("finale beat " + e.A); break; case EvType.Credits: Tell("**Credits**"); Note("CREDITS"); break;
        }
    }
    void Learn(Piece p)
    {
        double q = G.Appraise(p, true); foreach (var k in new[] { "s" + p.Shape, "k" + p.Skin, "c" + p.Colour }) score[k] = score.TryGetValue(k, out var o) ? o * .85 + q * .15 : q;
        if (made % (P.Dial ? 3 : 25) != 0) return;
        bool wander = rnd.Next(P.Dial ? 6 : 2) == 0; if (wander) { var s = (Shape)rnd.Next(7); var k = (Skin)rnd.Next(6); var c = (Colour)rnd.Next(7); G.SetShape(s); G.SetSkin(k); G.SetColour(c); return; }
        T Best<T>(string pre, int n, Func<int, bool> has) where T : Enum { int b = 0; double bs = -1; for (int i = 0; i < n; i++) { if (!has(i)) continue; double v = score.TryGetValue(pre + (T)Enum.ToObject(typeof(T), i), out var x) ? x : 1e99; if (v > bs) { bs = v; b = i; } } return (T)Enum.ToObject(typeof(T), b); }
        G.SetShape(Best<Shape>("s", 7, i => G.Has((Shape)i))); G.SetSkin(Best<Skin>("k", 6, i => G.Has((Skin)i))); G.SetColour(Best<Colour>("c", 7, i => G.Has((Colour)i)));
        if (P.Dial && G.Orders.Count > 0) { var o = G.Orders[rnd.Next(G.Orders.Count)]; if (o.Shape != null) G.SetShape(o.Shape.Value); if (o.Skin != null) G.SetSkin(o.Skin.Value); if (o.Colour != null) G.SetColour(o.Colour.Value); }
    }
    public Tuner Tune; public void Mark(string s) => Note(s);
    void Shop()
    {
        if (Tune != null) { if (P.Trips && G.CanSend) Trips(); Tune.Shop(this); return; }
        if (G.CanFinale) { Tell("**The last breath**"); Note("FINALE begins"); G.StartFinale(); return; } if (G.Finale.On) return;
        if (G.CanRemelt && T - lastMeltTry > 5) { lastMeltTry = T; peakBefore = trail.Count > 0 ? (G.RunGlints - trail.Peek()) / (trail.Count * 10) : G.IncomePerSecond; var ids = G.BestToMelt(); double gain = G.RemeltGain(ids, out var hh); if (G.Remelt(ids)) { meltAt = T; chasing = true; Melts.Add(T); if (FirstMelt < 0) FirstMelt = T; Tell($"**Re-melt {G.Remelts}**, everything ×{gain:0.00}, {G.HeartSum} hearts"); Note($"RE-MELT {G.Remelts}: x{gain:0.00}, hearts {string.Join("", G.Hearts)}"); score.Clear(); trail.Clear(); } }
        if (G.OpenNext()) { PlaceAt[(int)G.Place] = T; if (G.Place == Place.Square) SquareAt = T; Tell("**" + Data.PlaceNames[(int)G.Place] + " opens**"); Note("OPEN " + Data.PlaceNames[(int)G.Place]); }
        if (P.Trips && G.CanSend) Trips();
        Buying();
    }
    void Trips()
    { { int best = -1; for (int i = 0; i < 4; i++) if (G.RouteOpen(i)) { best = i; var c = Data.Routes[i].Sand; if (!G.Has(c)) break; } if (best >= 0 && G.Send(best)) Note("trip out: " + Data.Routes[best].Name, false); }
    }
    void Buying()
    {
        for (int guard = 0; guard < 6; guard++)
        {
            UpgradeDef pick = null; double low = double.MaxValue; bool saving = G.NextReady(out _, out double cost);
            foreach (var u in G.Upgrades) { if (!G.Visible(u.Id) || !G.CanBuy(u.Id)) continue; double p = G.Price(u.Id) * (u.Verb ? .7 : 1); if (saving && p > cost * .12) continue; if (p < low) { low = p; pick = u; } }
            if (pick == null || !G.Buy(pick.Id)) break; Bought++; if (FirstUp < 0) FirstUp = T; if (SecondDial < 0 && (pick.Section == Section.Hands || pick.Section == Section.Colour) && pick.Verb && pick.Id != "chair") SecondDial = T; if (FirstPerson < 0 && Data.PersonIds.Contains(pick.Id)) FirstPerson = T;
            string key = pick.Id + G.Level(pick.Id); if (!At.ContainsKey(key)) At[key] = T; if (At[key] == T) Tell(pick.Name + (pick.Max > 1 ? " " + (pick.Id == "gather" ? Data.Kinds[G.Level("gather")].Many : G.Level(pick.Id)) : "")); Note($"buy {pick.Name} {G.Level(pick.Id)}/{pick.Max}");
        }
    }
    double lastMeltTry = -99, nextTrail; readonly Queue<double> trail = new();
    public void Report(bool full)
    {
        if (full) foreach (var l in Log) Console.WriteLine(l);
        Console.WriteLine($"== {P.Name}: credits {(Ended < 0 ? "NEVER" : Clock(Ended))}  bought {Bought}  pieces {made} (perfect {100.0 * perfect / Math.Max(1, made):0}%, burst {100.0 * burst / Math.Max(1, made):0}%)  styles {G.StyleCount}/{G.Styles.Length}  hearts {G.HeartSum}  glints {Num.Short(G.TotalGlints)}");
        Console.WriteLine($"   first sale {FirstSale:0.0}s  upgrade {FirstUp:0}s  second dial {Clock(SecondDial)}  person {Clock(FirstPerson)}  square {Clock(SquareAt)}  first re-melt {Clock(FirstMelt)}  longest gap {LongestGap / 60:0.0} min at {Clock(GapAt)}, without trips {NewGap / 60:0.0} min at {Clock(NewGapAt)}");
        Console.WriteLine($"   open {string.Join(" ", PlaceAt.Select(Clock))}  lit {string.Join(" ", LitAt.Select(Clock))}");
        Console.WriteLine($"   melts {string.Join(" ", Melts.Select(Clock))}  back to peak after {string.Join(" ", Reruns.Select(Clock))}");
        Console.WriteLine($"   never bought: {string.Join(" ", G.Upgrades.Where(u => G.Level(u.Id) < u.Max && !(u.Rival != null && G.Level(u.Rival) > 0)).Select(u => u.Id + (u.Max > 1 ? G.Level(u.Id) + "/" + u.Max : "")))}");
    }
}

static class Program
{
    static int Main(string[] a)
    {
        Console.OutputEncoding = Encoding.UTF8; string m = a.Length > 0 ? a[0] : "all"; int bad = 0;
        if (m == "glass") { GlassView.Write(a.Length > 1 ? a[1] : "glass.html"); return 0; }
        if (m == "tune") { var tr = new Run(Player.Careful, 7); tr.Tune = new Tuner(a.Length > 2 ? double.Parse(a[2], System.Globalization.CultureInfo.InvariantCulture) : 1.33); tr.Play(); tr.Report(true); tr.Tune.Write(a[1]); return 0; }
        if (m == "retime") { Retimer.Go(a[1], a.Length > 2 ? int.Parse(a[2]) : 12); return 0; }
        if (m == "balance") return Balance.Write(a[1]);
        if (m == "dials") { Dials.Show(); return 0; }
        if (m is "careful" or "sloppy" or "idle") { var r = new Run(m == "careful" ? Player.Careful : m == "sloppy" ? Player.Sloppy : Player.Idle, a.Length > 1 ? uint.Parse(a[1]) : 7); r.Play(); r.Report(true); return 0; }
        if (m is "all" or "unit") bad += Unit.All();
        if (m == "all") foreach (uint seed in new uint[] { 7, 1234 })
        {
            var rs = new[] { new Run(Player.Careful, seed), new Run(Player.Sloppy, seed), new Run(Player.Idle, seed) }; System.Threading.Tasks.Parallel.ForEach(rs, r => r.Play());
            for (int i = 0; i < 3; i++) { rs[i].Report(false); bad += Judge(rs[i], i); }
        }
        Console.WriteLine(bad == 0 ? "BOT OK" : $"BOT FAILED: {bad}"); return bad == 0 ? 0 : 1;
    }
    internal static int Judge(Run r, int who)
    {
        int bad = 0; void Need(bool ok, string s) { if (!ok) { bad++; Console.WriteLine("   FAIL " + s); } } foreach (var f in r.Fail) Need(false, f); double H = 3600;
        Need(r.Ended > 0, "never reached the credits"); if (r.Ended < 0) return bad;
        Need(r.Ended < (who == 0 ? 4.05 : who == 1 ? 6 : 10) * H, "too long"); if (who == 0) Need(r.Ended > 3.1 * H, "too short");
        Need(r.LongestGap <= (who == 2 ? 480 : who == 1 ? 255 : 240), $"nothing to do for {r.LongestGap / 60:0.0} min"); if (r.NewGap > (who == 0 ? 360 : who == 1 ? 480 : 1200)) Console.WriteLine($"   WARN only trips to do for {r.NewGap / 60:0.0} min at {r.NewGapAt / 60:0} min");   // allowed, but worth knowing
        if (who < 2) { Need(r.FirstSale < 4.5, "first sale late"); Need(r.FirstUp <= 32, "first upgrade late"); }
        if (who == 0) { Need(r.SecondDial <= 130, "second dial late"); Need(r.FirstPerson <= 8 * 60, "first person late"); Need(r.SquareAt <= 15.5 * 60 && r.SquareAt >= 9 * 60, "Square not at 9 to 15 min"); Need(r.FirstMelt >= 33 * 60 && r.FirstMelt <= 51 * 60, "first re-melt not at 35 to 50 min"); Need(r.Melts.Count >= 4, "fewer than 4 re-melts"); }
        for (int i = 0; i < r.Reruns.Count && who < 2; i++) { double before = r.Melts[i] - (i > 0 ? r.Melts[i - 1] : 0); Need(r.Reruns[i] < before / 3, $"re-run {i + 1} took {r.Reruns[i] / before:P0} of the time"); }
        return bad;
    }
}
