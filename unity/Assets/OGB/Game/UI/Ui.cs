using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;
using OGB.Rules;

namespace OGB
{
    /// <summary>Everything flat. This file: the panel, scaling, layers, focus ring, number popups, toasts, letters and the finale line. The rest of the class is in Hud, Wall, Rooms and Menu.</summary>
    public sealed partial class Ui : IUi
    {
        public static Ui I; public static Btn Holding; public static void Snd(string n, float v = 1) { try { G.Sound?.Play(n, v); } catch (Exception e) { Debug.LogException(e); } }
        PanelSettings panel; UIDocument doc; VisualElement root, safe, pops, sheets, notes, ring; float scale = 1, W = 1280, H = 720, setText = 1; int sw, sh; Rect sa; bool portrait, narrow, shorty; public float Wide => W; public float High => H; public PanelSettings Panel => panel; public VisualElement Root => root;
        /// <summary>Test pictures: pretend that the window has this size.</summary>
        public static Vector2Int Fake; static int SW => Fake.x > 0 ? Fake.x : Screen.width; static int SH => Fake.y > 0 ? Fake.y : Screen.height; static Rect SA => Fake.x > 0 ? new Rect(0, 0, Fake.x, Fake.y) : Screen.safeArea;
        public void TestNav(Vector2Int d) => MoveRing(d); public void TestFire() => cur?.Fire();
        View view = View.Work; bool started; float now, slowT;

        // ------------------------------------------------------------------ setting up
        public void Init()
        {
            I = this; Ink.MakeSurfaces(); var go = new GameObject("Ui"); UnityEngine.Object.DontDestroyOnLoad(go);
            var src = Resources.Load<PanelSettings>("UI/Panel"); panel = src ? UnityEngine.Object.Instantiate(src) : ScriptableObject.CreateInstance<PanelSettings>(); if (!panel.themeStyleSheet) panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("UI/Theme");
            panel.scaleMode = PanelScaleMode.ConstantPixelSize; panel.sortingOrder = 100; panel.clearColor = false; doc = go.AddComponent<UIDocument>(); doc.panelSettings = panel; root = doc.rootVisualElement; root.styleSheets.Add(Resources.Load<StyleSheet>("UI/OGB")); root.Cls("root").Dead(); root.focusable = false;
            pops = Ink.Div("layer"); safe = Ink.Div("layer"); sheets = Ink.Div("layer"); notes = Ink.Div("layer"); ring = Ink.Div("ring").See(false); root.With(pops, safe);
            BuildHud(); safe.Add(sheets); BuildWall(); BuildRooms(); safe.Add(notes); BuildNotes(); BuildTitle(); BuildMenu(); root.Add(ring); BuildPops();
            root.RegisterCallback<NavigationMoveEvent>(e => { e.StopPropagation(); root.panel.focusController.IgnoreEvent(e); }, TrickleDown.TrickleDown); root.RegisterCallback<NavigationSubmitEvent>(e => e.StopPropagation(), TrickleDown.TrickleDown);
            if (G.In != null) G.In.Changed += _ => Retell(); if (G.Prefs != null) G.Prefs.Changed += Prefs_; Prefs_(); Scale(true); ShowTitle(true); SetView(View.Work);
        }
        void Prefs_() { var p = G.Prefs; if (p == null || root == null) return; setText = p.TextSize; int k = p.TextSize < .93f ? 0 : p.TextSize < 1.1f ? 1 : p.TextSize < 1.3f ? 2 : 3; for (int i = 0; i < 4; i++) root.EnableInClassList("t" + i, i == k); root.EnableInClassList("calm", p.ReducedMotion); hud?.EnableInClassList("gone", titleOn || p.HideHud && started && !ModalOpen); root.EnableInClassList("bare", p.HideHud && (started || Script.Busy) && !ModalOpen); hudDirty = true; }

