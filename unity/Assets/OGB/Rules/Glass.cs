using System; using System.Collections.Generic;
namespace OGB.Rules
{
    /// <summary>The verb: 28 rings of hot glass that swell like honey, sag, turn, cool, sing and let go. Outline targets are drawn from
    /// a few slow quantities (air, stretch, pinch, slump) and every ring follows them through its own viscosity, so nothing can pop.</summary>
    public sealed partial class GameRules
    {
        const int N = Blob.N; const float Pi = MathF.PI, PipeR = .17f, Gob = .43f, GatherTime = .6f, DropTime = .28f;
        readonly float[] tR = new float[N], tY = new float[N];
        /// <summary>Ring temperatures, pipe angle and spin at the moment the last piece left, so its picture can cool from exactly there.</summary>
        public readonly float[] LastT = new float[N]; public float LastAngle, LastSpin;
        /// <summary>This gather is one of the mallet's double-size ones.</summary>
        public bool Double => dbl;
        float air, puff, tire, phaseT, asp, pinch, foot, twist, split, dirAvg, dir = 1, gx, gy, ex, ey, vx, vy, wob, wobV, idle, sizeNow = 1, visNow = 1, firstQ, firstPeak, holdPay, stubR, stubL; bool dbl, held, sang;

        bool TwinOn => Blob.Breath == 2 || Shape == Shape.Twin || (Hearts[6] > 0 && Own("twin"));
        static float Soft(float t) => Num.Smooth(.12f, .62f, t);

        /// <summary>Whole-number size of the piece as it stands: 1 = usual for the kind.</summary>
        float SizeMul() { float s = Blob.Shape == Shape.Block ? 1.4f : 1; if (Blob.Colour == Colour.Moon || Blob.Mix == Colour.Moon) s *= 1.5f; if (dbl) s *= 2; if (Own("bellows")) s *= 2; return s; }
        public static float VisualSize(float size) => Math.Min(2.05f, MathF.Pow(Math.Max(size, .05f), .55f));
        float BreathTime()
        {
            float t = Data.Kinds[(int)Blob.Kind].Breath / (1 + .09f * Level("lungs")); if (Blob.Shape == Shape.Block) t *= 1.14f; if (Blob.Shape == Shape.LongDrop) t *= 1.1f; if (Blob.Colour == Colour.Moon) t *= 1.12f; return Blob.Breath == 2 ? t * .72f : t;
        }

        /// <summary>A fresh gather: the glass creeps onto the pipe over GatherTime.</summary>
        void Regather()
        {
            var b = Blob; b.Phase = Phase.Gathering; phaseT = 0; b.Kind = Kind; b.Shape = Shape; b.Skin = Skin; b.Colour = Colour; b.Mix = Mix; b.Seed = Rnd() | 1; b.Breath = 1; b.Life = 0; b.Blow = 0;
            dbl = Own("mallet") && Pick(6) == 0; air = 0; puff = tire = 0; asp = pinch = foot = twist = split = 0; gx = gy = 0; sang = false; firstQ = 0; firstPeak = 0; b.Sing = 0; b.Twist = 0;
            float w = Own("hood") ? 1.5f : 1, wh = Level("whistle"), g = Level("gloves"); b.SingLow = 1 - (.14f + .02f * wh) * w; b.SingHigh = 1 + (.08f + .025f * wh) * w; b.SingBurst = Math.Max(1.35f + .05f * g, b.SingHigh + .2f);
            if (stubL <= 0) { stubR = PipeR; stubL = .05f; }
            Array.Fill(b.T, 1f);
        }

