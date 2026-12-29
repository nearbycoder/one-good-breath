using System; using System.Collections.Generic;
namespace OGB.Rules
{
    /// <summary>The whole game without a picture: one breath at a time, the wall, the people, the light. Deterministic; time is only ever passed in.</summary>
    public sealed partial class GameRules
    {
        public const int Slots = 24, MaxRecent = 12; public const double AwayCap = 12 * 3600;
        static readonly int Kc = Data.Kinds.Length, Cc = 7, Pc = 5;

        // ---------------------------------------------------------------- state
        public readonly Queue<Ev> Events = new(); public Blob Blob = new(); public Piece Last;
        public double Glints, TotalGlints, PlaySeconds; public double[] Sand = new double[7]; public int[] Hearts = new int[7];
        public int Chain, Pieces, Remelts, EndlessMoon; public bool Ended, Endless, AutoLetGo;
        public Shape Shape { get; private set; } public Skin Skin { get; private set; } public Colour Colour { get; private set; } public Colour? Mix { get; private set; } public Kind Kind { get; private set; }
        public Place Place { get; private set; } public bool[] Opened = new bool[5]; public bool[] StylesSeen = new bool[StyleTable.Length];
        public List<Order> Orders = new(); public Person[] People = new Person[6]; public List<Piece> Recent = new();
        public Trip Trip; public RouteDef[] Routes => Data.Routes; public FinaleState Finale = new(); public AwayReport LastAway;
        /// <summary>Glints earned since the last re-melt, and the dearest single piece ever.</summary>
        public double RunGlints, BestPiece; public double RunSeconds;
        /// <summary>Seconds left of "everyone works double" and "orders pay half as much again".</summary>
        public double Warm, Letters;

        readonly Dictionary<string, List<double>> paid = new();     // what each level cost, so a refund is exact
        readonly Dictionary<string, int> known = new();             // highest level ever owned: comes back at a tenth of the price
        readonly HashSet<string> shown = new(), letters = new();
        readonly double[] light = new double[5]; readonly int[] lightPct = new int[5];
        readonly List<Piece>[] hung = new List<Piece>[5]; readonly bool[] recorded = new bool[6];
        uint rng = 1; int nextId = 1; bool toldCanOpen, toldCanMelt; double income, paidWait; readonly double[] merged = new double[7]; readonly int[] mergedN = new int[7];
        double playerIncome;

        GameRules() { for (int i = 0; i < 5; i++) hung[i] = new List<Piece>(); for (int i = 0; i < 6; i++) People[i] = new Person { Name = Data.PersonNames[i], Trade = Data.PersonTrades[i], Skill = Data.PersonSkill[i], Seconds = Data.PersonSeconds[i] }; }

        public static GameRules New(uint seed)
        {
            var g = new GameRules { rng = seed == 0 ? 0x9E3779B9u : seed * 2654435761u | 1u };
            g.Opened[0] = true; g.Regather(); return g;
        }

        // ---------------------------------------------------------------- chance
        uint Rnd() { rng ^= rng << 13; rng ^= rng >> 17; rng ^= rng << 5; return rng; }
        float Rand() => (Rnd() & 0xFFFFFF) / 16777216f;
        int Pick(int n) => n <= 0 ? 0 : (int)(Rnd() % (uint)n);

        void Emit(EvType t, int a = 0, int b = 0, double n = 0, Piece p = null, string text = null) { if (Events.Count < 4096) Events.Enqueue(new Ev { Type = t, A = a, B = b, N = n, P = p, Text = text }); }
        void Letter(string key) { if (letters.Add(key)) Emit(EvType.Letter, text: key); }
        /// <summary>Letters already delivered (so the UI can keep a drawer of them).</summary>
        public IEnumerable<string> LettersSeen => letters;

        // ---------------------------------------------------------------- owning
        public IReadOnlyList<UpgradeDef> Upgrades => Data.Upgrades; public UpgradeDef Def(string id) => Data.Def(id);
        public int Level(string id) => id == "gather" ? GatherLevel : paid.TryGetValue(id, out var l) ? l.Count : 0;
        int GatherFloor { get { int f = 0; for (int i = 0; i < 5; i++) if (Opened[i]) f = (int)Data.FirstKind[i]; return f; } }
        int GatherLevel => Math.Min(Kc - 1, GatherFloor + (paid.TryGetValue("gather", out var l) ? l.Count : 0));
        bool Own(string id) => Level(id) > 0;
        public bool Has(Shape s) => s == Shape.Free || Own(s switch { Shape.Block => "block", Shape.Jacks => "jacks", Shape.Paddle => "paddle", Shape.Optic => "optic", Shape.LongDrop => "longdrop", _ => "twin" });
        public bool Has(Skin s) => s == Skin.Plain || Own(s switch { Skin.Cane => "cane", Skin.Murrine => "murrine", Skin.Leaf => "leaf", Skin.Thread => "thread", _ => "crackle" });
        public bool Has(Colour c) => c == Colour.Clear || Own(c switch { Colour.Amber => "amber", Colour.Sea => "sea", Colour.Cobalt => "cobalt", Colour.Ruby => "ruby", Colour.Vaseline => "vaseline", _ => "moon" });
        public bool Has(Kind k) => (int)k <= GatherLevel && k >= 0;
        public static Place PlaceOf(Kind k) => Data.Kinds[Num.Clamp01((int)k / 100f) >= 1 ? 0 : (int)k].Place;
        public Kind BestKind(Place p) { Kind best = Data.FirstKind[(int)p]; for (int i = 0; i < Kc; i++) if (Data.Kinds[i].Place == p && Has((Kind)i)) best = (Kind)i; return best; }
        public int ChainMax => Own("overtone") ? 12 : 8;