        /// <summary>One unit is one CSS pixel or Android dp, or more on big windows, so a thumb and a sofa both work.</summary>
        void Scale(bool force = false)
        {
            if (!force && sw == SW && sh == SH && sa == SA) return; sw = Mathf.Max(1, SW); sh = Mathf.Max(1, SH); sa = SA;
            float dpi = Screen.dpi, one = dpi <= 0 || !Web.On && !Application.isMobilePlatform ? 1 : Web.On ? dpi / 96 : dpi / 160; one = Mathf.Clamp(one, 1, 4);   // a desktop window goes by its size: what a desktop says about its dots is not to be trusted
            float lo = Mathf.Min(sw, sh);
            scale = Mathf.Max(Mathf.Min(sw / 1480f, sh / 830f), Mathf.Min(one, lo / 345f)); scale = Mathf.Max(scale, .3f); panel.scale = scale; W = sw / scale; H = sh / scale; portrait = sw < sh * .95f; narrow = W < 560; shorty = H < 500;
            root.EnableInClassList("portrait", portrait); root.EnableInClassList("landscape", !portrait); root.EnableInClassList("narrow", narrow); root.EnableInClassList("short", shorty); root.EnableInClassList("roomy", W > 900 && !portrait);
            var s = safe.style; s.left = sa.xMin / scale; s.right = Mathf.Max(0, (sw - sa.xMax) / scale); s.top = Mathf.Max(0, (sh - sa.yMax) / scale); s.bottom = sa.yMin / scale; foreach (var m in fullscreen) { m.style.paddingLeft = s.left; m.style.paddingRight = s.right; m.style.paddingTop = s.top; m.style.paddingBottom = s.bottom; } hudDirty = true; roomDirty = true;
        }
        readonly List<VisualElement> fullscreen = new();

        // ------------------------------------------------------------------ the contract
        /// <summary>True when a press there belongs to a button or a sheet and not to the glass. Screen pixels, origin bottom left.</summary>
        public bool Blocks(Vector2 screen) { if (root?.panel == null) return false; var e = root.panel.Pick(new Vector2(screen.x / scale, H - screen.y / scale)); return e != null && e != root; }
        public bool ModalOpen => menuOpen || awayOpen || creditsOn || creditsIn > 0 || view != View.Work && started;
        public void Command(string name)
        {
            switch (name)
            {
                case "pause": case "menu": OpenMenu("pause"); break;
                case "settings": case "controls": case "lab": case "letters": case "save": OpenMenu(name); break;
                case "resume": case "close": CloseMenu(); break;
                case "back": Back(); break;
                case "work": case "glass": Look(View.Work); break; case "wall": Look(View.Wall); break; case "shelf": Look(View.Shelf); break; case "door": Look(View.Door); break; case "pot": Look(View.Pot); break; case "window": Look(View.Window); break;
                case "next": Step(1); break; case "prev": Step(-1); break;
                case "title": ShowTitle(true); break; case "start": ShowTitle(false); break; case "credits": Credits(true); break; case "away": ShowAway(); break;
                case "new": Adopt(); ShowTitle(true); break; case "loaded": case "reload": case "adopt": Adopt(); break; case "show": hud.RemoveFromClassList("gone"); break; case "hide": hud.AddToClassList("gone"); break; case "hud": hud.EnableInClassList("gone", !hud.ClassListContains("gone")); break;
                default: if (name.StartsWith("section:") && int.TryParse(name[8..], out int s)) { Look(View.Wall); Section_(s); } else if (name.StartsWith("select:")) SelectUp(name[7..]); else if (name.StartsWith("tab:") && int.TryParse(name[4..], out int t)) { roomTab = t; roomDirty = true; } else if (name.StartsWith("letter:")) Letter(name[7..]); break;
            }
        }
        /// <summary>Another game is on the bench now: forget everything we were showing.</summary>
        void Adopt() { shownGlints = Q.Glints; notesQ.Clear(); toastQ.Clear(); styleQ.Clear(); styleT = 0; styleCard.See(false); HideNote(); CloseMenu(); Credits(false); finaleOn = finaleReady = false; endT = -1; endI = 0; creditsIn = orlaIn = finaleT = waitT = 0; if (finA > 0 || finText.text != "") finNext = ""; else finNext = null; selected = null; hudDirty = roomDirty = true; Retell(); }

