using System;
using UnityEngine;
using UnityEngine.UIElements;
using OGB.Rules;

namespace OGB
{
    /// <summary>The look of everything flat: chalk on slate, brass, candlelight. Colours, small layout helpers, and the four surfaces, which are made from noise at start instead of loaded.</summary>
    public static class Ink
    {
        static Color C(uint c, float a = 1) => new(((c >> 16) & 255) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f, a);
        public static readonly Color Chalk = C(0xF3EBDA), Dim = C(0xBDB29D), Faint = C(0xF3EBDA, .16f), Night = C(0x0C0A09), Slate = C(0x1B1C1E), Brass = C(0xE0AC4C), BrassDark = C(0x7A5520), Ember = C(0xFF8B3D), Hot = C(0xFFD9A0), Paper = C(0xEADDC0), Brown = C(0x38291D), Good = C(0xB4D79A), Wax = C(0xB43A2E);
        public static Color Glass(Colour c) => c switch { Colour.Amber => C(0xF4A53C), Colour.Sea => C(0x62C6A8), Colour.Cobalt => C(0x5A86F2), Colour.Ruby => C(0xE0445A), Colour.Vaseline => C(0xCBF255), Colour.Moon => C(0xCFC6FA), _ => C(0xDCE9EC) };
        public static Color A(this Color c, float a) { c.a *= a; return c; }

