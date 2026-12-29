using System; using System.Collections.Generic; using System.Linq; using System.Text;
using OGB.Rules;

/// <summary>Small sharp tests: glass, saves, refunds, rivals, time that is too long, too short or backwards.</summary>
static class Unit
{
    static int bad; static void Is(bool ok, string what) { if (!ok) { bad++; Console.WriteLine("  FAIL " + what); } }
    static void Good(Blob b, string at)
    {
        for (int i = 0; i < Blob.N; i++) { if (!float.IsFinite(b.R[i] + b.Y[i] + b.W[i] + b.T[i] + b.SX[i] + b.SY[i]) || b.R[i] < .02f || b.W[i] <= 0) { Is(false, $"ring {i} broken at {at}: R{b.R[i]} Y{b.Y[i]} W{b.W[i]}"); return; } if (i > 0 && b.Y[i] < b.Y[i - 1]) { Is(false, $"rings out of order at {at}, {i}"); return; } }
    }
    /// <summary>A game with everything on the wall bought, for tests that need the lot.</summary>
    public static GameRules Rich(uint seed)
    {
        var g = GameRules.New(seed); var s = g.Save().Split('\n').Select(l => l.StartsWith("glints=") ? "glints=1E+30" : l.StartsWith("total=") ? "total=1E+30" : l.StartsWith("run=") ? "run=1E+30" : l.StartsWith("open=") ? "open=1,1,1,1,1" : l.StartsWith("sand=") ? "sand=99,99,99,99,99,99,99" : l); g = GameRules.Load(string.Join("\n", s), out _);
        for (int k = 0; k < 12; k++) foreach (var u in g.Upgrades) if (g.Visible(u.Id)) g.Buy(u.Id); g.Events.Clear(); return g;
    }
    public static int All()
    {
        bad = 0; Glass(); Values(); Saves(); Refunds(); Clock(); Styles(); Ending(); Numbers(); Console.WriteLine(bad == 0 ? "unit tests OK" : $"unit tests: {bad} failed"); return bad;
    }
    static Piece Blow(GameRules g, float aim, float turn, float h = 1 / 60f, Action<Blob> each = null, float second = 0) { var was = g.Last; int guard = 0; bool blow = false; while (g.Last == was && guard++ < 4000) { if (g.Blob.Phase == Phase.Ready) blow = true; if (g.Blob.Phase == Phase.Blowing && g.Blob.Sing >= (g.Blob.Breath == 2 && second > 0 ? second : aim)) blow = false; g.Step(h, blow, turn); each?.Invoke(g.Blob); } g.Step(h, false, turn); return g.Last; }
    static void Glass()
    {
        var top = new float[7]; var topAt = new string[7]; var g = Rich(3); foreach (Shape s in Enum.GetValues(typeof(Shape))) foreach (Colour c in Enum.GetValues(typeof(Colour))) foreach (float turn in new[] { 0f, 5f, -14f })
        {
            g.SetShape(s); g.SetColour(c); float worst = 0; string where = ""; var pr = new float[Blob.N]; var py = new float[Blob.N]; bool first = true; Phase was = Phase.Ready;
            foreach (float aim in new[] { .5f, 1f, 9f }) Blow(g, aim, turn, 1 / 60f, b => { Good(b, $"{s} {c} {turn} {aim}"); if (!first && b.Phase == was && b.Phase != Phase.LettingGo) for (int i = 0; i < Blob.N; i++) { float d = Math.Max(Math.Abs(b.R[i] - pr[i]), Math.Abs(b.Y[i] - py[i])); if (d > worst) { worst = d; where = $"{b.Phase} breath {b.Breath} ring {i} sing {b.Sing:0.00}"; } } first = false; was = b.Phase; Array.Copy(b.R, pr, Blob.N); Array.Copy(b.Y, py, Blob.N); });
            if (worst > top[(int)s]) { top[(int)s] = worst; topAt[(int)s] = where; } Is(worst < .2f, $"{s} {c} turn {turn}: a ring jumped {worst:0.000} in one frame ({where})");
        }
        if (Environment.GetEnvironmentVariable("OGB_VERBOSE") != null) for (int i = 0; i < 7; i++) Console.WriteLine($"  fastest ring, {(Shape)i}: {top[i]:0.000} per frame, {topAt[i]}");
        var e = GameRules.New(5); var spun = Blow(e, 1, 5); e = GameRules.New(5); var still = Blow(e, 1, 0); Is(spun.Even > still.Even + .1f, $"turning helps: {spun.Even:0.00} against {still.Even:0.00}"); Is(still.Even > .4f, "holding still is still nice");
        var rub = GameRules.New(5); float t = 0; int n = 0; bool bl = false; while (rub.Last == null && n++ < 999) { t += 1 / 60f; if (rub.Blob.Phase == Phase.Ready) bl = true; if (rub.Blob.Sing >= 1) bl = false; rub.Step(1 / 60f, bl, 7 * MathF.Sign(MathF.Sin(t * 9))); } Is(rub.Last.Even > still.Even + .08f, $"rubbing back and forth works: {rub.Last.Even:0.00}");
        foreach (float h in new[] { 1 / 24f, 1 / 144f, .25f }) { var q = Blow(GameRules.New(5), 1, 5, h); Is(q != null && (h > .1f || Math.Abs(q.Size - spun.Size) < .06f), $"same glass at {1 / h:0} fps: {q?.Size:0.00} {spun.Size:0.00}"); }
        {   // the helpers' copies are a little drunk, never needles
            var team = Rich(3); var first = Blow(team, 1, 5); foreach (var id in Data.PersonIds) team.Buy(id); for (int i = 0; i < 6; i++) team.Record(i, first); float far = 0; int helped = 0; team.Events.Clear();
            for (int i = 0; i < 60 * 120; i++) { team.Step(1 / 60f, i % 400 < 200, 5); foreach (var ev in team.Events) if (ev.Type == EvType.PersonMade && ev.P != null) { helped++; for (int k = 0; k < Blob.N; k++) far = Math.Max(far, Math.Max(Math.Abs(ev.P.SX[k]) + Math.Abs(ev.P.SY[k]), ev.P.Y[k] / 2)); } team.Events.Clear(); }
            Is(helped > 5 && far < 4, $"helpers make glass, not needles: {helped} pieces by {team.People.Count(x => x.Hired)} people, reach {far:0.0}"); }
        g = GameRules.New(9); for (int i = 0; i < 60 * 60; i++) g.Step(1 / 60f, true, 0); Is(g.Pieces >= 10 && g.Glints > 0, "holding for ever pays: " + g.Pieces);
        g = GameRules.New(9); g.AutoLetGo = true; for (int i = 0; i < 60 * 60; i++) g.Step(1 / 60f, true, 0); Is(g.Chain >= 8, "let go for me makes Good Breaths: " + g.Chain);
        g = GameRules.New(9); double tap = 0; for (int i = 0; i < 60 * 120; i++) g.Step(1 / 60f, i % 8 < 4, 0); tap = g.TotalGlints; g = GameRules.New(9); bl = false; for (int i = 0; i < 60 * 120; i++) { if (g.Blob.Phase == Phase.Ready) bl = true; if (g.Blob.Sing >= 1) bl = false; g.Step(1 / 60f, bl, 2); } Is(tap < g.TotalGlints * .25, $"tapping fast is worse: {tap:0} against {g.TotalGlints:0}");
    }
    static void Values()
    {
        var a = GameRules.New(1); double early = Blow(a, .5f, 4).Value; a = GameRules.New(1); double good = Blow(a, 1f, 4).Value; a = GameRules.New(1); double late = Blow(a, 1.3f, 4).Value; a = GameRules.New(1); double pop = Blow(a, 9, 4).Value;
        Is(good > early * 2, $"a Good Breath beats an early one: {good:0.00} {early:0.00}"); Is(late > good, $"daring pays: {late:0.00} {good:0.00}"); Is(pop > good * .4 && pop < good * .85, $"a burst is worth about 60%: {pop / good:P0}");
    }
    static void Saves()
    {
        var g = Rich(11); foreach (Shape s in Enum.GetValues(typeof(Shape))) { g.SetShape(s); Blow(g, 1, 3); } g.Record(0, g.Recent[0]); g.Send(1); for (int i = 0; i < 4000; i++) g.Step(1 / 20f, i % 90 < 70, 3);
        string a = g.Save(); var h = GameRules.Load(a, out var p); Is(p == null, "clean save loads clean: " + p); Is(h.Save() == a, "save round trip is exact"); if (h.Save() != a) { var x = a.Split('\n'); var y = h.Save().Split('\n'); for (int i = 0; i < Math.Min(x.Length, y.Length); i++) if (x[i] != y[i]) { Console.WriteLine($"    {x[i].Substring(0, Math.Min(160, x[i].Length))}\n    {y[i].Substring(0, Math.Min(160, y[i].Length))}"); break; } }
        Is(h.Glints == g.Glints && h.Pieces == g.Pieces && h.HungAt(Place.Crater).Count == g.HungAt(Place.Crater).Count, "values survive");
        var r = new Random(4); int told = 0; for (int k = 0; k < 400; k++)
        {
            var c = new StringBuilder(a); int hits = 1 + r.Next(30); for (int i = 0; i < hits; i++) { int at = r.Next(c.Length); switch (r.Next(4)) { case 0: c[at] = (char)r.Next(32, 126); break; case 1: c.Remove(at, Math.Min(c.Length - at, r.Next(200))); break; case 2: c.Insert(at, "\n-9e999,NaN=="); break; default: c[at] = (char)r.Next(1, 60000); break; } if (c.Length < 5) break; }
            GameRules q; try { q = GameRules.Load(c.ToString(), out var pr); if (pr != null) told++; } catch (Exception e) { Is(false, "corrupt save threw " + e.GetType().Name + " " + e.StackTrace.Split('\n')[0]); break; }
            for (int i = 0; i < 60; i++) q.Step(.05f, i % 50 < 40, 2); Good(q.Blob, "corrupt save"); if (!double.IsFinite(q.Glints) || q.Glints < 0) { Is(false, "corrupt save gave bad glints"); break; } q.Save(); q.Soon(3);
        }
        Is(told > 390, "damage is noticed: " + told); foreach (var s in new[] { null, "", "   ", "{}", "OGB1", "OGB1\nglints=-5", new string('x', 100000), a.Substring(0, a.Length / 2), a.Substring(0, a.Length / 3) }) { var q = GameRules.Load(s, out var pr); Is(pr != null, "bad save explained"); q.Step(.02f, true, 0); Is(q.Glints >= 0, "bad save plays"); }
        var half = GameRules.Load(a.Substring(0, a.Length * 2 / 3), out _); Is(half.Glints == g.Glints && half.Level("furnace") == g.Level("furnace"), "a cut save keeps what matters");
        Console.WriteLine($"  save size {a.Length / 1024} KB");
    }
    static void Refunds()
    {
        var g = Rich(21); foreach (var u in g.Upgrades) { while (g.Level(u.Id) > 0 && g.Refund(u.Id)) { } } g = Rich(22);
        var s = g.Save().Split('\n').Select(l => l.StartsWith("glints=") ? "glints=0" : l); g = GameRules.Load(string.Join("\n", s), out _); double back = 0; g = GameRules.New(2); var t = g.Save().Split('\n').Select(l => l.StartsWith("glints=") ? "glints=123456" : l.StartsWith("total=") ? "total=123456" : l.StartsWith("run=") ? "run=123456" : l); g = GameRules.Load(string.Join("\n", t), out _);
        foreach (var u in g.Upgrades) if (Array.IndexOf(Data.PersonIds, u.Id) < 0 && g.Visible(u.Id)) for (int k = 0; k < 3; k++) { double had = g.Glints; double price = g.Price(u.Id); if (!g.Buy(u.Id)) break; Is(Math.Abs(g.Glints - (had - price)) < 1e-6, u.Id + " costs its price"); int lv = g.Level(u.Id); Is(g.Refund(u.Id) && g.Glints == had, $"{u.Id} refund is exact: {had} {g.Glints}"); Is(g.Level(u.Id) == lv - 1, u.Id + " level back"); Is(g.Price(u.Id) == price, $"{u.Id} costs the same after a refund: {price} {g.Price(u.Id)}"); g.Buy(u.Id); back++; } Is(back > 8, "refund test bought things: " + back);
        { var m = Rich(24); for (int i = 0; i < 3000; i++) m.Step(1 / 20f, i % 90 < 70, 3); var ms = m.Save().Split('\n').Select(l => l.StartsWith("light=") ? "light=1E9,1E9,1E9,1E9,1E9" : l.StartsWith("runs=") ? "runs=999" : l); m = GameRules.Load(string.Join("\n", ms), out _); double full = m.PriceAt("furnace", 0); int lungs = m.Level("lungs"), gather = m.Level("gather"); Is(m.Remelt(m.BestToMelt()), "re-melt works"); Is(m.Level("lungs") == 0 && m.Price("furnace") < full * .2, "tools come back cheap"); Is(m.Level("sea") == 1 && m.People[0].Hired && m.Opened[4], "colours, people and places stay"); double zero = m.Sand[2]; m.Refund("sea"); Is(m.Sand[2] == zero, "a kept colour gives no sand back"); var again = m.Save(); Is(GameRules.Load(again, out _).Save() == again, "save after a re-melt");
          ms = again.Split('\n').Select(l => l.StartsWith("glints=") ? "glints=1E+40" : l); m = GameRules.Load(string.Join("\n", ms), out _); Is(m.Waiting > 60, "things wait on the wall: " + m.Waiting); int n = m.BuyBack(); Is(n > 60 && m.Waiting == 0 && m.Level("lungs") == lungs && m.Level("gather") == gather, $"take it all back down: {n}, {m.Waiting} left"); }
        g = Rich(23); foreach (var (x, y) in new[] { ("tweezers", "mallet"), ("skylight", "hood") }) { string own = g.Level(x) > 0 ? x : y, other = own == x ? y : x; Is(g.Level(own) == 1 && g.Level(other) == 0, "one rival only"); Is(!g.CanBuy(other) && g.WhyNot(other).Contains("back"), "rival is closed and says why"); Is(g.Refund(own) && g.Buy(other) && !g.CanBuy(own), "swap rivals for free"); }
        foreach (var u in Data.Upgrades) { if (u.Rival != null) Is(Data.Def(u.Rival)?.Rival == u.Id, "rival pair " + u.Id); if (u.Needs != null) Is(Data.Def(u.Needs) != null, "needs " + u.Id); Is(!string.IsNullOrEmpty(u.Line) && !string.IsNullOrEmpty(u.Does), "words " + u.Id); }
        Is(Data.Upgrades.Select(u => u.Id).Distinct().Count() == Data.Upgrades.Length && Data.Upgrades.Count(u => u.Verb) >= 12, "ids unique, plenty of verbs");
    }
    static void Clock()
    {
        var g = Rich(31); Blow(g, 1, 3); double was = g.TotalGlints; foreach (float d in new[] { -5f, float.NaN, float.PositiveInfinity, float.NegativeInfinity, 0f }) g.Step(d, true, float.NaN); Is(g.TotalGlints == was, "bad dt does nothing");
        g.Step(1e7f, true, float.PositiveInfinity); Is(double.IsFinite(g.Glints), "huge dt"); Good(g.Blob, "huge dt"); foreach (double s in new[] { -100, double.NaN, double.PositiveInfinity, 0 }) { var r = g.Away(s); Is(r != null && r.Glints == 0, "away " + s); }
        double one = g.Away(3600).Glints, cap = g.Away(12 * 3600).Glints, more = g.Away(1e9).Glints; Is(one > 0 && Math.Abs(cap / one - 12) < 1.5, $"away is fair: {cap / one:0.0}"); Is(Math.Abs(more / cap - 1) < .2, "away is capped at 12 h"); g.TakeAway(0); g.TakeAway(1); g.TakeAway(5);
        var a = GameRules.New(4); a.Away(5000); Is(a.Glints == 0, "nobody to work, nothing made"); g.GoTo((Place)0); g.SetKind((Kind)11); g.SkipOrder(-1); g.SkipOrder(99); g.TakeFind(9); g.Record(77, null); Is(g.Kind <= Kind.Bottle, "kinds stay in their place");
        Is(!GameRules.New(1).Remelt(new[] { 1, 2, 3 }), "no re-melt before its time");
    }
    static void Styles()
    {
        var seen = new bool[GameRules.StyleTable.Length]; var r = new Random(5); var g = Rich(41);
        for (int n = 0; n < 9000; n++) { if (n == 6000) { g.Refund("chair"); g.Refund("chair"); g.Refund("chair"); } g.SetShape((Shape)r.Next(7)); g.SetSkin(r.Next(2) == 0 ? Skin.Plain : (Skin)r.Next(6)); g.SetColour((Colour)r.Next(7)); g.SetMix(r.Next(3) == 0 ? (Colour)r.Next(7) : null); g.SetKind((Kind)r.Next(12)); if (n % 400 == 0) { if (g.Level("bellows") > 0) g.Refund("bellows"); else g.Buy("bellows"); } float turn = r.Next(3) == 0 ? 0 : r.Next(15), aim = r.Next(4) == 0 ? 9 : .3f + (float)r.NextDouble() * 1.2f; var p = Blow(g, aim, turn, 1 / 30f, null, r.Next(3) == 0 ? 9 : .5f + (float)r.NextDouble() * .7f); if (p != null) seen[p.Style] = true; g.Events.Clear(); }
        for (int i = 0; i < seen.Length; i++) Is(seen[i], $"style {i} '{GameRules.StyleTable[i].Name}' is reachable");
        Is(GameRules.StyleTable.Select(s => s.Name).Distinct().Count() == GameRules.StyleTable.Length, "style names are unique");
    }
    static void Ending()
    {
        var g = Rich(51); var s = g.Save().Split('\n').Select(l => l.StartsWith("light=") ? "light=1E9,1E9,1E9,1E9,1E9" : l); g = GameRules.Load(string.Join("\n", s), out _); Is(g.CanFinale, "finale opens"); g.StartFinale(); int beats = 0; double t = 0; bool ready = false, credits = false; float prev = 0;
        for (int i = 0; i < 60 * 200 && !credits; i++) { bool blow = !ready && (i / 60) % 10 != 9; g.Step(1 / 60f, blow, 3); t += 1 / 60.0; Good(g.Blob, "finale"); if (g.Finale.On) { Is(g.Finale.Progress >= prev - 1e-6, "finale never goes back"); prev = g.Finale.Progress; } while (g.Events.Count > 0) { var e = g.Events.Dequeue(); if (e.Type == EvType.FinaleBeat) beats++; if (e.Type == EvType.FinaleReady) ready = true; if (e.Type == EvType.Credits) credits = true; if (e.Type == EvType.Burst) Is(false, "the last breath burst"); } if (i == 1200) { var q = GameRules.Load(g.Save(), out _); Is(q.Finale.On && Math.Abs(q.Finale.Progress - g.Finale.Progress) < .01, "finale survives a save"); } }
        Is(credits && g.Ended && beats == 8, $"credits after {t:0} s, {beats} beats"); g.StartEndless(); Is(g.Endless, "endless"); for (int i = 0; i < 6000; i++) g.Step(1 / 20f, i % 100 < 80, 3); Is(GameRules.Load(g.Save(), out _).Endless, "endless survives a save"); Good(g.Blob, "endless");
    }
    static void Numbers()
    {
        foreach (var (v, s) in new[] { (0, "0"), (3.27, "3.2"), (999, "999"), (1234, "1,234"), (9999, "9,999"), (12345, "12.3k"), (999600, "1.00M"), (4.56e6, "4.56M"), (2e9, "2.00B"), (7.7e12, "7.70T"), (1e15, "1.00aa"), (1e18, "1.00ab"), (-12345, "-12.3k") }) Is(Num.Short(v) == s, $"Short({v}) = {Num.Short(v)} not {s}"); Is(Num.Short(double.NaN) == "0" && Num.Short(1e300) != "", "strange numbers");
    }
}