        // ------------------------------------------------------------------ rooms
        /// <summary>Walks to another part of the workshop.</summary>
        public void Look(View v, int section = 0)
        {
            try { G.Stage?.Look(v, section); } catch (Exception e) { Debug.LogException(e); } if (v != view) Snd("page", .6f); SetView(v);
        }
        void SetView(View v) { view = v; tray.See(false); trayOf = -1; cur = null; roomDirty = hudDirty = true; safe.EnableInClassList("inroom", v != View.Work); safe.EnableInClassList("atwall", v == View.Wall); pops.See(v == View.Work); wall.See(v == View.Wall); room.See(v is View.Shelf or View.Door or View.Pot or View.Window); if (v == View.Wall) OpenWall(); if (v is not View.Work) { roomScroll.scrollOffset = Vector2.zero; } }
        static readonly View[] order = { View.Work, View.Wall, View.Shelf, View.Door, View.Pot, View.Window };
        void Step(int d) { int i = Array.IndexOf(order, view); if (i < 0) i = 0; for (int k = 0; k < order.Length; k++) { i = (i + d + order.Length) % order.Length; if (RoomOpen(order[i])) { Look(order[i]); return; } } }
        void Back()
        {
            if (creditsOn) { Credits(false); return; } if (menuOpen) { if (page != "pause" && fromPause) OpenMenu("pause"); else CloseMenu(); return; } if (awayOpen) return; if (tray.Seen()) { tray.See(false); trayOf = -1; ClearRing(); return; } if (cur != null && view == View.Work) { ClearRing(); return; } if (teaching != null) { teaching = null; roomDirty = true; return; } if (view != View.Work) { Look(View.Work); return; } if (note.Seen()) { HideNote(); return; } OpenMenu("pause");
        }

