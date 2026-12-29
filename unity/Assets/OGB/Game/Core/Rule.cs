using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using OGB.Rules;

namespace OGB
{
    /// <summary>The one place where the game's plumbing meets GameRules: clock, events, saves, time away, and the shortcuts the test scripts use.</summary>
    public static class Rule
    {
        static uint seed;
        public static GameRules New(uint s) { seed = s; return GameRules.New(s); }
        public static uint Seed(GameRules r) => seed;
        public static string Store(GameRules r) => r.Save();
        /// <summary>Null when the text is no save of ours. The rules mend what they can; what they could not read is only worth a line in the log.</summary>
        public static GameRules Read(string body) { if (body == null || !body.Contains("glints=")) return null; var r = GameRules.Load(body, out string why); if (!string.IsNullOrEmpty(why)) Debug.LogWarning("OGB save: " + why); Resume(r); return r; }
        /// <summary>Closed in the middle of the last breath: the ending is staged again from where it was. A breath that was already full keeps its last two seconds, or the moon would leave before anybody is back at the pipe.</summary>
        static void Resume(GameRules r)
        {
            var f = r.Finale; if (!f.On || f.LetGo || f.Done) return; float most = GameRules.FinaleSeconds - 2; if (f.Ready || f.Hold > most) { f.Ready = false; f.Hold = most; f.Progress = most / GameRules.FinaleSeconds; } r.Events.Enqueue(new Ev { Type = EvType.FinaleBegin });
        }
        public static Place Where(GameRules r) => r.Place; public static double Glints(GameRules r) => r.Glints;

        public static void Step(GameRules r, float dt, bool blow, float turn) => r.Step(dt, blow, turn);
        public static void Drain(GameRules r, List<Ev> into) { while (r.Events.Count > 0) into.Add(r.Events.Dequeue()); }
        /// <summary>A short absence: the shop simply carries on, without hands.</summary>
        public static void CatchUp(GameRules r, double seconds) { r.Step((float)seconds, false, 0); }
        public static AwayReport Away(GameRules r, double seconds) => r.Away(seconds);

