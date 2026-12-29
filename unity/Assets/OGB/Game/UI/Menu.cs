using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using OGB.Rules;

namespace OGB
{
    /// <summary>Pause, settings, controls, the Graphics lab, old letters, moving a save, and the credits.</summary>
    public sealed partial class Ui
    {
        VisualElement menu, menuCard, menuFoot; ScrollView menuScroll; Label menuTitle, menuSub; Btn menuBack; bool menuOpen, fromPause; string page = "pause"; TextField field; float menuA; Label fps; float fpsT; int fpsN;
        static readonly string[] tiers = { "Low", "Medium", "High", "Ultra" };

        void BuildMenu()
        {
            menuTitle = Ink.Txt("", "t-xl disp"); menuSub = Ink.Txt("", "t-s dim wrap"); menuBack = new Btn("round", () => Back(), new Pic("back", 24)); menuScroll = new ScrollView(ScrollViewMode.Vertical).Cls("menuscroll"); menuFoot = Ink.Div("menufoot"); menuCard = Ink.Div("menucard", Ink.Div("row menuhead", menuBack, Ink.Div("grow", menuTitle, menuSub)), menuScroll, menuFoot).Slated(); menuCard.pickingMode = PickingMode.Position;
            menu = Ink.Div("layer full menu", menuCard).See(false); menu.pickingMode = PickingMode.Position; fullscreen.Add(menu); root.Add(menu); menu.RegisterCallback<PointerUpEvent>(e => { if (e.target == menu) CloseMenu(); }); fps = Ink.Txt("", "t-xs dim fps").See(false); root.Add(fps); BuildCredits();
        }
        void OpenMenu(string p) { if (creditsOn) Credits(false); fromPause = menuOpen && page == "pause" || p == "pause" || fromPause && menuOpen; if (!menuOpen) { menuA = 0; G.In?.Release(); } menuOpen = true; menu.See(true); hud.RemoveFromClassList("gone"); if (titleOn) hud.AddToClassList("gone"); if (page != p) menuScroll.scrollOffset = Vector2.zero; cur = null; Page(p); Snd("page", .7f); }
        void CloseMenu() { if (!menuOpen) return; menuOpen = fromPause = false; menu.See(false); field = null; ClearRing(); Prefs_(); G.Prefs?.Save(); Save.Write(); }
        void FrameMenu(float dt)
        {
            FrameAway(dt); FrameCredits(dt); if (menuOpen && menuA < 1) { menuA = G.Calm ? 1 : Mathf.Min(1, menuA + dt * 6); menuCard.style.opacity = menuA; menuCard.style.translate = new Translate(0, (1 - menuA) * 18); }
            bool f = G.Prefs != null && G.Prefs.ShowFps; fps.See(f); if (f) { fpsN++; fpsT += Time.unscaledDeltaTime; if (fpsT > .5f) { fps.text = Mathf.RoundToInt(fpsN / fpsT) + " fps"; fpsN = 0; fpsT = 0; } }
        }
        void Page(string p)
        {
            page = p; var at = menuScroll.scrollOffset; string keep = cur?.name; menuScroll.Clear(); menuFoot.Clear(); menuSub.Say(""); field = null; var c = menuScroll.contentContainer; menuCard.EnableInClassList("small", p == "pause");
            switch (p) { case "settings": Settings(c); break; case "controls": Controls_(c); break; case "lab": Lab(c); break; case "letters": Letters(c); break; case "save": Saves(c); break; default: page = "pause"; Pause(c); break; }
            menuSub.See(menuSub.text != ""); menuFoot.See(menuFoot.childCount > 0); menuScroll.schedule.Execute(() => menuScroll.scrollOffset = at); if (!string.IsNullOrEmpty(keep)) { var b = menuCard.Q<Btn>(keep); if (b != null) cur = b; }
        }
        void Pause(VisualElement c)
        {
            menuTitle.Say(titleOn ? Words.Title : "Paused"); menuSub.Say(titleOn ? Words.Tagline : "The glass will wait."); void Row(string icon, string text, string cls, Action a) { var b = Named(new Btn("menubtn " + cls, a, new Pic(icon, 26, cls.Contains("buy") ? Ink.Brown : Ink.Chalk), Ink.Txt(text, "t-l disp" + (cls.Contains("buy") ? " dark" : ""))), "m-" + icon); if (cls.Contains("buy")) b.Brassy(); c.Add(b); }
            Row("gather", Words.T("continue"), "buy first", CloseMenu); Row("gear", Words.T("settings"), "", () => OpenMenu("settings")); Row("letter", "Letters", "", () => OpenMenu("letters")); Row("mix", Words.SettingNames["lab"], "", () => OpenMenu("lab")); Row("tools", Words.SettingNames["controls"], "", () => OpenMenu("controls")); Row("copybook", "Your save", "", () => OpenMenu("save")); Row("song", Words.T("credits"), "", () => { CloseMenu(); Credits(true); });
#if UNITY_STANDALONE
            Row("door", Words.T("quit"), "", () => { Save.Write(true); Application.Quit(); });
#endif
            menuFoot.Add(Ink.Txt(Words.Tips[Mathf.Abs((int)(now * 7)) % Words.Tips.Length], "t-s hand wrap grow tip"));
        }

