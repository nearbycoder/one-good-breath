using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UIElements;
using OGB.Rules;

namespace OGB
{
    /// <summary>The rest of the workshop: the shelf (style book, colours, numbers), the door (people, orders, the cart), the pot, the places, and coming home after a while.</summary>
    public sealed partial class Ui
    {
        VisualElement room, roomHead, roomTabs, roomFoot; ScrollView roomScroll; Label roomTitle, roomSub; int roomTab; bool roomDirty; View roomOf = View.Work; int? teaching; readonly List<int> potPick = new(); readonly List<(Pic p, Label l, int i)> people = new(); Label tripLeft; Pic tripRing; float roomT;

        void BuildRooms()
        {
            roomTitle = Ink.Txt("", "t-l disp"); roomSub = Ink.Txt("", "t-s dim wrap roomsub"); var x = new Btn("round closer", () => Look(View.Work), new Pic("cross", 22)); roomHead = Ink.Div("roomhead", Ink.Div("grow", roomTitle, roomSub), x); roomTabs = Ink.Div("roomtabs"); roomScroll = new ScrollView(ScrollViewMode.Vertical).Cls("roomscroll"); roomFoot = Ink.Div("roomfoot");
            room = Ink.Div("room", roomHead, roomTabs, roomScroll, roomFoot).Slated().See(false); room.pickingMode = PickingMode.Position; sheets.Add(room); BuildAway();
        }
        void RoomKeys(Inp q) { if (q.Digit <= roomTabs.childCount && q.Digit > 0) SetTab(q.Digit - 1); }
        void SetTab(int i) { roomTab = i; teaching = null; roomDirty = true; roomScroll.scrollOffset = Vector2.zero; Snd("page", .6f); if (ringOn) cur = null; }
        void FrameRoom(float dt, bool slow)
        {
            if (!Q.Up) return; if (roomOf != view) { roomOf = view; roomTab = view == View.Door && !Q.AnyPeople ? 1 : 0; if (wantTab >= 0) roomTab = wantTab; teaching = null; potPick.Clear(); roomDirty = true; } wantTab = -1; roomT -= dt; if (roomDirty && roomT <= 0) { roomT = .1f; Room(); }
            for (int i = 0; i < people.Count; i++) { var (p, l, k) = people[i]; var h = Q.Person(k); if (h == null) continue; p.MarkDirtyRepaint(); }
            if (tripLeft != null && slow && Q.Trip != null) { if (Q.Trip.Out) tripLeft.Say(Words.T("trip.out", Num.Time(Q.Trip.Left))); tripRing?.MarkDirtyRepaint(); }
        }
        int wantTab = -1;
        void Tabs(params string[] names) { roomTabs.Clear(); roomTabs.See(names.Length > 1); for (int i = 0; i < names.Length; i++) { int k = i; roomTabs.Add(new Btn("tab" + (i == roomTab ? " on" : ""), () => SetTab(k), Ink.Txt(names[i], "t-s")) { Sound = "" }); } }
        void Room()
        {
            roomDirty = false; var at = roomScroll.scrollOffset; string keep = cur?.name; var c = roomScroll.contentContainer; c.Clear(); roomFoot.Clear(); people.Clear(); tripLeft = null; tripRing = null;
            switch (view) { case View.Shelf: Shelf_(c); break; case View.Door: Door_(c); break; case View.Pot: Pot_(c); break; case View.Window: Places_(c); break; }
            roomFoot.See(roomFoot.childCount > 0); roomSub.See(!string.IsNullOrEmpty(roomSub.text)); roomScroll.schedule.Execute(() => roomScroll.scrollOffset = at); if (ringOn && !string.IsNullOrEmpty(keep)) { var b = room.Q<Btn>(keep); if (b != null) cur = b; }
        }
        static Btn Named(Btn b, string n) { b.name = n; return b; }
        static VisualElement Head(string t) => Ink.Txt(t, "t-s brass bold sechead");

