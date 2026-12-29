using System; using System.Collections.Generic; using System.Globalization; using System.Text;
namespace OGB.Rules
{
    /// <summary>One line per fact, a version on top and a sum at the bottom. A damaged line costs only itself; everything read is checked and put back in range.</summary>
    public sealed partial class GameRules
    {
        const string Head = "OGB1"; const float Q = 2048;
        static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        static float Q1(float v) => float.IsNaN(v) ? 0 : MathF.Round(Num.Clamp(v, -15.9f, 15.9f) * Q) / Q;
        static void Quant(Piece p) { for (int i = 0; i < N; i++) { p.R[i] = Math.Max(.02f, Q1(p.R[i])); p.Y[i] = Q1(p.Y[i]); p.W[i] = Q1(p.W[i]); p.SX[i] = Q1(p.SX[i]); p.SY[i] = Q1(p.SY[i]); } }

        static string D(double v) => (Num.Fine(v) ? v : 0).ToString("R", Inv);
        static string Pack(Piece p)
        {
            var buf = new byte[N * 10]; int k = 0; void Put(float[] a) { for (int i = 0; i < N; i++) { short s = (short)MathF.Round(Num.Clamp(a[i], -15.9f, 15.9f) * Q); buf[k++] = (byte)s; buf[k++] = (byte)(s >> 8); } }
            Put(p.R); Put(p.Y); Put(p.W); Put(p.SX); Put(p.SY); int flags = (p.Burst ? 1 : 0) | (p.Perfect ? 2 : 0) | (p.Twin ? 4 : 0);
            return string.Join(",", p.Id, (int)p.Kind, (int)p.Shape, (int)p.Skin, (int)p.Colour, p.Mix == null ? -1 : (int)p.Mix, (int)p.Place, p.Seed, D(p.Size), D(p.Even), D(p.Thin), D(p.Daring), D(p.Twist), D(p.Tall), D(p.Slump), D(p.Hot), flags, p.Chain, p.Style, D(p.Value), p.By) + "," + Convert.ToBase64String(buf);
        }
        static int I(string s) => int.Parse(s, NumberStyles.Integer, Inv);
        static double Dbl(string s) { double v = double.Parse(s, NumberStyles.Float, Inv); if (!Num.Fine(v)) throw new FormatException(); return v; }
        static T En<T>(string s, int count) where T : struct { int v = I(s); if (v < 0 || v >= count) throw new FormatException(); return (T)Enum.ToObject(typeof(T), v); }
        static Piece Unpack(string s)
        {
            var f = s.Split(','); if (f.Length != 22) throw new FormatException(); var buf = Convert.FromBase64String(f[21]); if (buf.Length != N * 10) throw new FormatException();
            float F(int i, float lo, float hi) => Num.Clamp((float)Dbl(f[i]), lo, hi); int fl = I(f[16]), mix = I(f[5]);
            var p = new Piece { Id = Math.Max(0, I(f[0])), Kind = En<Kind>(f[1], 12), Shape = En<Shape>(f[2], 7), Skin = En<Skin>(f[3], 6), Colour = En<Colour>(f[4], 7), Mix = mix < 0 || mix > 6 ? null : (Colour)mix, Place = En<Place>(f[6], 5), Seed = uint.Parse(f[7], Inv), Size = F(8, 0, 20), Even = F(9, 0, 1), Thin = F(10, 0, 1), Daring = F(11, 0, 1), Twist = F(12, 0, 1000), Tall = F(13, 0, 10), Slump = F(14, 0, 1), Hot = F(15, 0, 1), Burst = (fl & 1) != 0, Perfect = (fl & 2) != 0, Twin = (fl & 4) != 0, Chain = Math.Clamp(I(f[17]), 0, 12), Style = Math.Clamp(I(f[18]), 0, StyleTable.Length - 1), Value = Math.Clamp(Dbl(f[19]), 0, 1e200), By = Math.Clamp(I(f[20]), 0, 6) };
            int k = 0; void Get(float[] a) { for (int i = 0; i < N; i++) { a[i] = (short)(buf[k] | buf[k + 1] << 8) / Q; k += 2; } } Get(p.R); Get(p.Y); Get(p.W); Get(p.SX); Get(p.SY);
            float prev = -1; for (int i = 0; i < N; i++) { if (p.R[i] < .02f) p.R[i] = .02f; if (p.Y[i] < prev) p.Y[i] = prev; prev = p.Y[i]; if (p.W[i] < .0005f) p.W[i] = .001f; } return p;
        }
        static uint Sum(string s) { uint h = 2166136261; foreach (char c in s) h = (h ^ c) * 16777619; return h; }