        // ------------------------------------------------------------------ rows
        VisualElement Line(string name, string sub, params VisualElement[] right) => Ink.Div("setting", Ink.Div("grow", Ink.Txt(name, "t-m"), string.IsNullOrEmpty(sub) ? null : Ink.Txt(sub, "t-xs dim wrap")), Ink.Div("row", right));
        static string Sn(string k) => Words.SettingNames.TryGetValue(k, out var s) ? s : k; static string Sl(string k) => Words.SettingLines.TryGetValue(k, out var s) ? s : "";
        VisualElement Switch(string id, string name, string sub, Func<bool> get, Action<bool> set)
        {
            Pic pic = null; pic = new Pic((p, r) => { bool on = get(); float y = r.center.y, h = r.height * .36f, a = r.xMin + h + 2, b = r.xMax - h - 2; p.lineCap = LineCap.Round; p.lineWidth = h * 2; p.strokeColor = on ? Ink.Brass : Ink.Chalk.A(.2f); p.BeginPath(); p.MoveTo(new(a, y)); p.LineTo(new(b, y)); p.Stroke(); p.fillColor = on ? Ink.Hot : Ink.Dim; p.BeginPath(); p.Arc(new(on ? b : a, y), h * .82f, 0, 360); p.Fill(); }, 58, 34); Label word = Ink.Txt(get() ? "On" : "Off", "t-s dim onoff");
            return Named(new Btn("setting", () => { set(!get()); word.text = get() ? "On" : "Off"; pic.MarkDirtyRepaint(); }, Ink.Div("grow", Ink.Txt(name, "t-m"), string.IsNullOrEmpty(sub) ? null : Ink.Txt(sub, "t-xs dim wrap")), word, pic) { Sound = "tick" }, "sw-" + id);
        }
        VisualElement Slide(string id, string name, string sub, Func<float> get, Action<float> set)
        {
            var bar = new Pic((p, r) => { float v = Mathf.Clamp01(get()), w = r.width / 10; for (int i = 0; i < 10; i++) { bool on = i < Mathf.RoundToInt(v * 10); float h = r.height * (.3f + .06f * i); p.fillColor = on ? Color.Lerp(Ink.Brass, Ink.Hot, i / 10f) : Ink.Chalk.A(.18f); p.BeginPath(); float x = r.xMin + i * w + 1.5f, y = r.yMax - 3; p.MoveTo(new(x, y)); p.LineTo(new(x + w - 3, y)); p.LineTo(new(x + w - 3, y - h)); p.LineTo(new(x, y - h)); p.ClosePath(); p.Fill(); } }, 96, 34);
            void Go(int d) { set(Mathf.Clamp01(Mathf.Round(get() * 10 + d) / 10)); bar.MarkDirtyRepaint(); Snd("tick"); } return Line(name, sub, Named(new Btn("step", () => Go(-1), new Pic("left", 22)) { Sound = "" }, "dn-" + id), bar, Named(new Btn("step", () => Go(1), new Pic("right", 22)) { Sound = "" }, "up-" + id));
        }
        VisualElement Pick(string id, string name, string sub, Func<string> get, Action<int> step) { var l = Ink.Txt(get(), "t-m pickval"); void Go(int d) { step(d); l.text = get(); } return Line(name, sub, Named(new Btn("step", () => Go(-1), new Pic("left", 22)), "dn-" + id), l, Named(new Btn("step", () => Go(1), new Pic("right", 22)), "up-" + id)); }