        public void SetShape(Shape s) { if (!Has(s) || s == Shape) return; Shape = s; if (Blob.Breath < 2 && !Finale.On) Blob.Shape = s; }
        public void SetSkin(Skin s) { if (!Has(s) || s == Skin) return; Skin = s; if (!Finale.On) Blob.Skin = s; }
        public void SetColour(Colour c) { if (!Has(c) || c == Colour) return; Colour = c; if (Mix == c) Mix = null; if (!Finale.On) { Blob.Colour = c; Blob.Mix = Mix; } }
        public void SetMix(Colour? c) { if (c != null && (!Own("mix") || !Has(c.Value) || c == Colour)) return; Mix = c; if (!Finale.On) Blob.Mix = c; }
        public void SetKind(Kind k) { if (!Has(k) || Data.Kinds[(int)k].Place != Place || k == Kind) return; Kind = k; if (Blob.Phase == Phase.Ready || Blob.Phase == Phase.Gathering) Regather(); }

        public double PriceAt(string id, int level)
        {
            var d = Def(id); if (d == null || level >= d.Max) return double.PositiveInfinity;
            double p = Data.PriceOf(d, level); if (known.TryGetValue(id, out int k) && level < k) p *= .1;
            return Nice(p);
        }
        public double Price(string id) { double p = PriceAt(id, Level(id)); return double.IsInfinity(p) ? 0 : p; }
        /// <summary>Two good digits: prices are chalked on by hand.</summary>
        static double Nice(double v) { if (!(v > 0)) return 0; if (v < 30) return Math.Max(1, Math.Round(v)); double e = Math.Pow(10, Math.Floor(Math.Log10(v)) - 1); return Math.Round(v / e) * e; }