        public string Save()
        {
            var b = new StringBuilder(16384); b.Append(Head).Append('\n'); void L(string k, string v) => b.Append(k).Append('=').Append(v).Append('\n');
            L("glints", D(Glints)); L("total", D(TotalGlints)); L("run", D(RunGlints)); L("runs", D(RunSeconds)); L("best", D(BestPiece)); L("play", D(PlaySeconds)); L("warm", D(Warm)); L("lett", D(Letters)); L("income", D(income));
            L("n", string.Join(",", rng, nextId, Chain, Pieces, Remelts, EndlessMoon, Ended ? 1 : 0, Endless ? 1 : 0, AutoLetGo ? 1 : 0, (int)Shape, (int)Skin, (int)Colour, Mix == null ? -1 : (int)Mix, (int)Kind, (int)Place, D(endlessLight)));
            L("sand", string.Join(",", Array.ConvertAll(Sand, D))); L("hearts", string.Join(",", Hearts)); L("open", string.Join(",", Array.ConvertAll(Opened, x => x ? 1 : 0))); L("light", string.Join(",", Array.ConvertAll(light, D)));
            var st = new char[StylesSeen.Length]; for (int i = 0; i < st.Length; i++) st[i] = StylesSeen[i] ? '1' : '0'; L("styles", new string(st));
            foreach (var u in Data.Upgrades) { if (paid.TryGetValue(u.Id, out var l) && l.Count > 0) L("own." + u.Id, string.Join(",", l.ConvertAll(D))); if (known.TryGetValue(u.Id, out int k) && k > 0) L("knew." + u.Id, k + (sandKept.Contains(u.Id) ? ",1" : "")); if (shown.Contains(u.Id)) L("shown", u.Id); }
            var lk = new List<string>(letters); lk.Sort(string.CompareOrdinal); foreach (var s in lk) L("letter", s);
            foreach (var o in Orders) L("order", string.Join("|", o.Who, o.Text, o.Want, D(o.Mult), o.Kind == null ? -1 : (int)o.Kind, o.Colour == null ? -1 : (int)o.Colour, o.Shape == null ? -1 : (int)o.Shape, o.Skin == null ? -1 : (int)o.Skin, (o.Even ? 1 : 0) | (o.Thin ? 2 : 0) | (o.Slumped ? 4 : 0) | (o.Burst ? 8 : 0) | (o.Tall ? 16 : 0)));
            for (int i = 0; i < 6; i++) if (People[i].Hired) L("man." + i, D(People[i].Progress) + ";" + People[i].Made + ";" + (recorded[i] ? 1 : 0) + ";" + (People[i].Copy == null ? "" : Pack(People[i].Copy)));
            if (Trip != null) L("trip", string.Join(",", Trip.Route, D(Trip.Left), D(Trip.Total), Trip.Out ? 1 : 0, Trip.Back ? 1 : 0, findA, findB));
            if (Finale.On || Finale.Done) L("finale", string.Join(",", Finale.On ? 1 : 0, Finale.LetGo ? 1 : 0, Finale.Done ? 1 : 0, D(Finale.Hold), Finale.Beat));
            for (int i = 0; i < 5; i++) foreach (var p in hung[i]) L("hung." + i, Pack(p)); foreach (var p in Recent) L("recent", Pack(p)); if (Last != null) L("last", Pack(Last));
            string body = b.ToString(); return body + "sum=" + Sum(body) + "\n";
        }