        void Settings(VisualElement c)
        {
            menuTitle.Say(Words.T("settings")); var p = G.Prefs; if (p == null) return; c.Add(Head("Sound")); c.Add(Slide("master", Sn("master"), "", () => p.Master, v => { p.Master = v; p.Mute = false; p.Apply(); })); c.Add(Slide("music", Sn("music"), "", () => p.Music, v => { p.Music = v; p.Apply(); })); c.Add(Slide("sfx", Sn("sfx"), "", () => p.Sfx, v => { p.Sfx = v; p.Apply(); }));
            c.Add(Head("Hands")); c.Add(Switch("assist", Sn("assist"), Sl("assist"), () => p.LetGoForMe, v => { p.LetGoForMe = v; p.Apply(); })); c.Add(Switch("toggle", Sn("toggle"), Sl("toggle"), () => p.HoldToggle, v => { p.HoldToggle = v; p.Apply(); }));
            c.Add(Head("Eyes")); c.Add(Pick("text", Sn("text"), "", () => p.TextSize < .93f ? "Small" : p.TextSize < 1.1f ? "Usual" : p.TextSize < 1.3f ? "Large" : "Larger", d => { float[] s = { .85f, 1, 1.2f, 1.4f }; int i = p.TextSize < .93f ? 0 : p.TextSize < 1.1f ? 1 : p.TextSize < 1.3f ? 2 : 3; p.TextSize = s[Mathf.Clamp(i + d, 0, 3)]; p.Apply(); }));
            c.Add(Switch("motion", Sn("motion"), Sl("motion"), () => p.ReducedMotion, v => { p.ReducedMotion = v; p.Apply(); })); c.Add(Slide("shake", Sn("shake"), Sl("shake"), () => p.Shake, v => { p.Shake = v; p.Apply(); })); c.Add(Switch("flash", Sn("flash"), Sl("flash"), () => p.Flashes, v => { p.Flashes = v; p.Apply(); })); c.Add(Switch("cues", Sn("cues"), Sl("cues"), () => p.ColourCues, v => { p.ColourCues = v; p.Apply(); }));
            c.Add(Head("Picture")); c.Add(Tier_()); c.Add(Pick("cap", "Frames a second", "Fewer is cooler, in the literal sense.", () => p.FrameCap == 0 ? "As the screen" : p.FrameCap.ToString(), d => { int[] f = { 0, 30, 60, 120 }; int i = Mathf.Max(0, Array.IndexOf(f, p.FrameCap)); p.FrameCap = f[(i + d + 4) % 4]; p.Apply(); }));
            if (!Application.isMobilePlatform) c.Add(Switch("full", Sn("fullscreen"), "", () => Screen.fullScreen, v => { if (Web.On) Screen.fullScreen = v; else if (v) Screen.SetResolution(Display.main.systemWidth, Display.main.systemHeight, FullScreenMode.FullScreenWindow); else Screen.SetResolution(Mathf.Min(1600, Display.main.systemWidth * 3 / 4), Mathf.Min(900, Display.main.systemHeight * 3 / 4), FullScreenMode.Windowed); }));
            c.Add(Switch("hud", "Hide everything flat", "For pictures. Escape brings this menu back.", () => p.HideHud, v => { p.HideHud = v; p.Apply(); })); c.Add(Switch("fps", "Count the frames", "", () => p.ShowFps, v => { p.ShowFps = v; p.Apply(); }));
            menuFoot.Add(Named(new Btn("quiet", () => { p.Reset(); Page("settings"); }, new Pic("refund", 18), Ink.Txt("As it came out of the box", "t-s")), "setreset"));
        }
        VisualElement Tier_() { var p = G.Prefs; return Pick("tier", Sn("quality"), Sl("quality"), () => p.Tier < 0 ? "Chosen: " + tiers[Mathf.Clamp(G.Gfx?.Tier ?? 2, 0, 3)] : tiers[p.Tier], d => { p.Tier = Mathf.Clamp(p.Tier + d, -1, 3); p.Apply(); }); }

