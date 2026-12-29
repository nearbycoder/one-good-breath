#ifndef OGB_GLASS_BODY
#define OGB_GLASS_BODY
#define TAU 6.2831853

struct A { float3 p : POSITION; float3 n : NORMAL; float4 a : TEXCOORD0; float4 b : TEXCOORD1; float4 k : TEXCOORD2; UNITY_VERTEX_INPUT_INSTANCE_ID };
struct V
{
    float4 cs : SV_POSITION; float3 op : TEXCOORD0; float3 on : TEXCOORD1;
    float4 a : TEXCOORD2;                    // angle 0..1, along 0..1, temperature, wall
    float4 b : TEXCOORD3;                    // radius of the bulge here, pattern angle offset, twist in turns, length
    nointerpolation float4 k : TEXCOORD4;    // colour (+8 x (second colour+1)), skin, seed, own light
    nointerpolation float3 sig : TEXCOORD5; nointerpolation float3 eye : TEXCOORD6; nointerpolation float4 s2 : TEXCOORD7;
};

float h11(float n) { return frac(sin(n*127.1)*43758.547); }
float h21(float2 p) { float3 q = frac(p.xyx*float3(.1031, .1030, .0973)); q += dot(q, q.yzx+33.33); return frac((q.x+q.y)*q.z); }
float2 h22(float2 p) { float3 q = frac(p.xyx*float3(.1031, .1030, .0973)); q += dot(q, q.yzx+33.33); return frac((q.xx+q.yz)*q.zy); }

// What each colour takes away per unit of glass.
float3 Sigma(float c)
{
    if (c < .5) return float3(.13, .045, .075);   // Clear, a breath of green like all real glass
    if (c < 1.5) return float3(.10, .80, 3.0);    // Amber
    if (c < 2.5) return float3(2.5, .36, .62);    // Sea
    if (c < 3.5) return float3(2.5, 1.35, .05);   // Cobalt
    if (c < 4.5) return float3(.16, 3.6, 2.7);    // Ruby
    if (c < 5.5) return float3(.80, .10, 2.6);    // Vaseline
    return float3(.10, .20, .34);                 // Moon: opal, warm when you look through it
}
float3 Pigment(float3 sig) { float3 t = exp(-sig*1.3); return t/max(max(t.r, t.g), max(t.b, .05)); }

V vert(A v)
{
    V o; UNITY_SETUP_INSTANCE_ID(v);
    float3 ws = TransformObjectToWorld(v.p); o.cs = TransformWorldToHClip(ws); o.op = v.p; o.on = v.n; o.a = v.a; o.b = v.b; o.k = v.k; float mx = floor(v.k.x/8)-1; o.k.x = v.k.x-8*(mx+1); o.sig = lerp(Sigma(o.k.x), _Sig.xyz, _Sig.w); o.s2 = mx > -.5 ? float4(Sigma(mx), 1) : float4(_MixSig.xyz, _MixAmt);
    o.eye = TransformWorldToObject(GetCameraPositionWS()); return o;
}

// Gold, orange, dull red, nothing. HDR. (The lamp that the gather is for the room has its own curve in Glass.cs.)
float3 Heat(float t)
{
    // Chosen for ACES: dark red, orange, amber, gold; only the very hottest end reaches cream, so there is always colour and shape in it.
    t = saturate(t); return 3.8*pow(t, 1.9)*float3(1, .055+.33*pow(t, 1.5), .002+.11*t*t*t*t);
}

