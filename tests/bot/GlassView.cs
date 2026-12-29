using System; using System.Globalization; using System.IO; using System.Text; using OGB.Rules;
/// <summary>Draws the glass as it swells, every shape in a row, so its feel can be judged without the game.</summary>
static class GlassView
{
    static string Num1(Blob b) => (1 - Math.Min(1, b.Even)).ToString("0.00", CultureInfo.InvariantCulture);
    public static void Write(string path)
    {
        var sb = new StringBuilder("<body style='background:#120d0c;margin:0;font:12px sans-serif;color:#cba'>"); var inv = CultureInfo.InvariantCulture; string F(float v) => v.ToString("0.0", inv);
        void Row(string name, Action<GameRules> set, float turn, Kind kind = Kind.Marble)
        {
            var g = Unit.Rich(3); g.Refund("bellows"); foreach (var id in new[] { "mallet", "tweezers", "chair", "chair", "chair" }) g.Refund(id); g.SetShape(Shape.Free); g.SetSkin(Skin.Plain); g.SetColour(Colour.Clear); g.SetMix(null); set(g); g.SetKind(kind); sb.Append($"<div style='display:flex;align-items:center'><div style='width:90px'>{name}<br>turn {turn}</div>"); float[] at = { 0, .15f, .3f, .5f, .7f, .85f, 1, 1.15f, 1.3f }; int k = 0; bool blow = false; var was = g.Last; int second = 0;
            for (int i = 0; i < 1500 && g.Last == was; i++) { if (g.Blob.Phase == Phase.Ready && i > 50) blow = true; if (g.Blob.Breath == 1 && g.Shape == Shape.Twin && g.Blob.Sing >= 1) { blow = false; } if (g.Blob.Breath == 2 && second == 0) { second = 1; k = 1; } g.Step(1 / 60f, blow, turn); if (i > 50 && k < at.Length && g.Blob.Sing >= at[k]) { k++; Draw(g.Blob); } } sb.Append("</div>");
        }
        void Draw(Blob b)
        {
            const float s = 30; sb.Append("<svg width=165 height=130 viewBox='-6 -65 165 130'>"); for (int i = 0; i < Blob.N - 1; i++) { float t = (b.T[i] + b.T[i + 1]) / 2; string c = t > .75f ? "#ffd9a0" : t > .55f ? "#ff9838" : t > .4f ? "#e0531c" : t > .25f ? "#8c3a2c" : "#7fa6b8"; sb.Append($"<polygon fill='{c}' stroke='#0004' points='{F(b.Y[i] * s)},{F((-b.SY[i] - b.R[i]) * s)} {F(b.Y[i + 1] * s)},{F((-b.SY[i + 1] - b.R[i + 1]) * s)} {F(b.Y[i + 1] * s)},{F((-b.SY[i + 1] + b.R[i + 1]) * s)} {F(b.Y[i] * s)},{F((-b.SY[i] + b.R[i]) * s)}'/>"); }
            sb.Append($"<text x=0 y=60 fill=#998 font-size=9>s{b.Sing:0.00} e{b.Even:0.00} th{b.Thin:0.00} ta{b.Tall:0.0} sl{Num1(b)} h{b.Heat:0.00} t{b.Life:0.0}</text></svg>");
        }
        Row("Free", g => { }, 0); Row("Free", g => { }, 5); Row("Free", g => { }, 13); foreach (Shape s in new[] { Shape.Block, Shape.Jacks, Shape.Paddle, Shape.Optic, Shape.LongDrop, Shape.Twin }) Row(s.ToString(), g => g.SetShape(s), s == Shape.LongDrop ? 0 : 3); Row("LongDrop", g => g.SetShape(Shape.LongDrop), 3); Row("Moon", g => g.SetColour(Colour.Moon), 0); Row("Cobalt", g => g.SetColour(Colour.Cobalt), 0); Row("Free Moonlet", g => g.GoTo(Place.Crater), 3, Kind.Moon); Row("Amber", g => g.SetColour(Colour.Amber), 0); File.WriteAllText(path, sb.ToString());
    }
}