        void Lab(VisualElement c)
        {
            menuTitle.Say(Sn("lab")); menuSub.Say(Sl("lab")); c.Add(Tier_()); for (int i = 1; i <= 12; i++) { int n = i; string name = Words.TechNames[i - 1]; c.Add(Switch("tech" + i, i.ToString("00") + "  " + name, Words.TechLines[i - 1], () => G.Prefs != null ? G.Prefs.Tech(n) : G.Gfx?.Tech(n) ?? true, v => { G.Prefs?.SetTech(n, v); if (G.Gfx != null && G.Gfx.Tech(n) != v) G.Gfx.SetTech(n, v); })); }
            menuFoot.Add(Named(new Btn("quiet", () => { menuPeek = !menuPeek; menuCard.EnableInClassList("peek", menuPeek); }, new Pic("window", 18), Ink.Txt("Move aside", "t-s")), "peek")); menuFoot.Add(Named(new Btn("quiet", () => { if (G.Prefs != null) { G.Prefs.Lab = 0xFFF; G.Prefs.Apply(); } Page("lab"); }, new Pic("refund", 18), Ink.Txt("All of them on", "t-s")), "labreset"));
        }
        bool menuPeek;

        void Controls_(VisualElement c)
        {
            menuTitle.Say(Sn("controls")); menuSub.Say("Everything works on everything."); string[] h = { "Mouse", "Keyboard", "Gamepad", "Touch" }; void Block(string what, params string[] by) { var b = Ink.Div("ctrl", Ink.Txt(what, "t-m disp")); for (int i = 0; i < 4; i++) b.Add(Ink.Div("ctrlrow" + ((int)(G.In?.Last ?? Device.Mouse) == i ? " now" : ""), Ink.Txt(h[i], "t-xs dim ctrldev"), Ink.Txt(by[i], "t-s wrap grow"))); c.Add(b); }
            foreach (var r in Words.Controls) if (r.Length > 4) Block(r[0], r[1], r[2], r[3], r[4]);
            Block("Shape, skin, colour", "The chalk squares", "1, 2, 3", "D-pad, then A. Or Y for the shape", "The chalk squares"); Block("Smaller or larger glass", "The two arrows", "4 and 5", "D-pad, then A", "The two arrows"); Block("Buy the nearest thing", "The chalk tag", "F", "X", "The chalk tag"); Block("Walk about the workshop", "The signs at the edge", "Q and E", "LB and RB", "The signs at the edge"); Block("Pause, and back", "The cog, or the cross", "P. Escape goes back", "Start. B goes back", "The cog, or the cross");
        }

        void Letters(VisualElement c)
        {
            menuTitle.Say("Letters"); int n = 0; var got = Q.LettersSeen; for (int i = got.Count - 1; i >= 0; i--) { if (!Words2.Has(got[i])) continue; var (who, text) = Words2.Letter(got[i]); c.Add(Ink.Div("oldletter", Ink.Txt(text, "t-m wrap ink"), string.IsNullOrEmpty(who) ? null : Ink.Txt(who, "t-s hand ink notehead")).Papery()); n++; } menuSub.Say(n == 0 ? "Nobody has written yet." : n == 1 ? "One so far." : n + " so far, newest first.");
        }