        public bool Visible(string id)
        {
            var d = Def(id); if (d == null) return false; if (Level(id) > 0 || shown.Contains(id)) return true;
            if (!Opened[(int)d.From] || (d.Needs != null && !Own(d.Needs))) return false;
            if (RunGlints < Data.PriceOf(d, 0) * .12 && TotalGlints < Data.PriceOf(d, 0) * .3 && !known.ContainsKey(id)) return false;
            shown.Add(id); return true;
        }
        public string WhyNot(string id)
        {
            var d = Def(id); if (d == null) return "No such thing."; int l = Level(id);
            if (l >= d.Max) return d.Max > 1 ? "That is as good as it gets." : "Yours already.";
            if (d.Rival != null && Own(d.Rival)) return $"Not while you have the {Def(d.Rival).Name}. Put it back first, it costs nothing.";
            if (d.Needs != null && !Own(d.Needs)) return $"Needs {Def(d.Needs).Name} first.";
            if (!Opened[(int)d.From]) return $"Something for {Data.PlaceNames[(int)d.From].Replace("The ", "the ")}.";
            if (id == "gather") { var k = Data.Kinds[Math.Min(l + 1, Kc - 1)]; if (!Opened[(int)k.Place]) return $"No room for {k.Many} in here. Open {Data.PlaceNames[(int)k.Place].Replace("The ", "the ")}."; }
            if (d.Sand != null && Sand[(int)d.Sand] + 1e-9 < d.SandCost && !known.ContainsKey(id)) return $"Needs {Num.Short(d.SandCost - Math.Floor(Sand[(int)d.Sand]))} more {Data.ColourNames[(int)d.Sand]} sand. Send the cart.";
            double p = Price(id); if (Glints < p) return $"{Num.Short(Math.Ceiling(p - Glints))} short.";
            return null;
        }
        public bool CanBuy(string id) => WhyNot(id) == null && !Finale.On;
        public bool Buy(string id)
        {
            if (!CanBuy(id)) return false; var d = Def(id); double p = Price(id);
            Glints = Math.Max(0, Glints - p); if (d.Sand != null && !known.ContainsKey(id)) Sand[(int)d.Sand] = Math.Max(0, Sand[(int)d.Sand] - d.SandCost);
            if (!paid.TryGetValue(id, out var l)) paid[id] = l = new List<double>(); l.Add(p); int lv = id == "gather" ? GatherLevel : l.Count;
            if (lv > (known.TryGetValue(id, out int k) ? k : 0)) known[id] = lv;
            shown.Add(id); Emit(EvType.Bought, Level(id), text: id); Applied(id); return true;
        }
        /// <summary>After a re-melt: takes everything you once had back off the wall, cheapest first, as far as the money goes. Returns how many levels came down.</summary>
        public int BuyBack()
        {
            var was = (Shape, Skin, Colour, Mix); int n = 0;
            for (; n < 400; n++)
            {
                string pick = null; double low = double.MaxValue; foreach (var u in Data.Upgrades) if (known.TryGetValue(u.Id, out int k) && Level(u.Id) < k && (u.Rival == null || !Own(u.Rival)) && CanBuy(u.Id)) { double p = Price(u.Id); if (p < low) { low = p; pick = u.Id; } }
                if (pick == null || !Buy(pick)) break;
            }
            if (n > 0) { SetShape(was.Shape); SetSkin(was.Skin); SetColour(was.Colour); SetMix(was.Mix); } return n;
        }
        /// <summary>How many levels are waiting on the wall at the old-friend price.</summary>
        public int Waiting { get { int n = 0; foreach (var kv in known) if (Def(kv.Key) is { } d && (d.Rival == null || !Own(d.Rival)) && (kv.Key != "gather" || Opened[(int)Data.Kinds[Math.Min(Level("gather") + 1, Kc - 1)].Place])) n += Math.Max(0, kv.Value - Level(kv.Key)); return n; } }
        /// <summary>Things that happen the moment something is taken off the wall.</summary>
        void Applied(string id)
        {
            switch (id)
            {
                case "block": SetShape(Shape.Block); break; case "jacks": SetShape(Shape.Jacks); break; case "paddle": SetShape(Shape.Paddle); break; case "optic": SetShape(Shape.Optic); break; case "longdrop": SetShape(Shape.LongDrop); break; case "twin": SetShape(Shape.Twin); break;
                case "cane": SetSkin(Skin.Cane); break; case "murrine": SetSkin(Skin.Murrine); break; case "leaf": SetSkin(Skin.Leaf); break; case "thread": SetSkin(Skin.Thread); break; case "crackle": SetSkin(Skin.Crackle); break;
                case "amber": case "sea": case "cobalt": case "ruby": case "vaseline": case "moon": { var c = (Colour)Array.IndexOf(ColourIds, id); SetColour(c); Letter("colour." + id); break; }
                case "gather": Kind = BestKind(Place); if (Blob.Phase is Phase.Ready or Phase.Gathering) Regather(); break;
                case "bell": FillOrders(); break;
                case "mix": foreach (var c in new[] { Colour.Moon, Colour.Vaseline, Colour.Ruby, Colour.Cobalt, Colour.Sea, Colour.Amber }) if (Has(c) && c != Colour) { SetMix(c); break; } break;
            }
            int who = Array.IndexOf(Data.PersonIds, id);
            if (who >= 0) { var p = People[who]; p.Hired = true; p.Copy ??= BestRecent(); p.Progress = .5f; p.Skill = SkillFor(who); p.Seconds = SecondsFor(who); Letter("person." + id); Letter("first.person"); }
        }
        internal static readonly string[] ColourIds = { "clear", "amber", "sea", "cobalt", "ruby", "vaseline", "moon" };
        Piece BestRecent() { Piece b = null; foreach (var p in Recent) if (!p.Burst && (b == null || p.Value > b.Value)) b = p; return b ?? Last; }

        /// <summary>Puts the last level back on its peg and returns exactly what it cost. People and places stay; so does anything something else hangs on.</summary>
        public bool CanRefund(string id)
        {
            if (Finale.On || !paid.TryGetValue(id, out var l) || l.Count == 0 || Array.IndexOf(Data.PersonIds, id) >= 0) return false;
            if (l.Count == 1) foreach (var u in Data.Upgrades) if (u.Needs == id && Own(u.Id)) return false;
            return true;
        }
        public bool Refund(string id)
        {
            if (!CanRefund(id)) return false; var l = paid[id]; var d = Def(id);
            Glints += l[^1]; l.RemoveAt(l.Count - 1);
            if (l.Count == 0) { paid.Remove(id); if (d.Sand != null && known.ContainsKey(id) && !sandKept.Contains(id)) { Sand[(int)d.Sand] += d.SandCost; known.Remove(id); } }
            if (!Has(Shape)) { Shape = Shape.Free; if (Blob.Breath < 2) Blob.Shape = Shape; } if (!Has(Skin)) Blob.Skin = Skin = Skin.Plain;
            if (!Has(Colour)) Blob.Colour = Colour = Colour.Clear; if (Mix != null && (!Own("mix") || !Has(Mix.Value) || Mix == Colour)) Blob.Mix = Mix = null;
            if (id == "gather" && !Has(Kind)) { Kind = BestKind(Place); if (Blob.Phase is Phase.Ready or Phase.Gathering) Regather(); }
            Chain = Math.Min(Chain, ChainMax); while (Orders.Count > OrderSlots) Orders.RemoveAt(Orders.Count - 1);
            Emit(EvType.Bought, Level(id), -1, text: id); return true;
        }
        readonly HashSet<string> sandKept = new();   // sand colours owned across a re-melt: nothing to give back