        // ---------------------------------------------------------------- shortcuts for tests; nothing here is used by the game itself
        public static void Give(GameRules r, double v) { r.Glints += v; r.TotalGlints += v; r.RunGlints += v; }
        public static void Sand(GameRules r, double v) { for (int i = 1; i < 7; i++) r.Sand[i] += v; }
        /// <summary>Buys an upgrade up to a level with somebody else's money, opening what it needs. All places opened on the way are closed again afterwards.</summary>
        public static void Own(GameRules r, string id, int level)
        {
            var d = r.Def(id) ?? throw new Exception("no upgrade called " + id); if (r.Level(id) >= Math.Min(level, d.Max)) return; if (d.Needs != null) Own(r, d.Needs, 1); if (d.Rival != null) while (r.Level(d.Rival) > 0 && r.Refund(d.Rival)) { }
            double g = r.Glints; var open = (bool[])r.Opened.Clone(); double sand = d.Sand is { } c ? r.Sand[(int)c] : 0; try { if (id != "gather") for (int i = 0; i < 5; i++) r.Opened[i] = true; while (r.Level(id) < Math.Min(level, d.Max)) { r.Glints = 1e199; if (d.Sand is { } s) r.Sand[(int)s] += 1000; int was = r.Level(id); if (!r.Buy(id) || r.Level(id) == was) { if (id == "gather") break; throw new Exception(id + ": " + r.WhyNot(id)); } } }
            finally { r.Glints = g; if (d.Sand is { } s) r.Sand[(int)s] = sand; for (int i = 0; i < 5; i++) r.Opened[i] = open[i]; }
        }
        public static void All(GameRules r) { foreach (var u in r.Upgrades) if (u.Rival == null || r.Level(u.Rival) == 0) Own(r, u.Id, u.Max); }
        public static bool Buy(GameRules r, string id) => r.Buy(id);
        public static void Open(GameRules r, Place p) { for (int i = 0; i <= (int)p; i++) r.Opened[i] = true; r.GoTo(p); }
        public static void Visit(GameRules r, Place p) => r.GoTo(p);
        public static void Light(GameRules r, float v) => LightOf(r, r.Place, v);
        static readonly BindingFlags In = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        static void LightOf(GameRules r, Place p, float v) { var l = (double[])typeof(GameRules).GetField("light", In).GetValue(r); var pct = (int[])typeof(GameRules).GetField("lightPct", In).GetValue(r); l[(int)p] = Mathf.Clamp01(v) * Data.LightNeed[(int)p]; pct[(int)p] = Mathf.FloorToInt(Mathf.Clamp01(v) * 100); r.Events.Enqueue(new Ev { Type = EvType.Light, A = (int)p, N = Mathf.Clamp01(v) }); }
        public static void SetKind(GameRules r, Kind k) { var p = Data.Kinds[(int)k].Place; if (!r.Opened[(int)p] || r.Place != p) Open(r, p); int n = 0; while (!r.Has(k) && n++ < 12) Own(r, "gather", r.Level("gather") + 1); r.SetKind(k); }
        public static void SetShape(GameRules r, Shape s) { if (s != Shape.Free) Own(r, s.ToString().ToLowerInvariant(), 1); r.SetShape(s); }
        public static void SetSkin(GameRules r, Skin s) { if (s != Skin.Plain) Own(r, s.ToString().ToLowerInvariant(), 1); r.SetSkin(s); }
        public static void SetColour(GameRules r, Colour c) { if (c != Colour.Clear) Own(r, c.ToString().ToLowerInvariant(), 1); r.SetColour(c); }
        public static void People(GameRules r) { foreach (var id in Data.PersonIds) Own(r, id, 1); }
        /// <summary>Makes n good pieces at once, so shelves and hooks are not empty in a picture. Colours, shapes and skins are varied over what is owned.</summary>
        public static void Make(GameRules r, int n)
        {
            var c = r.Colour; var s = r.Shape; var k = r.Skin; int col = 0, sh = 0, sk = 0;
            for (int i = 0; i < n; i++)
            {
                do col = (col + 1) % 7; while (!r.Has((Colour)col)); do sh = (sh + 1) % 7; while (!r.Has((Shape)sh)); do sk = (sk + 1) % 6; while (!r.Has((Skin)sk)); r.SetColour((Colour)col); r.SetShape((Shape)sh); r.SetSkin((Skin)sk); int at = r.Pieces;
                for (float t = 0; t < 40 && r.Pieces == at; t += .02f) { var b = r.Blob; r.Step(.02f, b.Phase is Phase.Ready or Phase.Blowing && b.Sing < (b.SingLow + b.SingHigh) / 2, r.Shape == Shape.LongDrop ? 1 : 6); }
            }
            r.SetColour(c); r.SetShape(s); r.SetSkin(k);
        }
        public static void Remelt(GameRules r) { Open(r, r.Furthest < Place.Square ? Place.Square : r.Furthest); for (int i = 0; i <= (int)r.Furthest; i++) LightOf(r, (Place)i, 1); r.RunSeconds = Math.Max(r.RunSeconds, 61); if (r.BestToMelt().Count == 0) Make(r, 5); if (!r.Remelt(r.BestToMelt())) throw new Exception("no re-melt offered"); }
        public static void Finale(GameRules r) { Open(r, Place.Crater); for (int i = 0; i < 5; i++) LightOf(r, (Place)i, 1); SetKind(r, Kind.Moon); r.StartFinale(); if (!r.Finale.On) throw new Exception("the finale did not start"); }
        public static void LetGo(GameRules r) { if (r.Finale.On && !r.Finale.Done) for (int i = 0; i < 6000 && !r.Finale.Ready; i++) r.Step(.02f, true, 4); }

        public static string State(GameRules r)
        {
            int up = 0; foreach (var u in r.Upgrades) up += r.Level(u.Id); int hung = 0; for (int i = 0; i < 5; i++) hung += r.HungAt((Place)i).Count; int people = 0; foreach (var p in r.People) if (p.Hired) people++; int st = 0; foreach (bool b in r.StylesSeen) if (b) st++;
            return $"place={r.Place} light={r.LightOf(r.Place):0.00} glints={r.Glints:0} total={r.TotalGlints:0} kind={r.Kind} shape={r.Shape} skin={r.Skin} colour={r.Colour} phase={r.Blob.Phase} sing={r.Blob.Sing:0.00} chain={r.Chain} pieces={r.Pieces} hung={hung} upgrades={up} people={people} styles={st} remelts={r.Remelts} played={r.PlaySeconds:0} ended={r.Ended}";
        }
    }
}