        // ------------------------------------------------------------------ focus: our own, so that a stick, arrows and Tab all walk the same way
        Btn cur; bool ringOn; float ringIdle; readonly List<Btn> stops = new(); Rect ringAt;
        static readonly List<VisualElement> walk = new();
        void Gather(VisualElement e) { if (e.resolvedStyle.display == DisplayStyle.None || e.resolvedStyle.opacity < .05f || e.resolvedStyle.visibility == Visibility.Hidden) return; if (e is Btn b && b.On) { var r = b.worldBound; if (r.width > 4 && r.height > 4) stops.Add(b); } int n = e.childCount; for (int i = 0; i < n; i++) Gather(e[i]); }
        VisualElement Active => creditsOn ? credits : awayOpen ? away : menuOpen ? menu : safe;
        void ClearRing() { cur = null; ringOn = false; ring.See(false); if (G.In != null) G.In.Captured = false; }
        void Focus(Btn b) { cur = b; ringOn = b != null; ringIdle = 0; if (b == null) { ClearRing(); return; } for (var p = b.parent; p != null; p = p.parent) if (p is ScrollView sv) { sv.ScrollTo(b); break; } }
        void MoveRing(Vector2Int d)
        {
            stops.Clear(); Gather(Active); if (stops.Count == 0) { ClearRing(); return; }
            if (cur == null || !stops.Contains(cur)) { Btn best = null; float bs = 1e9f; foreach (var b in stops) { float s = b.ClassListContains("first") ? -1 : b.worldBound.y * 2 + b.worldBound.x; if (view != View.Work && !menuOpen && !awayOpen && InHud(b)) s += 5000; if (s < bs) { bs = s; best = b; } } Focus(best); return; }
            var a = cur.worldBound; Btn to = null; float score = 1e9f; foreach (var b in stops) { if (b == cur) continue; var r = b.worldBound; float along, across; if (d.x != 0) { along = d.x > 0 ? r.xMin - a.xMax : a.xMin - r.xMax; float c = (r.center.x - a.center.x) * d.x; if (c < 4 || along < -Mathf.Min(a.width, r.width) * .6f) continue; across = Mathf.Max(0, Mathf.Max(r.yMin - a.yMax, a.yMin - r.yMax)) + Mathf.Abs(r.center.y - a.center.y) * .2f; } else { along = d.y < 0 ? r.yMin - a.yMax : a.yMin - r.yMax; float c = (r.center.y - a.center.y) * -d.y; if (c < 4 || along < -Mathf.Min(a.height, r.height) * .6f) continue; across = Mathf.Max(0, Mathf.Max(r.xMin - a.xMax, a.xMin - r.xMax)) + Mathf.Abs(r.center.x - a.center.x) * .2f; } float s = Mathf.Max(0, along) + across * 2.4f; if (s < score) { score = s; to = b; } }
            if (to != null) { Focus(to); Snd("tick", .35f); } else { ringIdle = 0; for (var p = cur.parent; p != null; p = p.parent) if (p is ScrollView sv && d.y != 0) { sv.scrollOffset += new Vector2(0, -d.y * 70); break; } }
        }
        void Tabbed(int d) { stops.Clear(); Gather(Active); if (stops.Count == 0) return; int i = cur == null ? -1 : stops.IndexOf(cur); Focus(stops[((i < 0 ? d > 0 ? 0 : -1 : i + d) % stops.Count + stops.Count) % stops.Count]); }
        bool InHud(VisualElement e) { for (; e != null; e = e.parent) if (e == hud) return true; return false; }
        void Hands(float dt)
        {
            var q = G.In; if (q == null) return; bool typing = menuOpen && field != null && field.panel != null && root.panel.focusController.focusedElement is VisualElement fe && (fe == field || field.Contains(fe)); if (typing) { if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) field.Blur(); return; }
            var kb = Keyboard.current; var gp = Gamepad.current; bool work = view == View.Work && !menuOpen && !awayOpen && !creditsOn; if ((q.Last is Device.Mouse or Device.Touch) && q.Any && ringOn) ClearRing();
            // a press on nothing: back to the glass, or, at the wall, the tool that hangs there
            if (view != View.Work && started && !menuOpen && !awayOpen && !creditsOn && q.Any && q.PointerDown && (q.Last is Device.Mouse or Device.Touch) && !Blocks(q.Pointer)) { if (view == View.Wall) TouchWall(q.Pointer); else Look(View.Work); }
            if (kb != null && kb.tabKey.wasPressedThisFrame) Tabbed(kb.shiftKey.isPressed ? -1 : 1);
            if (q.Nav != Vector2Int.zero && !finaleOn) { bool keys = q.Last == Device.Keys; if (!work || cur != null || keys && q.Nav.y != 0 || !keys && gp != null && gp.dpad.ReadValue().sqrMagnitude > .2f) MoveRing(q.Nav); }
            bool confirm = q.Confirm || !work && kb != null && kb.spaceKey.wasPressedThisFrame || work && cur != null && kb != null && kb.spaceKey.wasPressedThisFrame;
            if (confirm && creditsOn) { if (creditsT > 3) Credits(false); }
            else if (confirm && cur != null && cur.panel != null) { if (cur.Hold > 0) { cur.Press(true); keyHold = cur; } else { var c = cur; c.Fire(); ringIdle = 0; } } else if (confirm && work && note.Seen()) HideNote(); else if (confirm && !work) MoveRing(Vector2Int.zero);
            if (keyHold != null && !(kb != null && (kb.spaceKey.isPressed || kb.enterKey.isPressed || kb.numpadEnterKey.isPressed) || gp != null && gp.buttonSouth.isPressed)) { keyHold.Press(false); keyHold = null; }
            if (q.Back) Back(); else if (q.Menu) { if (menuOpen) CloseMenu(); else OpenMenu("pause"); }
            if (!menuOpen && !awayOpen && !creditsOn && !finaleOn && started) { if (q.Next) Step(1); else if (q.Prev) Step(-1); if (view == View.Work) WorkKeys(q); else if (view == View.Wall) WallKeys(q); else if (q.Digit > 0) RoomKeys(q); if (view != View.Work && Mathf.Abs(q.Scroll) > .001f && q.Last == Device.Pad) roomScroll.scrollOffset -= new Vector2(0, q.Scroll * 60); } else if (menuOpen && q.Last == Device.Pad && Mathf.Abs(q.Scroll) > .001f) menuScroll.scrollOffset -= new Vector2(0, q.Scroll * 60);
            if (ringOn) { ringIdle += dt; if (work && ringIdle > 7) ClearRing(); if (cur != null && (cur.panel == null || !cur.On)) { if (cur.panel == null) cur = null; if (!work) { stops.Clear(); } } }
            bool cap = ringOn && cur != null && work; if (q.Captured != cap) q.Captured = cap;
        }
        Btn keyHold;
        void DrawRing(float dt)
        {
            bool on = ringOn && cur != null && cur.panel != null; if (ring.Seen() != on) { ring.See(on); if (on) ringAt = cur.worldBound; } if (!on) return; var r = cur.worldBound; if (!(r.width > 1)) return; if (!(ringAt.width > 1)) ringAt = r; float k = G.Calm ? 1 : 1 - Mathf.Exp(-dt * 26); ringAt = new Rect(Vector2.Lerp(ringAt.position, r.position, k), Vector2.Lerp(ringAt.size, r.size, k)); var s = ring.style; s.left = ringAt.x - 5; s.top = ringAt.y - 5; s.width = ringAt.width + 10; s.height = ringAt.height + 10; ring.BringToFront();
        }

