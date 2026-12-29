#ifndef OGB_FOG
#define OGB_FOG
// The air. Every shader of the game includes this file (after URP's Core.hlsl) and ends with: col = OgbFog(col, ws);
// All of it is global and filled in by Game/Gfx/Gfx.cs. No keywords, no compute, WebGL 2 safe.
float _OgbT[13];                                  // the twelve techniques, 1 = on. Use OGB_ON(6) and so on
#define OGB_ON(n) (_OgbT[n] > .5)
float4 _OgbLampPos[32], _OgbLampCol[32];          // xyz + 1/r^2, linear HDR colour + r
float4 _OgbLampN;                                 // x lamps that light surfaces, y lamps that glow in the air, z 1 while the mirror camera draws
float4 _OgbFogP;                                  // x density per metre, y how fast it thins with height, z height where it lies, w how patchy
float4 _OgbFogCol, _OgbFogSun;                    // colour + most it can cover; colour towards the light + strength of the glow round lamps
float4 _OgbSunDir, _OgbSunCol, _OgbUp, _OgbSide, _OgbDown; // the one big light (direction TO it) and the light from everywhere else
float4 _OgbZen, _OgbHor, _OgbGlowDir, _OgbGlowCol; // sky: overhead + stars, horizon + cloud, the fallen moon's glow: direction + tightness, colour
float4 _OgbLit;                                   // x how lit the place is, y place 0..4, z seconds, w the new moon's rise 0..1
TEXTURE2D(_OgbNoise); SAMPLER(sampler_OgbNoise);  // tiling: r value, g cells, b layered, a fine

float3 OgbSky(float3 d)
{   // The sky without its stars: what fog fades to and what wet things reflect.
    float3 c = lerp(_OgbHor.rgb, _OgbZen.rgb, pow(saturate(d.y), .45)); float s = saturate(dot(d, _OgbGlowDir.xyz));
    c += _OgbGlowCol.rgb*(pow(s, _OgbGlowDir.w)*.8 + pow(s, 3)*.22)*(.35+.65*exp(-abs(d.y)*3)); return lerp(c, _OgbDown.rgb*.35+_OgbHor.rgb*.25, smoothstep(0, -.25, d.y));
}
/// How much a lamp gives at a squared distance measured in its own radius (0 at the lamp, 1 at the edge).
half OgbFall(float q) { half w = saturate(1-q*q); return w*w/(1+16*q); }
/// Light from lamps hanging in the air between the eye and L metres along d: the exact integral, so glows are smooth and never band.
half3 OgbHalo(float3 d, float L)
{
    half3 g = 0; float3 eye = _WorldSpaceCameraPos;
    [loop] for (int j = 0; j < 16; j++)
    {
        if (j >= (int)_OgbLampN.y) break; float4 P = _OgbLampPos[j]; float3 q = eye-P.xyz; float b = dot(q, d), h2 = max(dot(q, q)-b*b, 0); float w = saturate(1-h2*P.w); if (w <= 0) continue;
        float r2 = 1/P.w, a2 = r2*.0625, s = 1/sqrt(a2*.35+h2); float l = a2*s*(atan((L+b)*s)-atan(b*s)); g += _OgbLampCol[j].rgb*(l*w*w*sqrt(P.w));
    }
    return g*(_OgbFogSun.a*.075);
}
/// Fog over a colour that is already lit, for a point in the world. Glass, water, sparks and stone all call this.
half3 OgbFog(half3 col, float3 ws)
{
    if (_OgbT[10] > .5)
    {
    float3 eye = _WorldSpaceCameraPos, v = ws-eye; float L = length(v); float3 d = v/max(L, 1e-4); float k = _OgbFogP.y, y0 = clamp((eye.y-_OgbFogP.z)*k, -3, 30), dy = clamp(d.y*L*k, -12, 60);
    float od = _OgbFogP.x*L*exp(-y0)*(abs(dy) > .001 ? (1-exp(-dy))/dy : 1);
    float2 u = (eye.xz+v.xz*.6)*.045+(eye.y+v.y*.6)*.03; float n = SAMPLE_TEXTURE2D_LOD(_OgbNoise, sampler_OgbNoise, u+_OgbLit.z*float2(.0065, .004), 0).b; od *= 1+_OgbFogP.w*(n*2-1);
    float f = (1-exp(-max(od, 0)))*_OgbFogCol.a; float3 fc = _OgbFogCol.rgb+_OgbFogSun.rgb*pow(saturate(dot(d, _OgbSunDir.xyz)*.5+.5), 4)+OgbSky(normalize(float3(d.x, max(d.y*.4, .02), d.z)))*.35;
    col = lerp(col, half3(fc), half(f))+OgbHalo(d, L);
    }
    return col;
}
/// The same for additive things (sparks, glows): only dims them.
half OgbFogDim(float3 ws) { float3 v = ws-_WorldSpaceCameraPos; return _OgbT[10] < .5 ? 1 : exp(-_OgbFogP.x*length(v)*exp(-clamp((ws.y-_OgbFogP.z)*_OgbFogP.y, -2, 30))*_OgbFogCol.a); }
#endif
