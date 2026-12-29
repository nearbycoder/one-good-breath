using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using OGB.Rules;

namespace OGB
{
    /// <summary>A number whose digits roll like the wheels of a counter.</summary>
    public sealed class Roll : VisualElement
    {
        static readonly string[] cache = new string[128]; static string Of(char c) => c < 128 ? cache[c] ??= c.ToString() : c.ToString();
        sealed class Cell { public VisualElement Box; public Label A, B; public char C = ' '; public float T = 1; }
        readonly List<Cell> cells = new(); readonly float size; string was = "";
        public Roll(float px) { size = px; this.Dead().Cls("roll"); style.height = px * 1.16f; }
        static float Wide(char c) => c is '.' or ',' or ' ' or '-' ? .3f : c is 'M' or 'm' or 'w' or 'W' ? .92f : c is '1' ? .5f : c is >= '0' and <= '9' ? .62f : .64f;
        public void Set(string s, float mul)
        {
            if (s == was && mul == lastMul) return; was = s; lastMul = mul; style.height = size * mul * 1.16f; while (cells.Count < s.Length) { var c = new Cell { Box = Ink.Div("rollcell"), A = Ink.Txt("", "disp rolltext"), B = Ink.Txt("", "disp rolltext") }; c.Box.With(c.A, c.B); Insert(0, c.Box); cells.Insert(0, c); }
            while (cells.Count > s.Length) { Remove(cells[0].Box); cells.RemoveAt(0); }
            for (int i = 0; i < s.Length; i++) { var c = cells[i]; c.Box.style.height = size * mul * 1.16f; c.Box.style.width = Wide(s[i]) * size * mul; c.A.style.fontSize = c.B.style.fontSize = size * mul; if (c.C == s[i]) continue; c.B.text = c.A.text; c.A.text = Of(s[i]); c.C = s[i]; c.T = G.Calm ? 1 : 0; Place(c); }
        }
        float lastMul; public void Tick(float dt) { for (int i = 0; i < cells.Count; i++) { var c = cells[i]; if (c.T >= 1) continue; c.T = Mathf.Min(1, c.T + dt * 7); Place(c); } }
        void Place(Cell c) { float k = 1 - (1 - c.T) * (1 - c.T); c.A.style.translate = new Translate(0, Length.Percent((1 - k) * -100)); c.B.style.translate = new Translate(0, Length.Percent(k * 100)); c.B.style.opacity = 1 - k; }
    }

    public sealed partial class Ui
    {
        VisualElement hud, money, soonBox, dials, navs, orders, tray, trayRow, title; Roll roll; Pic coin, chain, lamp; Label drip, lampName, lampPct, chainText, kindName, hint; Btn lampBtn, pauseBtn, kindL, kindR; float dripT, moneyKick, chainKick, lightKick, lampShown, lampFrom = -1, rollT, orderKickT; int orderKick = -1, navKick = -1, trayOf = -1; double shownGlints; bool hudDirty = true; float navPulse;
        sealed class Dial { public Btn B; public Pic P; public Label L; public int Kind; }
        sealed class Tag { public Btn B; public Pic P, Bar; public Label Name, Price; public UpgradeDef D; public float K; public bool Can; }
        sealed class Face { public Btn B; public Pic P, Tick; public Label Text, Pay; public bool Match; public string Who; }
        sealed class NavB { public Btn B; public Pic P; public Label L; public View V; public Pic Dot; }
        readonly Dial[] dial = new Dial[4]; readonly Tag[] soon = new Tag[3]; readonly List<Face> faces = new(); readonly List<NavB> nav = new();