        void Hands(float h, bool blow, float turn)
        {
            var b = Blob; b.Life += h; phaseT += h; Spin(h, turn);
            if (Finale.On) { FinaleStep(h, blow); Settle(h); return; }
            switch (b.Phase)
            {
                case Phase.LettingGo:
                    if (phaseT >= DropTime) { Regather(); Emit(EvType.Gathered, (int)b.Kind); }
                    break;
                case Phase.Gathering:
                    if (Hearts[1] > 0) { float half = .5f * Num.Smooth(0, GatherTime, phaseT * (1 + .3f * Level("coal"))); if (air < half) { air = half; b.Sing = b.Air = air; } }   // amber heart: comes out half blown
                    if (phaseT >= GatherTime / (1 + .3f * Level("coal"))) { b.Phase = Phase.Ready; phaseT = 0; }
                    break;
                case Phase.Ready:
                    if (blow) { b.Phase = Phase.Blowing; phaseT = 0; held = true; Emit(EvType.BlowStart); wobV += .55f; vy += (Rand() - .5f) * .25f; }
                    break;
                case Phase.Blowing:
                    if (!blow && held) { held = false; Emit(EvType.BlowStop); }
                    if (AutoLetGo && b.Sing >= Math.Min(1f, (b.SingLow + b.SingHigh) * .5f)) { Release(false); break; }
                    if (!blow)
                    {
                        if (b.Sing >= .2f && !(b.Breath == 2 && b.Sing < .2f)) Release(false);
                        else if (b.Blow < .04f) { b.Phase = Phase.Ready; phaseT = 0; }                 // only a tap: nothing falls off, it just eases
                    }
                    break;
            }
            if (b.Phase is Phase.Blowing or Phase.Ready) Breathe(h, blow && b.Phase == Phase.Blowing);
            Cool(h); Sag(h); Settle(h);
            if (b.Phase == Phase.Blowing) { if (!sang && b.Sing >= b.SingLow) { sang = true; Emit(EvType.Sing); } if (b.Sing >= b.SingBurst) Release(true); }
        }

        void Spin(float h, float turn)
        {
            float want = Math.Min(Math.Abs(turn), 15); if (want > .4f) dirAvg += (Math.Sign(turn) - dirAvg) * (1 - MathF.Exp(-h / .45f)); if (dirAvg > .55f) dir = 1; else if (dirAvg < -.55f) dir = -1;
            float self = Blob.Shape == Shape.LongDrop && Blob.Phase == Phase.Blowing ? .25f : 1.0f + Level("chair") * 1.35f; want = Math.Max(want, self); float cur = Blob.Spin, goal = dir * want;
            Blob.Spin = cur + (goal - cur) * (1 - MathF.Exp(-h / (Math.Abs(goal) > Math.Abs(cur) ? .22f : 1.1f))); Blob.Angle += Blob.Spin * h; if (Math.Abs(Blob.Angle) > 1000 * 2 * Pi) Blob.Angle %= 2 * Pi;
        }

        /// <summary>Air. The breath ramps up, tires a little after a while, and the glass gives way faster while it is hot.</summary>
        void Breathe(float h, bool blow)
        {
            var b = Blob; bool cheeks = Own("cheeks"), bellows = Own("bellows");
            float up = cheeks ? .05f : .32f; b.Blow += ((blow ? 1 : 0) - b.Blow) * (1 - MathF.Exp(-h / (blow ? up : .12f))); if (b.Blow < .001f) b.Blow = 0;
            tire = blow ? tire + h : Math.Max(0, tire - h * 2); puff = blow ? puff + h : 0;
            float rate = 1 / BreathTime(), stiff = Num.Lerp(.72f, 1.06f, Soft(b.Heat)); if (!bellows) rate *= 1 - .22f * Num.Smooth(3.5f, 7, tire);
            if (cheeks && air < .3f) rate *= 2.6f; if (b.Shape == Shape.Jacks) rate *= .72f + .75f * Num.Clamp01(air);
            air += rate * stiff * b.Blow * h;
            b.Sing = air; b.Air = Math.Max(0, air);
            float soft = Soft(b.Heat), sp = Math.Abs(b.Spin), full = Num.Clamp01(air);
            if (b.Phase == Phase.Blowing) twist += sp * h / (2 * Pi) * (.35f + .65f * soft);
            // Slow shape quantities: how long (the long drop runs freely, then thins to a thread and slows), how pinched, how flat.
            float drop = b.Shape == Shape.LongDrop && b.Phase == Phase.Blowing ? (1 - Num.Smooth(1.2f, 6, sp)) * soft * 2.1f / BreathTime() * Num.Clamp01((2.5f - asp) * .8f) : 0; asp += drop * h;
            asp += (.12f * full * soft - Num.Smooth(7, 13, sp) * .55f * soft) * h / Math.Max(1, BreathTime() * .6f); asp = Num.Clamp(asp, -.32f, 2.6f);
            pinch += ((b.Shape == Shape.Jacks ? Num.Smooth(.05f, .55f, air) : 0) - pinch) * (1 - MathF.Exp(-h * 5)); foot += ((b.Shape == Shape.Paddle ? Num.Smooth(.15f, .8f, air) : 0) - foot) * (1 - MathF.Exp(-h * 5));
            if (b.Breath == 2) split = Math.Min(1, split + h * 2.6f);
        }