float Pane(float3 q, float3 l, float3 r, float2 s, float soft, out float2 p)
{
    float t = dot(q, l); float3 u = cross(l, r); p = float2(dot(q, r), dot(q, u))/max(t, .05); float2 d = smoothstep(s+soft, s-soft, abs(p)); return t > .05 ? d.x*d.y : 0;
}
// The room as the glass sees it: a furnace mouth on the left, a tall window up on the right behind you, a cold strip behind.
float3 Room(float3 d, float soft)
{
    float3 q = float3(dot(d, _GlX.xyz), d.y, dot(d, _GlZ.xyz)); float2 p;
    float3 c = lerp(_GlLow.rgb, _GlSky.rgb, smoothstep(-.35, .75, q.y+.12*sin(q.x*5+q.z*3)));
    float f = Pane(q, normalize(float3(-.86, .02, -.36)), normalize(float3(-.36, 0, .86)), float2(.42, .40), .05+soft, p);
    float ar = length(float2(p.x, max(p.y, 0)*1.05)); f *= smoothstep(.43+soft, .36-soft, ar); float bed = saturate(.75-ar*1.4)+smoothstep(.0, -.35, p.y)*(.6+.4*sin(p.x*31+sin(p.x*13)*2)); c += (_GlFire.rgb+float3(0, 1.3, .5)*bed)*f*(.35+1.1*bed);
    float w = Pane(q, normalize(float3(.55, .62, -.56)), normalize(float3(.72, 0, .70)), float2(.30, .42), .02+soft, p);
    float2 bar = abs(float2(p.x, abs(p.y)-.14)); w *= lerp(1, smoothstep(.012, .03, min(bar.x, bar.y)), saturate(1-soft*8)); c += _GlWin.rgb*w;
    float s = Pane(q, normalize(float3(.93, .12, .34)), normalize(float3(.34, 0, -.93)), float2(.07, .8), .05+soft, p); c += _GlWin.rgb*s*.35;
    if (_GlEnvAmt > 0) { float2 uv = float2(atan2(q.x, q.z)/TAU+.5, asin(clamp(q.y, -1, 1))/PI+.5); c += min(SAMPLE_TEXTURE2D_LOD(_GlEnv, sampler_GlEnv, uv, soft*20).rgb, 9)*_GlEnvAmt; }
    return c;
}

// ---- what is drawn in the glass. u runs round (whole numbers wrap), v runs from the pipe to the tip. Returns colour and cover; b = bump.
float Line(float x, float w, float aa) { return smoothstep(w+aa, w-aa, abs(x)); }
float4 Cane(float u, float v, float seed, float3 pig, float aa)
{
    float n = 9+floor(h11(seed)*4); float x = u*n; float i = floor(x), f = frac(x)-.5; float a = max(aa*n, .008);
    float3 enamel = float3(.95, .91, .82), dark = lerp(pig*pig, float3(.42, .02, .03), step(.6, h11(seed+3))); float alt = fmod(i+64, 3);
    float wide = Line(f, alt < .5 ? .19 : .07, a), pinA = Line(abs(f)-.31, .022, a); float3 c = alt < .5 ? enamel : (alt < 1.5 ? dark : enamel);
    return float4(lerp(enamel, c, wide), max(wide, pinA*.9)*smoothstep(0, .05, v));
}
float4 Murrine(float u, float v, float R, float L, float seed, float open, float aa, bool cheap)
{
    float nu = 11, nv = max(3, round(L*nu/(TAU*.8))); float2 g = float2(u*nu, v*nv), id = floor(g); float best = 9, sec = 9; float2 bd = 0, bid = 0;
    int r = 1; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { float2 c = id+float2(x, y); float2 wrap = float2(fmod(c.x+nu*8, nu), c.y); float2 o = .5+(h22(wrap+seed*7)-.5)*.55; float2 d = c+o-g; float q = dot(d, d); if (q < best) { sec = best; best = q; bd = d; bid = wrap; } else if (q < sec) sec = q; }
    float rr = sqrt(best), edge = sqrt(sec)-rr, h = h21(bid+seed), sz = lerp(.26, .52, open)*(.8+.4*h); float ang = atan2(bd.y, bd.x)+h*6; float a = max(aa*nu, .012);
    float petals = floor(6+h*3); float pet = .74+.26*cos(ang*petals); float q = rr/sz;
    float3 P0 = h < .25 ? float3(.80, .06, .05) : h < .5 ? float3(.05, .12, .62) : h < .75 ? float3(.93, .60, .10) : float3(.04, .42, .36), P1 = h > .5 ? float3(.95, .92, .84) : float3(.92, .85, .60);
    float3 c = P0; float k = a/sz; c = lerp(P1, P0, smoothstep(pet*.80-k, pet*.80+k, q)); c = lerp(P0*.55, c, smoothstep(pet*.52-k, pet*.52+k, q)); c = lerp(P1, c, smoothstep(.30-k, .30+k, q)); c = lerp(float3(.75, .1, .04), c, smoothstep(.15-k, .15+k, q));
    float cover = smoothstep(1+k, 1-k, q)*smoothstep(0, .05, edge); return float4(c, cover*.96);
}
// xy cell offset, z distance to the edge, w cell hash
float4 Shatter(float2 g, float wrapU, float seed)
{
    float2 id = floor(g); float best = 9; float2 bd = 0, bid = 0;
    for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { float2 c = id+float2(x, y); float2 w = float2(fmod(c.x+wrapU*8, wrapU), c.y); float2 d = c+h22(w+seed*5)-g; float q = dot(d, d); if (q < best) { best = q; bd = d; bid = w; } }
    float e = 9; for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++) { float2 c = id+float2(i, j); float2 w = float2(fmod(c.x+wrapU*8, wrapU), c.y); float2 d = c+h22(w+seed*5)-g; float2 m = d-bd; if (dot(m, m) > .0001) e = min(e, dot(.5*(bd+d), normalize(m))); }
    return float4(bd, e, h21(bid+seed));
}