        void BuildHud()
        {
            hud = Ink.Div("layer hud"); safe.Add(hud);
            coin = new Pic((p, r) => { Icons.Star(p, r.center, r.width * .5f, Ink.Brass); Icons.Star(p, r.center + new Vector2(r.width * .28f, -r.width * .28f), r.width * .16f, Ink.Hot); }, 24); roll = new Roll(28); drip = Ink.Txt("", "t-s good drip bold"); chain = new Pic(DrawChain, 132, 12); chainText = Ink.Txt("", "t-xs dim");
            money = Ink.Div("money", Ink.Div("row purse", coin, roll), Ink.Div("row chainrow", chain, chainText), drip).Plated(); hud.Add(money);
            lamp = new Pic(DrawLamp, 26, 36); lampName = Ink.Txt("", "t-xs"); lampPct = Ink.Txt("", "t-m disp"); lampBtn = new Btn("lamp", () => Look(view == View.Window ? View.Work : View.Window), lamp, Ink.Div("lamptext", lampPct, lampName)).Plated(); hud.Add(lampBtn);
            pauseBtn = new Btn("round pausebtn", () => OpenMenu("pause"), new Pic("gear", 24)).Plated(); hud.Add(pauseBtn);
            orders = Ink.Div("orders"); hud.Add(orders);
            soonBox = Ink.Div("soon"); hud.Add(soonBox); for (int i = 0; i < soon.Length; i++) { var t = new Tag(); soon[i] = t; t.P = new Pic("", 24); t.Bar = new Pic((p, r) => ChalkBar(p, r, t.K, t.Can), 0) { }; t.Bar.Cls("soonbar"); t.Name = Ink.Txt("", "t-s soonname"); t.Price = Ink.Txt("", "t-s hand price"); t.B = new Btn("soontag", () => BuySoon(t), Ink.Div("row", t.P, Ink.Div("grow", t.Name, Ink.Div("row", CoinSmall(), t.Price))), t.Bar).Chalked(); t.B.See(false); soonBox.Add(t.B); }
            dials = Ink.Div("dials"); hud.Add(dials); string[] cap = { "Shape", "Skin", "Colour", "Mix" }; for (int i = 0; i < 4; i++) { int k = i; var d = new Dial { Kind = i, P = new Pic("", 30), L = Ink.Txt("", "t-xs diallabel") }; d.B = new Btn("dial", () => Tray(k), Ink.Txt(cap[i], "t-xs dim dialcap"), d.P, d.L).Chalked(); d.B.See(false); dial[i] = d; }
            kindName = Ink.Txt("", "t-s kindname"); kindL = new Btn("kindstep", () => StepKind(-1), new Pic("left", 22)); kindR = new Btn("kindstep", () => StepKind(1), new Pic("right", 22)); kindPic = new Pic("", 30); kindBox = Ink.Div("kind", kindL, Ink.Div("kindmid", kindPic, kindName), kindR).Chalked(); kindBox.See(false); dials.Add(kindBox); for (int i = 0; i < 4; i++) dials.Add(dial[i].B);
            tray = Ink.Div("tray").Slated().See(false); trayRow = Ink.Div("trayrow"); trayText = Ink.Txt("", "t-s wrap dim traytext"); tray.With(trayRow, trayText); hud.Add(tray); tray.pickingMode = PickingMode.Position;
            navs = Ink.Div("navs"); hud.Add(navs); void N(View v, string icon, string name) { var n = new NavB { V = v, P = new Pic(icon, 24), L = Ink.Txt(name, "t-xs"), Dot = new Pic((p, r) => { p.fillColor = Ink.Ember; p.BeginPath(); p.Arc(r.center, r.width * .5f, 0, 360); p.Fill(); }, 10) }; n.Dot.Cls("dot").See(false); n.B = new Btn("nav", () => Look(view == v ? View.Work : v), n.P, n.L, n.Dot).Chalked(); n.B.See(false); navs.Add(n.B); nav.Add(n); }
            N(View.Work, "gather", "Glass"); N(View.Wall, "wall", "Tools"); N(View.Shelf, "shelf", "Styles"); N(View.Door, "door", "People"); N(View.Pot, "pot", "The Pot"); N(View.Window, "window", "Places");
            hint = Ink.Txt("", "t-m hinttext wrap").Plated(); hintBox = Ink.Div("hintbox", hint); hud.Add(hintBox);
        }
        Pic kindPic; VisualElement kindBox, hintBox; Label trayText;
        static Pic CoinSmall(float s = 13) { var c = new Pic("glint", s, Ink.Brass); c.style.marginRight = 4; return c; }
        static void ChalkBar(Painter2D p, Rect r, float k, bool full) { p.lineCap = LineCap.Round; float y = r.center.y, a = r.xMin + 3, b = r.xMax - 3; p.lineWidth = 3; p.strokeColor = Ink.Chalk.A(.18f); p.BeginPath(); p.MoveTo(new(a, y)); p.LineTo(new(b, y)); p.Stroke(); if (k <= .01f) return; p.strokeColor = full ? Ink.Brass : Ink.Chalk.A(.85f); p.BeginPath(); p.MoveTo(new(a, y)); p.LineTo(new(Mathf.Lerp(a, b, k), y)); p.Stroke(); }