        // ------------------------------------------------------------------ the shelf
        void Shelf_(VisualElement c)
        {
            Tabs(Words.T("book"), Words.T("shelf"), "Numbers"); roomTitle.Say(roomTab == 0 ? Words.T("book") : roomTab == 1 ? Words.T("shelf") : "Numbers"); if (roomTab == 0) Book(c); else if (roomTab == 1) Colours(c); else Numbers(c);
        }
        Label bookText, bookName; void Book(VisualElement c)
        {
            var st = Q.Styles; int n = st.Length, found = Q.StylesFound; roomSub.Say(found + " of " + n + " things with names. A new one pays five times."); var grid = Ink.Div("grid"); bookName = Ink.Txt("", "t-m disp"); bookText = Ink.Txt("", "t-s dim wrap"); 
            for (int i = 0; i < n; i++) { int k = i; bool f = Q.Found(i); var p = f ? Q.Sample(i) : null; var pic = f ? new Pic((q, r) => { if (p != null) Icons.Piece(q, p, r); else Icons.Draw(q, "kind.Bauble", r, Ink.Chalk); }, 54) : new Pic((q, r) => { q.strokeColor = Ink.Chalk.A(.22f); q.lineWidth = 1.6f; q.BeginPath(); q.Arc(r.center, r.width * .28f, 0, 360); q.ClosePath(); q.Stroke(); }, 54); var b = Named(new Btn("stylecell" + (f ? "" : " unknown"), () => TellStyle(k), pic, Ink.Txt(f ? st[i].Name : "?", "t-xs wrap stylename")) { Sound = "tick" }, "style" + i); grid.Add(b); } c.Add(grid);
            roomFoot.Add(Ink.Div("bookfoot", bookName, bookText)); TellStyle(-1);
        }
        void TellStyle(int i) { if (bookName == null) return; var st = Q.Styles; if (i < 0) { bookName.Say("Orla's book"); bookText.Say("When the glass does something new she gives it a name, so she can say it was on purpose."); return; } bool f = Q.Found(i); bookName.Say(f ? st[i].Name : st[i].Secret ? "A folded page" : Words.T("style.unknown")); bookText.Say(f ? st[i].Line : st[i].Secret ? Words.T("style.secret") : Q.StyleHint(i)); }
        void Colours(VisualElement c)
        {
            roomSub.Say("Swap whenever you like. The sand comes from the crash site."); for (int i = 0; i < 7; i++) { int k = i; bool have = Q.Has((Colour)i); if (!have && !Q.Visible(((Colour)i).ToString().ToLowerInvariant()) && i > 0) continue; double sand = Q.Sand((Colour)i); int hearts = Q.Heart((Colour)i); var row = new Btn("line" + ((int)Q.Colour == i ? " on" : "") + (have ? "" : " shut"), () => { if (have) { Q.Turn(2, k); Snd("colour"); roomDirty = hudDirty = true; } else { Look(View.Wall); Section_(3); SelectUp(((Colour)k).ToString().ToLowerInvariant()); } }, new Pic("colour." + (Colour)i, 40), Ink.Div("grow", Ink.Txt(Words.ColourNames[i], "t-m disp"), Ink.Txt(have ? Words.ColourLines[i] : "Still on the wall, on its peg.", "t-s dim wrap"), sand > 0 ? Ink.Txt(Num.Short(sand) + " sand", "t-xs brass") : null)); Named(row, "colour" + i); if (hearts > 0) row.Add(Ink.Div("hearts", new Pic("heart", 24, Ink.Glass((Colour)i)), Ink.Txt("x" + hearts, "t-s"))); c.Add(row); }
        }
        void Numbers(VisualElement c) { roomSub.Say("For people who like to know."); foreach (var (k, v) in Q.Stats()) c.Add(Ink.Div("stat", Ink.Txt(k, "t-m"), Ink.Txt(v, "t-m disp brass"))); }