struct Skinned { float4 c; float3 bump; float metal; float spark; };
Skinned Dress(float skin, float u, float v, float W, float R, float L, float seed, float3 pig, float aa, bool cheap)
{
    Skinned s; s.c = 0; s.bump = 0; s.metal = 0; s.spark = 0; float thin = saturate(1-W*3.2);
    if (skin < .5) return s;
    if (skin < 1.5) s.c = Cane(u, v, seed, pig, aa);
    else if (skin < 2.5) s.c = Murrine(u, v, R, L, seed, thin, aa, cheap);
    else if (skin < 3.5)
    {
        float2 g = float2(u*15, v*L*2.5+.15*sin(u*TAU*3)); g += .10*float2(sin(g.y*9+seed), sin(u*TAU*21+g.y*3))+.045*float2(sin(g.y*31), sin(u*TAU*67+g.y*11)); float4 q = Shatter(g, 15, seed); float gone = h11(q.w*91+seed);
        float tear = lerp(.012, .30, thin*(.45+.75*h11(q.w*37))); float m = smoothstep(tear, tear+.03+aa*17, q.z)*step(gone, lerp(.96, .72, thin)); m *= smoothstep(.02, .10, v);
        float cr = sin(g.x*13+sin(g.y*17)*1.5)*sin(g.y*19+sin(g.x*11)*1.7); s.c = float4(lerp(float3(.96, .93, .88), float3(1, .84, .58), h11(q.w*17)*.6)*(.82+.18*cr), m); s.metal = 1; s.bump = float3(q.w-.5, h11(q.w*51)-.5, h11(q.w*77)-.5)*.42+float3(cr, sin(g.x*23+g.y*9), -cr)*.10;
    }
    else if (skin < 4.5)
    {
        float turns = 9; float x = v*turns*max(L, 1)*.55-u; float f = frac(x)-.5; float w = .10+.02*sin(u*TAU*2+seed*9); float a = max(aa*turns*2, .02); float m = Line(f, w, a);
        float3 c = lerp(float3(.96, .93, .86), pig*pig*.7+.02, step(3.5, 0)); s.c = float4(c, m*.94*smoothstep(.03, .07, v)); s.bump = float3(0, 1, 0)*(-f/w)*m*.7;
    }
    else
    {
        float2 g = float2(u*17, v*L*2.7); g += .16*float2(sin(g.y*4.1+seed), sin(u*TAU*9+g.y)); float4 q = Shatter(g, 17, seed); float dp = .35+.65*h11(q.w*13+floor(g.y*1.7)); float wd = .030*dp+aa*9; float e = smoothstep(wd, wd*.2, q.z), glow = exp(-q.z*16)*dp;
        s.spark = (e*1.25*dp+glow*.16); s.bump = float3(q.w-.5, h11(q.w*51)-.5, h11(q.w*77)-.5)*.50+float3(q.x, 0, q.y)*e*.8; s.c = float4(.9, .95, 1, e*.10*dp);
    }
    return s;
}

