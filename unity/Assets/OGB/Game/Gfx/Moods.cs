using UnityEngine;
using OGB.Rules;

namespace OGB
{
    /// <summary>The colour script: what each place looks like in the dark and what it looks like once it is lit. Everything between is a blend.</summary>
    public struct Mood
    {
        public Vector3 Sun, Glow; public Color SunCol, Up, Side, Down, Zen, Hor, GlowCol, FogCol, FogSun, Dawn;
        public float Stars, Cloud, Tight, Fog, FogFall, FogY, Patch, FogMax, Halo, Wet, Pool, Frost, Moss, Env, Exposure, Bloom, Shaft, Sat;
        static Color C(float r, float g, float b, float k = 1) => new(r * k, g * k, b * k, 1);

        public static readonly Mood[] Dark = new Mood[5], Lit = new Mood[5];
        static Mood()
        {
            // The bench: soot, one fire, one cold window.
            var m = new Mood { Sun = new Vector3(.52f, .50f, .62f).normalized, Glow = new Vector3(.42f, .10f, .90f).normalized, SunCol = C(.34f, .52f, .95f, 1.5f), Up = C(.020f, .024f, .036f), Side = C(.022f, .017f, .016f), Down = C(.018f, .009f, .005f), Zen = C(.006f, .010f, .024f), Hor = C(.018f, .030f, .055f), GlowCol = C(.32f, .52f, .85f, .55f), FogCol = C(.020f, .015f, .013f), FogSun = C(.02f, .03f, .055f), Stars = 1, Cloud = .45f, Tight = 26, Fog = .05f, FogFall = .25f, FogY = 0, Patch = .45f, FogMax = .55f, Halo = .30f, Wet = .75f, Pool = .55f, Moss = .15f, Env = .55f, Exposure = .55f, Bloom = .55f, Shaft = .035f, Sat = 6 };
            Dark[0] = m; m.Up = C(.050f, .042f, .038f); m.Side = C(.075f, .052f, .036f); m.Down = C(.050f, .028f, .016f); m.FogCol = C(.045f, .030f, .020f); m.Halo = .36f; m.Env = 1; m.Exposure = .35f; m.Wet = .70f; Lit[0] = m;
            // The square: indigo after rain, then amber pools.
            m = new Mood { Sun = new Vector3(-.45f, .48f, .62f).normalized, Glow = new Vector3(-.30f, .07f, .95f).normalized, SunCol = C(.30f, .44f, .90f, .75f), Up = C(.026f, .034f, .070f), Side = C(.018f, .022f, .044f), Down = C(.010f, .010f, .016f), Zen = C(.007f, .011f, .034f), Hor = C(.030f, .042f, .088f), GlowCol = C(.34f, .52f, .90f, .75f), FogCol = C(.020f, .026f, .050f), FogSun = C(.02f, .03f, .06f), Stars = .9f, Cloud = .5f, Tight = 18, Fog = .016f, FogFall = .16f, FogY = 0, Patch = .6f, FogMax = .85f, Halo = .30f, Wet = 1, Pool = .72f, Moss = .5f, Env = .8f, Exposure = .65f, Bloom = .6f, Shaft = .0085f, Sat = 8 };
            Dark[1] = m; m.Up = C(.050f, .050f, .082f); m.Side = C(.080f, .054f, .042f); m.Down = C(.046f, .030f, .020f); m.Hor = C(.060f, .056f, .092f); m.FogCol = C(.060f, .042f, .038f); m.Fog = .011f; m.Halo = .42f; m.Exposure = .40f; Lit[1] = m;
            // The harbour: teal, bottle green, sodium gold.
            m = new Mood { Sun = new Vector3(-.55f, .42f, .66f).normalized, Glow = new Vector3(-.62f, .06f, .75f).normalized, SunCol = C(.26f, .56f, .72f, .8f), Up = C(.016f, .038f, .046f), Side = C(.012f, .026f, .032f), Down = C(.006f, .014f, .016f), Zen = C(.004f, .014f, .024f), Hor = C(.018f, .055f, .066f), GlowCol = C(.28f, .62f, .72f, .7f), FogCol = C(.012f, .036f, .042f), FogSun = C(.015f, .045f, .055f), Stars = .7f, Cloud = .6f, Tight = 14, Fog = .012f, FogFall = .10f, FogY = 0, Patch = .7f, FogMax = .9f, Halo = .30f, Wet = 1, Pool = .6f, Moss = .6f, Env = .8f, Exposure = .70f, Bloom = .6f, Shaft = .0075f, Sat = 8 };
            Dark[2] = m; m.Up = C(.034f, .058f, .062f); m.Side = C(.066f, .056f, .034f); m.Down = C(.026f, .028f, .022f); m.Hor = C(.044f, .078f, .080f); m.FogCol = C(.040f, .050f, .044f); m.Fog = .007f; m.Halo = .40f; m.Exposure = .45f; Lit[2] = m;
            // The observatory: violet, silver, brass, the first green of a morning.
            m = new Mood { Sun = new Vector3(.50f, .55f, .55f).normalized, Glow = new Vector3(.66f, .03f, .72f).normalized, SunCol = C(.52f, .50f, .98f, .9f), Up = C(.034f, .032f, .070f), Side = C(.024f, .022f, .046f), Down = C(.014f, .014f, .026f), Zen = C(.010f, .010f, .036f), Hor = C(.046f, .038f, .088f), GlowCol = C(.46f, .50f, .95f, .6f), FogCol = C(.030f, .028f, .062f), FogSun = C(.03f, .03f, .07f), Dawn = C(.20f, .55f, .42f), Stars = 1.5f, Cloud = .32f, Tight = 22, Fog = .008f, FogFall = .22f, FogY = -4, Patch = .7f, FogMax = .92f, Halo = .26f, Wet = .45f, Pool = .35f, Frost = .75f, Env = .9f, Exposure = .65f, Bloom = .6f, Shaft = .0065f, Sat = 8 };
            Dark[3] = m; m.Up = C(.052f, .060f, .088f); m.Side = C(.070f, .058f, .056f); m.Down = C(.032f, .030f, .036f); m.Hor = C(.070f, .088f, .118f); m.FogCol = C(.046f, .052f, .070f); m.Dawn.a = 1; m.Frost = .45f; m.Halo = .34f; m.Exposure = .45f; Lit[3] = m;
            Dark[3].Dawn.a = .12f;
            // The crater: bone on black, and then every colour there is.
            m = new Mood { Sun = new Vector3(-.60f, .40f, .30f).normalized, Glow = new Vector3(.10f, .10f, .98f).normalized, SunCol = C(.80f, .86f, 1.0f, .9f), Up = C(.026f, .030f, .040f), Side = C(.018f, .020f, .028f), Down = C(.016f, .017f, .020f), Zen = C(.003f, .004f, .010f), Hor = C(.018f, .022f, .036f), GlowCol = C(.62f, .74f, 1.0f, .55f), FogCol = C(.026f, .029f, .038f), FogSun = C(.04f, .045f, .06f), Stars = 1.7f, Cloud = .15f, Tight = 9, Fog = .0035f, FogFall = .07f, FogY = 0, Patch = .8f, FogMax = .85f, Halo = .26f, Wet = 0, Pool = 0, Frost = 0, Env = .8f, Exposure = .60f, Bloom = .65f, Shaft = .004f, Sat = 6 };
            Dark[4] = m; m.Up = C(.050f, .050f, .062f); m.Side = C(.066f, .056f, .056f); m.Down = C(.040f, .034f, .032f); m.Hor = C(.040f, .042f, .062f); m.Halo = .36f; m.Exposure = .45f; Lit[4] = m;
            // Air that is there, but does not lay a veil over the blacks: the glass has to be the brightest thing in the room.
            for (int i = 0; i < 5; i++) { Clear(ref Dark[i], i); Clear(ref Lit[i], i); }
        }
        static void Clear(ref Mood m, int i) { m.Fog *= .4f; m.Halo *= .4f; m.FogCol *= .6f; m.Hor *= .5f; m.Shaft *= .5f; if (i == 3) { m.GlowCol *= .55f; m.Zen *= .8f; } if (i == 4) { m.GlowCol *= .30f; m.Zen *= .6f; m.Hor *= .7f; m.Up *= .7f; } }
        /// <summary>For finding the right look in a running build (-ogb "tune Shaft .5"): field -> factor. "Lamps" is every lamp at once. Empty in a real game.</summary>
        public static readonly System.Collections.Generic.Dictionary<string, float> Tune = new();
        public static float Factor(string n) => Tune.Count > 0 && Tune.TryGetValue(n, out float v) ? v : 1;
        public static Mood Tuned(in Mood m)
        {
            object o = m; foreach (var t in Tune) { var f = typeof(Mood).GetField(t.Key); if (f == null) continue; if (f.FieldType == typeof(float)) f.SetValue(o, (float)f.GetValue(o) * t.Value); else if (f.FieldType == typeof(Color)) f.SetValue(o, (Color)f.GetValue(o) * t.Value); } return (Mood)o;
        }
        static Color L(Color a, Color b, float t) => Color.LerpUnclamped(a, b, t); static float L(float a, float b, float t) => a + (b - a) * t;
        public static Mood Blend(in Mood a, in Mood b, float t) => new()
        {
            Sun = Vector3.Slerp(a.Sun, b.Sun, t), Glow = Vector3.Slerp(a.Glow, b.Glow, t), SunCol = L(a.SunCol, b.SunCol, t), Up = L(a.Up, b.Up, t), Side = L(a.Side, b.Side, t), Down = L(a.Down, b.Down, t), Zen = L(a.Zen, b.Zen, t), Hor = L(a.Hor, b.Hor, t), GlowCol = L(a.GlowCol, b.GlowCol, t), FogCol = L(a.FogCol, b.FogCol, t), FogSun = L(a.FogSun, b.FogSun, t), Dawn = L(a.Dawn, b.Dawn, t),
            Stars = L(a.Stars, b.Stars, t), Cloud = L(a.Cloud, b.Cloud, t), Tight = L(a.Tight, b.Tight, t), Fog = L(a.Fog, b.Fog, t), FogFall = L(a.FogFall, b.FogFall, t), FogY = L(a.FogY, b.FogY, t), Patch = L(a.Patch, b.Patch, t), FogMax = L(a.FogMax, b.FogMax, t), Halo = L(a.Halo, b.Halo, t), Wet = L(a.Wet, b.Wet, t), Pool = L(a.Pool, b.Pool, t), Frost = L(a.Frost, b.Frost, t), Moss = L(a.Moss, b.Moss, t), Env = L(a.Env, b.Env, t), Exposure = L(a.Exposure, b.Exposure, t), Bloom = L(a.Bloom, b.Bloom, t), Shaft = L(a.Shaft, b.Shaft, t), Sat = L(a.Sat, b.Sat, t),
        };
    }
}
