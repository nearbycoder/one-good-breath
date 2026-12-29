using System;
using UnityEngine;
using UnityEngine.UIElements;
using OGB.Rules;

namespace OGB
{
    /// <summary>Every sign in the game, drawn in chalk on a square from 0 to 1. Names: ui signs, "shape.Jacks", "skin.Cane", "colour.Ruby", "kind.Bell", "sec.Fire", upgrade ids, and "face.Name".</summary>
    public static class Icons
    {
        static Painter2D p; static Vector2 o; static float s; static Color c;
        static Vector2 V(float x, float y) => new(o.x + x * s, o.y + y * s);
        static void W(float w) => p.lineWidth = Mathf.Max(1.2f, w * s);
        static void L(float x0, float y0, float x1, float y1) { p.BeginPath(); p.MoveTo(V(x0, y0)); p.LineTo(V(x1, y1)); p.Stroke(); }
        static void L(float x0, float y0, float x1, float y1, float x2, float y2) { p.BeginPath(); p.MoveTo(V(x0, y0)); p.LineTo(V(x1, y1)); p.LineTo(V(x2, y2)); p.Stroke(); }
        static void B(float x0, float y0, float a, float b, float d, float e, float x1, float y1) { p.BeginPath(); p.MoveTo(V(x0, y0)); p.BezierCurveTo(V(a, b), V(d, e), V(x1, y1)); p.Stroke(); }
        static void O(float x, float y, float r, bool fill = false) { p.BeginPath(); p.Arc(V(x, y), r * s, 0, 360); p.ClosePath(); if (fill) p.Fill(); else p.Stroke(); }
        static void Arc(float x, float y, float r, float a, float b) { p.BeginPath(); p.Arc(V(x, y), r * s, a, b); p.Stroke(); }
        static void R(float x, float y, float w, float h, bool fill = false) { p.BeginPath(); p.MoveTo(V(x, y)); p.LineTo(V(x + w, y)); p.LineTo(V(x + w, y + h)); p.LineTo(V(x, y + h)); p.ClosePath(); if (fill) p.Fill(); else p.Stroke(); }
        static void Oval(float x, float y, float rx, float ry, bool fill = false) { const float k = .5523f; p.BeginPath(); p.MoveTo(V(x - rx, y)); p.BezierCurveTo(V(x - rx, y - ry * k), V(x - rx * k, y - ry), V(x, y - ry)); p.BezierCurveTo(V(x + rx * k, y - ry), V(x + rx, y - ry * k), V(x + rx, y)); p.BezierCurveTo(V(x + rx, y + ry * k), V(x + rx * k, y + ry), V(x, y + ry)); p.BezierCurveTo(V(x - rx * k, y + ry), V(x - rx, y + ry * k), V(x - rx, y)); p.ClosePath(); if (fill) p.Fill(); else p.Stroke(); }
        static void Poly(bool fill, params float[] v) { p.BeginPath(); p.MoveTo(V(v[0], v[1])); for (int i = 2; i < v.Length; i += 2) p.LineTo(V(v[i], v[i + 1])); p.ClosePath(); if (fill) p.Fill(); else p.Stroke(); }
        static void Col(Color q) { p.strokeColor = q; p.fillColor = q; }
        public static void Star(Painter2D q, Vector2 at, float r, Color col) { q.fillColor = col; q.BeginPath(); for (int i = 0; i < 4; i++) { float a = i * Mathf.PI / 2 - Mathf.PI / 2, b = a + Mathf.PI / 4, e = a + Mathf.PI / 2; var tip = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r; if (i == 0) q.MoveTo(tip); q.QuadraticCurveTo(at + new Vector2(Mathf.Cos(b), Mathf.Sin(b)) * r * .14f, at + new Vector2(Mathf.Cos(e), Mathf.Sin(e)) * r); } q.ClosePath(); q.Fill(); }