float4 frag(V i) : SV_Target
{
    bool hero = _Hero > .5; float3 E = normalize(i.eye-i.op), N = normalize(i.on);
    float u = i.a.x+i.b.y, v = i.a.y, W = max(i.a.w, .004), Rc = max(i.b.x, .02), L = max(i.b.w, .1), seed = frac(i.k.z*.61803)*17+.37; float T = saturate((i.a.z*_Heat-.14)*1.163); T = T*(.7+.3*T); // stiff glass is already clear: the rules call that .25
    // The glass was turned by hand: slow waves, cords, and the shiver of the note.
    float ca = cos(u*TAU), sa = sin(u*TAU); float3 q = float3(ca*Rc, v*L, sa*Rc)*2.1+seed;
    float3 wav = sin(q.yzx*1.7+sin(q.zxy*1.3)*1.4); wav *= _GlTech.z; float cord = .5+.5*sin(q.y*6.1+2.3*sin(q.x*1.9+q.z*1.4)+1.7*sin(q.y*2.3+q.x*3.1)+u*TAU*3); cord = lerp(cord, .5+.5*sin(q.y*17+4*wav.x+u*TAU*5), .35);
    N = normalize(N+wav*.022*(1-.5*T)+float3(0, .012, 0)*(cord-.5));
    if (_Sing > .001) { float env = smoothstep(.05, .3, v)*_Sing*_Sing, r1 = sin(v*L*52-_GlNow*37)*cos(u*TAU*6+_GlNow*2.1), r2 = sin(v*L*39+_GlNow*29+u*TAU*4); N = normalize(N+(float3(0, 1, 0)*r1+float3(-N.z, 0, N.x)*r2*.7)*.020*env); }
    float ndv = saturate(dot(N, E)); float aa = fwidth(i.a.y)*1.0+.0008; aa = max(aa, min(fwidth(i.a.x), .02))*.75;
    float3 pig = Pigment(i.sig);
    float3 sig = i.sig; if (i.s2.w > 0) { float sw = smoothstep(.30, .70, .5+.5*sin(u*TAU+v*L*2.3+1.9*sin(v*L*1.7+u*TAU+seed)+1.3*sin(u*TAU*2-v*L*2.9+seed*1.7)+wav.x)); sig = lerp(sig, i.s2.rgb, sw*i.s2.w); pig = Pigment(sig); }
    if (_Hue > 0) { float3 hu = .5+.5*cos(TAU*(u+v*.9+_GlNow*.02+float3(0, .33, .67))+wav*1.1); sig = lerp(sig, 2.6*(1-hu)*(1-hu), _Hue); pig = Pigment(sig); }

    // Straight through the shell: how much glass is in the way, and how much of it acts as one solid lens.
    float oc = Rc*ndv, ri = max(Rc-W*1.15, 0), ic = sqrt(max(ri*ri-Rc*Rc*(1-ndv*ndv), 0)), path = 2*(oc-ic), solid = saturate(1-ic/max(oc, .001));
    path = max(path, W); float tau = 1.12*sqrt(path*(1+.12*(cord-.5))); float3 absb = exp(-sig*tau*1.25);
    float3 nb = N-2*ndv*E; float ub = atan2(nb.z, nb.x)/TAU; ub = ub+i.b.y; float vb = saturate(v-E.y*2*Rc*ndv/L*.8); ub += i.b.z*(vb-v);

    Skinned F = Dress(i.k.y, u, v, W, Rc, L, seed, pig, aa, !hero), B; B.c = 0; B.bump = 0; B.metal = 0; B.spark = 0;
    if (i.k.y > .5 && hero) B = Dress(i.k.y, ub, vb, W, Rc, L, seed, pig, aa*1.4, true);
    float3 Ns = normalize(N+F.bump*(F.metal > 0 ? F.c.a : 1)*(i.k.y > 4.5 ? .55 : 1));

    float3 Ew = TransformObjectToWorldDir(E), Nw = TransformObjectToWorldDir(N), Nsw = TransformObjectToWorldDir(Ns), Bw = TransformObjectToWorldDir(nb); float3 ws = TransformObjectToWorld(i.op);
    float nv = saturate(dot(Ns, E)); float k9 = _GlTech.x, k6 = _GlTech.y; float fr = .04+.96*pow(1-nv, 5)*k9;

    // Through the lens.
    float3 d1 = refract(-E, Ns, .658); float ch = -dot(Ns, d1); float3 n1 = normalize(Ns+2*ch*d1), d2 = refract(d1, -n1, 1.52); if (dot(d2, d2) < .1) d2 = d1; d2 = normalize(lerp(-E, d2, saturate(solid*solid*1.04)));
    float3 Dw = TransformObjectToWorldDir(d2); float3 bg; float soft = i.k.x > 5.5 ? .18 : 0;
    float3 room = Room(Dw, .10+soft);
    if (_DstB < .5 && _OgbLampN.z < .5) // never in the mirror: it has no picture behind it yet
    {
        float4 c0 = TransformWorldToHClip(ws), c1 = TransformWorldToHClip(ws+Dw*_Far+Bw*Rc*.2); float2 s0 = i.cs.xy/_ScaledScreenParams.xy, s1 = c1.xy/max(c1.w, .01)*.5+.5;
        #if UNITY_UV_STARTS_AT_TOP
        s1.y = 1-s1.y;
        #endif
        float2 off = s1-s0; float2 z = saturate((.5-abs(s0+off-.5))*9); float ok = z.x*z.y*(c1.w > .05 ? 1 : 0); s1 = saturate(s0+off);
        if (soft > 0) { bg = 0; for (int k = 0; k < 6; k++) { float2 j = float2(cos(k*1.05), sin(k*1.05))*.012; bg += SampleSceneColor(saturate(s1+j)); } bg /= 6; }
        else bg = float3(SampleSceneColor(saturate(s0+off*.965)).r, SampleSceneColor(s1).g, SampleSceneColor(saturate(s0+off*1.035)).b);
        bg = min(bg, 10)*ok+room*lerp(.42, 1, 1-ok);
    }
    else bg = room*.8;

    // Light that came in on the far side and is leaving here: what makes coloured glass look lit from inside.
    float3 fx = -_GlX.xyz*.9-_GlZ.xyz*.2; float into = saturate(dot(Nw, -fx)*.62+.38), into2 = into*into; float3 lamp = _GlFire.rgb*.16*into2*into2+_GlWin.rgb*.10*pow(saturate(dot(Nw, normalize(-_GlX.xyz*.5-float3(0, .7, 0)+_GlZ.xyz*.4))*.6+.4), 4);
    float3 hd = _GlHot.xyz-ws; float hl = length(hd)+.0001; float3 hot = _GlHotC.rgb*saturate(_GlHot.w*_GlHot.w/(hl*hl))*(hero ? 0 : smoothstep(1.1, 1.8, hl/max(_GlHot.w, .0001))); /* its neighbours, never itself */ lamp += hot*(.25+.75*pow(saturate(dot(Nw, -hd/hl)*.6+.4), 3))*(1-T);
    float dim = 1/(.30+.70*dot(pig, float3(.35, .55, .10))); float3 inner = k6*pig*exp(-sig*tau*.6)*lamp*dim*(.35+2.4*solid*solid+1.5*pow(1-ndv, 2)+1.2*pow(saturate(dot(Nw, -fx)), 6))+pig*dim*(1-exp(-tau*1.8))*(.25+.75*(1-ndv))*(.35+into2)*(1.15-min(pig.r, min(pig.g, pig.b)))*(.009*_GlFire.r+.009*_GlWin.b);
    float wrapF = saturate(dot(Nw, fx)*.6+.4), wrapB = saturate(dot(-Bw, fx)*.6+.4), top = saturate(Nw.y*.5+.5);
    float3 dif = _GlFire.rgb*.085*wrapF+_GlWin.rgb*.16*saturate(dot(Nsw, normalize(_GlX.xyz*.55+float3(0, .62, 0)-_GlZ.xyz*.56))*.7+.3)+_GlSky.rgb*top*1.5+hot*saturate(dot(Nw, hd/hl)*.6+.4)*.8;

    float3 e = i.k.x > 5.5 ? float3(1, 1, 1) : 0; // opal
    float milk = i.k.x > 5.5 ? saturate(1-exp(-tau*1.5))*(.25+.75*k6) : 0; float3 col = bg;
    // the far wall, seen through the near one
    float3 bl = _GlFire.rgb*.075*wrapB+_GlWin.rgb*.05+_GlSky.rgb+.6*lamp; float3 back = B.metal > 0 ? Room(TransformObjectToWorldDir(reflect(-E, normalize(-nb+B.bump))), .06)*B.c.rgb*.9 : B.c.rgb*bl*1.2; col = lerp(col, back, B.c.a*.92); col += B.spark*(_GlWin.rgb*.12+_GlFire.rgb*.10);
    col = col*absb*(1-fr)+inner;
    if (milk > 0) { float3 blue = float3(.58, .80, 1.25), warm = float3(1.0, .74, .48); float rimM = pow(1-ndv, 1.6); float3 op = blue*(dif*lerp(.7, 1.9, rimM)+.030+.12*rimM)+warm*lamp*2.0*(.35+into2)+warm*bg*.5*(1-rimM); col = lerp(col, op, milk*lerp(.55, .85, rimM)); }
    // the near wall
    float3 fc = F.metal > 0 ? (Room(reflect(-Ew, Nsw), .035)*1.0+dif*.6)*F.c.rgb : F.c.rgb*dif*1.25*lerp(1, pig, .12); col = lerp(col, fc, F.c.a);
    // glow of its own: hung pieces come on one after another as the place gets lighter
    float th0 = frac(i.k.z*.37)*.8, own = i.k.w*saturate((_GlLit-th0)/.06)*(.35+.65*_GlLit)+_Glow;
    if (i.k.x > 4.5 && i.k.x < 5.5) col += float3(.30, 1.0, .10)*(.030+.10*solid+.42*pow(1-ndv, 2.2))*(1+.6*own);
    if (own > 0) { float flame = pow(ndv, 11), body = pow(ndv, 2.2), rim = pow(1-ndv, 2.2); float3 gl = pig*pig*(.07+.22*body+.70*rim)*dim+float3(1.7, .95, .36)*flame*exp(-sig*tau*1.1)*1.1; col += own*gl*(1-F.c.a*.45)*(i.k.x > 5.5 ? float3(.62, .82, 1.35) : 1); }

    // Surfaces: the outside, the inside of the same wall, the far wall, each with its own copy of the window.
    float3 rf = Room(reflect(-Ew, Nsw), 0), sp = rf*fr*1.5; sp += min(rf, 3)*pow(1-nv, 3)*.12*k9;
    if (hero) { float3 Ni = normalize(Ns-float3(E.x, E.y, E.z)*.10*saturate(W*3)); sp += Room(TransformObjectToWorldDir(reflect(-E, Ni)), .01)*.035*(1-F.c.a)*exp(-sig*W); }
    sp += Room(TransformObjectToWorldDir(reflect(-E, -nb)), .02)*.07*absb*(1-F.c.a)*(1-solid*.4)*(1-milk);
    if (W < .16) { float ph = W*42+cord*1.3+ndv*2.5; float3 film = .5+.5*cos(TAU*(ph*.35+float3(0, .33, .67))); sp += film*rf*pow(1-nv, 2)*.5*smoothstep(.16, .03, W)*(1-T); sp += film*.012*smoothstep(.10, .03, W)*(1-ndv); }
    sp += F.spark*(rf*.8+_GlWin.rgb*.18+_GlFire.rgb*.10+pig*.06);
    if (hero) { float2 sg = float2(u*26, v*L*7); float2 si = floor(sg); float sh = h21(si+seed*3); if (sh > .86) { float2 sf = frac(sg)-.5-(h22(si+9)-.5)*.5; float sr = length(sf*float2(1, 1.5)), sz = .05+.10*h11(sh*99); float rim = smoothstep(sz, sz*.8, sr)*smoothstep(sz*.35, sz*.9, sr); sp += rim*(1-F.c.a)*(1-T)*(rf*.25+pig*(lamp*1.5+dif*.8)+.01); } }
    col += sp*(1-.35*saturate(T*1.5));

    // Fire. Thick glass shines more than thin; streaks where it is still hotter.
    float cover = 0;
    if (T > .002)
    {
        // The skin is cooler than the heart, so the limb turns orange and the body reads as round. Hollow glass is a glowing wall: brighter where the eye looks along it.
        float round = lerp(.42, 1, pow(ndv, .85)), th = T*(1.05-.16*v+.14*(cord-.5)+.09*wav.y)*lerp(1, round, saturate(solid*1.3)); float dens = 1-exp(-(.55+5.5*path)*(.5+T)); float edge = lerp(1, lerp(.55, 1, pow(ndv, .8)), solid); float3 h = Heat(th)*dens*edge*lerp(1, pig, .22*(1-T));
        float pat = F.c.a*(F.metal > 0 ? .55 : dot(F.c.rgb, .33)); h *= lerp(1, .42+.9*pat, F.c.a*.75); h *= lerp(1, .8, B.c.a*.5);
        cover = saturate(dot(h, .33)*.9); col = col*(1-.8*cover)+h; col += float3(1, .33, .06)*pow(1-ndv, 2)*T*(1-T)*1.6*k9;
    }
    // The note: a line of light round the edge.
    if (_Sing > .001) col += lerp(pig, float3(1, .90, .70), .35)*(pow(1-ndv, 4.5)*3.4*_Sing*_Sing*(.3+.7*k9)+pow(1-ndv, 1.8)*.16*_Sing);

    float tr = dot(absb, .3333)*(1-fr)*(1-F.c.a)*(1-B.c.a*.8)*(1-milk*.72)*(1-cover);
    col = max(col, 0);
    // The air in front: only over what the glass itself adds, because the picture behind it already has its fog. And without the glow round lamps: every piece of glass is a lamp, and its own glow turned it to milk.
    float fd = OgbFogDim(ws); float3 fv = normalize(ws-GetCameraPositionWS()), mist = _OgbFogCol.rgb+OgbSky(normalize(float3(fv.x, max(fv.y*.4, .02), fv.z)))*.35;
    col = col*(_DstB < .5 ? lerp(fd, 1, tr) : fd)+mist*(1-fd)*(1-tr); return float4(col*_Fade, lerp(1, tr, _Fade));
}
#endif