        // ------------------------------------------------------------------ every frame
        public void Frame(float dt)
        {
            if (root == null) return; now += dt; Scale(); if (G.Stage != null && G.Stage.View != view && G.Stage.View != View.Away) SetView(G.Stage.View);
            Hands(dt); if (Holding != null && !Holding.Tick(dt)) Holding = null; slowT -= dt; bool slow = slowT <= 0; if (slow) slowT = .2f;
            FrameHud(dt, slow); if (view == View.Wall) FrameWall(dt, slow); else if (view != View.Work) FrameRoom(dt, slow); FrameNotes(dt); FramePops(dt); FrameMenu(dt); FrameFinale(dt); DrawRing(dt);
        }

        public void On(in Ev e)
        {
            switch (e.Type)
            {
                case EvType.BlowStart: if (!started) ShowTitle(false); break;
                case EvType.LetGo: hudDirty = true; Money(e.N, e.A == 1 ? 1.35f : 1, e.A == 1 ? Ink.Hot : Ink.Chalk, G.Glass != null ? G.Glass.HotCentre : default); if (note.Seen() && noteAge > (portrait || shorty ? 2.5f : 5) + noteText.text.Length * (portrait || shorty ? .03f : .045f)) HideNote(); if (e.A == 1 && Q.Chain > 1) chainKick = 1; break;
                case EvType.Burst: hudDirty = true; Money(e.N, 1, new Color(1, .86f, .6f), G.Glass != null ? G.Glass.HotCentre : default); break;
                case EvType.Paid: paid += e.N; if (e.B > 0) paidN += e.B; moneyKick = Mathf.Max(moneyKick, .35f); break;
                case EvType.PersonMade: hudDirty = true; break;
                case EvType.NewStyle: StyleCard(e.A, e.P); roomDirty = true; break;
                case EvType.OrderFilled: if (toastQ.Count == 0 && view == View.Work) Toast(string.IsNullOrEmpty(e.Text) ? "Order filled." : e.Text + " is delighted."); orderKick = e.A; orderKickT = 1; hudDirty = roomDirty = true; break;
                case EvType.OrderNew: hudDirty = roomDirty = true; break;
                case EvType.Bought: hudDirty = roomDirty = true; wallDirty = true; break;
                case EvType.Hung: case EvType.Light: hudDirty = true; if (e.Type == EvType.Light) lightKick = 1; break;
                case EvType.CanOpen: hudDirty = roomDirty = true; Toast(Words2.Place((Place)Mathf.Min(4, e.A)) + ": the way is open."); navKick = (int)View.Window; break;
                case EvType.PlaceOpened: hudDirty = roomDirty = true; Big(Words2.Place((Place)Mathf.Clamp(e.A, 0, 4))); break;
                case EvType.TripBack: hudDirty = roomDirty = true; Toast("The cart is back."); navKick = (int)View.Door; break;
                case EvType.CanRemelt: hudDirty = roomDirty = true; navKick = (int)View.Pot; break;
                case EvType.Remelted: hudDirty = roomDirty = wallDirty = true; shownGlints = Q.Glints; Look(View.Work); break;
                case EvType.Letter: Letter(e.Text); break;
                case EvType.FinaleBegin: finaleOn = true; finaleReady = false; endT = -1; finaleT = 0; Look(View.Work); HideNote(); notesQ.Clear(); break;
                case EvType.FinaleBeat: finaleOn = true; FinaleLine("finale." + e.A); break;
                case EvType.FinaleReady: finaleOn = finaleReady = true; FinaleSay("Let go."); break;
                case EvType.FinaleLetGo: finaleReady = false; FinaleSay(""); endT = 0; endI = 0; break;
                case EvType.Credits: finaleReady = false; if (endT < 0) { FinaleSay(Words2.Letter("end.orla").text); creditsIn = 6; } else { orlaIn = 5.5f; creditsIn = 12; } break;
                case EvType.AwayBack: ShowAway(); break;
            }
        }

