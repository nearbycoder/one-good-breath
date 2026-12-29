// Where a tool used to hang: its shape, left behind by years of smoke. Drawn once per pixel however tangled the tool was.
Shader "OGB/StageSoot"
{
    Properties { _Amount ("Amount", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+450" "RenderType"="Transparent" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } ZWrite Off Cull Off Offset -2,-2 Blend DstColor Zero Stencil { Ref 7 Comp NotEqual Pass Replace }
            HLSLPROGRAM
            #pragma vertex V
            #pragma fragment F
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial) float _Amount; CBUFFER_END
            struct A { float4 p : POSITION; }; struct O { float4 p : SV_POSITION; float3 w : TEXCOORD0; };
            O V(A i) { O o; o.w = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.w); return o; }
            half4 F(O i) : SV_Target { float n = sin(i.w.x * 41 + sin(i.w.y * 37)) * sin(i.w.y * 53 + 1.7) * .5 + .5; return half4(lerp(half3(1,1,1), half3(.30,.27,.25) + n * .09, _Amount), 1); }
            ENDHLSL
        }
    }
}
