#ifndef OGB_WORLD
#define OGB_WORLD
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
CBUFFER_START(UnityPerMaterial)
half4 _Tint; half _Glow, _Sway, _Wet, _Frost;   // _Tint: rgb multiplies dye, a = how much. _Glow: below 0 follows the place's light, else 0..1 for this object alone
CBUFFER_END
#include "WorldFog.hlsl"
TEXTURE2D_ARRAY(_OgbAlb); SAMPLER(sampler_OgbAlb); TEXTURE2D_ARRAY(_OgbNrm); SAMPLER(sampler_OgbNrm); TEXTURE2D(_OgbCausTex); SAMPLER(sampler_OgbCausTex); TEXTURE2D(_OgbCookie); SAMPLER(sampler_OgbCookie);
TEXTURE2D(_OgbEnvA); SAMPLER(sampler_OgbEnvA); TEXTURE2D(_OgbMirrorTex); SAMPLER(sampler_OgbMirrorTex);
float4 _OgbEnvP;      // x strength, y 1 = picture of the place, 0 = plain sky
float4 _OgbMirror;    // x height of the mirror, y how much of it to believe, z highest mip
float4 _OgbWetP;      // x wetness, y puddles, z frost, w moss
float4 _OgbWaterP, _OgbWaterBox; // x height, y strength of the caustics; box xz min, xz max
float4 _OgbCaus, _OgbCausCol, _OgbCausP; // from + reach, colour + strength, turn + cookie

struct Attributes { float3 pos : POSITION; half4 nor : NORMAL; half4 dye : COLOR; half4 mat : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
/// mat: layer, shade (baked ambient occlusion), thickness, grain axis * 64 + piece number
#define LAYER(m) floor(m.x*255+.5)
float3 Move(float3 ws, half4 mat, float3 os)
{   // leaves, and anything on a material with _Sway, breathe with the air
    float L = LAYER(mat); float a = _Sway*saturate(os.y*.5)+(L == 14 ? .012 : 0); if (a > 0) { float t = _OgbLit.z; ws += a*float3(sin(t*1.3+ws.x*1.7+ws.y*2.1), .35*sin(t*1.9+ws.z*2.3), cos(t*1.1+ws.z*1.9+ws.y*1.3)); } return ws;
}
half3 ToLin(half3 c) { return c*(c*(c*.305306011+.682171111)+.012522878); }
#endif