        // ------------------------------------------------------------------ numbers in the air: pooled, and near ones grow into one
        struct PopS { public Label L; public Vector3 At; public Vector2 Off; public float T, Life, Size; public double V; public bool On; }
        PopS[] pop = new PopS[16]; double paid; int paidN; float paidT; VisualElement toasts; readonly List<(Label l, float t)> toast = new(); readonly Stack<Label> spare = new(); Label big; float bigT; VisualElement styleCard; Pic styleArt; Label styleName, styleLine; float styleT; Piece styleP; readonly Queue<(int, Piece)> styleQ = new();
        void BuildPops()
        {
            for (int i = 0; i < pop.Length; i++) { var l = Ink.Txt("", "pop disp").See(false); pops.Add(l); pop[i].L = l; } toasts = Ink.Div("toasts"); feed = Ink.Div("feed", toasts); safe.Add(feed); big = Ink.Txt("", "big disp").See(false); safe.Add(big);
            styleArt = new Pic((p, r) => Icons.Piece(p, styleP, r), 58); styleName = Ink.Txt("", "t-l disp wrap"); styleLine = Ink.Txt("", "t-s dim wrap"); styleCard = new Btn("stylecard", () => styleT = Mathf.Min(styleT, .25f), styleArt, Ink.Div("grow", Ink.Txt("New in the Style Book", "t-xs brass bold"), styleName, styleLine)) { Sound = "tick" }; styleCard.Slated().See(false); feed.Add(styleCard);
        }
        void Money(double v, float size, Color c, Vector3 at)
        {
            if (v <= 0) return; for (int i = 0; i < pop.Length; i++) if (pop[i].On && pop[i].V > 0 && pop[i].T < .5f && (pop[i].At - at).sqrMagnitude < 4) { pop[i].V += v; pop[i].Size = Mathf.Max(pop[i].Size, size) * 1.04f; pop[i].T *= .5f; pop[i].L.text = "+" + Num.Short(pop[i].V); return; }
            int k = Slot(); pop[k].V = v; Launch(k, at, "+" + Num.Short(v), size, c); moneyKick = 1;
        }
        int Slot() { int k = 0; float old = -1; for (int i = 0; i < pop.Length; i++) { if (!pop[i].On) return i; if (pop[i].T > old) { old = pop[i].T; k = i; } } return k; }
        void Launch(int k, Vector3 at, string t, float size, Color c) { ref var p = ref pop[k]; p.On = true; p.At = at; p.T = 0; p.Life = 1.5f + size * .25f; p.Size = size; p.Off = default; p.L.text = t; p.L.style.color = c; p.L.See(true); }
        public void Pop(Vector3 world, string text, float size, Color c)
        {
            if (string.IsNullOrEmpty(text) || root == null) return; int k = Slot(); pop[k].V = 0; Launch(k, world, text, Mathf.Clamp(size <= 0 ? 1 : size, .6f, 2.4f), c); float lift = 0; for (int i = 0; i < pop.Length; i++) if (i != k && pop[i].On && pop[i].T < .7f && (pop[i].At - world).sqrMagnitude < 9) lift += 30; pop[k].Off = new Vector2(0, -lift);
        }
        void FramePops(float dt)
        {
            var cam = G.Stage?.Cam; float calm = G.Calm ? .25f : 1; for (int i = 0; i < pop.Length; i++) { ref var p = ref pop[i]; if (!p.On) continue; p.T += dt; if (p.T > p.Life) { p.On = false; p.L.See(false); continue; } Vector3 v = cam ? cam.WorldToViewportPoint(p.At) : new Vector3(.5f, .5f, 1); if (v.z < 0) v = new Vector3(.5f, .6f, 1); float k = p.T / p.Life, x = Mathf.Clamp(v.x * W, 60, W - 60), y = Mathf.Clamp((1 - v.y) * H, 90, H - 60) - (1 - Mathf.Pow(1 - k, 3)) * 74 * calm - 34; float pin = G.Calm ? 1 : 1 + .45f * Mathf.Exp(-p.T * 11) * Mathf.Cos(p.T * 22); p.L.style.translate = new Translate(x + p.Off.x, y + p.Off.y); p.L.style.scale = new Scale(Vector3.one * p.Size * pin); p.L.style.opacity = Mathf.Clamp01((1 - k) * 3); }
            for (int i = toast.Count - 1; i >= 0; i--) { var (l, t) = toast[i]; t -= dt; toast[i] = (l, t); l.style.opacity = Mathf.Clamp01(t * 3); if (t <= 0) { toasts.Remove(l); toast.RemoveAt(i); spare.Push(l); } }
            if (bigT > 0) { bigT -= dt; big.style.opacity = Mathf.Clamp01(bigT) * Mathf.Clamp01((4 - bigT) * 2); if (bigT <= 0) big.See(false); }
            // one card at a time, never over a panel; on a small screen everything takes turns
            bool tight = portrait || shorty, noted = portrait && noteWant; if (toastQ.Count > 0 && toast.Count < (tight || view != View.Work ? 1 : 2) && !(tight && styleT > 0 && !Busy_) && !(noted && !Busy_)) ShowToast(toastQ.Dequeue());
            if (styleT > 0) { if (Busy_) styleCard.See(false); else { styleCard.See(true); styleT -= dt; if (styleQ.Count > 0 && styleT > 1.2f) styleT -= dt; styleCard.style.opacity = Mathf.Clamp01(styleT * 3); styleCard.style.translate = new Translate(G.Calm ? 0 : (1 - Mathf.Clamp01((4.2f - styleT) * 5)) * 40, 0); if (styleT <= 0) styleCard.See(false); } } else if (styleQ.Count > 0 && !Busy_ && !noted && !(tight && toast.Count > 0)) { var (a, b) = styleQ.Dequeue(); ShowStyle(a, b); }
            // what the helpers earned arrives in one lump every second, by the counter
            if (paid > 0 && (paidT -= dt) <= 0) { if (paidN > 0) { drip.Say("+" + Num.Short(paid)); dripT = 1.1f; } paid = 0; paidN = 0; paidT = 1; }
        }
        public void Toast(string text)
        {
            if (string.IsNullOrEmpty(text) || toasts == null || finaleOn) return; if (menuOpen) { menuSub.Say(text); menuSub.See(true); return; } if (portrait && view == View.Wall) return; foreach (var (l0, _) in toast) if ((l0.userData as string) == text) return; if (toastQ.Contains(text)) return; if (toastQ.Count > 1) toastQ.Dequeue(); toastQ.Enqueue(text);
        }
        readonly Queue<string> toastQ = new(); VisualElement feed;
        /// <summary>Something else has the player's eyes: a panel, the wall, the menu. Letters and cards wait for it to close.</summary>
        bool Busy_ => view != View.Work || menuOpen || awayOpen || creditsOn || titleOn || finaleOn;
        void ShowToast(string text)
        {
            var l = spare.Count > 0 ? spare.Pop() : Ink.Txt("", "toast t-s wrap").Chalked(); l.Say(text); toasts.Add(l); l.style.opacity = 0; toast.Add((l, 2f + text.Length * .04f));
        }
        void Big(string text) { big.Say(text); big.See(true); bigT = 4; }
        void StyleCard(int i, Piece p) { if (p != null && Q.Style(i) != null) Q.Keep(i, p); if (finaleOn) return; if (styleQ.Count > 2) styleQ.Dequeue(); styleQ.Enqueue((i, p)); }
        void ShowStyle(int i, Piece p) { var d = Q.Style(i); if (d == null) return; styleP = p; styleName.Say(d.Name); styleLine.Say(d.Line); styleArt.MarkDirtyRepaint(); styleCard.style.opacity = 0; styleCard.See(true); styleT = 4.2f; }