        /// <summary>Heat leaves by the tip and by thin glass first. Waiting on the pipe keeps it near the fire.</summary>
        void Cool(float h)
        {
            var b = Blob; float k = 1.2f / BreathTime(); if (b.Colour == Colour.Amber || b.Mix == Colour.Amber) k *= .5f; if (b.Colour == Colour.Cobalt) k *= 1.15f; bool glory = Own("glory"); float sum = 0;
            for (int i = 0; i < N; i++)
            {
                float u = i / (N - 1f), t = b.T[i], thin = Num.Clamp(.09f / Math.Max(.02f, b.W[i]), .25f, 2.1f), c = k * (.42f + .4f * u * u + .5f * thin);
                if (b.Phase == Phase.Blowing) { t -= t * c * h * (.35f + .65f * Num.Clamp01(air * 1.6f)); if (glory && t < .6f) t += (.6f - t) * (1 - MathF.Exp(-h * 5)); }
                else if (b.Phase == Phase.Ready || b.Phase == Phase.Gathering) t += ((b.Breath == 2 ? .72f : .97f - .1f * u) - t) * (1 - MathF.Exp(-h * 2.2f));
                b.T[i] = Num.Clamp(t, .02f, 1); sum += b.T[i];
            }
            for (int i = 1; i < N - 1; i++) b.T[i] += (b.T[i - 1] + b.T[i + 1] - 2 * b.T[i]) * Math.Min(.4f, h * 3);
            b.Heat = sum / N;
        }

        /// <summary>Gravity pulls the soft glass down in the world; the pipe turns that round, so spinning averages it away. A small fast spring on top gives the jelly.</summary>
        void Sag(float h)
        {
            var b = Blob; float soft = Soft(b.Heat), g = .33f * soft, len = Num.Lerp(.35f, 1.1f, Num.Clamp01(air)); if (b.Shape == Shape.Block) g *= .5f; if (b.Colour == Colour.Cobalt || b.Mix == Colour.Cobalt) g *= .34f; if (b.Colour == Colour.Moon) g *= -.8f;  if (b.Phase != Phase.Blowing) g *= .3f;
            float time = Data.Kinds[(int)b.Kind].Breath; g *= 2.4f / (.6f + .75f * time);           // the big ones are slower, not worse
            float c = MathF.Cos(b.Angle), s = MathF.Sin(b.Angle); float dx = -s * g * len, dy = -c * g * len;   // world down, seen from the turning glass
            float back = (b.Phase == Phase.Blowing ? .16f : 1.4f) + .22f * Num.Smooth(1, 8, Math.Abs(b.Spin)) * soft; gx += (dx - gx * back) * h; gy += (dy - gy * back) * h;
            float m = MathF.Sqrt(gx * gx + gy * gy); if (m > .95f) { gx *= .95f / m; gy *= .95f / m; }
            float w = 13, tx = 0, ty = -.05f * soft * Math.Sign(g == 0 ? 1 : g); vx += ((tx - ex) * w * w - vx * 4.2f) * h; vy += ((ty - ey) * w * w - vy * 4.2f) * h; ex = Num.Clamp(ex + vx * h, -.2f, .2f); ey = Num.Clamp(ey + vy * h, -.2f, .2f);
            float ww = 19; wobV += (-wob * ww * ww - wobV * 5.5f) * h; wob = Num.Clamp(wob + wobV * h, -.08f, .08f);
        }