        /// <summary>Two or three good things to want next, cheapest first, always with one that changes the verb when there is one near.</summary>
        public List<UpgradeDef> Soon(int n)
        {
            var all = new List<UpgradeDef>();
            foreach (var u in Data.Upgrades)
            {
                if (Level(u.Id) >= u.Max || !Visible(u.Id) || (u.Rival != null && Own(u.Rival)) || (u.Needs != null && !Own(u.Needs))) continue;
                if (u.Id == "gather" && !Opened[(int)Data.Kinds[Math.Min(Level("gather") + 1, Kc - 1)].Place]) continue;
                if (u.Rival != null && all.Exists(x => x.Rival == u.Id)) continue;
                all.Add(u);
            }
            all.Sort((a, b) => { int c = Want(a).CompareTo(Want(b)); return c != 0 ? c : string.CompareOrdinal(a.Id, b.Id); });
            var r = new List<UpgradeDef>(); for (int i = 0; i < all.Count && r.Count < n; i++) r.Add(all[i]);
            if (n > 1 && r.Count == n && !r.Exists(u => u.Verb)) { var v = all.Find(u => u.Verb); if (v != null && Price(v.Id) < Math.Max(Glints, 1) * 8 + IncomePerSecond * 400) r[n - 1] = v; }
            return r;
        }
        double Want(UpgradeDef u) { double p = Price(u.Id); if (u.Sand != null && Sand[(int)u.Sand] < u.SandCost && !known.ContainsKey(u.Id)) p *= 3; if (u.Verb) p *= .7; if (u.Section == Section.People) p *= .8; return p; }

        // ---------------------------------------------------------------- places and light
        public double LightOf(Place p) => Num.Clamp01(light[(int)p] / Data.LightNeed[(int)p]);
        public Place Furthest { get { int f = 0; for (int i = 0; i < 5; i++) if (Opened[i]) f = i; return (Place)f; } }
        public bool CanOpenNext(out Place next, out double cost)
        {
            int f = (int)Furthest; next = (Place)Math.Min(4, f + 1); cost = f >= 4 ? 0 : Data.OpenCost[f + 1];
            return f < 4 && LightOf((Place)f) >= 1 && Glints >= cost;
        }
        /// <summary>The place is bright enough for the next one to be opened, whether or not there is money for it yet.</summary>
        public bool NextReady(out Place next, out double cost) { CanOpenNext(out next, out cost); return Furthest != Place.Crater && LightOf(Furthest) >= 1; }
        public bool OpenNext()
        {
            if (!CanOpenNext(out var next, out double cost)) return false;
            Glints -= cost; int had = GatherLevel; Opened[(int)next] = true; toldCanOpen = false; paid.Remove("gather");
            Emit(EvType.PlaceOpened, (int)next); GoTo(next); Letter(PlaceKey(next) + ".0"); return true;
        }
        static string PlaceKey(Place p) => p switch { Place.Bench => "bench", Place.Square => "square", Place.Harbour => "harbour", Place.Observatory => "observatory", _ => "crater" };
        public void GoTo(Place p)
        {
            if (!Opened[(int)p] || p == Place || Finale.On) return; Place = p; Kind = BestKind(p); Regather();
            for (int i = 0; i < Orders.Count; i++) if (Orders[i].Kind != null && Data.Kinds[(int)Orders[i].Kind].Place != p) { Orders[i] = MakeOrder(); Emit(EvType.OrderNew, i); }
        }
        void AddLight(double value, double share)
        {
            int p = (int)Place; double m = value / Data.Kinds[(int)Data.FirstKind[p]].Base; if (!(m > 0)) return;
            double add = Math.Pow(m, Data.LightPower) * share; light[p] = Math.Min(light[p] + add, Data.LightNeed[p]);
            Lit(p); if (Endless) endlessLight += add;
        }
        void Lit(int p)
        {
            int pct = (int)Math.Floor(LightOf((Place)p) * 100 + 1e-9), was = lightPct[p]; if (pct <= was) return; lightPct[p] = pct;
            Emit(EvType.Light, p, 0, pct / 100.0); string k = PlaceKey((Place)p);
            if (was < 25 && pct >= 25) Letter(k + ".25"); if (was < 50 && pct >= 50) Letter(k + ".50"); if (was < 75 && pct >= 75) Letter(k + ".75"); if (was < 100 && pct >= 100) Letter(k + ".100");
        }
        double endlessLight; public double EndlessNeed => 5000 * Math.Pow(1.35, Math.Min(EndlessMoon, 60)); public double EndlessProgress => Num.Clamp01(endlessLight / EndlessNeed);