        void DrawChain(Painter2D p, Rect r) { int n = Q.ChainMax, c = Q.Chain; if (c <= 0) return; float s = Mathf.Min(r.height, r.width / n); for (int i = 0; i < n; i++) { var at = new Vector2(r.xMin + s * (i + .5f), r.center.y); float q = s * .34f * (i == c - 1 ? 1 + chainKick * .5f : 1); p.lineWidth = i < c ? 2.6f : 1.2f; p.strokeColor = i < c ? Color.Lerp(Ink.Brass, Ink.Hot, i / (float)n) : Ink.Chalk.A(.25f); p.BeginPath(); p.Arc(at, q, 0, 360); p.ClosePath(); p.Stroke(); } }
        /// <summary>A lantern that fills with light from the bottom.</summary>
        void DrawLamp(Painter2D p, Rect r)
        {
            float w = r.width, h = r.height, x = r.xMin, y = r.yMin; Vector2 V(float a, float b) => new(x + a * w, y + b * h); float k = lampShown; float top = .28f, bot = .84f, l = Mathf.Lerp(bot, top, k); float Edge(float t) => Mathf.Lerp(.12f, .22f, Mathf.InverseLerp(bot, top, t));
            if (k > .004f) { var c = Color.Lerp(Ink.Ember, Ink.Hot, k); p.fillColor = c.A(.25f + .25f * lightKick); p.BeginPath(); p.Arc(V(.5f, (l + bot) / 2), w * (.3f + .28f * k), 0, 360); p.Fill(); p.fillColor = c.A(.92f); p.BeginPath(); p.MoveTo(V(Edge(bot), bot)); p.LineTo(V(1 - Edge(bot), bot)); p.LineTo(V(1 - Edge(l), l)); p.LineTo(V(Edge(l), l)); p.ClosePath(); p.Fill(); }
            p.strokeColor = Ink.Chalk; p.lineWidth = 2; p.lineJoin = LineJoin.Round; p.lineCap = LineCap.Round; p.BeginPath(); p.MoveTo(V(.22f, top)); p.LineTo(V(.12f, bot)); p.LineTo(V(.88f, bot)); p.LineTo(V(.78f, top)); p.ClosePath(); p.Stroke(); p.BeginPath(); p.MoveTo(V(.1f, .94f)); p.LineTo(V(.9f, .94f)); p.Stroke(); p.BeginPath(); p.MoveTo(V(.22f, top)); p.LineTo(V(.36f, .16f)); p.LineTo(V(.64f, .16f)); p.LineTo(V(.78f, top)); p.Stroke(); p.BeginPath(); p.Arc(V(.5f, .1f), w * .12f, 180, 360); p.Stroke();
            p.strokeColor = Ink.Chalk.A(.4f); p.lineWidth = 1.4f; p.BeginPath(); p.MoveTo(V(.5f, top)); p.LineTo(V(.5f, bot)); p.Stroke();
        }