        /// <summary>Where the rings would like to be: neck, body, pinch, foot, second bubble.</summary>
        void Outline(float body, float size)
        {
            var b = Blob; float air = this.air; if (split > 0) { body = firstPeak / .82f; air = 1; }
            float neckLen = .16f + .1f * Num.Clamp01(air), a = (b.Shape == Shape.Block ? 1.0f : 1.08f) + asp - .3f * foot, B = body * size * (1 + .16f * foot - .13f * Num.Clamp(asp, -.4f, 2.4f)) * (1 - wob), L = 2 * body * size * a * (1 + 1.6f * wob); if (pinch > 0) { B *= 1 - .06f * pinch; L *= 1 + .3f * pinch; }
            float cup = b.Shape == Shape.Block ? .25f : 1, pear = (.05f + .08f * Num.Clamp01(air)) * cup + .1f * Num.Clamp01(asp), near = b.Shape == Shape.Block ? .72f : .9f;
            if (split < .995f)
            {
                float k = .001f + 2.7f * foot;
                for (int i = 0; i < N; i++)
                {
                    float u = i / (N - 1f), v = Math.Max(0, (u - .1f) / .9f), th = Pi * v, sn = MathF.Sin(th), cs = -MathF.Cos(th), e = cs > 0 ? 1 - .55f * foot : near + (1 - near) * Num.Smooth(-1, 0, cs), y = cs <= 0 || foot < .01f ? cs : MathF.Tanh(k * cs) / MathF.Tanh(k);
                    float r = B * MathF.Pow(Math.Max(0, sn), e) * (1 + pear * cs); r *= 1 - .74f * pinch * MathF.Exp(-Sq((v - .3f) / .13f)); float nr = PipeR * (1 - Num.Smooth(.08f, .5f, u)) * (1 + .15f * pinch);
                    if (asp > .3f) r = Num.Lerp(r, B * MathF.Pow(Math.Max(0, sn), .8f) * (.62f + .38f * v + .2f * v * v), Num.Clamp01((asp - .3f) * .5f));
                    tR[i] = MathF.Sqrt(r * r + nr * nr); tY[i] = neckLen * Num.Smooth(-.05f, .2f, u) + L * (y + 1) * .5f; }
            }
            if (split > 0)
            {
                // Two bubbles: the first keeps what it had, the second grows out of its tip.
                air = this.air; float mix = Num.Smooth(0, 1, split); neckLen = .24f;
                float B1 = firstPeak * size, L1 = 2 * B1 * 1.02f, B2 = (.3f + .62f * MathF.Pow(Math.Max(0, air), .8f)) * size * (1 - wob), L2 = 2 * B2 * (1.04f + .3f * asp), cut = L1 * .92f; int half = 15;
                for (int i = 0; i < N; i++)
                {
                    float y = i <= half ? cut * (1 - MathF.Cos(Pi * i / half)) * .5f : cut + (L2 * .95f) * (1 - MathF.Cos(Pi * (i - half) / (N - 1f - half))) * .5f, x1 = (y - L1 * .5f) / (L1 * .5f), x2 = (y - (cut + L2 * .45f)) / (L2 * .5f);
                    float r1 = B1 * MathF.Sqrt(Math.Max(0, 1 - x1 * x1)), r2 = B2 * MathF.Sqrt(Math.Max(0, 1 - x2 * x2)), nr = PipeR * (1 - Num.Smooth(0, .4f, i / (N - 1f))); r1 *= r1 * r1; r2 *= r2 * r2;
                    float tr = MathF.Sqrt(MathF.Pow(r1 * r1 + r2 * r2, 1 / 3f) + nr * nr), ty = neckLen * Num.Smooth(0, .25f, i / (N - 1f)) + y;
                    tR[i] = split < .995f ? Num.Lerp(tR[i], tr, mix) : tr; tY[i] = split < .995f ? Num.Lerp(tY[i], ty, mix) : ty;
                }
            }
            tR[N - 1] = .02f;
        }
        static float Sq(float x) => x * x;

        float Body() { float a = MathF.Pow(Math.Max(0, air), 1.55f), g3 = Gob * Gob * Gob; return MathF.Cbrt(g3 + (1 - g3) * a); }   // slow at first, like honey, then it goes