        public static void Draw(Painter2D q, string n, Rect r, Color col)
        {
            if (string.IsNullOrEmpty(n)) return; p = q; s = Mathf.Min(r.width, r.height); o = new Vector2(r.center.x - s / 2, r.center.y - s / 2); c = col; p.lineCap = LineCap.Round; p.lineJoin = LineJoin.Round; Col(col); W(.065f);
            int dot = n.IndexOf('.'); if (dot > 0) { string k = n[..dot], v = n[(dot + 1)..]; switch (k) { case "shape": Shape_(v); return; case "skin": Skin_(v); return; case "colour": Jar(v); return; case "kind": Kind_(v); return; case "sec": Sec(v); return; case "face": Face(v); return; } }
            switch (n)
            {
                case "glint": Star(p, V(.5f, .5f), .48f * s, c); break;
                case "back": L(.62f, .2f, .3f, .5f, .62f, .8f); L(.32f, .5f, .82f, .5f); break;
                case "left": L(.6f, .22f, .34f, .5f, .6f, .78f); break;
                case "right": L(.4f, .22f, .66f, .5f, .4f, .78f); break;
                case "up": L(.22f, .62f, .5f, .34f, .78f, .62f); break;
                case "tick": W(.1f); L(.2f, .54f, .42f, .76f, .82f, .26f); break;
                case "cross": L(.25f, .25f, .75f, .75f); L(.75f, .25f, .25f, .75f); break;
                case "gear": O(.5f, .5f, .13f); O(.5f, .5f, .28f); W(.1f); for (int i = 0; i < 8; i++) { float a = i * Mathf.PI / 4; L(.5f + Mathf.Cos(a) * .31f, .5f + Mathf.Sin(a) * .31f, .5f + Mathf.Cos(a) * .4f, .5f + Mathf.Sin(a) * .4f); } break;
                case "pause": W(.12f); L(.36f, .25f, .36f, .75f); L(.64f, .25f, .64f, .75f); break;
                case "lock": R(.26f, .46f, .48f, .36f); Arc(.5f, .46f, .16f, 180, 360); O(.5f, .63f, .04f, true); break;
                case "wall": case "tools": L(.3f, .12f, .3f, .3f); O(.3f, .12f, .025f, true); B(.3f, .3f, .12f, .45f, .2f, .7f, .24f, .88f); B(.3f, .3f, .48f, .45f, .4f, .7f, .36f, .88f); O(.7f, .12f, .025f, true); L(.7f, .12f, .7f, .52f); R(.58f, .52f, .24f, .32f); break;
                case "shelf": case "book": L(.5f, .26f, .5f, .84f); B(.5f, .26f, .36f, .16f, .22f, .17f, .12f, .22f); L(.12f, .22f, .12f, .78f); B(.12f, .78f, .24f, .73f, .38f, .74f, .5f, .84f); B(.5f, .26f, .64f, .16f, .78f, .17f, .88f, .22f); L(.88f, .22f, .88f, .78f); B(.88f, .78f, .76f, .73f, .62f, .74f, .5f, .84f); break;
                case "door": case "people": O(.34f, .3f, .13f); B(.12f, .82f, .12f, .44f, .56f, .44f, .56f, .82f); O(.69f, .36f, .1f); B(.66f, .54f, .82f, .5f, .88f, .64f, .88f, .82f); break;
                case "window": case "lantern": Arc(.5f, .2f, .09f, 180, 360); L(.34f, .28f, .66f, .28f); Poly(false, .34f, .28f, .27f, .74f, .73f, .74f, .66f, .28f); L(.24f, .84f, .76f, .84f); B(.5f, .66f, .36f, .56f, .48f, .5f, .5f, .4f); B(.5f, .66f, .64f, .56f, .52f, .5f, .5f, .4f); break;
                case "pot": B(.18f, .4f, .18f, .92f, .82f, .92f, .82f, .4f); L(.12f, .4f, .88f, .4f); L(.3f, .88f, .24f, .95f); L(.7f, .88f, .76f, .95f); B(.38f, .3f, .3f, .22f, .46f, .16f, .38f, .06f); B(.6f, .3f, .52f, .22f, .68f, .16f, .6f, .06f); break;
                case "letter": R(.12f, .24f, .76f, .54f); L(.12f, .26f, .5f, .56f, .88f, .26f); break;
                case "heart": Star(p, V(.5f, .56f), .2f * s, c); B(.5f, .86f, .02f, .58f, .1f, .1f, .5f, .32f); B(.5f, .86f, .98f, .58f, .9f, .1f, .5f, .32f); break;
                case "sand": B(.1f, .8f, .4f, .74f, .4f, .34f, .5f, .34f); B(.9f, .8f, .6f, .74f, .6f, .34f, .5f, .34f); L(.1f, .8f, .9f, .8f); O(.44f, .62f, .02f, true); O(.56f, .56f, .02f, true); O(.6f, .7f, .02f, true); O(.36f, .72f, .02f, true); break;
                case "clock": O(.5f, .5f, .36f); L(.5f, .28f, .5f, .5f, .66f, .6f); break;
                case "cart": case "trip": L(.08f, .3f, .22f, .34f); Poly(false, .22f, .34f, .86f, .34f, .76f, .62f, .3f, .62f); O(.52f, .74f, .13f); O(.52f, .74f, .02f, true); break;
                case "orders": Poly(false, .2f, .14f, .8f, .14f, .8f, .86f, .7f, .8f, .6f, .86f, .5f, .8f, .4f, .86f, .3f, .8f, .2f, .86f); L(.34f, .34f, .66f, .34f); L(.34f, .5f, .58f, .5f); break;
                case "skip": L(.24f, .25f, .5f, .5f, .24f, .75f); L(.52f, .25f, .78f, .5f, .52f, .75f); break;
                case "copy": R(.2f, .3f, .44f, .54f); L(.36f, .3f, .36f, .16f, .8f, .16f); L(.8f, .16f, .8f, .7f, .64f, .7f); break;
                case "refund": Arc(.5f, .54f, .3f, -200, 80); L(.12f, .34f, .22f, .62f, .44f, .46f); break;
                case "gloves": B(.3f, .86f, .24f, .5f, .22f, .3f, .3f, .22f); B(.3f, .22f, .4f, .1f, .6f, .1f, .64f, .3f); B(.64f, .48f, .78f, .3f, .9f, .4f, .7f, .64f); L(.7f, .64f, .64f, .86f); L(.28f, .74f, .66f, .74f); L(.64f, .3f, .64f, .48f); break;
                case "tweezers": B(.5f, .12f, .3f, .3f, .3f, .6f, .44f, .88f); B(.5f, .12f, .7f, .3f, .7f, .6f, .56f, .88f); break;
                case "mallet": R(.22f, .16f, .56f, .26f); W(.1f); L(.5f, .42f, .5f, .88f); break;
                case "chair": L(.24f, .14f, .24f, .88f); L(.24f, .54f, .76f, .54f); L(.76f, .54f, .76f, .88f); L(.24f, .24f, .4f, .24f, .4f, .54f); break;
                case "gather": W(.08f); L(.1f, .5f, .5f, .5f); Oval(.68f, .5f, .2f, .16f, true); break;
                case "furnace": B(.14f, .84f, .14f, .06f, .86f, .06f, .86f, .84f); L(.1f, .84f, .9f, .84f); B(.34f, .84f, .34f, .46f, .66f, .46f, .66f, .84f); Flame(.5f, .8f, .12f); break;
                case "glory": O(.5f, .5f, .36f); O(.5f, .5f, .2f); Flame(.5f, .62f, .1f); break;
                case "annealer": R(.18f, .22f, .64f, .5f); L(.26f, .72f, .26f, .88f); L(.74f, .72f, .74f, .88f); O(.5f, .47f, .12f); L(.62f, .47f, .7f, .47f); break;
                case "coal": Poly(false, .16f, .8f, .24f, .58f, .42f, .54f, .5f, .8f); Poly(false, .5f, .8f, .54f, .56f, .74f, .56f, .84f, .8f); Poly(false, .34f, .52f, .42f, .3f, .6f, .32f, .66f, .52f); break;
                case "skylight": Poly(false, .3f, .2f, .84f, .2f, .7f, .56f, .16f, .56f); L(.57f, .2f, .43f, .56f); L(.23f, .38f, .77f, .38f); L(.3f, .7f, .24f, .86f); L(.5f, .7f, .46f, .86f); L(.7f, .7f, .68f, .86f); break;
                case "hood": Poly(false, .38f, .12f, .62f, .12f, .62f, .34f, .86f, .62f, .14f, .62f, .38f, .34f); B(.36f, .86f, .3f, .8f, .42f, .76f, .36f, .7f); B(.6f, .86f, .54f, .8f, .66f, .76f, .6f, .7f); break;
                case "lungs": L(.5f, .12f, .5f, .4f); B(.5f, .4f, .3f, .3f, .1f, .5f, .16f, .84f); B(.16f, .84f, .3f, .86f, .42f, .78f, .42f, .5f); B(.5f, .4f, .7f, .3f, .9f, .5f, .84f, .84f); B(.84f, .84f, .7f, .86f, .58f, .78f, .58f, .5f); break;
                case "cheeks": O(.42f, .5f, .3f); O(.36f, .42f, .025f, true); O(.56f, .42f, .025f, true); O(.62f, .58f, .1f); L(.78f, .54f, .94f, .5f); L(.78f, .64f, .92f, .68f); break;
                case "whistle": O(.36f, .6f, .2f); L(.36f, .4f, .88f, .4f); L(.88f, .4f, .88f, .56f, .54f, .56f); L(.5f, .28f, .46f, .16f); L(.66f, .28f, .7f, .14f); break;
                case "overtone": case "song": O(.28f, .74f, .1f, true); O(.7f, .66f, .1f, true); L(.38f, .74f, .38f, .24f, .8f, .16f); L(.8f, .16f, .8f, .66f); break;
                case "bellows": Poly(false, .14f, .3f, .7f, .44f, .7f, .56f, .14f, .7f); L(.7f, .5f, .94f, .5f); L(.3f, .34f, .3f, .66f); L(.46f, .38f, .46f, .62f); L(.14f, .3f, .04f, .22f); L(.14f, .7f, .04f, .78f); break;
                case "chorus": for (int i = 0; i < 3; i++) { O(.2f + i * .3f, .42f, .1f); Arc(.2f + i * .3f, .84f, .13f, 180, 360); O(.2f + i * .3f, .45f, .025f, true); } break;
                case "frit": O(.3f, .7f, .06f, true); O(.5f, .74f, .08f, true); O(.7f, .7f, .05f, true); O(.42f, .54f, .05f, true); O(.6f, .52f, .07f, true); O(.52f, .34f, .04f, true); O(.36f, .3f, .03f, true); O(.66f, .24f, .03f, true); break;
                case "mix": Arc(.5f, .5f, .36f, 0, 360); B(.5f, .14f, .84f, .34f, .16f, .66f, .5f, .86f); O(.36f, .4f, .05f, true); O(.64f, .6f, .05f); break;
                case "teach": R(.12f, .2f, .76f, .46f); L(.3f, .52f, .42f, .34f, .54f, .52f); L(.62f, .36f, .76f, .36f); L(.3f, .66f, .22f, .88f); L(.7f, .66f, .78f, .88f); break;
                case "copybook": R(.2f, .14f, .6f, .72f); L(.3f, .14f, .3f, .86f); O(.55f, .44f, .13f); L(.42f, .7f, .68f, .7f); break;
                case "bell": B(.2f, .74f, .34f, .66f, .26f, .2f, .5f, .2f); B(.8f, .74f, .66f, .66f, .74f, .2f, .5f, .2f); L(.16f, .74f, .84f, .74f); O(.5f, .84f, .06f, true); L(.5f, .1f, .5f, .2f); break;
                case "lamplighter": L(.22f, .92f, .6f, .24f); Flame(.68f, .3f, .14f); L(.6f, .24f, .5f, .2f); break;
                default: if (Enum.TryParse<Shape>(n, true, out var sh)) Shape_(sh.ToString()); else if (Enum.TryParse<Skin>(n, true, out var sk)) Skin_(sk.ToString()); else if (Enum.TryParse<Colour>(n, true, out var cl)) Jar(cl.ToString()); else if (n is "wick" or "juno" or "twins" or "vicar" or "ines" or "osei") Face(n); else O(.5f, .5f, .3f); break;
            }
        }
        static void Flame(float x, float y, float r) { B(x, y, x - r * 1.4f, y - r * .6f, x - r * .3f, y - r * 1.6f, x, y - r * 2.4f); B(x, y, x + r * 1.4f, y - r * .6f, x + r * .3f, y - r * 1.6f, x, y - r * 2.4f); }
        static void Sec(string v) { switch (v) { case "Hands": Draw(p, "gloves", new Rect(o, new Vector2(s, s)), c); break; case "Fire": Flame(.5f, .86f, .3f); Flame(.5f, .86f, .13f); break; case "Breath": B(.1f, .36f, .3f, .2f, .5f, .5f, .74f, .34f); Arc(.72f, .24f, .1f, -160, 90); B(.1f, .56f, .3f, .42f, .5f, .7f, .84f, .56f); B(.1f, .76f, .3f, .62f, .44f, .86f, .62f, .74f); break; case "Colour": Jar("Amber"); break; default: Draw(p, "people", new Rect(o, new Vector2(s, s)), c); break; } }
        static void Jar(string v)
        {
            Enum.TryParse<Colour>(v, true, out var k); var g = Ink.Glass(k); Col(g.A(.9f)); Poly(true, .24f, .44f, .76f, .44f, .76f, .8f, .7f, .87f, .3f, .87f, .24f, .8f); Col(c); B(.36f, .24f, .2f, .32f, .2f, .3f, .2f, .5f); L(.2f, .5f, .2f, .82f); B(.2f, .82f, .2f, .9f, .24f, .9f, .32f, .9f); L(.32f, .9f, .68f, .9f); B(.68f, .9f, .76f, .9f, .8f, .9f, .8f, .82f); L(.8f, .82f, .8f, .5f); B(.8f, .5f, .8f, .3f, .8f, .32f, .64f, .24f); R(.36f, .1f, .28f, .14f);
            // a mark for each, so nobody has to tell teal from green
            Col(Ink.Night.A(.85f)); W(.055f); switch (k) { case Colour.Amber: O(.5f, .66f, .08f, true); break; case Colour.Sea: B(.34f, .66f, .42f, .56f, .56f, .76f, .66f, .64f); break; case Colour.Cobalt: R(.42f, .58f, .16f, .16f, true); break; case Colour.Ruby: Poly(true, .5f, .54f, .6f, .66f, .5f, .78f, .4f, .66f); break; case Colour.Vaseline: L(.5f, .54f, .5f, .78f); L(.38f, .66f, .62f, .66f); break; case Colour.Moon: B(.56f, .54f, .36f, .56f, .36f, .76f, .56f, .78f); B(.56f, .54f, .48f, .62f, .48f, .72f, .56f, .78f); break; }
        }
        static void Shape_(string v)
        {
            switch (v)
            {
                case "Block": O(.5f, .4f, .26f); B(.16f, .5f, .2f, .92f, .8f, .92f, .84f, .5f); L(.12f, .5f, .22f, .5f); L(.78f, .5f, .88f, .5f); break;
                case "Jacks": L(.42f, .1f, .42f, .3f); L(.58f, .1f, .58f, .3f); B(.42f, .3f, .1f, .44f, .12f, .9f, .5f, .9f); B(.58f, .3f, .9f, .44f, .88f, .9f, .5f, .9f); L(.38f, .1f, .62f, .1f); L(.16f, .3f, .34f, .3f); L(.66f, .3f, .84f, .3f); break;
                case "Paddle": L(.14f, .3f, .86f, .3f); B(.14f, .3f, .2f, .74f, .34f, .76f, .36f, .78f); B(.86f, .3f, .8f, .74f, .66f, .76f, .64f, .78f); W(.1f); L(.24f, .86f, .76f, .86f); break;
                case "Optic": Oval(.5f, .54f, .34f, .32f); Oval(.5f, .54f, .16f, .32f); L(.5f, .22f, .5f, .86f); L(.5f, .22f, .5f, .1f); break;
                case "LongDrop": B(.5f, .06f, .5f, .5f, .3f, .6f, .3f, .74f); B(.3f, .74f, .3f, .96f, .7f, .96f, .7f, .74f); B(.7f, .74f, .7f, .6f, .5f, .5f, .5f, .06f); break;
                case "Twin": O(.5f, .3f, .19f); O(.5f, .68f, .22f); break;
                default: O(.5f, .54f, .32f); B(.32f, .48f, .34f, .38f, .42f, .33f, .5f, .32f); L(.5f, .08f, .5f, .22f); break;
            }
        }
        static void Skin_(string v)
        {
            O(.5f, .5f, .36f); W(.05f); switch (v)
            {
                case "Cane": B(.26f, .24f, .5f, .3f, .7f, .5f, .74f, .77f); B(.15f, .44f, .4f, .46f, .54f, .62f, .56f, .85f); B(.45f, .14f, .7f, .2f, .84f, .4f, .85f, .55f); break;
                case "Murrine": Flower(.4f, .4f, .11f); Flower(.62f, .52f, .11f); Flower(.42f, .66f, .09f); break;
                case "Leaf": Poly(true, .32f, .36f, .42f, .3f, .46f, .4f, .38f, .46f); Poly(true, .56f, .34f, .68f, .4f, .62f, .48f); Poly(true, .4f, .58f, .54f, .54f, .56f, .66f, .46f, .7f); Poly(true, .66f, .6f, .72f, .58f, .7f, .68f); break;
                case "Thread": for (int i = 0; i < 4; i++) { float y = .3f + i * .14f, w = Mathf.Sqrt(Mathf.Max(0, .1296f - (y - .5f) * (y - .5f))); B(.5f - w, y, .5f - w * .4f, y + .1f, .5f + w * .4f, y + .1f, .5f + w, y); } break;
                case "Crackle": L(.3f, .24f, .44f, .44f, .3f, .6f); L(.44f, .44f, .62f, .4f, .74f, .26f); L(.62f, .4f, .66f, .62f, .82f, .62f); L(.66f, .62f, .5f, .7f, .48f, .84f); break;
                default: B(.28f, .46f, .3f, .34f, .38f, .29f, .46f, .27f); break;
            }
        }
        static void Flower(float x, float y, float r) { for (int i = 0; i < 5; i++) { float a = i * 1.2566f; O(x + Mathf.Cos(a) * r * .75f, y + Mathf.Sin(a) * r * .75f, r * .42f, true); } var k = c; Col(Ink.Night); O(x, y, r * .3f, true); Col(k); }
        static void Kind_(string v)
        {
            switch (v)
            {
                case "Marble": O(.5f, .5f, .22f); B(.38f, .5f, .44f, .4f, .56f, .6f, .62f, .5f); break;
                case "Bead": O(.5f, .5f, .22f); O(.5f, .5f, .07f); B(.1f, .3f, .2f, .5f, .26f, .5f, .28f, .5f); B(.72f, .5f, .76f, .5f, .8f, .5f, .9f, .7f); break;
                case "Bauble": O(.5f, .58f, .3f); R(.43f, .2f, .14f, .08f); Arc(.5f, .15f, .06f, 90, 420); break;
                case "Bottle": Shape_("Jacks"); break;
                case "Lantern": Draw(p, "lantern", new Rect(o, new Vector2(s, s)), c); break;
                case "Bell": Draw(p, "bell", new Rect(o, new Vector2(s, s)), c); break;
                case "Float": O(.5f, .46f, .28f); B(.24f, .36f, .4f, .5f, .6f, .5f, .76f, .36f); B(.24f, .56f, .4f, .42f, .6f, .42f, .76f, .56f); B(.08f, .84f, .3f, .74f, .7f, .94f, .92f, .82f); break;
                case "Lens": B(.5f, .1f, .24f, .34f, .24f, .66f, .5f, .9f); B(.5f, .1f, .76f, .34f, .76f, .66f, .5f, .9f); L(.8f, .5f, .96f, .5f); L(.78f, .36f, .92f, .28f); L(.78f, .64f, .92f, .72f); break;
                case "Cloche": B(.2f, .82f, .16f, .1f, .84f, .1f, .8f, .82f); L(.12f, .82f, .88f, .82f); O(.5f, .2f, .05f, true); B(.5f, .82f, .5f, .66f, .46f, .62f, .4f, .56f); B(.5f, .7f, .54f, .6f, .6f, .56f, .62f, .5f); break;
                case "Dome": Arc(.5f, .76f, .38f, 180, 360); L(.08f, .76f, .92f, .76f); B(.5f, .38f, .34f, .5f, .32f, .64f, .32f, .76f); B(.5f, .38f, .66f, .5f, .68f, .64f, .68f, .76f); L(.5f, .38f, .5f, .28f); break;
                case "Moonlet": O(.5f, .46f, .24f); O(.42f, .42f, .05f); O(.58f, .54f, .035f); L(.38f, .84f, .38f, .76f); L(.5f, .92f, .5f, .8f); L(.62f, .84f, .62f, .76f); break;
                case "Moon": O(.5f, .5f, .4f); O(.38f, .38f, .09f); O(.62f, .56f, .12f); O(.4f, .68f, .05f); O(.64f, .3f, .04f, true); break;
            }
        }