        void Saves(VisualElement c)
        {
            menuTitle.Say("Your save"); menuSub.Say("The game saves by itself. This is for carrying it somewhere else."); c.Add(Named(new Btn("setting", () => { Web.Copy(Save.Export()); Toast(Words.T("save.copied")); }, new Pic("copy", 28), Ink.Div("grow", Ink.Txt(Sn("export"), "t-m"), Ink.Txt(Sl("export"), "t-xs dim wrap"))), "s-copy")); c.Add(Named(new Btn("setting", () => { Web.Download("one-good-breath-save.txt", Save.Export()); Toast("Written to a file."); }, new Pic("letter", 28), Ink.Div("grow", Ink.Txt("Save it to a file", "t-m"), Ink.Txt("one-good-breath-save.txt", "t-xs dim wrap"))), "s-file")); c.Add(Named(new Btn("setting", () => Web.Paste(), new Pic("copybook", 28), Ink.Div("grow", Ink.Txt(Sn("import"), "t-m"), Ink.Txt(Sl("import"), "t-xs dim wrap"))), "s-paste")); if (Web.On) c.Add(Named(new Btn("setting", () => Web.PickFile(), new Pic("shelf", 28), Ink.Div("grow", Ink.Txt("Open a save file", "t-m"), Ink.Txt(Sl("import"), "t-xs dim wrap"))), "s-open"));
            field = new TextField { multiline = false, isDelayed = false }; field.Cls("field"); field.textEdition.placeholder = "or paste the long line here"; var f = field; c.Add(f); c.Add(Named(new Btn("quiet", () => { var bad = Save.Import(f.value); Toast(bad ?? Words.T("save.pasted")); if (bad == null) CloseMenu(); }, new Pic("tick", 18), Ink.Txt("Use that line", "t-s")), "s-use"));
            c.Add(Head(Sn("reset"))); c.Add(Ink.Txt(Words.T("reset.ask"), "t-s wrap dim pad")); c.Add(Named(new Btn("danger hold", () => { CloseMenu(); Main.I?.NewGame(); ShowTitle(true); }, Ink.Txt("Hold: " + Words.T("reset.yes"), "t-m bold")) { Hold = 2.6f, Sound = "" }, "s-reset"));
        }

        // ------------------------------------------------------------------ credits, over the lit village
        VisualElement credits, creditRoll; bool creditsOn; float creditsT, creditY, creditDown;
        void BuildCredits() { creditRoll = Ink.Div("creditroll"); credits = Ink.Div("layer credits", creditRoll).See(false); credits.RegisterCallback<PointerDownEvent>(_ => creditDown = creditsT); credits.RegisterCallback<PointerUpEvent>(_ => { if (creditsT > 3 && creditsT - creditDown < .35f) Credits(false); }); root.Add(credits); }
        void Credits(bool on)
        {
            if (on == creditsOn) return; creditsOn = on; credits.See(on); credits.pickingMode = on ? PickingMode.Position : PickingMode.Ignore; hud.EnableInClassList("quiet", on); if (!on) { creditRoll.Clear(); hudDirty = true; return; } ClearRing(); HideNote(); creditsT = 0; creditY = 0; creditRoll.Clear(); int note_ = 0; void L(string s, string c) => creditRoll.Add(Ink.Txt(s, c)); bool blank = true; int k = 0;
            foreach (var s in Words.Credits) { if (s == "") { blank = true; creditRoll.Add(Ink.Div("cgap")); if (Q.Ended && ++k > 2 && k % 2 == 1 && note_ < Words.CreditNotes.Length) { var (who, text) = Words2.Split(Words.CreditNotes[note_++]); creditRoll.Add(Ink.Div("oldletter cnote", Ink.Txt(text, "t-m wrap ink"), Ink.Txt(who, "t-s hand ink notehead")).Papery()); creditRoll.Add(Ink.Div("cgap")); } continue; } L(s, k == 0 && s == Words.Title ? "t-xxl disp center" : blank ? "t-l disp center brass" : "t-l center"); blank = false; }
            creditRoll.Add(Ink.Div("cgap")); foreach (var s in Q.Tally()) L(s, "t-m hand center"); creditRoll.Add(Ink.Div("cgap")); L("Typefaces: Young Serif, Alegreya Sans, Patrick Hand. All under the Open Font License.", "t-xs dim center wrap");
        }
        void FrameCredits(float dt) { if (!creditsOn) return; creditsT += dt; creditY += dt * (G.In != null && (G.In.PointerDown || G.In.Move.y < -.5f) ? 130 : 38); float h = creditRoll.resolvedStyle.height; creditRoll.style.translate = new Translate(0, H * .82f - creditY); if (!float.IsNaN(h) && h > 10 && creditY > h + H * .7f) Credits(false); }
    }
}