        /// <summary>Never throws and never returns null. problem is null when all was well, otherwise a sentence for the player.</summary>
        public static GameRules Load(string text, out string problem)
        {
            problem = null; if (string.IsNullOrWhiteSpace(text)) { problem = "There was no save here, so the furnace is lit afresh."; return New(1); }
            text = text.Replace("\r", ""); int at = text.IndexOf(Head, StringComparison.Ordinal); if (at < 0) { problem = "That save could not be read, so the furnace is lit afresh."; return New(1); } if (at > 0) text = text.Substring(at);
            var g = new GameRules(); int bad = 0; int sum = text.LastIndexOf("sum=", StringComparison.Ordinal); bool whole = sum > 0 && uint.TryParse(text.Substring(sum + 4).Trim(), NumberStyles.Integer, Inv, out uint s0) && s0 == Sum(text.Substring(0, sum)); string finale = null; Colour? mix = null;
            foreach (var line in text.Split('\n'))
            {
                int e = line.IndexOf('='); if (e <= 0) continue; string k = line.Substring(0, e), v = line.Substring(e + 1), sub = ""; int dot = k.IndexOf('.'); if (dot > 0) { sub = k.Substring(dot + 1); k = k.Substring(0, dot); }
                try
                {
                    switch (k)
                    {
                        case "glints": g.Glints = Pos(v); break; case "total": g.TotalGlints = Pos(v); break; case "run": g.RunGlints = Pos(v); break; case "runs": g.RunSeconds = Pos(v); break; case "best": g.BestPiece = Pos(v); break; case "play": g.PlaySeconds = Pos(v); break;
                        case "warm": g.Warm = Math.Min(900, Pos(v)); break; case "lett": g.Letters = Math.Min(900, Pos(v)); break; case "income": g.income = Pos(v); break;
                        case "n": { var f = v.Split(','); g.rng = Math.Max(1, uint.Parse(f[0], Inv)); g.nextId = Math.Max(1, I(f[1])); g.Chain = Math.Clamp(I(f[2]), 0, 12); g.Pieces = Math.Max(0, I(f[3])); g.Remelts = Math.Clamp(I(f[4]), 0, 100000); g.EndlessMoon = Math.Clamp(I(f[5]), 0, 1000000); g.Ended = f[6] == "1"; g.Endless = f[7] == "1"; g.AutoLetGo = f[8] == "1"; g.Shape = En<Shape>(f[9], 7); g.Skin = En<Skin>(f[10], 6); g.Colour = En<Colour>(f[11], 7); int m = I(f[12]); mix = m >= 0 && m < 7 ? (Colour)m : null; g.Kind = En<Kind>(f[13], 12); g.Place = En<Place>(f[14], 5); g.endlessLight = Pos(f[15]); break; }
                        case "sand": Fill(g.Sand, v, x => Math.Min(1e9, Pos(x))); break; case "hearts": { var t = new double[7]; Fill(t, v, Pos); for (int i = 0; i < 7; i++) g.Hearts[i] = (int)Math.Min(1e6, t[i]); break; }
                        case "open": { var t = new double[5]; Fill(t, v, Pos); for (int i = 0; i < 5; i++) g.Opened[i] = t[i] > 0; break; } case "light": Fill(g.light, v, Pos); break;
                        case "styles": for (int i = 0; i < v.Length && i < g.StylesSeen.Length; i++) g.StylesSeen[i] = v[i] == '1'; break;
                        case "own": { var d = Data.Def(sub); if (d == null) break; var l = new List<double>(); foreach (var x in v.Split(',')) if (l.Count < d.Max) l.Add(Pos(x)); if (l.Count > 0) g.paid[sub] = l; break; }
                        case "knew": { var d = Data.Def(sub); if (d == null) break; var f = v.Split(','); g.known[sub] = Math.Clamp(I(f[0]), 1, d.Max); if (f.Length > 1) g.sandKept.Add(sub); break; }
                        case "shown": if (Data.Def(v) != null) g.shown.Add(v); break; case "letter": if (v.Length < 40) g.letters.Add(v); break;
                        case "order": { var f = v.Split('|'); int T(int i, int n) { int x = I(f[i]); return x < n ? x : throw new FormatException(); } int a = T(4, 12), c = T(5, 7), h = T(6, 7), z = T(7, 6), fl = I(f[8]); if (g.Orders.Count < 5) g.Orders.Add(new Order { Who = f[0], Text = f[1], Want = f[2], Mult = Math.Clamp(Dbl(f[3]), 1, 10), Kind = a < 0 ? null : (Kind)a, Colour = c < 0 ? null : (Colour)c, Shape = h < 0 ? null : (Shape)h, Skin = z < 0 ? null : (Skin)z, Even = (fl & 1) != 0, Thin = (fl & 2) != 0, Slumped = (fl & 4) != 0, Burst = (fl & 8) != 0, Tall = (fl & 16) != 0 }); break; }
                        case "man": { int i = I(sub); var f = v.Split(';'); var p = g.People[i]; p.Progress = (float)Num.Clamp01(Dbl(f[0])); p.Made = Math.Max(0, I(f[1])); g.recorded[i] = f[2] == "1"; if (f[3] != "") p.Copy = Unpack(f[3]); break; }
                        case "trip": { var f = v.Split(','); int r = I(f[0]); if (r < 0 || r >= Data.Routes.Length) break; g.findA = Math.Clamp(I(f[5]), 0, Data.Finds.Length - 1); g.findB = Math.Clamp(I(f[6]), 0, Data.Finds.Length - 1); double tot = Math.Max(1, Pos(f[2])); g.Trip = new Trip { Route = r, Total = tot, Left = Math.Min(tot, Pos(f[1])), Out = f[3] == "1", Back = f[4] == "1" && f[3] != "1", Finds = new[] { FindText(g.findA), FindText(g.findB) } }; if (!g.Trip.Out && !g.Trip.Back) g.Trip = null; break; }
                        case "finale": finale = v; break;
                        case "hung": { int i = I(sub); if (g.hung[i].Count < Slots) g.hung[i].Add(Unpack(v)); break; } case "recent": if (g.Recent.Count < MaxRecent) g.Recent.Add(Unpack(v)); break; case "last": g.Last = Unpack(v); break;
                    }
                }
                catch (Exception) { bad++; }
            }
            g.Repair(mix);
            if (finale != null) try { var f = finale.Split(','); if (f[2] == "1" || g.Ended || f[1] == "1") { g.Ended = true; g.Finale = new FinaleState { Done = true, LetGo = true, Ready = true, Progress = 1, Beat = 7 }; } else if (f[0] == "1" && g.CanFinale) { g.StartFinale(); g.Events.Clear(); g.Finale.Hold = Num.Clamp((float)Dbl(f[3]), 0, FinaleSeconds); g.Finale.Beat = Math.Clamp(I(f[4]), -1, 7); g.Finale.Progress = g.Finale.Hold / FinaleSeconds; g.Finale.Ready = g.Finale.Progress >= 1; } } catch (Exception) { bad++; }
            if (bad > 0) problem = "The save was a little cracked. Everything that could be read is back on its hook."; else if (!whole) problem = "The save was cut short somewhere. Everything that could be read is back on its hook."; return g;
        }
        static double Pos(string s) { double v = Dbl(s); if (v < 0) return 0; return Math.Min(v, 1e200); }
        static void Fill(double[] a, string v, Func<string, double> f) { var p = v.Split(','); for (int i = 0; i < a.Length && i < p.Length; i++) a[i] = f(p[i]); }

