using System;
using UnityEngine;
using OGB.Rules;

namespace OGB
{
    /// <summary>
    /// A careful sort of robot that plays the real game from the first marble to the credits: blows, turns, lets go on the note (and now and then too early or too late),
    /// buys, records, sends the cart, fills orders, re-melts, opens places, and holds the last long breath. Started with "autopilot speed seconds" (Script).
    /// Logs AUTOPILOT lines and ends with AUTOPILOT DONE credits=1 errors=0.
    /// </summary>
    public static class Autopilot
    {
        static System.Random rnd; static float speedWas, limit, aim, think, look, lineAt, dials, pause, finaleRest, afterEnd; static double t0, played0; static int bought, perfects, bursts, pieces, orders, trips, styles, seen; static bool rested, credits;
        static readonly double[] shapeV = new double[7], skinV = new double[6], colV = new double[7]; static readonly int[] shapeN = new int[7], skinN = new int[6], colN = new int[7]; static readonly int[] person = new int[6];
        static readonly View[] tour = { View.Wall, View.Shelf, View.Door, View.Window, View.Pot };

        public static void Begin(float speed, float realSeconds)
        {
            rnd = new System.Random(7); speedWas = G.Speed; G.Speed = Mathf.Clamp(speed, .1f, 400); limit = realSeconds; t0 = Time.realtimeSinceStartupAsDouble; played0 = G.R.PlaySeconds; aim = -1; think = look = dials = pause = finaleRest = afterEnd = 0; lineAt = 0; bought = perfects = bursts = pieces = orders = trips = styles = seen = 0; rested = credits = false;
            Array.Clear(shapeV, 0, 7); Array.Clear(skinV, 0, 6); Array.Clear(colV, 0, 7); Array.Clear(shapeN, 0, 7); Array.Clear(skinN, 0, 6); Array.Clear(colN, 0, 7); G.In.FakeOnly = true; G.Autopilot = true; Say("starts at speed " + G.Speed);
        }
        public static void End() { if (!G.Autopilot) return; G.Autopilot = false; G.In.FakeOnly = false; G.In.FakeBlow = false; G.In.FakeTurn = 0; G.Speed = speedWas; }
        static void Say(string s) { var R = G.R; Debug.Log($"AUTOPILOT {(Time.realtimeSinceStartupAsDouble - t0):0}s game {(R.PlaySeconds - played0) / 60:0.0} min: {s}"); }
        static float Rnd(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

        /// <summary>Called for every small step of the rules.</summary>
        public static void Tick(float h)
        {
            var R = G.R; var I = G.In; var b = R.Blob; double real = Time.realtimeSinceStartupAsDouble - t0; if (real > limit) { Finish("out of time"); return; }
            if (real > lineAt) { lineAt = (float)real + 20; Line(); }
            if (credits) { afterEnd += h; if (afterEnd > 6 && !R.Endless) { R.StartEndless(); Say("carries on: other villages have written in"); } if (afterEnd > 90) { Finish("to the end and a bit further"); return; } }

            // the last breath: hold, rest once in the middle to see that it waits, let go when it is ready
            if (R.Finale.On && !R.Finale.Done)
            {
                bool hold = !R.Finale.Ready; if (hold && !rested && R.Finale.Progress > .5f) { finaleRest += h; hold = false; if (finaleRest > 3) rested = true; } if (R.Finale.Ready) { finaleRest += h; hold = finaleRest < 5; } I.FakeBlow = hold; I.FakeTurn = 4; return;
            }

            switch (b.Phase)
            {
                case Phase.Gathering: case Phase.LettingGo: I.FakeBlow = false; aim = -1; pause = Rnd(.05f, .3f); break;
                case Phase.Ready: aim = -1; pause -= h; I.FakeBlow = pause <= 0; break;
                case Phase.Blowing:
                    if (aim < 0) { float r = Rnd(0, 1); aim = r < .82f ? Mathf.Lerp(b.SingLow, b.SingHigh, Rnd(.25f, .8f)) : r < .9f ? Mathf.Lerp(b.SingHigh, b.SingBurst, Rnd(.1f, .8f)) : r < .95f ? Rnd(.4f, .8f) : 9; }
                    I.FakeBlow = b.Sing < aim; break;
                default: I.FakeBlow = true; break;
            }
            I.FakeTurn = b.Shape == Shape.LongDrop ? 0 : 6 + Mathf.Sin(b.Life * 1.7f) * 2;
            think -= h; if (think <= 0) { think = 1; Think(R); }
            look -= h; if (look <= 0 && G.Stage != null) { bool work = G.Stage.View == View.Work; look = work ? 12 : 60; Main.Try("Stage.Look", () => G.Stage.Look(work ? tour[seen++ % tour.Length] : View.Work, seen % 5)); }
        }

        static void Think(GameRules R)
        {
            if (R.Trip is { Back: true }) R.TakeFind(rnd.Next(2)); if (R.LastAway != null) R.TakeAway(rnd.Next(2));
            if (R.CanFinale) { Say("one breath for the moon"); finaleRest = 0; R.StartFinale(); return; }
            if (R.CanOpenNext(out _, out _)) { R.OpenNext(); return; }
            if (R.CanRemelt && R.Remelts < 5) { var ids = R.BestToMelt(); double g = R.RemeltGain(ids, out _); if (ids.Count > 0 && R.Remelt(ids)) { Say($"re-melted {ids.Count}, worth x{g:0.00}"); return; } }
            if (R.CanSend) { int best = -1; for (int r = 0; r < R.Routes.Length; r++) if (R.RouteOpen(r) && (best < 0 || R.Sand[(int)R.Routes[r].Sand] <= R.Sand[(int)R.Routes[best].Sand])) best = r; if (best >= 0) R.Send(best); }

            // saves up for the next place once it is bright enough, but never stops buying the small things
            bool saving = R.NextReady(out _, out double cost); double purse = saving && cost > R.Glints ? R.Glints * .12 : R.Glints;
            for (int k = 0; k < 6; k++) { string pick = null; double low = double.MaxValue; foreach (var u in R.Upgrades) { if (!R.Visible(u.Id) || !R.CanBuy(u.Id)) continue; double p = R.Price(u.Id) * (u.Verb ? .6 : 1) * (u.Id is "gather" or "furnace" ? .5 : 1); if (R.Price(u.Id) <= purse && p < low) { low = p; pick = u.Id; } } if (pick == null || !R.Buy(pick)) break; bought++; }

            // the best of the recent pieces goes into the copybook
            Piece top = null; foreach (var p in R.Recent) if (!p.Burst && (top == null || p.Value > top.Value)) top = p; if (top != null) for (int i = 0; i < 6; i++) if (R.People[i].Hired && person[i] != top.Id && (R.People[i].Copy == null || top.Value > R.People[i].Copy.Value * 1.05)) { R.Record(i, top); person[i] = top.Id; }

            dials -= 1; if (dials > 0) return; dials = 14; foreach (var o in R.Orders) if (Fits(R, o)) return; if (R.Orders.Count > 0 && rnd.NextDouble() < .3) R.SkipOrder(rnd.Next(R.Orders.Count));
            R.SetKind(R.BestKind(R.Place)); R.SetShape((Shape)Choose(shapeV, shapeN, i => R.Has((Shape)i))); R.SetSkin((Skin)Choose(skinV, skinN, i => R.Has((Skin)i))); R.SetColour((Colour)Choose(colV, colN, i => R.Has((Colour)i))); if (rnd.NextDouble() < .3) R.SetMix((Colour)(1 + rnd.Next(6)));
        }
        /// <summary>Sets the dials to what somebody at the door asked for, when everything it takes is owned.</summary>
        static bool Fits(GameRules R, Order o)
        {
            if (o.Colour is { } c && !R.Has(c) || o.Shape is { } s && !R.Has(s) || o.Skin is { } k && !R.Has(k) || o.Slumped || o.Burst || rnd.NextDouble() < .35) return false;
            if (o.Kind is { } kind) R.SetKind(kind); if (o.Colour is { } c2) R.SetColour(c2); if (o.Tall && R.Has(Shape.LongDrop)) R.SetShape(Shape.LongDrop); else if (o.Shape is { } s2) R.SetShape(s2); if (o.Skin is { } k2) R.SetSkin(k2); return true;
        }
        static int Choose(double[] v, int[] n, Func<int, bool> has)
        {
            int best = 0; double top = -1; for (int i = 0; i < v.Length; i++) { if (!has(i)) continue; double w = n[i] < 4 ? 1e9 - n[i] : v[i] / n[i]; if (rnd.NextDouble() < .12) w *= 3; if (w > top) { top = w; best = i; } } return best;
        }

        /// <summary>Every event of the game comes by here while it plays.</summary>
        public static void On(in Ev e)
        {
            switch (e.Type)
            {
                case EvType.LetGo: case EvType.Burst:
                    if (e.P == null || e.P.By != 0) break; pieces++; if (e.P.Perfect) perfects++; if (e.Type == EvType.Burst) bursts++; if (double.IsNaN(e.N) || double.IsInfinity(e.N) || e.N < 0) Debug.LogError("AUTOPILOT a piece is worth " + e.N);
                    { double v = Math.Log10(1 + e.P.Value / Math.Max(1, G.R.BestPiece) * 1000); int a = (int)e.P.Shape, b = (int)e.P.Skin, c = (int)e.P.Colour; Learn(shapeV, shapeN, a, v); Learn(skinV, skinN, b, v); Learn(colV, colN, c, v); } break;
                case EvType.OrderFilled: orders++; break; case EvType.NewStyle: styles++; break; case EvType.TripBack: trips++; break;
                case EvType.PlaceOpened: Say("opened " + (Place)e.A); Line(); break; case EvType.FinaleBeat: Say("beat " + e.A); break; case EvType.FinaleReady: Say("let go"); break; case EvType.FinaleLetGo: Say("up it goes"); break;
                case EvType.Credits: if (!credits) { credits = true; afterEnd = 0; Say("credits"); } break;
            }
        }
        static void Learn(double[] v, int[] n, int i, double x) { if (n[i] > 60) { v[i] *= .5; n[i] /= 2; } v[i] += x; n[i]++; }
        static void Line()
        {
            var R = G.R; Say($"{R.Place} light {R.LightOf(R.Furthest) * 100:0}% glints {Num.Short(R.Glints)} ({Num.Short(R.IncomePerSecond)}/s) pieces {pieces} good {perfects} burst {bursts} bought {bought} orders {orders} trips {trips} styles {styles} remelts {R.Remelts} fps {Perf.Fps:0} mono {GC.GetTotalMemory(false) / 1048576} MB errors {Main.Errors}");
            if (double.IsNaN(R.Glints) || double.IsInfinity(R.Glints)) Debug.LogError("AUTOPILOT glints are " + R.Glints);
        }
        static void Finish(string why) { Line(); Say(why); Debug.Log($"AUTOPILOT DONE credits={(credits ? 1 : 0)} errors={Main.Errors} minutes={(G.R.PlaySeconds - played0) / 60:0} real={(Time.realtimeSinceStartupAsDouble - t0):0}s first={Main.FirstError}"); End(); if (!credits) throw new Exception("autopilot did not reach the credits: " + why); }
    }
}