        // ---------------------------------------------------------------- the clock
        public void Step(float dt, bool blow, float turn)
        {
            if (!(dt > 0) || float.IsInfinity(dt)) return; if (float.IsNaN(turn) || float.IsInfinity(turn)) turn = 0;
            double all = Math.Min(dt, 86400.0 * 2), hot = Math.Min(all, 60);           // more than a minute at once: the hands stop, the shop does not
            int n = Math.Max(1, (int)Math.Ceiling(hot / (hot > 2 ? 1 / 30.0 : 1 / 80.0))); float h = (float)(hot / n);
            for (int i = 0; i < n; i++) Hands(h, blow, turn);
            Shop(all);
        }

        /// <summary>Everything that runs by itself: people, trips, trickles, offers.</summary>
        void Shop(double dt)
        {
            PlaySeconds += dt; RunSeconds += dt; shopEarned = 0;
            if (!Finale.On)
            {
                double warm = Math.Min(Warm, dt); double work = dt + warm; Warm -= warm; Letters = Math.Max(0, Letters - dt);
                for (int i = 0; i < 6; i++)
                {
                    var p = People[i]; if (!p.Hired || p.Copy == null) continue; p.Seconds = SecondsFor(i); p.Skill = SkillFor(i);
                    double pr = p.Progress + work / p.Seconds; double whole = Math.Floor(pr); p.Progress = (float)Num.Clamp01(pr - whole);
                    if (whole > 0) Made(i, (int)Math.Min(whole, 1e7));
                }
                double t = Trickle * dt; if (t > 0) { Earn(t); merged[0] += t; }
            }
            if (Trip is { Out: true })
            {
                Trip.Left -= dt; if (Trip.Left <= 0) { Trip.Left = 0; Trip.Out = false; Trip.Back = true; var r = Data.Routes[Trip.Route]; Sand[(int)r.Sand] += TripSand(Trip.Route); Letter("trip." + Trip.Route); Letter("first.trip"); Emit(EvType.TripBack, Trip.Route); }
            }
            paidWait -= dt; if (paidWait <= 0) { paidWait = .5; for (int i = 0; i < 7; i++) if (merged[i] > 0) { Emit(EvType.Paid, i, mergedN[i], merged[i]); merged[i] = 0; mergedN[i] = 0; } }
            double rate = (shopEarned + playerIncome) / dt; playerIncome = 0; income += (rate - income) * Math.Min(1, dt / 40);
            if (!toldCanOpen && NextReady(out var next, out _)) { toldCanOpen = true; Emit(EvType.CanOpen, (int)next); }
            if (!toldCanMelt && CanRemelt) { toldCanMelt = true; Emit(EvType.CanRemelt); }
            if (Endless && endlessLight >= EndlessNeed) { endlessLight = 0; EndlessMoon++; toldCanMelt = false; Emit(EvType.Light, 4, 1, 1); Letter("endless.1"); }
        }
        double shopEarned; void Earn(double v) { if (!(v > 0) || !Num.Fine(v)) return; shopEarned += v; Glints = Math.Min(Glints + v, 1e200); TotalGlints = Math.Min(TotalGlints + v, 1e200); RunGlints = Math.Min(RunGlints + v, 1e200); }
        public float IncomePerSecond => (float)Math.Min(1e30, Num.Fine(income) ? income : 0);

