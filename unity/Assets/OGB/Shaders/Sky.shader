// The night. Stars with their own colours, the milky band, thin cloud, the cold light of the moon that fell behind the hill, the first green of dawn, and in the end a new moon going up.
Shader "OGB/Sky"
{
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ OGB_LOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "WorldFog.hlsl"
            float4 _OgbMoon, _OgbMoonA, _OgbMoonB, _OgbMoonC, _OgbDawn; // the new moon: direction + size (sine), its colours; dawn: colour + strength
            struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            V vert(float4 p : POSITION) { V o; o.cs = TransformObjectToHClip(p.xyz); o.d = p.xyz; return o; }
            float3 Hash(float3 p) { p = frac(p*float3(.1031, .1030, .0973)); p += dot(p, p.yxz+33.33); return frac((p.xxy+p.yxx)*p.zyx); }
            float4 N(float2 u) { return SAMPLE_TEXTURE2D_LOD(_OgbNoise, sampler_OgbNoise, u, 0); }
            // Stars live in the cells of a cube grid pushed out to the sphere. Near the size of a pixel they fade instead of flickering.
            half3 Stars(float3 d, float k, float rare, float size, float px)
            {
                float3 q = d*k, f = floor(q), h = Hash(f); if (h.x < rare) return 0; float3 at = normalize(f+.2+.6*Hash(f+17.3)); float r = length(d-at)*k, w = max(size, px*k*.8); half s = smoothstep(w, 0, r)*(size*size)/(w*w); half tw = 1-.35*(.5+.5*sin(_OgbLit.z*(1.5+3*h.y)+h.z*60));
                half3 c = lerp(half3(1, .72, .48), half3(.62, .78, 1), h.y); return c*s*tw*(.4+3.5*pow(saturate((h.x-rare)/(1-rare)), 6));
            }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.d); half3 c = OgbSky(d); float px = length(fwidth(d)); half clear = smoothstep(-.02, .25, d.y), st = _OgbZen.a*clear;
                float3 mx = normalize(float3(.62, .52, .59)); float band = dot(d, mx); half milk = 0;
                if (OGB_ON(1) && st > .01)
                {
                    float2 u = float2(atan2(dot(d, float3(-.64, .77, 0)), dot(d, cross(mx, float3(-.64, .77, 0)))), band); half n = N(u*float2(.35, .8)).b, m = N(u*float2(.9, 1.9)+.3).b; milk = exp(-band*band*14)*saturate(.25+1.5*n-.9*m*exp(-band*band*90)); c += st*milk*half3(.050, .056, .080)*(.5+m);
                }
                if (st > .01) { c += st*Stars(d, 190, .955-.05*milk, .16, px)*.9; c += st*Stars(d.zxy, 90, .985, .13, px)*1.6;
                #if !OGB_LOW
                    c += st*Stars(d.yzx, 340, .92-.16*milk, .22, px)*.35;
                #endif
                }
                c += _OgbDawn.rgb*_OgbDawn.a*exp(-abs(d.y-.02)*7)*pow(saturate(dot(normalize(float3(d.x, 0, d.z)+1e-4), normalize(float3(_OgbGlowDir.z, 0, -_OgbGlowDir.x)))*.5+.5), 3);
                // the new moon: a ball of glass with every colour still turning in it
                [branch] if (_OgbLit.w > .001)
                {
                    float3 M = _OgbMoon.xyz; float s = _OgbMoon.w, a = dot(d, M); float3 x = normalize(cross(float3(0, 1, 0), M)), y = cross(M, x); float2 p = float2(dot(d, x), dot(d, y))/s; float r = length(p); half on = smoothstep(1.0, 1-px/s*1.5, r)*step(0, a)*saturate(_OgbLit.w*4);
                    half halo = exp(-max(r-1, 0)*.55)*.16+exp(-max(r-1, 0)*2.6)*.42; half3 mean = (_OgbMoonA.rgb+_OgbMoonB.rgb+_OgbMoonC.rgb)/3; c += step(0, a)*halo*lerp(mean, half3(.9, .92, 1), .6)*saturate(_OgbLit.w*4)*1.1;
                    float z = sqrt(saturate(1-r*r)); float an = _OgbLit.z*.03; float3 q = float3(p.x*cos(an)+z*sin(an), p.y, z*cos(an)-p.x*sin(an)); float2 w = float2(atan2(q.x, q.z)*.32, q.y*.5); half n = N(w*.8).b, m = N(w*1.7+n*.35).b, f = N(w*3.9+m*.2).r; half3 g = lerp(_OgbMoonA.rgb, _OgbMoonB.rgb, smoothstep(.35, .62, n)); g = lerp(g, _OgbMoonC.rgb, smoothstep(.50, .70, m)); g = lerp(g, half3(1, 1, 1), .38+.25*f);
                    half lit = .35+.65*z; g *= lit*(.75+.5*f)*2.3; g += pow(1-z, 3)*half3(1.2, 1.3, 1.5)*1.2+pow(saturate(dot(q, normalize(float3(-.4, .5, .75)))), 60)*3; c = lerp(c, g, on);
                }
                // two thin veils of cloud, lit from below by whatever glows
                if (OGB_ON(1) && d.y > .0) { float2 u = d.xz/(d.y+.16)*.10; float t = _OgbLit.z*.0011; half n = N(u+t).b, m = N(u*2.3-t*1.7+n*.12).b; half k = smoothstep(1-_OgbHor.a, 1.35-_OgbHor.a, n*.7+m*.5)*smoothstep(0, .14, d.y); half g = pow(saturate(dot(d, _OgbGlowDir.xyz)), 5); half3 cc = _OgbHor.rgb*1.1+_OgbZen.rgb*.6+_OgbGlowCol.rgb*g*.9+_OgbDawn.rgb*_OgbDawn.a*.15; if (_OgbLit.w > .001) cc += pow(saturate(dot(d, _OgbMoon.xyz)), 24)*.5*saturate(_OgbLit.w*4); c = lerp(c, cc, k*.72); }
                c += (N(i.cs.xy/512).a-.5)*.0022; return half4(OgbFog(max(c, 0), _WorldSpaceCameraPos+d*(d.y > .02 ? 60 : 180)), 1);
            }
            ENDHLSL
        }
    }
}