        // ------------------------------------------------------------------ the door
        void Door_(VisualElement c)
        {
            Tabs("People", "Orders", "The cart"); if (roomTab == 0) People_(c); else if (roomTab == 1) Orders_(c); else Cart(c);
        }
        void People_(VisualElement c)
        {
            if (teaching != null) { Teach(c, teaching.Value); return; } roomTitle.Say("People"); int hired = 0; for (int i = 0; i < Q.PeopleCount; i++) if (Q.Person(i)?.Hired == true) hired++; roomSub.Say(hired == 0 ? "Nobody works here yet. Somebody will offer." : "They copy what you give them, wobble included.");
            for (int i = 0; i < Q.PeopleCount; i++)
            {
                var h = Q.Person(i); if (h == null) continue; int k = i; string id = Data.PersonIds[i]; if (!h.Hired) { if (!Q.Visible(id)) continue; var d = Q.Def(id); bool can = Q.CanBuy(id); var hire = Named(new Btn("buy small" + (can ? "" : " poor"), () => { if (Q.Buy(id)) { roomDirty = hudDirty = true; } else Toast(Q.WhyNot(id)); }, Ink.Txt(Words.T("hire"), "t-s dark bold"), CoinDark(), Ink.Txt(Num.Short(Q.Price(id)), "t-m disp dark")), "hire" + i).Brassy(); c.Add(Ink.Div("person", new Pic("face." + id, 58), Ink.Div("grow", Ink.Txt(Words.PersonNames[i], "t-m disp"), Ink.Txt(d?.Line ?? Words.PersonTrades[i], "t-s dim wrap"), hire)).Chalked()); continue; }
                var ring = new Pic((p, r) => { float a = Mathf.Clamp01(Q.Person(k)?.Progress ?? 0); p.lineWidth = 4; p.lineCap = LineCap.Round; p.strokeColor = Ink.Chalk.A(.16f); p.BeginPath(); p.Arc(r.center, r.width * .46f, 0, 360); p.ClosePath(); p.Stroke(); p.strokeColor = Ink.Ember; if (a > .01f) { p.BeginPath(); p.Arc(r.center, r.width * .46f, -90, -90 + 360 * a); p.Stroke(); } Icons.Draw(p, "face." + id, new Rect(r.x + 8, r.y + 7, r.width - 16, r.height - 16), Ink.Chalk); }, 66); people.Add((ring, null, i));
                var copy = h.Copy; var art = new Pic((p, r) => { if (copy != null) Icons.Piece(p, copy, r); else Icons.Draw(p, "copy", r, Ink.Dim); }, 46); var teach = Q.CanTeach ? Named(new Btn("quiet teach", () => { teaching = k; roomDirty = true; roomScroll.scrollOffset = Vector2.zero; }, new Pic("copybook", 18), Ink.Txt("Give them a piece", "t-s")), "teach" + i) : null; c.Add(Ink.Div("person", ring, Ink.Div("grow", Ink.Txt(Words.PersonNames[i], "t-m disp"), Ink.Txt(copy == null ? "Waiting for something to copy." : "Copies your " + Q.Name(copy) + ". One every " + Num.Time(Math.Max(1, h.Seconds)) + ".", "t-s dim wrap"), Ink.Txt(Num.Short(h.Made) + " made" + (h.Skill > 0 ? ", hands " + Mathf.RoundToInt(Mathf.Clamp01(h.Skill) * 100) + "% steady" : ""), "t-xs dim"), teach), art).Chalked());
            }
            if (!Q.CanTeach && hired > 0) c.Add(Ink.Txt("They copy your last good piece by themselves. The Copybook on the wall lets you choose.", "t-s dim wrap pad"));
        }
        void Teach(VisualElement c, int who)
        {
            roomTitle.Say("Something for " + Words.PersonNames[who]); roomSub.Say("Pick one of yours. A better piece makes better copies."); var l = Q.Recent; if (l == null || l.Count == 0) { c.Add(Ink.Txt("Nothing on the tray yet. Make something first.", "t-m wrap pad")); } else { var grid = Ink.Div("grid"); for (int i = l.Count - 1, m = 0; i >= 0 && m < 24; i--, m++) { var p = l[i]; if (p == null) continue; grid.Add(Named(new Btn("piececell", () => { if (Q.Record(who, p)) { Snd("page"); Toast(Words.T("recorded", Words.PersonNames[who])); } teaching = null; roomDirty = true; }, new Pic((q, r) => Icons.Piece(q, p, r), 58), Ink.Txt(Q.Name(p), "t-xs wrap stylename"), Ink.Div("row", CoinSmall(11), Ink.Txt(Num.Short(p.Value), "t-xs"))), "rec" + p.Id)); } c.Add(grid); }
            roomFoot.Add(Named(new Btn("quiet", () => { teaching = null; roomDirty = true; }, new Pic("back", 18), Ink.Txt(Words.T("back"), "t-s")), "teachback"));
        }
        void Orders_(VisualElement c)
        {
            roomTitle.Say("At the door"); roomSub.Say("No hurry, any of them. Set the dials to match and blow."); var o = Q.Orders; int n = 0; if (o != null) for (int i = 0; i < o.Count; i++) { var q = o[i]; if (q == null) continue; n++; int k = i; bool m = Q.Matches(i); string how = Words.How(q); var skip = Named(new Btn("quiet", () => { if (Q.Skip(k)) { Snd("page"); roomDirty = hudDirty = true; } }, new Pic("skip", 18), Ink.Txt(Words.T("orders.skip"), "t-s")), "skip" + i); var set = Q.CanSet(q) && !m ? Named(new Btn("quiet", () => { Q.SetFor(q); Snd("dial"); roomDirty = hudDirty = true; }, new Pic("tick", 18), Ink.Txt("Set the dials", "t-s")), "set" + i) : null; c.Add(Ink.Div("person" + (m ? " match" : ""), new Pic("face." + q.Who, 58), Ink.Div("grow", Ink.Txt(q.Who, "t-m disp"), Ink.Txt(q.Text, "t-s hand wrap"), Ink.Txt(string.IsNullOrEmpty(q.Want) ? Words.Want(q) : q.Want, "t-s bold wrap"), how != "" ? Ink.Txt(how, "t-xs dim wrap") : null, m ? Ink.Txt("The dials are right. Go and blow it.", "t-xs good") : null, Ink.Div("row wraprow", set, skip)), Ink.Div("pay", Ink.Txt("x" + Q.Mult(q).ToString("0.#"), "t-l disp brass"))).Chalked()); }
            if (n == 0) c.Add(Ink.Txt(Words.T("orders.none"), "t-m wrap pad"));
        }
        void Cart(VisualElement c)
        {
            roomTitle.Say("The cart"); roomSub.Say("Somebody goes to the crash site and comes back with sand. It always comes back."); var t = Q.Trip; if (!Q.TripsOn) { c.Add(Ink.Txt("The road to the crash site starts in the Square. Light the bench first.", "t-m wrap pad")); return; }
            if (t != null && t.Back) { c.Add(Ink.Txt(Words.T("trip.pick"), "t-m wrap pad")); var pair = Ink.Div("pair"); for (int i = 0; t.Finds != null && i < t.Finds.Length; i++) { int k = i; var (a, b) = Q.Find(t.Finds[i]); pair.Add(Named(new Btn("choice" + (i == 0 ? " first" : ""), () => { if (Q.TakeFind(k)) { Snd("coin"); roomDirty = hudDirty = true; } }, new Pic(a, 40), Ink.Txt(b, "t-s wrap center")), "find" + i).Chalked()); } c.Add(pair); return; }
            if (t != null && t.Out) { var r0 = Q.Route(t.Route); tripRing = new Pic((p, r) => { float k = t.Total > 0 ? 1 - (float)(t.Left / t.Total) : 0; p.lineWidth = 6; p.strokeColor = Ink.Chalk.A(.16f); p.BeginPath(); p.Arc(r.center, r.width * .44f, 0, 360); p.ClosePath(); p.Stroke(); p.strokeColor = Ink.Brass; p.BeginPath(); p.Arc(r.center, r.width * .44f, -90, -90 + 360 * Mathf.Clamp01(k)); p.Stroke(); Icons.Draw(p, "cart", new Rect(r.x + 26, r.y + 26, r.width - 52, r.height - 52), Ink.Chalk); }, 120); tripLeft = Ink.Txt(Words.T("trip.out", Num.Time(t.Left)), "t-l disp center"); c.Add(Ink.Div("tripout", tripRing, tripLeft, Ink.Txt(r0 != null ? r0.Name + ". " + r0.Line : "", "t-s dim wrap center"))); return; }
            for (int i = 0; i < Q.RouteCount; i++) { var r = Q.Route(i); int k = i; bool open = Q.Opened(r.From); if (!open && i > 0 && !Q.Opened(Q.Route(i - 1).From)) continue; c.Add(Ink.Div("person", new Pic("colour." + r.Sand, 50), Ink.Div("grow", Ink.Txt(open ? r.Name : "Further on", "t-m disp"), Ink.Txt(open ? r.Line : "You would need to be at " + Words2.Place(r.From) + ".", "t-s dim wrap"), open ? Ink.Txt(Num.Time(Q.RouteSeconds(i)) + ", about " + Num.Short(Q.RouteSand(i)) + " " + Words.ColourNames[(int)r.Sand].ToLowerInvariant() + " sand", "t-s brass") : null, open ? Named(new Btn("buy small", () => { if (Q.Send(k)) { Snd("cart", .6f); roomDirty = hudDirty = true; } }, Ink.Txt(Words.T("trip"), "t-s dark bold")), "send" + i).Brassy() : null)).Chalked()); }
        }