        // ------------------------------------------------------------------ what the hands may change
        void BuySoon(Tag t) { if (t.D == null) return; if (Q.Buy(t.D.Id)) { hudDirty = true; Said(t.D); } else { selected = t.D.Id; Look(View.Wall); } }
        void Said(UpgradeDef d) { if (d.Verb) Toast(d.Does); }
        void StepKind(int d) { if (Q.StepKind(d)) { Snd("tick"); hudDirty = true; } }
        static string DialIcon(int k) => k switch { 0 => "shape." + Q.Shape, 1 => "skin." + Q.Skin, 2 => "colour." + Q.Colour, _ => Q.Mix.HasValue ? "colour." + Q.Mix.Value : "mix" };
        static string DialName(int k) => k switch { 0 => Data.ShapeNames[(int)Q.Shape], 1 => Data.SkinNames[(int)Q.Skin], 2 => Data.ColourNames[(int)Q.Colour], _ => Q.Mix.HasValue ? Data.ColourNames[(int)Q.Mix.Value] : "None" };
        /// <summary>The choices of one dial, laid out on a slate above it.</summary>
        void Tray(int k)
        {
            if (trayOf == k && tray.Seen()) { tray.See(false); trayOf = -1; return; } trayOf = k; trayRow.Clear(); string line = ""; int n = k switch { 0 => 7, 1 => 6, _ => 7 };
            for (int i = k == 3 ? -1 : 0; i < n; i++)
            {
                int j = i; bool have = j < 0 || k switch { 0 => Q.Has((Shape)j), 1 => Q.Has((Skin)j), _ => Q.Has((Colour)j) && (k != 3 || (Colour)j != Q.Colour) }; if (!have) continue; bool on = j < 0 ? !Q.Mix.HasValue : k switch { 0 => (int)Q.Shape == j, 1 => (int)Q.Skin == j, 2 => (int)Q.Colour == j, _ => Q.Mix.HasValue && (int)Q.Mix.Value == j };
                string icon = j < 0 ? "cross" : k switch { 0 => "shape." + (Shape)j, 1 => "skin." + (Skin)j, _ => "colour." + (Colour)j }, name = j < 0 ? "None" : k switch { 0 => Data.ShapeNames[j], 1 => Data.SkinNames[j], _ => Data.ColourNames[j] };
                var b = new Btn("opt" + (on ? " on first" : ""), () => { Turn_(k, j); }, new Pic(icon, 36), Ink.Txt(name, "t-xs")); if (on) line = Q.Does(k, j); trayRow.Add(b);
            }
            trayText.Say(line); trayText.See(line != ""); tray.See(true); if (ringOn) tray.schedule.Execute(() => { if (tray.Seen() && ringOn) foreach (var e in trayRow.Children()) if (e is Btn b && b.ClassListContains("on")) Focus(b); }).ExecuteLater(50);
        }
        void Turn_(int k, int j) { Q.Turn(k, j); Snd(k == 2 || k == 3 ? "colour" : "dial"); hudDirty = true; int t = trayOf; trayOf = -1; Tray(t); trayIdle = 0; if (ringOn) foreach (var e in trayRow.Children()) if (e is Btn b && b.ClassListContains("on")) Focus(b); }
        float trayIdle;
        void CycleDial(int k) { int n = k == 1 ? 6 : 7, c = k == 0 ? (int)Q.Shape : k == 1 ? (int)Q.Skin : (int)Q.Colour; for (int i = 1; i < n; i++) { int j = (c + i) % n; if (k == 0 ? Q.Has((Shape)j) : k == 1 ? Q.Has((Skin)j) : Q.Has((Colour)j)) { Q.Turn(k, j); Snd("dial"); hudDirty = true; Toast(k == 0 ? Data.ShapeNames[j] : k == 1 ? Data.SkinNames[j] : Data.ColourNames[j]); return; } } }
        void WorkKeys(Inp q)
        {
            if (q.Digit is >= 1 and <= 3) CycleDial(q.Digit - 1); else if (q.Digit == 4) StepKind(-1); else if (q.Digit == 5) StepKind(1);
            if (q.Alt) { Tag best = null; foreach (var t in soon) if (t.B.Seen() && t.Can) { best = t; break; } if (best != null) BuySoon(best); else Look(View.Wall); }
            if (q.Info && dial[0].B.Seen()) { CycleDial(0); }
        }