        /// <summary>Makes any half-read state one that could have been played.</summary>
        void Repair(Colour? mix)
        {
            Opened[0] = true; for (int i = 4; i > 0; i--) if (Opened[i]) for (int j = 0; j < i; j++) Opened[j] = true;
            if (Own("tweezers") && Own("mallet")) paid.Remove("mallet"); if (Own("skylight") && Own("hood")) paid.Remove("hood");
            foreach (var kv in paid) if (kv.Key != "gather" && (!known.TryGetValue(kv.Key, out int k) || k < kv.Value.Count)) known[kv.Key] = kv.Value.Count;
            for (int i = 0; i < 5; i++) { light[i] = Math.Min(light[i], Data.LightNeed[i]); if (i < (int)Furthest) light[i] = Data.LightNeed[i]; lightPct[i] = (int)Math.Floor(LightOf((Place)i) * 100 + 1e-9); }
            if (!Opened[(int)Place]) Place = Furthest; if (!Has(Shape)) Shape = Shape.Free; if (!Has(Skin)) Skin = Skin.Plain; if (!Has(Colour)) Colour = Colour.Clear; Mix = mix != null && Own("mix") && Has(mix.Value) && mix != Colour ? mix : null;
            if (!Has(Kind) || Data.Kinds[(int)Kind].Place != Place) Kind = BestKind(Place);
            foreach (var l in hung) foreach (var p in l) nextId = Math.Max(nextId, p.Id + 1); foreach (var p in Recent) nextId = Math.Max(nextId, p.Id + 1);
            for (int i = 0; i < 6; i++) { People[i].Hired = Own(Data.PersonIds[i]); if (People[i].Hired) { People[i].Copy ??= BestRecent(); People[i].Skill = SkillFor(i); People[i].Seconds = SecondsFor(i); } else People[i].Copy = null; }
            Chain = Math.Min(Chain, ChainMax); while (Orders.Count > OrderSlots) Orders.RemoveAt(Orders.Count - 1); TotalGlints = Math.Max(TotalGlints, Glints); toldCanOpen = NextReady(out _, out _); toldCanMelt = CanRemelt;
            uint keep = rng; Regather(); rng = keep;
        }
    }
}