        // ------------------------------------------------------------------ surfaces
        public static Texture2D SlateTex, BrassTex, PaperTex, TagTex, GlowTex, PlateTex;
        static float H(int x, int y) { uint h = (uint)(x * 374761393 + y * 668265263); h = (h ^ (h >> 13)) * 1274126177; return ((h ^ (h >> 16)) & 0xffff) / 65535f; }
        static float V(float x, float y) { int i = Mathf.FloorToInt(x), j = Mathf.FloorToInt(y); float u = x - i, v = y - j; u = u * u * (3 - 2 * u); v = v * v * (3 - 2 * v); return Mathf.Lerp(Mathf.Lerp(H(i, j), H(i + 1, j), u), Mathf.Lerp(H(i, j + 1), H(i + 1, j + 1), u), v); }
        static float F(float x, float y) => V(x, y) * .5f + V(x * 2.1f, y * 2.1f) * .3f + V(x * 4.3f, y * 4.3f) * .2f;
        /// <summary>Distance inside a rounded box, in pixels (negative = outside).</summary>
        static float Box(float x, float y, int n, float inset, float r) { float h = n / 2f - inset, dx = Mathf.Abs(x + .5f - n / 2f) - (h - r), dy = Mathf.Abs(y + .5f - n / 2f) - (h - r); return r - (new Vector2(Mathf.Max(dx, 0), Mathf.Max(dy, 0)).magnitude + Mathf.Min(Mathf.Max(dx, dy), 0)); }
        static Texture2D Make(int n, Func<int, int, Color> f) { var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.HideAndDontSave }; var p = new Color32[n * n]; for (int y = 0; y < n; y++) for (int x = 0; x < n; x++) p[y * n + x] = f(x, y); t.SetPixels32(p); t.Apply(false, true); return t; }
        public static void MakeSurfaces()
        {
            if (SlateTex) return;
            // near-black glass over slate: old chalk smears in it, a worn brass line round the edge
            SlateTex = Make(160, (x, y) => { float d = Box(x, y, 160, 1, 15), smear = Mathf.Clamp01(F(x * .022f + y * .009f, y * .06f) * 1.7f - .72f), g = H(x, y) * .018f; var c = Color.Lerp(C(0x151416), C(0x2B2A2A), smear * .55f); c.r += g; c.g += g; c.b += g; float line = Mathf.Clamp01(1.4f - Mathf.Abs(d - 3.2f)) * (.32f + .5f * F(x * .09f, y * .09f)); c = Color.Lerp(c, C(0xB98A45), line * .75f); c.a = Mathf.Clamp01(d) * Mathf.Lerp(.975f, 1, line); return c; });
            // rolled brass: a bright shoulder, a dull belly, scratches
            BrassTex = Make(96, (x, y) => { float d = Box(x, y, 96, 1, 14), v = y / 95f; var c = Color.Lerp(C(0xA9762B), C(0xEDBE63), Mathf.SmoothStep(0, 1, v)); c = Color.Lerp(c, C(0xFFE6AA), Mathf.Clamp01(1.5f - Mathf.Abs(d - 3)) * (v > .5f ? .8f : .12f)); c = Color.Lerp(c, C(0x5A3B12), Mathf.Clamp01(2.4f - d) * .8f); float s = (F(x * .05f, y * .8f) - .5f) * .12f; c.r += s; c.g += s; c.b += s * .7f; c.a = Mathf.Clamp01(d); return c; });
            // laid paper with a deckle edge
            PaperTex = Make(160, (x, y) => { float rag = (F(x * .13f, y * .13f) - .5f) * 5, d = Box(x, y, 160, 4, 5) + rag; var c = Color.Lerp(C(0xD9C7A0), C(0xF1E6CC), F(x * .03f, y * .03f) * .8f + .25f); c = Color.Lerp(c, C(0xA98B58), Mathf.Clamp01(1 - d / 9) * .5f); float g = (H(x, y) - .5f) * .035f + (y % 5 == 0 ? -.012f : 0); c.r += g; c.g += g; c.b += g; c.a = Mathf.Clamp01(d); return c; });
            // a frame somebody drew with the side of a stick of chalk
            TagTex = Make(128, (x, y) => { float wob = (V(x * .05f, y * .05f) - .5f) * 3.4f, d = Box(x, y, 128, 4, 12) + wob, grain = Mathf.Clamp01(H(x, y) * 1.5f - .15f) * (.55f + .6f * F(x * .2f, y * .2f)); float line = Mathf.Clamp01(1.9f - Mathf.Abs(d - 1)) * grain; var c = Color.Lerp(C(0x121113), C(0xF3EBDA), line); c.a = Mathf.Max(Mathf.Clamp01(d) * .92f, line); return c; });
            // a breath of soot behind bare words: hardly there in the dark, and enough of it in the light (glass is bright, and light blends as light)
            PlateTex = Make(96, (x, y) => { float k = Mathf.SmoothStep(0, 1, Mathf.Clamp01(Box(x, y, 96, 1, 24) / 9)); var c = C(0x100E0F); c.a = k * .9f; return c; });
            GlowTex = Make(64, (x, y) => { float r = new Vector2(x - 31.5f, y - 31.5f).magnitude / 32, a = Mathf.Clamp01(1 - r); return new Color(1, 1, 1, a * a * (3 - 2 * a) * .8f); });
        }
        static T Nine<T>(T e, Texture2D t, int s, float scale) where T : VisualElement { e.style.backgroundImage = Background.FromTexture2D(t); e.style.unitySliceLeft = e.style.unitySliceRight = e.style.unitySliceTop = e.style.unitySliceBottom = s; e.style.unitySliceScale = scale; e.style.backgroundColor = Color.clear; return e; }
        public static T Slated<T>(this T e) where T : VisualElement => Nine(e, SlateTex, 24, .8f);
        public static T Brassy<T>(this T e) where T : VisualElement => Nine(e, BrassTex, 20, .7f);
        public static T Papery<T>(this T e) where T : VisualElement => Nine(e, PaperTex, 26, .8f);
        public static T Chalked<T>(this T e) where T : VisualElement => Nine(e, TagTex, 20, .7f);
        public static T Plated<T>(this T e) where T : VisualElement => Nine(e, PlateTex, 30, .6f);
        /// <summary>Only our own thin line of brass, and only up and down.</summary>
        public static ScrollView Scroll(string cls) { var s = new ScrollView(ScrollViewMode.Vertical) { horizontalScrollerVisibility = ScrollerVisibility.Hidden, verticalScrollerVisibility = ScrollerVisibility.Auto, touchScrollBehavior = ScrollView.TouchScrollBehavior.Clamped, mouseWheelScrollSize = 60 }; return s.Cls(cls); }