        // ------------------------------------------------------------------ keeping it true
        void Retell() { hudDirty = true; roomDirty = true; if (titleHint != null) TellTitle(); if (menuOpen) Page(page); }
        bool RoomOpen(View v) => v switch { View.Work => true, View.Wall => Q.Bought > 0 || Q.Glints >= 8 || Q.Earned, View.Shelf => Q.StylesFound > 0, View.Door => Q.AnyPeople || Q.OrdersOn, View.Pot => Q.CanRemelt || Q.Remelts > 0, View.Window => Q.Many || Q.CanOpenNext, _ => false };
        void Refresh()
        {
            hudDirty = false; if (!Q.Up) return; bool work = view == View.Work;
            // dials come one by one, when there is something to choose
            bool sh = Q.Owned(0) > 1, sk = Q.Owned(1) > 1, co = Q.Owned(2) > 1; bool[] on = { sh, sk, co, Q.HasMix }; for (int i = 0; i < 4; i++) { dial[i].B.See(on[i]); if (on[i]) { dial[i].P.Set(DialIcon(i)); dial[i].L.Say(DialName(i)); dial[i].B.EnableInClassList("on", trayOf == i); } }
            kindBox.See(Q.Kinds > 1); kindPic.Set("kind." + Q.Kind); kindName.Say(Data.Kinds[(int)Q.Kind].Name); kindL.On = Q.CanStep(-1); kindR.On = Q.CanStep(1);
            foreach (var n in nav) { bool see = RoomOpen(n.V) && !(n.V == View.Work && work); n.B.See(see); n.B.EnableInClassList("on", n.V == view); if (n.V == view && navKick == (int)n.V) navKick = -1; bool dot = n.V != view && (n.V == View.Wall ? Q.AnyAffordable : n.V == View.Door ? Q.TripBack : n.V == View.Pot ? Q.CanRemelt : n.V == View.Window && Q.CanOpenNext); n.Dot.See(dot); }
            RefreshSoon(); RefreshOrders(); lampName.Say(Words2.Place(Q.Place)); chain.MarkDirtyRepaint(); chainText.Say(Q.Chain > 1 ? "x" + Q.Chain : "");
        }
        void RefreshSoon()
        {
            var l = Q.Soon(3); int max = shorty || portrait ? 2 : 3; if (W > 520 && portrait) max = 3; for (int i = 0; i < soon.Length; i++) { var t = soon[i]; var d = l != null && i < l.Count && i < max ? l[i] : null; t.D = d; t.B.See(d != null); if (d == null) continue; t.P.Set(d.Id); int lv = Q.Level(d.Id); t.Name.Say(d.Max > 1 && lv > 0 ? d.Name + " " + (lv + 1) : d.Name); t.Price.Say(Num.Short(Q.Price(d.Id))); Afford(t); }
        }
        void Afford(Tag t) { double p = Q.Price(t.D.Id), g = Q.Glints; float k = p <= 0 ? 1 : (float)Math.Min(1, g / p); bool can = Q.CanBuy(t.D.Id); if (Mathf.Abs(k - t.K) > .004f || can != t.Can) { t.K = k; if (can && !t.Can) Snd("chalk", .35f); t.Can = can; t.B.EnableInClassList("can", can); t.Bar.MarkDirtyRepaint(); } }
        void RefreshOrders()
        {
            var o = Q.Orders; int n = o?.Count ?? 0; orders.See(Q.OrdersOn && n > 0 && view == View.Work); while (faces.Count < n) { int k = faces.Count; var f = new Face(); f.P = new Pic("", 34); f.Tick = new Pic("tick", 18, Ink.Good); f.Tick.Cls("facetick"); f.Text = Ink.Txt("", "t-xs wrap facetext"); f.B = new Btn("face", () => { roomTab = 1; Look(View.Door); }, Ink.Div("facepic", f.P, f.Tick), f.Text).Chalked(); orders.Add(f.B); faces.Add(f); }
            for (int i = 0; i < faces.Count; i++) { var f = faces[i]; bool on = i < n && o[i] != null && i < (narrow || shorty ? 3 : 4); f.B.See(on); if (!on) continue; if (f.Who != o[i].Who) { f.Who = o[i].Who; f.P.Set("face." + f.Who); } f.Text.Say(string.IsNullOrEmpty(o[i].Want) ? o[i].Text : o[i].Want); bool m = Q.Matches(i); f.Tick.See(m); f.B.EnableInClassList("match", m); if (m && !f.Match) Snd("tick", .4f); f.Match = m; }
        }
        void FrameHud(float dt, bool slow)
        {
            if (!Q.Up) return; double g = Q.Glints; if (Math.Abs(g - shownGlints) > 1e-9) { double k = 1 - Math.Exp(-dt * 9); shownGlints += (g - shownGlints) * k; if (Math.Abs(g - shownGlints) < Math.Max(.05, g * .0008)) shownGlints = g; } if (double.IsNaN(shownGlints)) shownGlints = g;
            if ((rollT -= dt) <= 0) { rollT = .07f; roll.Set(Num.Short(shownGlints < 10000 ? Math.Floor(shownGlints + 1e-6) : shownGlints), narrow || shorty ? .88f : 1); } roll.Tick(dt); if (moneyKick > 0) { moneyKick = Mathf.Max(0, moneyKick - dt * 4); float s = G.Calm ? 1 : 1 + .22f * moneyKick; coin.style.scale = new Scale(new Vector3(s, s, 1)); coin.style.rotate = new Rotate(G.Calm ? 0 : moneyKick * 40); }
            if (dripT > 0) { dripT -= dt; drip.style.opacity = Mathf.Clamp01(dripT * 2); } if (chainKick > 0) { chainKick = Mathf.Max(0, chainKick - dt * 4); chain.MarkDirtyRepaint(); }
            float l = Q.LightShown; lampShown = Mathf.MoveTowards(lampShown, l, dt * .5f); lightKick = Mathf.Max(0, lightKick - dt * 2); if (Mathf.Abs(lampShown - lampFrom) > .002f || lightKick > 0 && slow) { lampFrom = lampShown; lamp.MarkDirtyRepaint(); lampPct.Say(Mathf.FloorToInt(l * 100 + .01f) + "%"); }
            if (hudDirty) Refresh(); else if (slow) { foreach (var t in soon) if (t.D != null) Afford(t); if ((++slowN & 3) == 0) hudDirty = true; }
            if (orderKickT > 0) { orderKickT -= dt; if (orderKick >= 0 && orderKick < faces.Count) { float s = 1 + .16f * Mathf.Max(0, orderKickT) * (G.Calm ? 0 : 1); faces[orderKick].B.style.scale = new Scale(new Vector3(s, s, 1)); } }
            if (navKick >= 0) { navPulse += dt; foreach (var n in nav) if ((int)n.V == navKick) { float s = G.Calm ? 1 : 1 + .06f * Mathf.Sin(navPulse * 5); n.B.style.scale = new Scale(new Vector3(s, s, 1)); if (!n.B.ClassListContains("kick")) n.B.AddToClassList("kick"); } else Calm(n); } else foreach (var n in nav) Calm(n);
            static void Calm(NavB n) { if (n.B.ClassListContains("kick")) { n.B.RemoveFromClassList("kick"); n.B.style.scale = StyleKeyword.Null; } }
            safe.EnableInClassList("trayopen", tray.Seen()); if (tray.Seen()) { trayIdle += dt; var ph = Q.Phase; if (trayIdle > 1.2f && ph == Phase.Blowing && !ringOn) { tray.See(false); trayOf = -1; hudDirty = true; } } else trayIdle = 0;
            Hints(dt); FrameTitle(dt); Cue();
        }
        // ------------------------------------------------------------------ for eyes and ears that want to be told: the moment to let go, drawn round the glass
        Pic cue; float cueR;
        void Cue()
        {
            var b = Q.Blob; bool on = G.Prefs != null && G.Prefs.ColourCues && started && view == View.Work && !finaleOn && !menuOpen && b != null && b.Phase == Phase.Blowing && G.Stage?.Cam && G.Glass != null; if (cue == null) { if (!on) return; cue = new Pic(DrawCue); cue.Cls("cue"); hud.Insert(0, cue); } cue.See(on); if (!on) return;
            var cam = G.Stage.Cam; var c = G.Glass.HotCentre; var v = cam.WorldToViewportPoint(c); var e = cam.WorldToViewportPoint(c + cam.transform.up * G.Glass.HotRadius); cueR = Mathf.Clamp(Mathf.Abs(e.y - v.y) * H + 24, 44, Mathf.Min(W, H) * .42f); float s = cueR * 2 + 40; cue.style.width = cue.style.height = s; cue.style.translate = new Translate(v.x * W - safe.resolvedStyle.left - s / 2, (1 - v.y) * H - safe.resolvedStyle.top - s / 2); cue.MarkDirtyRepaint();
        }
        void DrawCue(Painter2D p, Rect r)
        {
            var b = Q.Blob; if (b == null) return; const float a0 = 130, span = 280; float At(float s) => a0 + span * Mathf.Clamp01(s / Mathf.Max(.1f, b.SingBurst)); void Arc(float from, float to, float w, Color c) { if (to - from < .5f) return; p.lineWidth = w; p.strokeColor = c; p.BeginPath(); p.Arc(r.center, cueR, from, to); p.Stroke(); } p.lineCap = LineCap.Round; bool now_ = b.Sing >= b.SingLow && b.Sing <= b.SingHigh;
            Arc(a0, a0 + span, 3, Ink.Chalk.A(.2f)); Arc(At(b.SingLow), At(b.SingHigh), 9, Ink.Good.A(now_ ? 1 : .55f)); Arc(a0, At(b.Sing), 4, now_ ? Ink.Good : b.Sing > b.SingHigh ? Ink.Ember : Ink.Chalk); if (now_) Icons.Draw(p, "tick", new Rect(r.center.x - 17, r.center.y - cueR - 17, 34, 34), Ink.Good);
        }
        int slowN;