        // ------------------------------------------------------------------ the pot
        void Pot_(VisualElement c)
        {
            roomTabs.See(false); roomTitle.Say(Words.T("pot")); bool ok = Q.CanRemelt; roomSub.Say(ok ? Words.T("remelt.ask") : "Not yet. There is more to light first."); var all = Q.Hung(); potPick.RemoveAll(id => all.Find(p => p.Id == id) == null);
            var hearts = Ink.Div("heartrow"); int total = 0; for (int i = 0; i < 7; i++) { int h = Q.Heart((Colour)i); total += h; if (h > 0) hearts.Add(Ink.Div("heartbox", new Pic("heart", 26, Ink.Glass((Colour)i)), Ink.Txt(Words.ColourNames[i] + " x" + h, "t-xs"))); } if (total > 0) { c.Add(Head("In your glass for good")); c.Add(hearts); } if (!ok) return;
            c.Add(Head("Hanging up, best first")); var grid = Ink.Div("grid"); int shown = 0; foreach (var p in all) { if (shown++ >= 40) break; bool on = potPick.Contains(p.Id); grid.Add(Named(new Btn("piececell" + (on ? " on" : ""), () => { if (!potPick.Remove(p.Id)) { if (potPick.Count >= 3) potPick.RemoveAt(0); potPick.Add(p.Id); } Snd("tick"); roomDirty = true; }, new Pic((q, r) => Icons.Piece(q, p, r), 58), Ink.Txt(Words.ColourNames[(int)p.Colour], "t-xs"), on ? new Pic("tick", 20, Ink.Good).Cls("celltick") : null), "pot" + p.Id)); } c.Add(grid); if (all.Count == 0) c.Add(Ink.Txt("Nothing is hanging up yet.", "t-m wrap pad"));
            var box = Ink.Div("potfoot"); var pick = new List<Piece>(); foreach (int id in potPick) { var p = all.Find(q => q.Id == id); if (p != null) pick.Add(p); } if (pick.Count == 0) box.Add(Ink.Txt("Touch a piece to choose it. Up to three.", "t-s dim wrap")); else
            {
                double gain = Q.Gain(pick, out var h); int hs = 0; foreach (int x in h) hs += x; box.Add(Ink.Txt(hs + (hs == 1 ? " heart" : " hearts") + ". Everything you make is worth " + gain.ToString("0.0#") + " times what it was, for good.", "t-m wrap brass")); for (int i = 0; i < 7; i++) { if (h[i] > 0 && Q.Heart((Colour)i) == 0) box.Add(Ink.Div("row rule", new Pic("heart", 20, Ink.Glass((Colour)i)), Ink.Txt(Words2.HeartRule[i], "t-s wrap grow"))); }
                box.Add(Ink.Txt(Words.T("remelt.lose") + " " + Words.T("remelt.keep"), "t-xs dim wrap")); var go = Named(new Btn("buy hold", () => { var l = new List<Piece>(pick); potPick.Clear(); if (!Q.Remelt(l)) Toast("The pot is not ready."); roomDirty = true; }, Ink.Txt("Hold to put them in", "t-m dark bold")) { Hold = 1.8f, Sound = "" }, "potgo").Brassy(); box.Add(go);
            }
            roomFoot.Add(box);
        }