        // ------------------------------------------------------------------ faces
        static readonly Color[] skins = { new(.93f, .76f, .62f), new(.84f, .62f, .46f), new(.62f, .42f, .29f), new(.43f, .28f, .20f), new(.96f, .82f, .72f) }, hairs = { new(.20f, .14f, .11f), new(.46f, .27f, .14f), new(.78f, .56f, .28f), new(.72f, .70f, .66f), new(.62f, .26f, .13f) }, cloth = { new(.62f, .22f, .18f), new(.22f, .40f, .44f), new(.72f, .52f, .20f), new(.36f, .40f, .24f), new(.38f, .30f, .48f) };
        /// <summary>The same name always gets the same face. The six have their own.</summary>
        static void Face(string name)
        {
            uint h = 2166136261; foreach (char q in name.ToLowerInvariant()) h = (h ^ q) * 16777619; h ^= h >> 15; string n = name.ToLowerInvariant(); int id = n.Contains("wick") ? 0 : n.Contains("juno") ? 1 : n.Contains("twin") || n.StartsWith("hal") ? 2 : n.Contains("vicar") ? 3 : n.Contains("ines") ? 4 : n.Contains("osei") ? 5 : n.Contains("orla") ? 6 : -1;
            if (id == 2) { var keep = o; float ks = s; s = ks * .74f; o = keep + new Vector2(-.06f, .16f) * ks; One(skins[4], hairs[4], cloth[3], 1, 0, false); o = keep + new Vector2(.34f, .16f) * ks; One(skins[4], hairs[4], cloth[2], 1, 0, false); o = keep; s = ks; return; }
            switch (id) { case 0: One(skins[4], hairs[2], cloth[2], 1, 0, true); break; case 1: One(skins[2], hairs[0], cloth[0], 2, 0, false); break; case 3: One(skins[0], hairs[3], Ink.Night, 0, 2, false); break; case 4: One(skins[1], hairs[0], cloth[1], 3, 0, false); break; case 5: One(skins[3], hairs[0], cloth[4], 4, 1, false); break; case 6: One(skins[0], hairs[3], cloth[0], 4, 1, false); break; default: One(skins[h % 5], hairs[(h >> 4) % 5], cloth[(h >> 8) % 5], (int)((h >> 12) % 5), (int)((h >> 16) % 3), false); break; }
        }
        /// <summary>hat: 0 bald with a fringe, 1 tousled, 2 flat cap, 3 woolly hat, 4 bun. face: 0 plain, 1 spectacles, 2 whiskers.</summary>
        static void One(Color skin, Color hair, Color coat, int hat, int face, bool small)
        {
            var ink = new Color(.12f, .08f, .06f); if (hat == 4) { Col(hair); O(.5f, .14f, .1f, true); } if (hat is 1 or 4) { Col(hair); O(.5f, .4f, .3f, true); }
            Col(coat); p.BeginPath(); p.MoveTo(V(.12f, 1)); p.BezierCurveTo(V(.14f, .7f), V(.86f, .7f), V(.88f, 1)); p.ClosePath(); p.Fill(); Col(skin); Oval(.5f, .46f, .24f, .28f, true); Col(Color.Lerp(coat, Color.white, .22f)); Oval(.5f, .78f, .22f, .075f, true);
            Col(hair); switch (hat) { case 0: O(.26f, .46f, .07f, true); O(.74f, .46f, .07f, true); break; case 1: p.BeginPath(); p.MoveTo(V(.24f, .42f)); p.BezierCurveTo(V(.2f, .02f), V(.8f, .02f), V(.76f, .42f)); p.LineTo(V(.64f, .3f)); p.LineTo(V(.56f, .36f)); p.LineTo(V(.44f, .28f)); p.LineTo(V(.34f, .37f)); p.ClosePath(); p.Fill(); break; case 2: Col(Color.Lerp(coat, Ink.Night, .45f)); p.BeginPath(); p.MoveTo(V(.2f, .32f)); p.BezierCurveTo(V(.18f, .06f), V(.76f, .06f), V(.78f, .28f)); p.LineTo(V(.92f, .36f)); p.LineTo(V(.24f, .36f)); p.ClosePath(); p.Fill(); break; case 3: Col(coat); p.BeginPath(); p.MoveTo(V(.23f, .34f)); p.BezierCurveTo(V(.22f, .02f), V(.78f, .02f), V(.77f, .34f)); p.ClosePath(); p.Fill(); Col(Color.Lerp(coat, Color.white, .3f)); p.lineWidth = .09f * s; L(.25f, .33f, .75f, .33f); O(.5f, .08f, .06f, true); break; case 4: p.BeginPath(); p.MoveTo(V(.25f, .44f)); p.BezierCurveTo(V(.22f, .08f), V(.78f, .08f), V(.75f, .44f)); p.BezierCurveTo(V(.7f, .28f), V(.5f, .26f), V(.4f, .27f)); p.BezierCurveTo(V(.32f, .3f), V(.28f, .36f), V(.25f, .44f)); p.ClosePath(); p.Fill(); break; }
            Col(ink); O(.41f, .47f, .028f, true); O(.59f, .47f, .028f, true); W(.03f); B(.42f, .61f, .46f, .65f, .54f, .65f, .58f, .61f); Col(new Color(.8f, .32f, .22f, .3f)); O(.35f, .56f, .05f, true); O(.65f, .56f, .05f, true);
            if (face == 1) { Col(ink); W(.026f); O(.41f, .47f, .075f); O(.59f, .47f, .075f); L(.485f, .46f, .515f, .46f); } else if (face == 2) { Col(hair); W(.06f); B(.36f, .6f, .42f, .54f, .47f, .55f, .5f, .58f); B(.64f, .6f, .58f, .54f, .53f, .55f, .5f, .58f); }
        }