        /// <summary>Rings move to their targets through their own viscosity; then thickness, slump and the numbers are read off.</summary>
        void Settle(float h)
        {
            var b = Blob; float want = Finale.On ? finSize : VisualSize(SizeMul()); visNow += (want - visNow) * (1 - MathF.Exp(-h * 5)); sizeNow = SizeMul(); float body = Body(), vis = visNow;
            if (b.Phase == Phase.LettingGo) { float k = Num.Smooth(0, DropTime, phaseT); for (int i = 0; i < N; i++) { float u = i / (N - 1f); tR[i] = PipeR * MathF.Sqrt(Math.Max(0, 1 - u * u)) * (1 - .25f * k); tY[i] = Num.Lerp(.34f, .06f, k) * u; } }
            else if (b.Phase == Phase.Gathering && !Finale.On) { float k = Num.Smooth(0, 1, phaseT / (GatherTime / (1 + .3f * Level("coal")))); Outline(body, Num.Lerp(1, vis, k)); for (int i = 0; i < N; i++) { float u = i / (N - 1f); tR[i] = Num.Lerp(PipeR * .75f * MathF.Sqrt(Math.Max(0, 1 - u * u)), tR[i], k); tY[i] = Num.Lerp(.06f * u, tY[i], k); } }
            else Outline(body, vis);
            float yk = 1 - MathF.Exp(-h * 13), prev = -1, peak = 0, area = 0, soft0 = Soft(b.Heat);
            for (int i = 0; i < N; i++)
            {
                float k = 1 - MathF.Exp(-h * (4.5f + 13 * Soft(b.T[i]))); if (b.Phase is Phase.LettingGo or Phase.Gathering) k = 1 - MathF.Exp(-h * 26);
                float r = b.R[i] + (tR[i] - b.R[i]) * k, y = b.Y[i] + (tY[i] - b.Y[i]) * (b.Phase is Phase.LettingGo or Phase.Gathering ? k : yk); if (!(r > .02f)) r = .02f; if (r > 60) r = 60; if (!(y > prev + .0004f)) y = prev + .0005f; if (i == 0) y = 0; b.R[i] = r; b.Y[i] = y; prev = y; if (r > peak) peak = r;
            }
            b.R[N - 1] = Math.Max(.02f, Math.Min(b.R[N - 1], .03f));
            for (int i = 1; i < N; i++) area += Pi * (b.R[i] + b.R[i - 1]) * MathF.Sqrt(Sq(b.R[i] - b.R[i - 1]) + Sq(b.Y[i] - b.Y[i - 1]));
            b.Glass = .52f * vis * vis * vis; float mean = b.Glass / Math.Max(.05f, area), ca = MathF.Cos(b.Angle), sa = MathF.Sin(b.Angle), wx = ca * gx - sa * gy, wy = sa * gx + ca * gy, tip = Math.Max(.01f, b.Y[N - 1]), lank = 1 + .5f * Num.Clamp(asp, 0, 2.4f);   // the long ones hang their heads
            for (int i = 0; i < N; i++)
            {
                float u = b.Y[i] / tip, w = mean * (1.75f - .95f * b.R[i] / Math.Max(peak, .05f)) * (1 + .5f * (1 - Num.Smooth(0, .3f, u)) + .25f * Num.Smooth(.8f, 1, u)); b.W[i] = Num.Clamp(Math.Min(w, b.R[i] * .96f), .006f, 9);
                float bend = u * u * (1.6f - .6f * u) * vis * 1.45f * lank; b.SX[i] = (wx + ex * (.4f + .6f * u)) * bend; b.SY[i] = (wy + ey * (.4f + .6f * u)) * bend;
            }
            float gone = b.Phase is Phase.LettingGo or Phase.Gathering ? 0 : 1; b.Thin = gone * Num.Clamp01((.0415f * vis / Math.Max(1e-4f, mean) - .32f) / 1.02f); b.Tall = Num.Clamp((tip - .2f) / Math.Max(.05f, 2 * peak), 0, 9); b.Twist = twist;
            float sl = MathF.Sqrt(gx * gx + gy * gy); b.Even = Num.Clamp01(1.03f - sl * 1.5f - Math.Abs(wob) * .6f); if (Finale.On) b.Even = Math.Max(b.Even, .9f);
        }
        float Slumped => Num.Clamp01(MathF.Sqrt(gx * gx + gy * gy) * 1.6f);