        // ------------------------------------------------------------------ the places
        void Places_(VisualElement c)
        {
            roomTabs.See(false); roomTitle.Say("Places"); roomSub.Say("Old places stay open, and keep their glass."); for (int i = 0; i < 5; i++)
            {
                var p = (Place)i; int k = i; bool open = Q.Opened(p); if (!open && !(Q.Next == p)) { if (i > 0 && Q.Next != (Place)(i - 1) && !Q.Opened((Place)(i - 1))) break; continue; }
                if (open) { float l = Q.LightOf(p); var b = Named(new Btn("line" + (Q.Place == p ? " on" : ""), () => { if (Q.GoTo((Place)k)) { try { G.Stage?.Go((Place)k, false); } catch (Exception e) { Debug.LogException(e); } Snd("swoosh", .6f); } Look(View.Work); }, new Pic((q, r) => { float f = l; q.fillColor = Color.Lerp(Ink.Ember, Ink.Hot, f).A(.15f + .75f * f); q.BeginPath(); q.Arc(r.center + new Vector2(0, r.height * .06f), r.width * .24f, 0, 360); q.Fill(); Icons.Draw(q, "lantern", r, Ink.Chalk); }, 44), Ink.Div("grow", Ink.Txt(Words2.Place(p), "t-m disp"), Ink.Txt(Words.PlaceLines[i], "t-s dim wrap"), new Pic((q, r) => ChalkBar(q, r, l, l >= 1), 0).Cls("lightbar")), Ink.Txt(Mathf.FloorToInt(l * 100) + "%", "t-m disp brass")), "place" + i); c.Add(b); continue; }
                bool can = Q.CanOpenNext; float now_ = Q.LightOf((Place)(i - 1)); c.Add(Ink.Div("person", new Pic("lock", 40, Ink.Dim), Ink.Div("grow", Ink.Txt(Words2.Place(p), "t-m disp"), Ink.Txt(now_ >= 1 ? Words.PlaceLines[i] : "Light " + Words2.Place((Place)(i - 1)) + " all the way first. It is at " + Mathf.FloorToInt(now_ * 100) + "%.", "t-s dim wrap"), Named(new Btn("buy small" + (can ? "" : " poor"), () => { if (Q.OpenNext()) { Snd("swoosh", .6f); Look(View.Work); } else Toast(now_ < 1 ? "More light first." : Words.T("poor") + ". That takes " + Num.Short(Q.OpenPrice) + "."); hudDirty = true; }, Ink.Txt("Wheel the bench there", "t-s dark bold"), CoinDark(), Ink.Txt(Num.Short(Q.OpenPrice), "t-m disp dark")), "open").Brassy())).Chalked());
            }
            if (Q.CanFinale) c.Add(Ink.Div("person", new Pic("kind.Moon", 50, Ink.Hot), Ink.Div("grow", Ink.Txt("One good breath", "t-l disp"), Ink.Txt(Words.FinaleAsk, "t-s wrap"), Named(new Btn("buy first", () => { Look(View.Work); Q.StartFinale(); }, Ink.Txt(Words.T("finale"), "t-m dark bold")), "finale").Brassy())).Chalked()); if (Q.Ended && !Q.Endless) c.Add(Ink.Div("person", new Pic("letter", 44), Ink.Div("grow", Ink.Txt("Other villages have written in", "t-m disp"), Ink.Txt("Moons of other colours. No more plot.", "t-s dim wrap"), Named(new Btn("buy small", () => { Q.StartEndless(); Look(View.Work); }, Ink.Txt(Words.T("endless"), "t-s dark bold")), "endless").Brassy())).Chalked());
        }

