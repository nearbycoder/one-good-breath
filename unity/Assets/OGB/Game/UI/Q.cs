using System;
using System.Collections.Generic;
using UnityEngine;
using OGB.Rules;

namespace OGB
{
    /// <summary>Every question the UI asks the rules, and every order it gives them, in one place.</summary>
    static class Q
    {
        static GameRules R => G.R; public static bool Up => G.R != null && G.R.Blob != null;
        public static double Glints => R?.Glints ?? 0; public static int Chain => R?.Chain ?? 0; public static int ChainMax => R?.ChainMax ?? 8; public static Blob Blob => R?.Blob; public static Phase Phase => R?.Blob?.Phase ?? Phase.Gathering; public static int Made => R?.Pieces ?? 0;
        public static bool Earned => R != null && R.TotalGlints > 40; public static bool Ended => R?.Ended ?? false; public static bool Endless => R?.Endless ?? false; public static int Remelts => R?.Remelts ?? 0; public static AwayReport Away => R?.LastAway;

        // ------------------------------------------------------------------ the wall
        public static UpgradeDef Def(string id) => id == null ? null : Data.Def(id); public static int Level(string id) => R?.Level(id) ?? 0; public static double Price(string id) => R?.Price(id) ?? 0; public static bool Visible(string id) => R != null && R.Visible(id);
        public static bool CanBuy(string id) { if (R == null) return false; var d = Data.Def(id); return d != null && R.Level(id) < d.Max && R.Glints >= R.Price(id) && R.Visible(id) && R.CanBuy(id); }
        public static string WhyNot(string id) => R?.WhyNot(id) ?? ""; public static bool Buy(string id) => R != null && R.Buy(id); public static bool Refund(string id) => R != null && R.Refund(id); public static bool CanRefund(string id) => R != null && R.CanRefund(id); public static List<UpgradeDef> Soon(int n) => R?.Soon(n);
        public static bool Shut(UpgradeDef d) => d.Rival != null && Level(d.Rival) > 0; public static double SandCost(UpgradeDef d) => d.SandCost; public static double Sand(Colour c) => R == null ? 0 : R.Sand[(int)c];
        public static int Bought { get { int n = 0; if (R != null) foreach (var d in Data.Upgrades) if (R.Level(d.Id) > 0) n++; return n; } }
        public static bool AnyAffordable { get { foreach (var d in Data.Upgrades) if (CanBuy(d.Id)) return true; return false; } }

        // ------------------------------------------------------------------ the dials
        public static Shape Shape => R?.Shape ?? Shape.Free; public static Skin Skin => R?.Skin ?? Skin.Plain; public static Colour Colour => R?.Colour ?? Colour.Clear; public static Colour? Mix => R?.Mix; public static Kind Kind => R?.Kind ?? Kind.Marble; public static bool HasMix => R != null && R.Level("mix") > 0;
        public static bool Has(Shape s) => R == null ? s == Shape.Free : R.Has(s); public static bool Has(Skin s) => R == null ? s == Skin.Plain : R.Has(s); public static bool Has(Colour c) => R == null ? c == Colour.Clear : R.Has(c);
        public static int Owned(int dial) { int n = 0; for (int i = 0; i < 7; i++) if (dial == 0 ? Has((Shape)i) : dial == 1 ? i < 6 && Has((Skin)i) : Has((Colour)i)) n++; return n; }
        public static void Turn(int dial, int i) { if (R == null) return; switch (dial) { case 0: R.SetShape((Shape)i); break; case 1: R.SetSkin((Skin)i); break; case 2: R.SetColour((Colour)i); break; default: R.SetMix(i < 0 ? null : (Colour)i); break; } }
        public static string Does(int dial, int i) => i < 0 ? "" : dial == 0 ? Words.ShapeLines[i] : dial == 1 ? Words.SkinLines[i] : Words.ColourLines[i];
        static bool KindHere(int k) => k >= 0 && k < 12 && R != null && Data.Kinds[k].Place == R.Place && R.Has((Kind)k);
        public static int Kinds { get { int n = 0; for (int i = 0; i < 12; i++) if (KindHere(i)) n++; return n; } }
        public static bool CanStep(int d) => R != null && KindHere((int)R.Kind + d); public static bool StepKind(int d) { if (!CanStep(d)) return false; R.SetKind((Kind)((int)R.Kind + d)); return true; }

        // ------------------------------------------------------------------ places
        public static Place Place => R?.Place ?? Place.Bench; public static bool Opened(Place p) => R != null && R.Opened[(int)p]; public static bool Many => Opened(Place.Square); public static float LightOf(Place p) => R == null ? 0 : (float)R.LightOf(p); public static float LightShown => R == null ? 0 : Endless && Place == Place.Crater ? (float)R.EndlessProgress : LightOf(Place);
        public static bool CanOpenNext => R != null && !R.Finale.On && R.CanOpenNext(out _, out _); public static Place? Next { get { if (R == null || R.Furthest == Place.Crater) return null; return (Place)((int)R.Furthest + 1); } }
        public static double OpenPrice { get { if (R == null) return 0; R.CanOpenNext(out _, out double c); return c; } } public static bool OpenNext() => R != null && R.OpenNext(); public static bool GoTo(Place p) { if (R == null || !R.Opened[(int)p] || R.Place == p) return false; R.GoTo(p); return R.Place == p; }
        public static bool CanFinale => R != null && R.CanFinale; public static void StartFinale() => R?.StartFinale(); public static void StartEndless() => R?.StartEndless(); public static bool FinaleHeld => R != null && R.Finale.On && R.Blob.Blow > .3f;