        // ---------------------------------------------------------------- people
        float SkillFor(int i) => Math.Min(.98f, Data.PersonSkill[i] + .07f * Level("teach"));
        float SecondsFor(int i) => Data.PersonSeconds[i] / (1 + .22f * Level("song"));
        double PersonPiece(int i) { var p = People[i]; if (p.Copy == null) return 0; return Appraise(p.Copy, true) * (.45 + .55 * p.Skill) * Data.PersonWorth[i]; }
        /// <summary>What a person earns per second at the moment, for the door.</summary>
        public double PersonIncome(int i) => i >= 0 && i < 6 && People[i].Hired ? PersonPiece(i) / Math.Max(1, People[i].Seconds) : 0;
        void Made(int i, int n)
        {
            var p = People[i]; double v = PersonPiece(i) * n; Earn(v); p.Made += n; Pieces += n; merged[i + 1] += v; mergedN[i + 1] += n;
            for (int k = Math.Min(n, 50); k > 0; k--) AddLight(v / n, Data.PeopleLight * (n > 50 ? n / 50.0 : 1));
            var c = Copy(p.Copy); c.By = i + 1; c.Id = nextId++; c.Place = Place; c.Value = v / n; c.Seed = Rnd(); Wobble(c, 1 - p.Skill); Quant(c);
            if (!Finale.On && hung[(int)Place].Count < Slots && (p.Made % 5) == 1) Hang(c, Place);
            Emit(EvType.PersonMade, i, n, v, c);
        }
        /// <summary>Somebody else's hands: the same outline, a little drunk. Smooth, seeded, and never enough to spoil it.</summary>
        static void Wobble(Piece c, float a)
        {
            float s1 = (c.Seed & 255) / 40f, s2 = (c.Seed >> 8 & 255) / 40f, s3 = ((c.Seed >> 16 & 255) - 127) / 127f, s4 = ((c.Seed >> 24 & 255) - 127) / 127f;
            for (int i = 0; i < Blob.N; i++)
            {
                float u = i / (Blob.N - 1f), env = MathF.Sin(MathF.PI * u); c.R[i] = Math.Max(.02f, c.R[i] * (1 + a * env * (.17f * MathF.Sin(u * 7 + s1) + .08f * MathF.Sin(u * 13 + s2)))); c.Y[i] *= 1 + .14f * a * s3;
                c.SX[i] += a * .34f * u * u * s3 + a * .05f * env * MathF.Sin(u * 9 + s2); c.SY[i] += a * .34f * u * u * s4 + a * .05f * env * MathF.Sin(u * 8 + s1);
            }
            c.Even = Num.Clamp01(c.Even * (1 - .35f * a)); c.Tall *= 1 + .14f * a * s3;
        }
        public void Record(int person, Piece p)
        {
            if (person < 0 || person >= 6 || p == null || !People[person].Hired || !Own("copybook")) return;
            People[person].Copy = Copy(p); recorded[person] = true; People[person].Progress = 0;
        }
        /// <summary>True when somebody repeats a piece you chose, false when they still follow your last good one.</summary>
        public bool IsRecorded(int person) => person >= 0 && person < 6 && recorded[person];
        public void Forget(int person) { if (person >= 0 && person < 6) recorded[person] = false; }
        double Trickle
        {
            get
            {
                bool pole = Own("lamplighter"); double x = 0;
                for (int i = 0; i < 5; i++) foreach (var p in hung[i]) { double r = (pole ? 1 : 0) + (p.Colour == Colour.Vaseline || p.Mix == Colour.Vaseline ? 1.5 : 0); if (r > 0) x += p.Value * r; }
                return x * Data.TrickleRate * (Hearts[5] > 0 ? 10 : 1);
            }
        }

        // ---------------------------------------------------------------- hanging
        public List<Piece> HungAt(Place p) => hung[(int)p];
        /// <summary>A free hook while there is one. After that the least of the older pieces makes room; the first marble never does.</summary>
        void Hang(Piece p, Place at)
        {
            var l = hung[(int)at]; int slot = -1;
            if (l.Count < Slots) { slot = l.Count; l.Add(p); }
            else
            {
                double worst = double.MaxValue; int newest = 0; foreach (var q in l) newest = Math.Max(newest, q.Id);
                for (int i = at == Place.Bench ? 1 : 0; i < l.Count; i++) { if (l[i].Id > newest - 6) continue; double w = l[i].Value * (l[i].By > 0 ? .25 : 1); if (w < worst) { worst = w; slot = i; } }
                if (slot < 0) slot = l.Count - 1; if (p.By > 0) return; l[slot] = p;
            }
            Emit(EvType.Hung, (int)at, slot, p.Value, p);
        }