        // ------------------------------------------------------------------ glass
        /// <summary>The outline of a real piece, exactly as it came off the pipe, hung from its pipe end.</summary>
        public static void Piece(Painter2D q, Piece g, Rect r, bool found = true)
        {
            if (g?.R == null || g.R.Length < 4) return; p = q; float maxR = .01f, len = .01f, y0 = g.Y[0]; int n = g.R.Length; for (int i = 0; i < n; i++) { maxR = Mathf.Max(maxR, g.R[i] + Mathf.Abs(g.SX[i])); len = Mathf.Max(len, g.Y[i] - y0); }
            float k = Mathf.Min(r.width * .46f / maxR, r.height * .86f / len); if (float.IsNaN(k) || float.IsInfinity(k)) return; var top = new Vector2(r.center.x, r.center.y - len * k * .5f); var col = Ink.Glass(g.Colour);
            Vector2 At(int i, int side) => top + new Vector2((g.SX[i] + side * g.R[i]) * k, (g.Y[i] - y0) * k);
            p.lineJoin = LineJoin.Round; p.lineCap = LineCap.Round; p.BeginPath(); p.MoveTo(At(0, -1)); for (int i = 1; i < n; i++) p.LineTo(At(i, -1)); for (int i = n - 1; i >= 0; i--) p.LineTo(At(i, 1)); p.ClosePath(); p.fillColor = found ? col.A(g.Burst ? .16f : .34f) : Ink.Night.A(.6f); p.Fill(); p.strokeColor = found ? Color.Lerp(col, Color.white, .35f) : Ink.Dim.A(.5f); p.lineWidth = Mathf.Max(1.4f, r.width * .022f); p.Stroke(); if (!found) return;
            p.strokeColor = Color.white.A(.55f); p.lineWidth = Mathf.Max(1, r.width * .018f); p.BeginPath(); int a = n / 4, b = n * 5 / 8; for (int i = a; i <= b; i++) { var v = top + new Vector2((g.SX[i] - g.R[i] * .62f) * k, (g.Y[i] - y0) * k); if (i == a) p.MoveTo(v); else p.LineTo(v); } p.Stroke();
            p.strokeColor = col.A(.75f); if (g.Skin == Skin.Cane || g.Skin == Skin.Thread) for (int j = 0; j < 5; j++) { p.BeginPath(); for (int i = 0; i < n; i++) { float ph = j * 1.2566f + i * (.08f + g.Twist * .22f); if (Mathf.Cos(ph) < 0) { p.Stroke(); p.BeginPath(); continue; } var v = top + new Vector2((g.SX[i] + g.R[i] * Mathf.Sin(ph)) * k, (g.Y[i] - y0) * k); if (i == 0 || Mathf.Cos(ph - .08f - g.Twist * .22f) < 0) p.MoveTo(v); else p.LineTo(v); } p.Stroke(); }
        }
    }
}