        // ------------------------------------------------------------------ letters: paper that slides in and never asks to be dealt with
        Btn note; Label noteHead, noteText; float noteAge, noteX = 1; bool noteWant; readonly Queue<string> notesQ = new(); VisualElement fin; Label finText; bool finaleOn, finaleReady; float finaleT, finA; string finNext; float finHold;
        void BuildNotes()
        {
            noteHead = Ink.Txt("", "t-s hand notehead"); noteText = Ink.Txt("", "t-m wrap notetext"); note = new Btn("note", () => HideNote(), noteHead, noteText, Ink.Txt("carry on blowing, it will keep", "t-xs notefoot")) { Sound = "paper" }; note.Papery().See(false); notes.Add(note);
            finText = Ink.Txt("", "fintext disp wrap"); fin = Ink.Div("fin", finText).See(false); notes.Add(fin);
        }
        void Letter(string key) { if (string.IsNullOrEmpty(key)) return; if (key == "end.orla") return; if (key.StartsWith("finale.")) { FinaleLine(key); return; } if (!Words2.Has(key)) return; if (notesQ.Count < 6 && !notesQ.Contains(key)) notesQ.Enqueue(key); }
        void ShowNote(string key) { var (who, text) = Words2.Letter(key); noteHead.Say(who); noteHead.See(!string.IsNullOrEmpty(who)); noteText.Say(text); note.See(true); noteWant = true; noteAge = 0; noteX = 1; }
        void HideNote() { noteWant = false; }
        void FrameNotes(float dt)
        {
            if (!note.Seen()) { if (notesQ.Count > 0 && !Busy_ && !(portrait && (styleT > 0 || toast.Count > 0))) ShowNote(notesQ.Dequeue()); return; } var vis = root.ClassListContains("bare") || Busy_ && !finaleOn || portrait && styleT > 0 ? Visibility.Hidden : Visibility.Visible; if (note.style.visibility != vis) note.style.visibility = vis; if (vis == Visibility.Hidden) return; noteAge += dt; if (noteAge > 9 + noteText.text.Length * .06f && (notesQ.Count > 0 || noteAge > 26 || portrait && styleQ.Count + toastQ.Count > 0)) noteWant = false;
            noteX = Mathf.MoveTowards(noteX, noteWant ? 0 : 1, dt * (G.Calm ? 100 : 3.2f)); float k = noteX * noteX; if (portrait) note.style.translate = new Translate(0, k * -24); else note.style.translate = new Translate(k * 460, 0); note.style.rotate = new Rotate(-1.1f + k * 5); note.style.opacity = Mathf.Clamp01((1 - noteX) * 3); if (!noteWant && noteX >= 1) note.See(false);
        }

