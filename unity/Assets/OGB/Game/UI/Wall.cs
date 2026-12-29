using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using OGB.Rules;

namespace OGB
{
    /// <summary>The upgrade screen is the real wall of the workshop. This hangs a chalk price tag on every peg and puts one tool at a time on a slate, in plain words.</summary>
    public sealed partial class Ui
    {
        sealed class Peg_ { public Btn B; public Pic P; public Label Name, Price; public UpgradeDef D; public Vector2 At, Want; public bool Free; }
        VisualElement wall, wallTabs, pegBox, card, cardPips, cardRival; Label cardName, cardLine, cardDoes, cardPrice, cardWhy, cardSand; Pic cardPic; Btn buyBtn, refundBtn; ScrollView pegList; readonly List<Peg_> pegs = new(); readonly List<Btn> tabs = new(); int section; string selected; bool wallDirty, listed; float buyKick; readonly int[] freshMask = new int[5];

        void BuildWall()
        {
            wall = Ink.Div("layer wall").See(false); sheets.Add(wall); wallTabs = Ink.Div("walltabs"); wall.Add(wallTabs); for (int i = 0; i < 5; i++) { int k = i; var b = new Btn("walltab", () => Section_(k), new Pic("sec." + (Section)i, 24), Ink.Txt(Words.SectionNames[i], "t-xs")) { Sound = "page" }; b.Chalked(); tabs.Add(b); wallTabs.Add(b); }
            pegBox = Ink.Div("layer"); wall.Add(pegBox); pegBox.SendToBack(); pegList = Ink.Scroll("peglist"); pegList.contentContainer.Cls("peglistin"); wall.Add(pegList);
            cardPic = new Pic("", 46); cardName = Ink.Txt("", "t-l disp wrap"); cardLine = Ink.Txt("", "t-m hand wrap cardline"); cardDoes = Ink.Txt("", "t-m wrap"); cardPips = Ink.Div("pips"); cardRival = Ink.Div("rival"); cardPrice = Ink.Txt("", "t-l disp dark"); cardSand = Ink.Txt("", "t-s dark"); cardWhy = Ink.Txt("", "t-s dim wrap cardwhy");
            buyBtn = new Btn("buy first", () => BuyCard(), Ink.Div("row", CoinDark(), cardPrice, cardSand)) { Sound = "" }; buyBtn.Brassy(); refundBtn = new Btn("quiet", () => { if (selected != null && Q.Refund(selected)) { Snd("page"); wallDirty = hudDirty = true; Toast("Back on its peg. Your glints are back too."); } }, new Pic("refund", 18, Ink.Dim), Ink.Txt("Refund, free", "t-s")); 
            card = Ink.Div("card", Ink.Div("row top", cardPic, Ink.Div("grow", cardName, cardPips)), cardLine, cardDoes, cardRival, cardWhy, Ink.Div("row cardfoot", buyBtn, refundBtn)).Slated(); card.pickingMode = PickingMode.Position; backText = Ink.Txt("", "t-xs dark wrap"); backBtn = new Btn("buy backup", () => HangBack(), new Pic("wall", 26, Ink.Brown), Ink.Div("grow", Ink.Txt("Hang everything back up", "t-m dark bold wrap"), backText)) { Sound = "" }; backBtn.Brassy().See(false); side = Ink.Div("wallside", backBtn, card); wall.Add(side);
        }
        static Pic CoinDark() { var c = new Pic("glint", 20, Ink.Brown); c.style.marginRight = 6; return c; }
        void OpenWall() { wallDirty = true; if (selected == null || Q.Def(selected) == null) { var l = Q.Soon(1); if (l != null && l.Count > 0) { selected = l[0].Id; section = (int)l[0].Section; } } else section = (int)Q.Def(selected).Section; try { G.Stage?.Look(View.Wall, section); } catch (Exception e) { Debug.LogException(e); } SelectUp(selected); }
        void Section_(int i) { i = (i % 5 + 5) % 5; section = i; wallDirty = true; try { G.Stage?.Look(View.Wall, i); } catch (Exception e) { Debug.LogException(e); } if (Q.Def(selected)?.Section != (Section)i) { selected = null; foreach (var d in Data.Upgrades) if (d.Section == (Section)i && Q.Visible(d.Id) && (selected == null || Q.CanBuy(d.Id) && !Q.CanBuy(selected))) selected = d.Id; } SelectUp(selected); if (ringOn) cur = null; }
        void SelectUp(string id) { selected = id; wallDirty = true; try { G.Stage?.Highlight(id); } catch (Exception e) { Debug.LogException(e); } }
        void BuyCard() { if (selected == null) return; var d = Q.Def(selected); if (Q.Buy(selected)) { buyKick = 1; wallDirty = hudDirty = true; } else { Snd("no", .5f); var w = Q.WhyNot(selected); if (!string.IsNullOrEmpty(w)) Toast(w); } }
        VisualElement side; Btn backBtn; Label backText; int waiting;
        /// <summary>After a re-melt: one press, and what was on the wall is in your hands again.</summary>
        void HangBack()
        {
            if (G.R == null || !backBtn.Seen()) return; int n = G.R.BuyBack(); if (n > 0) { buyKick = 1; Toast(G.R.Waiting > 0 ? "That is as far as the money goes. The rest will wait." : "All of it. As if you had never been away."); } else { Snd("no", .5f); Toast("Blow something first. Even old friends want paying."); } cur = cur == backBtn ? null : cur; wallDirty = hudDirty = roomDirty = true;
        }
        void TellBack() { waiting = Q.Up && Q.Remelts > 0 ? G.R.Waiting : 0; backBtn.See(waiting > 0); if (waiting <= 0) return; var d = G.In?.Last ?? Device.Mouse; backText.Say(waiting + (waiting == 1 ? " thing you had" : " things you had") + ", at a tenth of the price." + (d == Device.Pad ? " Press View." : d == Device.Keys ? " Press B." : "")); }
        void WallKeys(Inp q)
        {
            if (UnityEngine.InputSystem.Keyboard.current?.bKey.wasPressedThisFrame == true || UnityEngine.InputSystem.Gamepad.current?.selectButton.wasPressedThisFrame == true) HangBack();
            if (q.Digit is >= 1 and <= 5) Section_(q.Digit - 1); if (q.Alt && refundBtn.Seen()) refundBtn.Fire(); if (q.Info) BuyCard();
            if (Mathf.Abs(q.Scroll) > .5f && q.Last == Device.Mouse && (wheel -= Time.unscaledDeltaTime) <= 0) { Section_(section - (int)Mathf.Sign(q.Scroll)); wheel = .35f; } else if (wheel > 0) wheel -= Time.unscaledDeltaTime;
        }
        float wheel;
        /// <summary>A press on the wall itself: the tool nearest to the finger.</summary>
        void TouchWall(Vector2 at) { var cam = G.Stage?.Cam; if (!cam) return; string best = null; float d0 = 90 * scale; foreach (var d in Data.Upgrades) { if ((int)d.Section != section || !Q.Visible(d.Id) || !G.Stage.Peg(d.Id, out var w)) continue; var v = cam.WorldToScreenPoint(w); float dd = Vector2.Distance(at, new Vector2(v.x, v.y + 40 * scale)); if (v.z > 0 && dd < d0) { d0 = dd; best = d.Id; } } if (best != null) { SelectUp(best); Snd("peg", .5f); } }