        // ---------------------------------------------------------------- letting go
        void Release(bool burst)
        {
            var b = Blob; bool perfect = !burst && b.Sing >= b.SingLow && b.Sing <= b.SingHigh; float daring = Num.Clamp01((b.Sing - b.SingHigh) / Math.Max(.05f, b.SingBurst - b.SingHigh)); if (burst) daring = 1;
            if (!burst && b.Breath == 1 && TwinOn)
            {
                firstQ = .45f + .4f * Num.Clamp01(b.Sing) + (perfect ? .25f : 0) + .2f * daring; firstPeak = Body() * .82f; b.Breath = 2; b.Phase = held && AutoLetGo ? Phase.Blowing : Phase.Ready; phaseT = 0; air = 0; sang = false; b.Sing = 0; firstPerfect = perfect; if (perfect) wobV += .5f; Emit(EvType.BlowStop, 1); return;
            }
            var p = new Piece { Id = nextId++, Kind = b.Kind, Shape = b.Shape, Skin = b.Skin, Colour = b.Colour, Mix = b.Mix, Place = Place, Seed = b.Seed, Burst = burst, Hot = b.Heat, Twin = b.Breath == 2 };
            float cs = MathF.Cos(-b.Angle), sn = MathF.Sin(-b.Angle);
            for (int i = 0; i < N; i++) { p.R[i] = b.R[i]; p.Y[i] = b.Y[i]; p.W[i] = b.W[i]; p.SX[i] = cs * b.SX[i] - sn * b.SY[i]; p.SY[i] = sn * b.SX[i] + cs * b.SY[i]; LastT[i] = b.T[i]; }
            LastAngle = b.Angle; LastSpin = b.Spin;
            p.Size = sizeNow * (p.Twin ? .5f + .5f * Body() : Body()); p.Even = b.Even; p.Thin = b.Thin; p.Daring = daring; p.Twist = b.Twist; p.Tall = b.Tall; p.Slump = Slumped; p.Perfect = perfect;
            if (p.Twin) { p.Even = Num.Clamp01(p.Even * .5f + .5f * Math.Min(1, firstQ)); if (firstPerfect && perfect) p.Even = Num.Clamp01(p.Even + .05f); }
            bool sea = Hearts[2] > 0 && p.Slump > .3f, sky = Own("skylight");
            if (perfect || sea) Chain = Math.Min(ChainMax, Chain + 1); else if (burst ? Hearts[4] == 0 : daring <= 0 || !sky) Chain = Math.Max(Math.Min(1, Chain), daring > 0 && !burst ? Chain - 1 : Chain / 2);
            p.Chain = Chain; p.Style = StyleOf(p); Quant(p); Finish(p);
            b.Phase = Phase.LettingGo; phaseT = 0; b.Blow = 0; b.Sing = 0; b.Thin = 0; stubL = 1; air = 0; split = 0; asp = pinch = foot = 0; gx = gy = 0; wob = wobV = 0; held = false;
            for (int i = 0; i < N; i++) { float u = i / (N - 1f); b.R[i] = Math.Max(.02f, PipeR * MathF.Sqrt(Math.Max(0, 1 - u * u))); b.Y[i] = .34f * u; b.W[i] = b.R[i] * .9f; b.SX[i] = b.SY[i] = 0; }
        }
        bool firstPerfect;

