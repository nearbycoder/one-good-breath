// The light going out for a moment, and coming back: darkness (or moonlight) that closes in from the corners.
Shader "OGB/StageFade"
{
    Properties { _Amount ("Amount", Float) = 0 _Tint ("Tint", Color) = (0,0,0,1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Overlay+500" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } ZTest Always ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float _Amount; float4 _Tint; CBUFFER_END
            struct A { float4 p : POSITION; }; struct O { float4 p : SV_POSITION; float2 q : TEXCOORD0; };
            O V(A i) { O o; o.p = float4(i.p.xy, UNITY_NEAR_CLIP_VALUE, 1); o.q = i.p.xy; return o; }
            half4 F(O i) : SV_Target { float r = length(i.q * float2(.72, .66)); float a = saturate(_Amount * 2.1 - (1.1 - r) * (1 - _Amount) * 1.2); return half4(_Tint.rgb, a * a * (3 - 2 * a)); }
            ENDHLSL
        }
    }
}