        void RefreshWall()
        {
            wallDirty = false; if (!Q.Up) return; for (int i = 0; i < 5; i++) { tabs[i].EnableInClassList("on", i == section); bool any = false; foreach (var d in Data.Upgrades) if ((int)d.Section == i && Q.CanBuy(d.Id)) any = true; tabs[i].EnableInClassList("can", any); }
            int n = 0; foreach (var d in Data.Upgrades)
            {
                if ((int)d.Section != section || !Q.Visible(d.Id)) continue; if (n >= pegs.Count) { var p = new Peg_ { P = new Pic("", 22), Name = Ink.Txt("", "t-xs pegname"), Price = Ink.Txt("", "t-s hand") }; p.B = new Btn("peg", () => { if (selected == p.D.Id && !portrait && Q.CanBuy(selected) && ringOn) BuyCard(); else SelectUp(p.D.Id); if (ringOn && Q.CanBuy(p.D.Id)) Focus(buyBtn); }, p.P, Ink.Div("grow", p.Name, p.Price)).Chalked(); pegs.Add(p); }
                var q = pegs[n++]; if (q.D != d) { q.D = d; q.Free = true; q.P.Set(d.Id); q.Name.Say(d.Name); } int lv = Q.Level(d.Id); bool max = lv >= d.Max, shut = Q.Shut(d); q.Price.Say(max ? "yours" : shut ? "closed" : Num.Short(Q.Price(d.Id)) + (d.Sand.HasValue ? " + sand" : "")); q.B.EnableInClassList("own", max); q.B.EnableInClassList("shut", shut && !max); q.B.EnableInClassList("can", !max && Q.CanBuy(d.Id)); q.B.EnableInClassList("sel", d.Id == selected);
            }
            for (int i = 0; i < pegs.Count; i++) { pegs[i].B.See(i < n); if (i >= n) pegs[i].D = null; } shownPegs = n; Hang();
            TellBack(); if (Q.Def(selected) == null) foreach (var d in Data.Upgrades) if ((int)d.Section == section && Q.Visible(d.Id)) { selected = d.Id; break; }
            var c = Q.Def(selected); card.See(c != null); if (c == null) return; int l = Q.Level(c.Id); bool full = l >= c.Max; cardPic.Set(c.Id); cardName.Say(c.Name); cardLine.Say(c.Line); cardDoes.Say(c.Does); var r = c.Rival != null ? Q.Def(c.Rival) : null; string key = c.Id + l + (r != null ? Q.Level(r.Id) : 0); bool fresh = key != cardKey; cardKey = key; if (fresh) { cardPips.Clear(); if (c.Max > 1) { for (int i = 0; i < c.Max; i++) cardPips.Add(Ink.Div(i < l ? "pip on" : "pip")); cardPips.Add(Ink.Txt(l + " of " + c.Max, "t-xs dim pipn")); } }
            bool can = Q.CanBuy(c.Id); buyBtn.See(!full); buyBtn.EnableInClassList("poor", !can); cardPrice.Say(Num.Short(Q.Price(c.Id))); cardSand.Say(c.Sand.HasValue ? "+ " + Num.Short(Q.SandCost(c)) + " " + Words.ColourNames[(int)c.Sand.Value].ToLowerInvariant() + " sand" : "");
            string why = full ? Words.T(c.Max > 1 ? "maxed" : "owned") : can ? "" : Q.WhyNot(c.Id); cardWhy.Say(why); cardWhy.See(!string.IsNullOrEmpty(why)); refundBtn.See(l > 0 && Q.CanRefund(c.Id));
            if (!fresh) return; cardRival.Clear(); cardRival.See(r != null); if (r != null) { void Half(UpgradeDef u) { var b = new Btn("half" + (u.Id == c.Id ? " on" : "") + (Q.Level(u.Id) > 0 ? " own" : ""), () => SelectUp(u.Id), new Pic(u.Id, 22), Ink.Txt(u.Name, "t-s")); cardRival.Add(b); } Half(c); cardRival.Add(Ink.Txt("or", "t-m hand either")); Half(r); }
        }
        int shownPegs, wallTick; ulong wallBits; string cardKey = "";
        /// <summary>On a wide screen the tags hang on the pegs. When the pegs cannot be seen, or there is no room, the same tags stand in a list.</summary>
        void Hang()
        {
            int hit = 0; for (int i = 0; i < shownPegs; i++) if (pegs[i].D != null && G.Stage != null && G.Stage.Peg(pegs[i].D.Id, out _)) hit++; bool list = hit < Mathf.Max(1, shownPegs * 2 / 3); listed = list; pegList.See(list); for (int i = 0; i < pegs.Count; i++) { var b = pegs[i].B; VisualElement home = list ? pegList.contentContainer : pegBox; if (b.parent != home) { home.Add(b); b.EnableInClassList("free", !list); if (list) { b.style.translate = StyleKeyword.Null; } pegs[i].Free = true; } }
        }
        void FrameWall(float dt, bool slow)
        {
            if (slow) { Hang(); ulong bits = 0; int k = 0; foreach (var d in Data.Upgrades) { if (Q.CanBuy(d.Id)) bits |= 1ul << k; k++; } if (bits != wallBits || (++wallTick & 7) == 0) { wallBits = bits; wallDirty = true; } } if (wallDirty) RefreshWall(); if (buyKick > 0) { buyKick = Mathf.Max(0, buyKick - dt * 3); float s = G.Calm ? 1 : 1 + .05f * Mathf.Sin(buyKick * 9) * buyKick; card.style.scale = new Scale(new Vector3(s, s, 1)); } if (listed) { if (portrait) { float up = side.layout.yMin, all = safe.layout.height; if (up > 200 && all > 0) pegList.style.bottom = all - up + 6; } else if (pegList.style.bottom.keyword != StyleKeyword.Null) pegList.style.bottom = StyleKeyword.Null; return; } var cam = G.Stage?.Cam; if (!cam) return;
            float w0 = safe.resolvedStyle.width, h0 = safe.resolvedStyle.height, left = safe.resolvedStyle.left, top = safe.resolvedStyle.top; if (float.IsNaN(w0) || w0 < 10) return; float cw = card.Seen() && !portrait ? w0 - side.layout.xMin + 12 : 0, ch = card.Seen() && portrait ? side.layout.height : 0; float maxY = portrait ? h0 - ch - 100 : h0 - 96, minY = portrait ? 128 : shorty ? 58 : 78;
            for (int i = 0; i < shownPegs; i++) { var p = pegs[i]; if (p.D == null) continue; bool on = G.Stage.Peg(p.D.Id, out var at); if (!on) { p.B.style.opacity = 0; p.Want = new Vector2(-999, -999); continue; } p.B.style.opacity = 1; var v = cam.WorldToViewportPoint(at); float bw = p.B.resolvedStyle.width, bh = p.B.resolvedStyle.height; if (float.IsNaN(bw)) { bw = 90; bh = 44; } p.Want = new Vector2(Mathf.Clamp(v.x * W - left - bw / 2, 4, Mathf.Max(4, w0 - cw - bw - 4)), Mathf.Clamp((1 - v.y) * H - top, minY, Mathf.Max(minY, maxY - bh))); }
            // tags that would cover each other step aside
            for (int k = 0; k < 6; k++) for (int i = 0; i < shownPegs; i++) for (int j = i + 1; j < shownPegs; j++) { var a = pegs[i]; var b = pegs[j]; if (a.Want.x < -900 || b.Want.x < -900) continue; float aw = a.B.resolvedStyle.width, ah = a.B.resolvedStyle.height, bw = b.B.resolvedStyle.width, bh = b.B.resolvedStyle.height; if (float.IsNaN(aw) || float.IsNaN(bw)) continue; float ox = Mathf.Min(a.Want.x + aw, b.Want.x + bw) - Mathf.Max(a.Want.x, b.Want.x) + 4, oy = Mathf.Min(a.Want.y + ah, b.Want.y + bh) - Mathf.Max(a.Want.y, b.Want.y) + 4; if (ox <= 0 || oy <= 0) continue; if (oy < ox) { float s = a.Want.y <= b.Want.y ? -oy / 2 : oy / 2; a.Want.y = Mathf.Clamp(a.Want.y + s, minY, Mathf.Max(minY, maxY - ah)); b.Want.y = Mathf.Clamp(b.Want.y - s, minY, Mathf.Max(minY, maxY - bh)); } else { float s = a.Want.x <= b.Want.x ? -ox / 2 : ox / 2; a.Want.x = Mathf.Clamp(a.Want.x + s, 4, Mathf.Max(4, w0 - cw - aw - 4)); b.Want.x = Mathf.Clamp(b.Want.x - s, 4, Mathf.Max(4, w0 - cw - bw - 4)); } }
            float e = 1 - Mathf.Exp(-dt * 22); for (int i = 0; i < shownPegs; i++) { var p = pegs[i]; if (p.Free && !float.IsNaN(p.B.resolvedStyle.width)) { p.At = p.Want; p.Free = false; } p.At = Vector2.Lerp(p.At, p.Want, e); p.B.style.translate = new Translate(p.At.x, p.At.y); }
        }
    }
}