        /// <summary>Money, light, orders, styles and hooks for a piece of your own.</summary>
        void Finish(Piece p)
        {
            double v = Appraise(p, false) * (1 + .12 * Chain); int triple = Own("tweezers") ? 3 : 1; bool fresh = !StylesSeen[p.Style]; double pay = v; if (fresh) { StylesSeen[p.Style] = true; pay *= 5; }
            int slot = -1; for (int i = 0; i < Orders.Count && slot < 0; i++) if (Matches(Orders[i], p)) slot = i;
            double bonus = 0; if (slot >= 0) { bonus = pay * (Orders[slot].Mult * (Hearts[0] > 0 ? 5 / 3.0 : 1) - 1) * (Letters > 0 ? 1.5 : 1); }
            p.Value = v; Last = p; Pieces += triple; if (v > BestPiece) BestPiece = v;
            Emit(p.Burst ? EvType.Burst : EvType.LetGo, p.Perfect ? 1 : 0, Chain, pay, p); Earn(pay + bonus); playerIncome += pay + bonus; Emit(EvType.Paid, 0, triple, pay + bonus);
            if (fresh) { Emit(EvType.NewStyle, p.Style, p: p); Letter("first.style"); }
            if (slot >= 0) { Emit(EvType.OrderFilled, slot, 0, bonus, p, Orders[slot].Who); Orders[slot] = MakeOrder(); Emit(EvType.OrderNew, slot); }
            AddLight(v, triple == 3 ? 1.12 : 1); Recent.Add(p); if (Recent.Count > MaxRecent) Recent.RemoveAt(0); Hang(p, Place);
            if (Hearts[3] > 0 && second != null) { double w = Appraise(second, true) * .5; Earn(w); playerIncome += w; AddLight(w, .3); Emit(EvType.PersonMade, -1, 1, w, second); Emit(EvType.Paid, 0, 1, w); }
            second = p;
            if (!p.Burst && p.Size > .6f * sizeNow) for (int i = 0; i < 6; i++) if (People[i].Hired && !recorded[i] && (p.Perfect || People[i].Copy == null || Appraise(p, true) > Appraise(People[i].Copy, true))) People[i].Copy = p;
            if (p.Perfect && Own("chorus")) for (int i = 0; i < 6; i++) if (People[i].Hired && People[i].Copy != null) Made(i, 1);
            Letter("first.piece"); if (p.Burst) Letter("first.burst"); if (p.Perfect) Letter("first.perfect"); FillOrders();
        }
        Piece second;
        /// <summary>With a cobalt heart: the piece the pipe beside you is repeating, otherwise null.</summary>
        public Piece SecondPipe => Hearts[3] > 0 ? second : null;

        /// <summary>What a piece is worth today, chain and orders aside. The same sum for you, for your people and for the shelf.</summary>
        public double Appraise(Piece p, bool copy)
        {
            if (p == null) return 0; bool ruby = p.Colour == Colour.Ruby || p.Mix == Colour.Ruby; int ann = Level("annealer"), gl = Level("gloves");
            double even = p.Even, thin = p.Thin, twist = Math.Min(p.Twist, 6), size = Num.Clamp(p.Size, .05f, 12); if (p.Colour == Colour.Sea || p.Mix == Colour.Sea) even = Math.Max(even, Math.Min(1, .55 + p.Slump)); if (p.Shape == Shape.LongDrop) even = Math.Max(even, .9);
            double v = Data.Kinds[(int)p.Kind].Base * Math.Pow(size, 1.7) * (.4 + .6 * even) * (.55 + thin * (.6 + .16 * gl + .14 * ann));
            v *= 1 + p.Daring * .9 * (ruby ? 2 : 1) * (Own("skylight") ? 2 : 1) * (1 + .2 * ann); if (p.Perfect) v *= 1.5;
            v *= p.Shape switch { Shape.Block => 1.05, Shape.Jacks => 1.55, Shape.Paddle => 1.36 + Math.Max(0, .95 - p.Tall) * 1.2, Shape.Optic => 1.35 + .33 * twist, Shape.LongDrop => 1.05 + .45 * Num.Clamp(p.Tall - 1, 0, 3), _ => 1 }; if (p.Twin) v *= 3.4;
            v *= p.Skin switch { Skin.Cane => 1.2 + .22 * twist, Skin.Murrine => 1.15 + .55 * Math.Min(3, size), Skin.Leaf => 1.2 + 1.3 * thin, Skin.Thread => 1.3 + .34 * twist * even, Skin.Crackle => 1.3 + 2.4 * Num.Clamp01((p.Hot - .35f) * 1.8f), _ => 1 };
            double c = Rich(p.Colour); if (p.Mix != null) { double m = Rich(p.Mix.Value); c = Math.Max(c, m) + .35 * Math.Min(c, m); } if (p.Colour != Colour.Clear) c *= Math.Pow(1.2, Level("frit")); v *= c;
            if (p.Burst) v *= .32; if (Own("tweezers")) v *= 1.4;
            v *= Math.Pow(1.3, Level("furnace")) * (Own("glory") ? 1.15 : 1) * HeartFactor(HeartSum) * (1 + .01 * Level("book") * StyleCount); return Num.Fine(v) && v > 0 ? Math.Min(v, 1e100) : 0;
        }
        /// <summary>What a colour is worth, and every spare sack of its own sand makes it 1% richer, up to 60%.</summary>
        double Rich(Colour c) => Worth(c) * (1 + .01 * Math.Min(60, Sand[(int)c]));
        static double Worth(Colour c) => c switch { Colour.Amber => 1.35, Colour.Sea => 1.75, Colour.Cobalt => 1.6, Colour.Ruby => 1.9, Colour.Vaseline => 2.3, Colour.Moon => 2.6, _ => 1 };
        public int StyleCount { get { int n = 0; foreach (bool s in StylesSeen) if (s) n++; return n; } }

