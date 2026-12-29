// The glass. One surface that is molten light at one end of its life and clear coloured glass at the other.
// All the optics are worked out in the glass's own space (blob units, axis = Y) from two radii: the outer wall and the cavity inside it.
// So every pixel knows how much glass the eye looks through, where the far wall is and what is drawn on it.
Shader "OGB/Glass"
{
    Properties
    {
        _DstB("Dst blend: 0 refracts the picture, 5 = SrcAlpha lets it through", Float) = 0
        _Hero("1 = all the trimmings, 0 = cheap", Float) = 1
        _Heat("Heat left", Float) = 1
        _Sing("Sing", Float) = 0
        _Glow("Inner lamp", Float) = 0
        _Far("How far behind the picture is, metres", Float) = 2
        _Fade("Fade", Float) = 1
        _MixAmt("Second colour", Float) = 0
        _MixSig("Second colour absorbs", Vector) = (0,0,0,0)
        _Sig("First colour absorbs, w = 1 to use this instead of the vertex colour", Vector) = (0,0,0,0)
        _Hue("Finale rainbow", Float) = 0
        [HideInInspector] _ZW("ZWrite", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" "IgnoreProjector"="True" }
        Pass
        {
            Name "Glass" Tags { "LightMode"="UniversalForward" }
            Blend One [_DstB], Zero One  ZWrite [_ZW]  Cull Back
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float _DstB, _Hero, _Heat, _Sing, _Glow, _Far, _Fade, _MixAmt, _Hue, _ZW; float4 _MixSig, _Sig;
            CBUFFER_END
            // Set by Glass.cs once a frame: the studio the glass reflects.
            float4 _GlX, _GlZ;                       // camera right and forward, level with the ground
            float4 _GlFire, _GlWin, _GlSky, _GlLow;  // furnace, window, upper room, floor
            float _GlLit, _GlNow, _GlEnvAmt; float4 _GlTech; // rim light, light inside the glass, noise: the Graphics lab can switch them off
            float4 _GlHot, _GlHotC;                  // the gather in hand as a lamp for its neighbours: xyz + radius, colour
            TEXTURE2D(_GlEnv); SAMPLER(sampler_GlEnv);
            #include "Assets/OGB/Shaders/WorldFog.hlsl"
            #include "OGBGlassBody.hlsl"
            ENDHLSL
        }
    }
}