        // ------------------------------------------------------------------ the few words of advice there are, each once
        float hintT, hintAge; int hintBit = -1;
        void Hints(float dt)
        {
            if (!started || finaleOn || view != View.Work || menuOpen || (portrait || shorty) && note.Seen()) { hint.See(false); return; } if (hintBit >= 0) hint.See(true); int seen = G.Prefs?.Seen ?? 0; var b = Q.Blob; if (hintBit >= 0) { hintAge += dt; bool done = hintBit switch { 0 => b != null && b.Phase == Phase.LettingGo, 1 => b != null && Mathf.Abs(b.Spin) > 3.4f && hintAge > 1.5f, 2 => Q.Bought > 0, 3 => hintAge > 9, _ => true }; if (done || hintAge > 25) { if (G.Prefs != null) { G.Prefs.Seen |= 1 << hintBit; if (done) G.Prefs.Save(); } hintBit = -1; hint.See(false); } return; }
            hintT += dt; if (b == null) return; int w = -1; if ((seen & 1) == 0 && b.Phase == Phase.Blowing && b.Sing > .8f) w = 0; else if ((seen & 1) != 0 && (seen & 2) == 0 && b.Phase == Phase.Blowing && Q.Made >= 1) w = 1; else if ((seen & 4) == 0 && Q.Bought == 0 && Q.AnyAffordable) w = 2; else if ((seen & 8) == 0 && Q.Owned(0) > 1) w = 3; if (w < 0) return; hintBit = w; hintAge = 0;
            bool touch = G.In == null || G.In.Last is Device.Touch or Device.Mouse, pad = G.In != null && G.In.Last == Device.Pad; hint.Say(w switch { 0 => "It is singing. Let go.", 1 => touch ? "Slide sideways while you hold, to keep it turning." : pad ? "Left stick, to keep it turning." : "A and D, to keep it turning.", 2 => touch ? G.In != null && G.In.Last == Device.Touch ? "That chalk tag is for you. Tap it." : "That chalk tag is for you. Click it." : pad ? "X buys the tag you can afford." : "F buys the tag you can afford.", _ => "Shapes change how it blows. Swap whenever you like." }); hint.See(true); hint.style.opacity = 1;
        }