        // ---------------------------------------------------------------- re-melting
        double LightSum { get { double s = 0; for (int i = 0; i < 5; i++) s += LightOf((Place)i); return s; } }
        public double NextRemeltAt => Remelts < Data.RemeltAt.Length ? Data.RemeltAt[Remelts] : 5 + (Remelts - Data.RemeltAt.Length + 1);
        public bool CanRemelt => !Finale.On && LightSum + (Endless ? EndlessMoon : 0) >= NextRemeltAt - 1e-9 && LightOf(Place.Square) >= 1 && RunSeconds > 60;
        static int HeartsIn(Piece p) => 1 + (int)p.Place + (p.Perfect && p.Chain >= 8 ? 1 : 0);
        Piece FindHung(int id, out int place, out int slot) { for (place = 0; place < 5; place++) for (slot = 0; slot < hung[place].Count; slot++) if (hung[place][slot].Id == id) return hung[place][slot]; place = slot = -1; return null; }
        bool IsFirst(int place, int slot) => place == 0 && slot == 0;
        /// <summary>How many times more everything will be worth after putting these (up to three) back in the pot. The first marble does not melt.</summary>
        public double RemeltGain(IList<int> ids, out int[] hearts)
        {
            hearts = new int[7]; int all = 0, n = 0; if (ids != null) for (int i = 0; i < ids.Count && n < 3; i++)
            {
                bool dup = false; for (int j = 0; j < i; j++) dup |= ids[j] == ids[i]; if (dup) continue;
                var p = FindHung(ids[i], out int pl, out int s); if (p == null || IsFirst(pl, s)) continue; n++; int h = HeartsIn(p); all += h; hearts[(int)p.Colour] += h; if (p.Mix != null) { hearts[(int)p.Mix.Value]++; all++; }
            }
            return HeartFactor(HeartSum + all) / HeartFactor(HeartSum);
        }
        public int HeartSum { get { int s = 0; for (int i = 0; i < 7; i++) s += Hearts[i]; return s; } }
        static double HeartFactor(int n) => 1 + Data.HeartWorth * n;
        /// <summary>The best three to melt: new colours first, then whatever carries most.</summary>
        public List<int> BestToMelt()
        {
            var r = new List<int>(); var have = new bool[7]; for (int c = 0; c < 7; c++) have[c] = Hearts[c] > 0;
            for (int k = 0; k < 3; k++)
            {
                double top = -1; Piece best = null; for (int pl = 0; pl < 5; pl++) for (int s = 0; s < hung[pl].Count; s++)
                { var p = hung[pl][s]; if (IsFirst(pl, s) || r.Contains(p.Id)) continue; double w = HeartsIn(p) + (have[(int)p.Colour] ? 0 : 20) + (p.Mix != null && !have[(int)p.Mix] ? 15 : 0) + (p.By > 0 ? -.5 : 0) + p.Id * 1e-9; if (w > top) { top = w; best = p; } }
                if (best == null) break; r.Add(best.Id); have[(int)best.Colour] = true; if (best.Mix != null) have[(int)best.Mix] = true;
            }
            return r;
        }
        public bool Remelt(IList<int> ids)
        {
            if (!CanRemelt) return false; RemeltGain(ids, out var h); int sum = 0; for (int i = 0; i < 7; i++) sum += h[i]; if (sum == 0) return false;
            int n = 0; for (int i = 0; i < ids.Count && n < 3; i++) { if (FindHung(ids[i], out int pl, out int s) == null || IsFirst(pl, s)) continue; hung[pl].RemoveAt(s); n++; }
            for (int i = 0; i < 7; i++) Hearts[i] += h[i]; Remelts++;
            foreach (var u in Data.Upgrades) if (Data.Kept(u.Id)) { if (paid.TryGetValue(u.Id, out var l)) for (int i = 0; i < l.Count; i++) l[i] = 0; if (u.Sand != null && Own(u.Id)) sandKept.Add(u.Id); } else paid.Remove(u.Id);
            Glints = 0; RunGlints = 0; RunSeconds = 0; Chain = 0; income = 0; toldCanMelt = false; Letters = 0;
            if (!Has(Shape)) Shape = Shape.Free; if (!Has(Skin)) Skin = Skin.Plain; if (!Has(Colour)) Colour = Colour.Clear; if (Mix != null && !Has(Mix.Value)) Mix = null;
            while (Orders.Count > OrderSlots) Orders.RemoveAt(Orders.Count - 1); for (int i = 0; i < Orders.Count; i++) Orders[i] = MakeOrder();
            Place = Furthest; Kind = BestKind(Place); Regather(); Emit(EvType.Remelted, n: sum); Letter("remelt." + Math.Min(Remelts, 5)); return true;
        }

        // ---------------------------------------------------------------- orders
        public int OrderSlots => 3 + Level("bell"); int sinceOrders;
        void FillOrders() { if (Pieces < 8) return; while (Orders.Count < OrderSlots) { Orders.Add(MakeOrder()); Emit(EvType.OrderNew, Orders.Count - 1); Letter("first.order"); } }
        public void SkipOrder(int i) { if (i < 0 || i >= Orders.Count) return; Orders[i] = MakeOrder(); Emit(EvType.OrderNew, i); }
        readonly Queue<string> asked = new();   // the last few texts, so nobody asks twice running
        Order MakeOrder()
        {
            Order o = Words.Ask((int)(Rnd() % 100003), x => CanAsk(x) && !asked.Contains(x.Text)) ?? Words.Ask((int)(Rnd() % 100003), CanAsk) ?? new Order { Who = "Mr. Pell", Text = "Anything you like.", Want = "Anything", Mult = 3 };
            asked.Enqueue(o.Text); while (asked.Count > 9) asked.Dequeue(); return o;
        }
        /// <summary>Only things that can be made today, here, with what is on the wall.</summary>
        bool CanAsk(Order o)
        {
            if (o.Kind == Kind.Moon && !Endless) return false; if (o.Kind != null && (!Has(o.Kind.Value) || Data.Kinds[(int)o.Kind].Place != Place)) return false;
            if (o.Colour != null && !Has(o.Colour.Value) || o.Shape != null && !Has(o.Shape.Value) || o.Skin != null && !Has(o.Skin.Value)) return false;
            if (o.Tall && !Has(Shape.LongDrop)) return false; if (o.Slumped && Level("chair") > 0 && !Has(Shape.LongDrop)) return false; return true;
        }
        public bool Matches(Order o, Piece p) => o != null && p != null && (o.Kind == null || o.Kind == p.Kind) && (o.Colour == null || o.Colour == p.Colour || o.Colour == p.Mix) && (o.Shape == null || o.Shape == p.Shape) && (o.Skin == null || o.Skin == p.Skin)
            && (!o.Even || p.Even >= .7f) && (!o.Thin || p.Thin >= .68f) && (!o.Slumped || p.Slump >= .3f) && (!o.Burst || p.Burst) && (!o.Tall || p.Tall >= 1.4f) && (p.Burst == o.Burst || !p.Burst);

