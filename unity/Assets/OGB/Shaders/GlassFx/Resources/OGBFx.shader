// Sparks, steam, dust, shards, angel hair, coins of light and rings. One shader, one draw per kind, everything premultiplied.
Shader "OGB/Fx"
{
    Properties { _Kind("0 dot 1 streak 2 puff 3 shard 4 hair 5 ring", Float) = 0 _DstB("Dst", Float) = 1 _ZT("ZTest", Float) = 4 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+50" "IgnoreProjector"="True" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend One [_DstB], Zero One  ZWrite Off Cull Off ZTest [_ZT]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _Kind, _DstB, _ZT;
            CBUFFER_END
            #include "Assets/OGB/Shaders/WorldFog.hlsl"
            float _GlNow; float4 _GlHot, _GlHotC, _GlFire, _GlWin, _GlSky;
            struct A { float3 p : POSITION; float4 c : COLOR; float4 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float4 c : COLOR; float4 uv : TEXCOORD0; float3 ws : TEXCOORD1; };
            V vert(A v) { V o; o.ws = v.p; o.cs = TransformWorldToHClip(v.p); o.c = v.c; if (_Kind != 2) o.c.rgb *= OgbFogDim(v.p); o.uv = v.uv; return o; }
            float h(float2 p) { float3 q = frac(p.xyx*float3(.1031, .1030, .0973)); q += dot(q, q.yzx+33.33); return frac((q.x+q.y)*q.z); }
            float n2(float2 p) { float2 i = floor(p), f = frac(p); f = f*f*(3-2*f); return lerp(lerp(h(i), h(i+float2(1, 0)), f.x), lerp(h(i+float2(0, 1)), h(i+1), f.x), f.y); }
            float4 frag(V i) : SV_Target
            {
                float4 c = i.c; float2 q = i.uv.xy*2-1; float r = length(q);
                if (_Kind < .5) { float a = saturate(1-r); float core = smoothstep(.22, .05, r); return float4(c.rgb*(a*a*a*.55+core)*c.a, 0); }
                if (_Kind < 1.5) { float x = abs(q.x), y = i.uv.y; float a = saturate(1-x)*saturate(1-x)*smoothstep(0, .15, y)*smoothstep(1.0, .75, y)*lerp(.15, 1, y*y); return float4(c.rgb*a*c.a, 0); }
                if (_Kind < 2.5)
                {
                    float n = n2(i.uv.xy*3+i.uv.z*19+float2(0, -_GlNow*.15))*.6+n2(i.uv.xy*7-i.uv.z*7)*.4; float a = saturate((1-r-(n-.5)*1.1)/.9); a = a*a*(3-2*a)*saturate((1-r)*2.6)*c.a; // the last factor keeps the corners of the card empty
                    float3 hd = _GlHot.xyz-i.ws; float w = _GlHot.w*2.2; float hot = w*w/(dot(hd, hd)+w*w*.6);
                    float3 lit = _GlSky.rgb*2.2+_GlFire.rgb*.030+_GlWin.rgb*.02+_GlHotC.rgb*hot*.22; return float4(c.rgb*lit*a, a*.6);
                }
                if (_Kind < 3.5) { float e = min(min(i.uv.x, i.uv.y), 1-i.uv.x-i.uv.y); if (e < 0) discard; float rim = smoothstep(.10, .0, e); float g = i.uv.w; return float4((c.rgb*(_GlFire.rgb*.045+_GlWin.rgb*.05)*(.45+rim*.55)+c.rgb*g*g*7)*c.a, c.a*.3); }
                if (_Kind < 4.5) { float x = abs(q.x); float a = saturate(1-x)*c.a*smoothstep(0, .06, i.uv.y)*smoothstep(1, .9, i.uv.y); float g = pow(saturate(.5+.5*sin(i.uv.y*21+i.uv.z*50+_GlNow*2.3)), 14); return float4(c.rgb*(.75+.75*i.uv.w+g*6)*a, a*.35); }
                // Ring: uv.z = radius as a part of the quad, uv.w = width. alpha carries strength.
                { float R = i.uv.z, w = i.uv.w; float d = abs(r-R); float line1 = smoothstep(w, w*.35, d), halo = exp(-d/(w*3.0)); return float4(c.rgb*(line1+halo*.22)*c.a*smoothstep(1, .93, r), 0); }
            }
            ENDHLSL
        }
    }
}