        // ------------------------------------------------------------------ the last breath: one line at a time, then two words
        void FinaleLine(string key) { if (!Words2.Has(key)) return; if (finaleReady || endT >= 0) return; FinaleSay(Words2.Letter(key).text); }
        void FinaleSay(string t) { if (finNext == null && (finText.userData as string) == t && finA > .1f) return; finNext = t; }
        float endT = -1, creditsIn, orlaIn, waitT; int endI; static readonly float[] endAt = { .6f, 3.3f, 7.6f, 9.9f, 12.3f, 14.7f, 17.3f };   // in step with Stage/Finale.cs
        void FrameFinale(float dt)
        {
            if (!finaleOn && finNext == null && finA <= 0) { if (fin.Seen()) fin.See(false); if (!creditsOn && hud.ClassListContains("quiet")) hud.RemoveFromClassList("quiet"); return; } hud.EnableInClassList("quiet", finaleOn || creditsOn); if (!fin.Seen()) fin.See(true); finaleT += dt;
            // the moon goes up: a line for every place its light crosses, then Orla, then the credits
            if (endT >= 0) { endT += dt; if (endI < Words.Ending.Length && endT > endAt[Mathf.Min(endI, 6)]) FinaleSay(Words.Ending[endI++]); } if (orlaIn > 0 && (orlaIn -= dt) <= 0) FinaleSay(Words2.Letter("end.orla").text); if (creditsIn > 1.5f && creditsIn - dt <= 1.5f) FinaleSay(""); if (creditsIn > 0 && (creditsIn -= dt) <= 0) { finaleOn = false; endT = -1; FinaleSay(""); Credits(true); }
            if (finaleOn && !finaleReady && endT < 0 && creditsIn <= 0) { waitT = Q.FinaleHeld ? 0 : waitT + dt; if (waitT > 2.5f && finaleT > 3) { FinaleSay(Words.FinaleWaiting); waitT = -6; } }
            if (finNext != null) { finA -= dt * 2.2f; if (finA <= 0) { finText.Say(finNext); finText.EnableInClassList("letgo", finaleReady); finNext = null; finA = 0; finHold = 0; } } else if (finText.text != "") { finHold += dt; finA = Mathf.Min(1, finA + dt * 1.4f); if (!finaleReady && finHold > (orlaIn <= 0 && creditsIn > 0 ? 9 : endT >= 0 ? endI == 7 ? 2.6f : 1.2f : 3.5f + finText.text.Length * .07f)) { finA -= dt * 2.4f; if (finA <= 0) finText.Say(""); } } else finA = 0; float a = Mathf.Clamp01(finA) * (finaleReady && !G.Calm ? .8f + .2f * Mathf.Sin(now * 2.4f) : 1); finText.style.opacity = a;
        }
    }
}