        // ------------------------------------------------------------------ the door
        public static bool OrdersOn => R != null && R.Orders.Count > 0; public static List<Order> Orders => R?.Orders; public static bool Skip(int i) { if (R == null) return false; R.SkipOrder(i); return true; }
        /// <summary>The dials are right for this order; how it is blown is up to the hands.</summary>
        public static bool Matches(int i) { if (R == null || i < 0 || i >= R.Orders.Count) return false; var o = R.Orders[i]; return o != null && (o.Kind == null || o.Kind == R.Kind) && (o.Colour == null || o.Colour == R.Colour || o.Colour == R.Mix) && (o.Shape == null || o.Shape == R.Shape) && (o.Skin == null || o.Skin == R.Skin); }
        public static bool CanSet(Order o) => R != null && (o.Kind == null || KindHere((int)o.Kind.Value)) && (o.Colour == null || R.Has(o.Colour.Value)) && (o.Shape == null || R.Has(o.Shape.Value)) && (o.Skin == null || R.Has(o.Skin.Value)) && (o.Kind ?? (object)o.Colour ?? (object)o.Shape ?? o.Skin) != null;
        public static void SetFor(Order o) { if (R == null) return; if (o.Kind != null) R.SetKind(o.Kind.Value); if (o.Colour != null) R.SetColour(o.Colour.Value); if (o.Shape != null) R.SetShape(o.Shape.Value); if (o.Skin != null) R.SetSkin(o.Skin.Value); }
        public static double Mult(Order o) => o.Mult * (R != null && R.Hearts[0] > 0 ? 5.0 / 3 : 1);
        public const int PeopleCount = 6; public static Person Person(int i) => R?.People[i]; public static bool AnyPeople { get { if (R == null) return false; for (int i = 0; i < 6; i++) if (R.People[i].Hired || R.Visible(Data.PersonIds[i])) return true; return false; } }
        public static bool CanTeach => R != null && R.Level("copybook") > 0; public static List<Piece> Recent => R?.Recent; public static bool Record(int who, Piece p) { if (R == null || !CanTeach) return false; R.Record(who, p); return true; }
        public static bool TripsOn => Opened(Place.Square) && R.People[0].Hired; public static Trip Trip => R?.Trip; public static bool TripBack => R?.Trip != null && R.Trip.Back; public static int RouteCount => Data.Routes.Length; public static RouteDef Route(int i) => i >= 0 && i < Data.Routes.Length ? Data.Routes[i] : null; public static double RouteSeconds(int i) => R?.TripSeconds(i) ?? 0; public static double RouteSand(int i) => R?.TripSand(i) ?? 0;
        public static bool Send(int i) => R != null && R.Send(i); public static bool TakeFind(int i) { if (!TripBack) return false; R.TakeFind(i); return true; } public static void TakeAway(int i) => R?.TakeAway(i);
        public static (string icon, string text) Find(string s) { s ??= ""; int bar = s.IndexOf('|'); if (bar >= 0) s = s[(bar + 1)..]; bool H(string w) => s.IndexOf(w, StringComparison.OrdinalIgnoreCase) >= 0; return (H("sand") ? "sand" : H("warm") ? "coal" : H("letters") ? "letter" : H("fork") ? "overtone" : H("lamp") || H("light") ? "lantern" : "glint", s); }

        // ------------------------------------------------------------------ the pot
        public static bool CanRemelt => R != null && R.CanRemelt; public static int Heart(Colour c) => R == null ? 0 : R.Hearts[(int)c]; static readonly List<int> ids = new();
        public static List<Piece> Hung() { var l = new List<Piece>(); if (R == null) return l; for (int p = 0; p < 5; p++) { var h = R.HungAt((Place)p); for (int i = p == 0 ? 1 : 0; i < h.Count; i++) l.Add(h[i]); } var best = R.BestToMelt(); l.Sort((a, b) => { int x = best.IndexOf(a.Id), y = best.IndexOf(b.Id); if (x < 0) x = 99; if (y < 0) y = 99; return x != y ? x - y : b.Value.CompareTo(a.Value); }); return l; }
        static List<int> Ids(List<Piece> l) { ids.Clear(); foreach (var p in l) ids.Add(p.Id); return ids; }
        public static double Gain(List<Piece> l, out int[] hearts) { hearts = new int[7]; return R == null ? 1 : R.RemeltGain(Ids(l), out hearts); } public static bool Remelt(List<Piece> l) => R != null && R.Remelt(new List<int>(Ids(l)));