        // ------------------------------------------------------------------ the title, over the live scene
        Label titleHint, titleSub; Pic logoRing; VisualElement logo; float titleA; bool titleOn; VisualElement titleGlyph; Pic glyph;
        void BuildTitle()
        {
            var art = Resources.Load<Texture2D>("UI/logo"); logo = Ink.Div("logo"); if (art) logo.style.backgroundImage = Background.FromTexture2D(art); else { logoRing = new Pic(DrawO, 0); logoRing.Cls("logo-o"); logo.With(Ink.Div("row logorow", logoRing, Ink.Txt("ne Good", "disp logo1")), Ink.Txt("Breath", "disp logo2")); }
            title = Ink.Div("title", Ink.Div("titletop", logo, Ink.Txt(Words.Tagline, "t-m titlesub wrap")));
            titleHint = Ink.Txt("Hold to blow", "disp titlehint"); titleSub = Ink.Txt("", "t-s dim titlewhat"); glyph = new Pic(DrawHold, 54); title.Add(Ink.Div("titlefoot", glyph, titleHint, titleSub)); title.Add(new Btn("round pausebtn", () => OpenMenu("pause"), new Pic("gear", 24)).Plated()); safe.Add(title);
        }
        /// <summary>The O of One is a ring of hot glass, and it swells a little, like everything here.</summary>
        void DrawO(Painter2D p, Rect r) { float s = r.width, k = .5f + .5f * Mathf.Sin(now * 1.3f), q = s * (.35f + .02f * k); var c = r.center + new Vector2(0, s * .02f); for (int i = 4; i > 0; i--) { p.strokeColor = Ink.Ember.A(.07f + .02f * k); p.lineWidth = s * (.13f + i * .07f); p.BeginPath(); p.Arc(c, q, 0, 360); p.ClosePath(); p.Stroke(); } p.strokeColor = Ink.Ember; p.lineWidth = s * .17f; p.BeginPath(); p.Arc(c, q, 0, 360); p.ClosePath(); p.Stroke(); p.strokeColor = Ink.Hot; p.lineWidth = s * .09f; p.BeginPath(); p.Arc(c, q * 1.01f, 0, 360); p.ClosePath(); p.Stroke(); p.strokeColor = Color.white.A(.8f); p.lineCap = LineCap.Round; p.lineWidth = s * .035f; p.BeginPath(); p.Arc(c, q * 1.06f, 200, 262); p.Stroke(); }
        void DrawHold(Painter2D p, Rect r)
        {
            var c = r.center; float s = r.width, k = (now * .5f) % 1; p.strokeColor = Ink.Hot.A((1 - k) * .9f); p.lineWidth = 2.4f; p.BeginPath(); p.Arc(c, s * (.2f + .28f * k), 0, 360); p.ClosePath(); p.Stroke(); p.strokeColor = Ink.Chalk; p.lineWidth = 2.4f; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; p.fillColor = Ink.Chalk;
            switch (G.In?.Last ?? Device.Mouse)
            {
                case Device.Keys: p.BeginPath(); p.MoveTo(c + new Vector2(-s * .24f, -s * .08f)); p.LineTo(c + new Vector2(s * .24f, -s * .08f)); p.LineTo(c + new Vector2(s * .24f, s * .12f)); p.LineTo(c + new Vector2(-s * .24f, s * .12f)); p.ClosePath(); p.Stroke(); break;
                case Device.Pad: p.BeginPath(); p.Arc(c, s * .16f, 0, 360); p.ClosePath(); p.Fill(); p.strokeColor = Ink.Night; p.BeginPath(); p.MoveTo(c + new Vector2(-s * .06f, s * .08f)); p.LineTo(c + new Vector2(0, -s * .09f)); p.LineTo(c + new Vector2(s * .06f, s * .08f)); p.Stroke(); break;
                case Device.Mouse: p.BeginPath(); p.Arc(c + new Vector2(0, -s * .06f), s * .12f, 180, 360); p.LineTo(c + new Vector2(s * .12f, s * .1f)); p.Arc(c + new Vector2(0, s * .08f), s * .12f, 0, 180); p.ClosePath(); p.Stroke(); p.BeginPath(); p.MoveTo(c + new Vector2(0, -s * .16f)); p.LineTo(c + new Vector2(0, -s * .02f)); p.Stroke(); break;
                default: p.BeginPath(); p.Arc(c, s * .11f, 0, 360); p.ClosePath(); p.Fill(); break;
            }
        }
        void TellTitle() { var d = G.In?.Last ?? Device.Mouse; if (Web.Phone || Application.isMobilePlatform) d = d == Device.Mouse ? Device.Touch : d; titleSub.Say(d switch { Device.Keys => "the space bar will do", Device.Pad => "A, or the right trigger", Device.Touch => "anywhere, with whichever thumb is free", _ => "anywhere, with the mouse button, or the space bar" }); }
        void ShowTitle(bool on) { started = !on; titleOn = on; hud.EnableInClassList("gone", on); if (on) { title.See(true); TellTitle(); titleA = 1; title.style.opacity = 1; } else { shownGlints = Q.Glints; Prefs_(); } }
        void FrameTitle(float dt) { if (!title.Seen()) return; if (!titleOn) { titleA -= dt * 1.6f; title.style.opacity = Mathf.Max(0, titleA); if (titleA <= 0) title.See(false); return; } logoRing?.MarkDirtyRepaint(); glyph.MarkDirtyRepaint(); }
    }
}
