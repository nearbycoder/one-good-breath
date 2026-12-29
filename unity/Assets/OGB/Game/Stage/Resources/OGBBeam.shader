// Light you can see in the air: the lighthouse, the moon through the door, the glow on its way up to the new moon. Soft at the edges because it is brightest where you look through most of it.
Shader "OGB/StageBeam"
{
    Properties { [HDR] _Tint ("Tint", Color) = (1,.8,.5,1) _Amount ("Amount", Float) = 1 _Flow ("Flow", Float) = 0 _Fall ("Fall along", Float) = 1 _Soft ("Edge", Float) = 2 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } ZWrite Off Cull Off Blend One One
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float4 _Tint; float _Amount, _Flow, _Fall, _Soft; CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 u : TEXCOORD0; }; struct O { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 u : TEXCOORD2; };
            O V(A i) { O o; o.w = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); o.u = i.u; return o; }
            half4 F(O i) : SV_Target
            {
                float3 v = normalize(GetCameraPositionWS() - i.w); float e = pow(abs(dot(normalize(i.n), v)), _Soft), y = i.u.y;
                float ends = smoothstep(0, .04, y) * (_Fall > .5 ? (1 - y) * (1 - y) : smoothstep(0, .06, 1 - y));
                float run = 1; if (_Flow > 0) { float a = y * 26 - _Time.y * _Flow, b = y * 61 - _Time.y * _Flow * 1.7 + i.u.x * 6.28; run = .35 + .9 * pow(saturate(sin(a) * .5 + .5), 6) + .7 * pow(saturate(sin(b) * .5 + .5), 14); }
                else run = .8 + .2 * sin(i.w.x * .7 + _Time.y * .3) * sin(i.w.y * .9 - _Time.y * .2);
                return half4(_Tint.rgb * (e * ends * run * _Amount), 0);
            }
            ENDHLSL
        }
    }
}