        // ------------------------------------------------------------------ the book
        public static StyleDef[] Styles => GameRules.StyleTable; public static StyleDef Style(int i) => i >= 0 && i < GameRules.StyleTable.Length ? GameRules.StyleTable[i] : null; public static bool Found(int i) => R != null && i >= 0 && i < R.StylesSeen.Length && R.StylesSeen[i]; public static int StylesFound => R?.StyleCount ?? 0;
        public static string Name(Piece p) => p == null ? "" : (Style(p.Style)?.Name ?? "piece"); static readonly Dictionary<int, Piece> kept = new(); static bool read; const string Key = "ogb.outlines";
        /// <summary>The outline of the first piece of each style is kept beside the settings, so the book can always draw it.</summary>
        public static void Keep(int i, Piece p) { if (p == null) return; Load(); kept[i] = p; var b = new System.Text.StringBuilder(); foreach (var k in kept) { var q = k.Value; b.Append(k.Key).Append(',').Append((int)q.Colour).Append(',').Append((int)q.Skin).Append(',').Append(q.Burst ? 1 : 0).Append(',').Append(Mathf.RoundToInt(q.Twist * 10)); for (int j = 0; j < Blob.N; j += 1) b.Append(',').Append(Mathf.RoundToInt(q.R[j] * 100)).Append(',').Append(Mathf.RoundToInt(q.Y[j] * 100)).Append(',').Append(Mathf.RoundToInt(q.SX[j] * 100)); b.Append(';'); } try { PlayerPrefs.SetString(Key, b.ToString()); } catch (Exception e) { Debug.LogWarning(e.Message); } }
        static void Load() { if (read) return; read = true; try { foreach (var s in PlayerPrefs.GetString(Key, "").Split(';')) { var f = s.Split(','); if (f.Length < 5 + Blob.N * 3) continue; var p = new Piece { Colour = (Colour)Mathf.Clamp(int.Parse(f[1]), 0, 6), Skin = (Skin)Mathf.Clamp(int.Parse(f[2]), 0, 5), Burst = f[3] == "1", Twist = int.Parse(f[4]) / 10f }; for (int j = 0; j < Blob.N; j++) { p.R[j] = int.Parse(f[5 + j * 3]) / 100f; p.Y[j] = int.Parse(f[6 + j * 3]) / 100f; p.SX[j] = int.Parse(f[7 + j * 3]) / 100f; } kept[int.Parse(f[0])] = p; } } catch (Exception e) { Debug.LogWarning("outlines unreadable: " + e.Message); } }
        public static Piece Sample(int i) { Load(); if (kept.TryGetValue(i, out var p)) return p; if (R == null) return null; foreach (var q in R.Recent) if (q.Style == i) return q; for (int k = 0; k < 5; k++) foreach (var q in R.HungAt((Place)k)) if (q.Style == i) return q; return null; }
        public static string StyleHint(int i) => Style(i)?.Line ?? "";
        public static List<string> LettersSeen { get { var l = new List<string>(); if (R != null) foreach (var s in R.LettersSeen) if (!s.StartsWith("finale.")) l.Add(s); return l; } }
        public static int HungCount { get { int n = 0; if (R != null) for (int i = 0; i < 5; i++) n += R.HungAt((Place)i).Count; return n; } }
        public static List<string> Tally() => R == null ? new() : Words.CreditTally(R.Pieces, 0, StylesFound, HungCount);
        public static IEnumerable<(string, string)> Stats()
        {
            if (R == null) yield break; yield return ("Breaths", R.Pieces.ToString("#,0")); yield return ("Glints, all told", Num.Short(R.TotalGlints)); yield return ("Best single piece", Num.Short(R.BestPiece)); yield return ("Coming in by itself", Num.Short(R.IncomePerSecond) + " a second"); yield return ("Things with names", StylesFound + " of " + Styles.Length); yield return ("Hanging up", HungCount.ToString()); yield return ("Hearts in your glass", R.HeartSum.ToString()); yield return ("Times the pot was used", R.Remelts.ToString()); yield return ("Time at the pipe", Num.Time(R.PlaySeconds)); if (R.Endless) yield return ("Moons since", R.EndlessMoon.ToString());
        }
    }

    /// <summary>Letters come as text with the name on the last line; this takes them apart. And the rule each first heart changes, in plain words.</summary>
    static class Words2
    {
        public static string Place(Place p) => Words.PlaceNames[(int)p]; public static bool Has(string key) => key != null && Words.Letters.ContainsKey(key);
        public static (string who, string text) Letter(string key) => Split(Words.Letter(key)); public static (string who, string text) Split(string s) { int i = s.LastIndexOf('\n'); return i < 0 ? ("", s) : (s[(i + 1)..], s[..i]); }
        public static readonly string[] HeartRule = { "Clear heart: orders pay five times instead of three.", "Amber heart: every gather starts already half blown.", "Sea heart: a proper slump also adds to your chain.", "Cobalt heart: a second pipe beside you repeats your last piece.", "Ruby heart: a burst keeps your chain.", "Vaseline heart: hung pieces pay ten times as much.", "Moon heart: Twin works with every shape." };
    }
}