        // ---------------------------------------------------------------- trips
        public bool CanSend => People[0].Hired && Opened[1] && (Trip == null || (!Trip.Out && !Trip.Back)) && !Finale.On;
        public bool RouteOpen(int r) => r >= 0 && r < Data.Routes.Length && Opened[(int)Data.Routes[r].From];
        public double TripSeconds(int r) => Data.Routes[r].Seconds / (1 + .25 * Level("cart")); public double TripSand(int r) => Math.Round(Data.Routes[r].Amount * (1 + .35 * Level("cart")));
        public bool Send(int r)
        {
            if (!CanSend || !RouteOpen(r)) return false; int a = Pick(Data.Finds.Length), b = Pick(Data.Finds.Length - 1); if (b >= a) b++;
            double t = TripSeconds(r); Trip = new Trip { Route = r, Left = t, Total = t, Out = true, Finds = new[] { FindText(a), FindText(b) } }; findA = a; findB = b; return true;
        }
        int findA, findB; static string FindText(int i) { string s = Data.Finds[i]; return s.Substring(s.IndexOf('|') + 1); }
        /// <summary>After TripBack: take one of the two finds (0 or 1). Returns the finds that were on offer.</summary>
        public string[] TakeFind(int i)
        {
            if (Trip is not { Back: true }) return Array.Empty<string>(); var had = Trip.Finds; string s = Data.Finds[i == 1 ? findB : findA]; int r = Trip.Route; Trip = null;
            switch (s.Substring(0, s.IndexOf('|')))
            {
                case "sand": Sand[(int)Data.Routes[r].Sand] += TripSand(r); break;
                case "glints": { double v = Math.Max(IncomePerSecond, 1) * 75; Earn(v); Emit(EvType.Paid, 0, 1, v); break; }
                case "warm": Warm = Math.Min(Warm + 180, 900); break;
                case "light": { int p = (int)Furthest; light[p] = Math.Min(Data.LightNeed[p], light[p] + Data.LightNeed[p] * .03); Lit(p); break; }
                case "orders": Letters = Math.Min(Letters + 240, 900); break;
                case "chain": Chain = ChainMax; break;
            }
            return had;
        }

        // ---------------------------------------------------------------- away
        public AwayReport Away(double seconds)
        {
            var r = new AwayReport { Choices = Array.Empty<string>() }; if (!(seconds > 0) || double.IsInfinity(seconds)) return r; r.Seconds = seconds; double t = r.Counted = Math.Min(seconds, AwayCap); if (Finale.On) return r;
            shopEarned = 0; int made = Pieces;
            for (int i = 0; i < 6; i++) { var p = People[i]; if (!p.Hired || p.Copy == null) continue; p.Seconds = SecondsFor(i); p.Skill = SkillFor(i); int n = (int)Math.Min(1e7, t / p.Seconds); if (n > 0) { Made(i, n); if (r.Best.Count < 6 && p.Copy != null) { var c = Copy(p.Copy); c.By = i + 1; c.Place = Place; c.Value = PersonPiece(i); c.Seed = Rnd(); r.Best.Add(c); } } }
            for (int i = 0; i < 7; i++) { merged[i] = 0; mergedN[i] = 0; } Earn(Trickle * t);
            if (Trip is { Out: true }) Trip.Left = Math.Max(.01, Trip.Left - seconds);
            r.Glints = shopEarned; r.Pieces = Pieces - made; LastAway = r;
            if (r.Pieces > 0 && t >= 60) { r.Choices = new[] { $"Sell the wonky ones to the pub as well: {Num.Short(r.Glints * .3)} more.", "Hang the lot where people can see it: more light here." }; Emit(EvType.AwayBack, n: r.Glints); Letter("away"); }
            return r;
        }
        public void TakeAway(int choice)
        {
            var r = LastAway; LastAway = null; if (r == null || r.Pieces <= 0) return;
            if (choice == 0) { Earn(r.Glints * .3); Emit(EvType.Paid, 0, r.Pieces, r.Glints * .3); }
            else { int p = (int)Furthest; light[p] = Math.Min(Data.LightNeed[p], light[p] + Data.LightNeed[p] * Math.Min(.08, r.Counted / 3600 * .02)); Lit(p); }
        }

        // ---------------------------------------------------------------- the ending
        public bool CanFinale => !Finale.On && !Ended && Opened[4] && LightOf(Place.Crater) >= 1 && GatherLevel >= (int)Kind.Moon;
        public void StartFinale()
        {
            if (!CanFinale) return; if (Place != Place.Crater) GoTo(Place.Crater); Kind = Kind.Moon; Finale = new FinaleState { On = true, Beat = -1 }; Regather(); Emit(EvType.FinaleBegin);
        }
        public void StartEndless() { if (!Ended || Endless) return; Endless = true; Finale = new FinaleState { Done = true, LetGo = true, Ready = true, Progress = 1, Beat = 7 }; Letter("endless.1"); Kind = BestKind(Place); Regather(); }
    }
}
