// Black harbour water: it gives the whole place back upside down, broken by small waves.
Shader "OGB/Water"
{
    Properties { _Deep("Deep", Color) = (.004,.014,.016,1) _Chop("Chop", Float) = 1 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-60" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ OGB_LOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Deep; float _Chop;
            CBUFFER_END
            #include "WorldFog.hlsl"
            TEXTURE2D(_OgbMirrorTex); SAMPLER(sampler_OgbMirrorTex); float4 _OgbMirror; TEXTURE2D(_OgbCausTex); SAMPLER(sampler_OgbCausTex);
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; };
            V vert(float3 p : POSITION) { V o; o.ws = TransformObjectToWorld(p); o.cs = TransformWorldToHClip(o.ws); return o; }
            float2 Slope(float2 p) { const float e = .004; float a = SAMPLE_TEXTURE2D(_OgbNoise, sampler_OgbNoise, p).b; return float2(SAMPLE_TEXTURE2D(_OgbNoise, sampler_OgbNoise, p+float2(e, 0)).b-a, SAMPLE_TEXTURE2D(_OgbNoise, sampler_OgbNoise, p+float2(0, e)).b-a)/e; }
            half4 frag(V i) : SV_Target
            {
                float3 v = _WorldSpaceCameraPos-i.ws; float L = length(v); v /= L; float t = _OgbLit.z, far = exp(-L*.02); float2 p = i.ws.xz;
                float2 g = Slope(p*.031+t*float2(.006, .004))*.055+Slope(p*.083-t*float2(.011, .007))*.040*lerp(.4, 1, far); 
                #if !OGB_LOW
                g += Slope(p*.23+t*float2(-.02, .024))*.016*far;
                #endif
                if (!OGB_ON(2)) g = 0; g *= _Chop; float3 n = normalize(float3(-g.x, 1, -g.y)); half nv = saturate(dot(n, v)); half fr = .03+.97*pow(1-nv, 5); float3 r = reflect(-v, n); r.y = abs(r.y)+.01; half3 sky = OgbSky(normalize(r));
                if (OGB_ON(7) && abs(i.ws.y-_OgbMirror.x) < .3) { float2 uv = GetNormalizedScreenSpaceUV(i.cs); uv.x = 1-uv.x; uv += -n.xz*float2(-.30, .85)*(.25+.75*saturate(4/(L+2))); half3 m = SAMPLE_TEXTURE2D_LOD(_OgbMirrorTex, sampler_OgbMirrorTex, saturate(uv), .6+1.8*(1-far)).rgb; sky = lerp(sky, m, _OgbMirror.y); fr = min(1, fr*1.25+.07); }
                half3 c = _Deep.rgb*(_OgbUp.rgb*6+_OgbSunCol.rgb*.4+.15)+_Deep.rgb*2; 
                // lamps on the water: long broken paths of light
                [loop] for (int j = 0; j < 24; j++) { if (j >= (int)_OgbLampN.x) break; float4 P = _OgbLampPos[j]; float3 q = P.xyz-i.ws; float d2 = dot(q, q), k = d2*P.w*.35; if (k >= 1) continue; float3 l = q/sqrt(d2+1e-4); half s = saturate(dot(normalize(l+v), n)); c += _OgbLampCol[j].rgb*OgbFall(k)*(pow(s, 500)*7+pow(s, 60)*.25+.01*_Deep.rgb*40); }
                { half s = saturate(dot(normalize(v+_OgbSunDir.xyz), n)); c += _OgbSunCol.rgb*(pow(s, 700)*9+pow(s, 60)*.12); }
                c = lerp(c, sky, fr); return half4(max(OgbFog(c, i.ws), 0), lerp(.93, 1, fr));
            }
            ENDHLSL
        }
    }
}