        static Piece Dup(Piece p) => new Piece { Id = p.Id, Kind = p.Kind, Shape = p.Shape, Skin = p.Skin, Colour = p.Colour, Mix = p.Mix, Place = p.Place, Seed = p.Seed, Size = p.Size, Even = p.Even, Thin = p.Thin, Daring = p.Daring, Twist = p.Twist, Tall = p.Tall, Slump = p.Slump, Burst = p.Burst, Perfect = p.Perfect, Chain = p.Chain, Style = p.Style, Value = p.Value, By = p.By, Hot = p.Hot, Twin = p.Twin };
        static Piece Copy(Piece p) { var c = Dup(p); c.R = (float[])p.R.Clone(); c.Y = (float[])p.Y.Clone(); c.W = (float[])p.W.Clone(); c.SX = (float[])p.SX.Clone(); c.SY = (float[])p.SY.Clone(); return c; }

        // ---------------------------------------------------------------- the last breath
        float finSize = 1, finEnd; public const float FinaleSeconds = 66, FinaleRise = 16;
        void FinaleStep(float h, bool blow)
        {
            var f = Finale; var b = Blob; b.Breath = 1; if (f.LetGo) { b.Phase = Phase.Done; finEnd += h; if (finEnd >= FinaleRise && !f.Done) { f.Done = true; f.On = false; Ended = true; Letter("end.orla"); Emit(EvType.Credits); Regather(); } return; }
            b.Phase = Phase.Finale; b.Blow += ((blow ? 1 : 0) - b.Blow) * (1 - MathF.Exp(-h / (blow ? .4f : .25f)));
            if (blow != held) { held = blow; Emit(blow ? EvType.BlowStart : EvType.BlowStop); if (blow) wobV += .3f; }
            if (!f.Ready) { f.Hold += h * b.Blow; f.Progress = Num.Clamp01(f.Hold / FinaleSeconds); int beat = Math.Min(7, (int)(f.Progress * 8)); while (f.Beat < beat) { f.Beat++; wobV += .7f; vy += .5f; Emit(EvType.FinaleBeat, f.Beat); Letter("finale." + f.Beat); } if (f.Progress >= 1) { f.Ready = true; Emit(EvType.FinaleReady); } }
            else if (!blow) { f.LetGo = true; finEnd = 0; Letter("finale.7"); Emit(EvType.FinaleLetGo); return; }
            float p = f.Progress; air = .12f + 1.0f * MathF.Pow(p, .8f); finSize = 1 + .9f * p; b.Sing = f.Ready ? 1 : p * .97f; b.SingBurst = 9; b.Kind = Kind.Moon; b.Shape = Shape.Free; b.Skin = Skin.Plain; twist += Math.Abs(b.Spin) * h / (2 * Pi); asp += (0 - asp) * h; gx *= 1 - h * .6f; gy *= 1 - h * .6f;
            // The colours you kept swirl in, one beat at a time.
            int want = Math.Max(0, f.Beat - 1), seen = 0; Colour main = Colour.Clear, other = Colour.Clear; for (int i = 1; i < 7; i++) if ((Hearts[i] > 0 || Has((Colour)i)) && seen < want) { other = main; main = (Colour)i; seen++; } b.Colour = main; b.Mix = other != main ? other : null;
            float sum = 0; for (int i = 0; i < N; i++) { b.T[i] += (Num.Lerp(.95f, .5f, p) - b.T[i]) * (1 - MathF.Exp(-h * .8f)); sum += b.T[i]; } b.Heat = sum / N; Sag(h);
        }
    }
}