        // ------------------------------------------------------------------ layout
        public static T Cls<T>(this T e, string c) where T : VisualElement { foreach (var s in c.Split(' ')) if (s != "") e.AddToClassList(s); return e; }
        public static T Dead<T>(this T e) where T : VisualElement { e.pickingMode = PickingMode.Ignore; return e; }
        public static T See<T>(this T e, bool on) where T : VisualElement { var d = on ? DisplayStyle.Flex : DisplayStyle.None; if (e.style.display != d) e.style.display = d; return e; }
        public static bool Seen(this VisualElement e) => e.style.display != DisplayStyle.None;
        public static T With<T>(this T e, params VisualElement[] k) where T : VisualElement { foreach (var q in k) if (q != null) e.Add(q); return e; }
        public static VisualElement Div(string cls, params VisualElement[] k) => new VisualElement().Dead().Cls(cls).With(k);
        /// <summary>A piece of text. Classes: t-xs t-s t-m t-l t-xl t-xxl for the size, disp hand bold for the letters, dim brass good for the colour.</summary>
        public static Label Txt(string s, string cls = "t-m") => new Label(Clean(s)) { pickingMode = PickingMode.Ignore, enableRichText = false }.Cls("txt " + cls);
        public static void Say(this Label l, string s) { s ??= ""; if (!ReferenceEquals(l.userData, s) && (l.userData as string) != s) { l.userData = s; l.text = Clean(s); } }
        /// <summary>Our letters have no star; the money sign is always drawn. Words that carry one lose it here.</summary>
        static string Clean(string s) => s == null ? "" : s.IndexOf('\u2726') < 0 ? s : s.Replace(" \u2726", "").Replace("\u2726", "");
    }

    /// <summary>A picture drawn with a pen instead of loaded from a file.</summary>
    public class Pic : VisualElement
    {
        public Action<Painter2D, Rect> Pen;
        public Pic(Action<Painter2D, Rect> pen, float w = 0, float h = 0) { Pen = pen; pickingMode = PickingMode.Ignore; if (w > 0) { style.width = w; style.minWidth = w; style.height = h > 0 ? h : w; style.minHeight = h > 0 ? h : w; } generateVisualContent += c => { var r = contentRect; if (r.width > 1 && r.height > 1) Pen?.Invoke(c.painter2D, r); }; }
        public Pic(string icon, float size, Color? c = null) : this((Action<Painter2D, Rect>)null, size) { Icon = icon; Tint = c ?? Ink.Chalk; Pen = (p, r) => Icons.Draw(p, Icon, r, Tint); AddToClassList("icon"); }
        public string Icon; public Color Tint = Ink.Chalk;
        public void Set(string icon) { if (Icon != icon) { Icon = icon; MarkDirtyRepaint(); } }
        public void Set(string icon, Color c) { if (Icon != icon || Tint != c) { Icon = icon; Tint = c; MarkDirtyRepaint(); } }
    }

    /// <summary>Anything that can be pressed: by a finger, a mouse, a key or a gamepad. With Hold above 0 it has to be held, and shows how long still.</summary>
    public class Btn : VisualElement
    {
        public Action Click; public float Hold; public string Sound = "tap"; public Func<string> Hint;
        float held; bool down; public float Held => held; readonly VisualElement fill; Vector2 from;
        public Btn(string cls, Action click, params VisualElement[] kids)
        {
            Click = click; this.Cls("btn " + cls); fill = Ink.Div("holdfill").See(false); Add(fill); this.With(kids);
            RegisterCallback<PointerDownEvent>(e => { if (e.button > 0) return; from = e.position; Press(true); if (Hold > 0) this.CapturePointer(e.pointerId); });
            RegisterCallback<PointerMoveEvent>(e => { if (down && Hold <= 0 && ((Vector2)e.position - from).sqrMagnitude > 22 * 22) Press(false); });
            RegisterCallback<PointerUpEvent>(e => { bool was = down; Press(false); if (Hold > 0) this.ReleasePointer(e.pointerId); if (was && Hold <= 0) Fire(); });
            RegisterCallback<PointerLeaveEvent>(_ => { if (Hold <= 0) Press(false); });
            RegisterCallback<PointerCancelEvent>(_ => Press(false)); RegisterCallback<PointerCaptureOutEvent>(_ => Press(false));
        }
        public Btn(string text, string cls, Action click) : this(cls, click, Ink.Txt(text, "t-m btntext")) { }
        public bool On { get => enabledSelf; set { if (enabledSelf != value) SetEnabled(value); } }
        public void Press(bool d) { if (down == d) return; down = d && On; EnableInClassList("down", down); if (Hold > 0) { if (down) Ui.Holding = this; else { held = 0; fill.See(false); } } }
        public void Fire() { if (!On) return; if (Sound != "") Ui.Snd(Sound); Click?.Invoke(); }
        /// <summary>Called every frame while a held button is held.</summary>
        public bool Tick(float dt) { if (!down) return false; held += dt; fill.See(true); fill.style.width = Length.Percent(Mathf.Clamp01(held / Hold) * 100); if (held >= Hold) { Press(false); Fire(); return false; } return true; }
    }
}