        // ------------------------------------------------------------------ while you were out
        VisualElement away, awayCard; bool awayOpen; AwayReport rep; float awayT; Label awaySum; readonly List<VisualElement> awayBits = new();
        void BuildAway() { awayCard = Ink.Div("awaycard").Slated(); away = Ink.Div("layer full away", awayCard).See(false); away.pickingMode = PickingMode.Position; fullscreen.Add(away); root.Add(away); }
        void ShowAway()
        {
            var r = Q.Away; if (r == null || finaleOn) return; rep = r; awayOpen = true; awayT = 0; awayBits.Clear(); awayCard.Clear(); away.See(true); ClearRing(); try { G.Stage?.Look(View.Away); } catch (Exception e) { Debug.LogException(e); }
            void A(VisualElement e) { e.style.opacity = 0; awayBits.Add(e); awayCard.Add(e); } A(Ink.Txt(Words.T("away.title"), "t-xl disp center")); A(Ink.Txt(Words.AwayLine((int)(r.Pieces % 97), Q.Ended), "t-m hand wrap center")); var shelf = Ink.Div("awayshelf"); int n = Mathf.Min(r.Best?.Count ?? 0, narrow ? 5 : 8); for (int i = 0; i < n; i++) { var p = r.Best[i]; shelf.Add(new Pic((q, z) => Icons.Piece(q, p, z), narrow ? 50 : 66).Cls("awaypiece")); } if (n > 0) A(shelf);
            awaySum = Ink.Txt("", "t-l disp brass center"); A(Ink.Div("row center", CoinSmall(24), awaySum)); A(Ink.Txt("Gone " + Num.Time(r.Seconds) + ". " + (r.Pieces == 1 ? "One piece made." : Num.Short(r.Pieces) + " pieces made.") + (r.Counted < r.Seconds - 60 ? " " + Words.T("away.cap") : ""), "t-s dim wrap center"));
            if (r.Choices != null && r.Choices.Length > 0) { A(Ink.Txt(Words.T("away.pick"), "t-m wrap center")); var pair = Ink.Div("pair"); for (int i = 0; i < r.Choices.Length; i++) { int k = i; var (ic, tx) = Q.Find(r.Choices[i]); pair.Add(new Btn("choice" + (i == 0 ? " first" : ""), () => TakeAway(k), new Pic(ic, 40), Ink.Txt(tx, "t-s wrap center")).Chalked()); } A(pair); } else A(new Btn("buy first", () => TakeAway(0), Ink.Txt("Thank them", "t-m dark bold")).Brassy());
        }
        void TakeAway(int i) { if (!awayOpen || awayT < .4f) return; Q.TakeAway(i); Snd("coin"); awayOpen = false; away.See(false); ClearRing(); rep = null; if (titleOn) ShowTitle(false); try { G.Stage?.Look(View.Work); } catch (Exception e) { Debug.LogException(e); } SetView(View.Work); }
        void FrameAway(float dt) { if (!awayOpen) { return; } awayT += dt; for (int i = 0; i < awayBits.Count; i++) awayBits[i].style.opacity = G.Calm ? 1 : Mathf.Clamp01((awayT - i * .28f) * 3); double k = Math.Min(1, Math.Max(0, (awayT - .8) / 1.6)); awaySum.Say("+" + Num.Short((rep?.Glints ?? 0) * (1 - Math.Pow(1 - k, 3)))); }
    }
}
