// One shader for everything solid in the game. What a surface is made of comes from the mesh, corner by corner, so a whole street is a handful of draw calls.
Shader "OGB/World"
{
    Properties { _Tint("Tint", Color) = (1,1,1,0) _Glow("Glow, below 0 follows the place", Float) = -1 _Sway("Sway", Float) = 0 _Wet("Wetness, times the place", Float) = 1 _Frost("Frost", Float) = 1 [HideInInspector] _Cull("Cull", Float) = 2 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit" Tags { "LightMode"="UniversalForward" } Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ OGB_LOW
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_instancing
            #include "WorldCore.hlsl"
            struct V { float4 cs : SV_POSITION; centroid float3 ws : TEXCOORD0; centroid float3 os : TEXCOORD1; centroid half3 n : TEXCOORD2; centroid half3 on : TEXCOORD3; centroid half4 dye : TEXCOORD4; nointerpolation half4 mat : TEXCOORD5; centroid half2 ao : TEXCOORD6; nointerpolation half4 mean : TEXCOORD7; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V vert(Attributes v)
            {
                V o; UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v, o); o.ws = Move(TransformObjectToWorld(v.pos), v.mat, v.pos); o.cs = TransformWorldToHClip(o.ws); o.os = v.pos; o.on = v.nor.xyz; o.n = TransformObjectToWorldNormal(v.nor.xyz);
                o.dye = half4(ToLin(v.dye.rgb), v.dye.a); o.mat = v.mat; o.ao = v.mat.yz; float L = LAYER(v.mat); o.mean = L < 16 ? SAMPLE_TEXTURE2D_ARRAY_LOD(_OgbAlb, sampler_OgbAlb, float2(.5, .5), L, 9) : half4(.2, .2, .2, .5); return o;
            }
            //                                flag cobble oak dark brick plast iron brass slate moon sand cloth leath skin leaf paint
            static const float TILE[16] =  { 2.0, 1.6, 1.0, 1.0, .90, 2.0, .60, .40, 1.2, 2.0, 1.0, .25, .50, .40, .25, 1.0 };
            static const half BUMP[16] =   { 1.1, 1.2,  .9, 1.1, 1.1,  .9,  .8,  .5, 1.1, 1.3, 1.0,  .8,  .8,  .5,  .9,  .7 };
            static const half DRINK[16] =  { 1.0, 1.0,  .5,  .4,  .5,  .4,  .5,  .2, 1.0,  .0,  .5,  .3,  .3,  .0,  .3,  .4 }; // how much rain darkens and polishes it
            // Three looks at the same picture, one along each axis; on a flat wall only one of them is taken. swap turns a look so that the grain runs along the piece.
            void Tri(float3 p, half3 on, float layer, half3 swap, float3 dx, float3 dy, out half4 a, out half4 b, out half3 bn)
            {
                half3 w = abs(on); w *= w; w *= w;
                #if OGB_LOW
                w *= w; w *= w;
                #endif
                w = saturate(w/(w.x+w.y+w.z)-.05); w /= w.x+w.y+w.z; a = 0; b = 0; bn = 0;
                #define LOOK(k, U, W, AX, AY) [branch] if (w.k > 0) { bool s = swap.k > .5; float2 u = s ? p.W##U : p.U##W, gx = s ? dx.W##U : dx.U##W, gy = s ? dy.W##U : dy.U##W; half4 q = SAMPLE_TEXTURE2D_ARRAY_GRAD(_OgbNrm, sampler_OgbNrm, u, layer, gx, gy); a += w.k*SAMPLE_TEXTURE2D_ARRAY_GRAD(_OgbAlb, sampler_OgbAlb, u, layer, gx, gy); b += w.k*q; q.xy = q.xy*2-1; if (s) q.xy = q.yx; bn += w.k*(q.x*AX+q.y*AY); }
                LOOK(x, z, y, half3(0,0,1), half3(0,1,0))
                LOOK(y, x, z, half3(1,0,0), half3(0,0,1))
                LOOK(z, x, y, half3(1,0,0), half3(0,1,0))
            }
            half GGX(half nh, half r) { half a = r*r; half d = (nh*a-nh)*nh+1; return a/(d*d+1e-5); }
            half3 Env(float3 r, half rough)
            {
                half3 c = OgbSky(r); [branch] if (_OgbEnvP.y > .01) { float2 uv = float2(atan2(r.x, r.z)*.15915494+.5, asin(clamp(r.y, -1, 1))*.31830989+.5); half4 t = SAMPLE_TEXTURE2D_LOD(_OgbEnvA, sampler_OgbEnvA, uv, rough*7); half3 e = t.rgb*t.a; c = lerp(c, e*e*16, _OgbEnvP.y); } return c*_OgbEnvP.x;
            }
            /// The pattern the glass throws: folded light, a little prism at its edges, turning with the pipe.
            half3 GlassLight(float3 ws, half3 n)
            {
                float3 v = ws-_OgbCaus.xyz; float d = length(v), q = d/_OgbCaus.w; [branch] if (q >= 1 || _OgbCausCol.a <= .001) return 0; v /= max(d, 1e-4); half face = saturate(dot(n, -v)*1.2+.05);
                float2 p = v.xz/(1.05+abs(v.y)); float s = sin(_OgbCausP.x), c = cos(_OgbCausP.x); p = float2(p.x*c-p.y*s, p.x*s+p.y*c); float2 u = p*.62+_OgbCausP.zw, k = p*.018; float2 e = p*1.31+u.yx*.3+_OgbLit.z*.012;
                half3 a = half3(SAMPLE_TEXTURE2D_LOD(_OgbCausTex, sampler_OgbCausTex, u-k, 0).b, SAMPLE_TEXTURE2D_LOD(_OgbCausTex, sampler_OgbCausTex, u, 0).b, SAMPLE_TEXTURE2D_LOD(_OgbCausTex, sampler_OgbCausTex, u+k, 0).b), b = SAMPLE_TEXTURE2D_LOD(_OgbCausTex, sampler_OgbCausTex, e, 0).a;
                a = lerp(min(a, b), a, .35); a = a*a*a*9; half ring = exp(-pow((length(p)-.42)*7, 2)); half fall = (1-q)*(1-q); return _OgbCausCol.rgb*(_OgbCausCol.a*face*fall)*(a+ring*.5);
            }
            half WaterLight(float3 ws, half3 n)
            {   // on the bottom under water, and thrown up on whatever stands beside it
                float h = ws.y-_OgbWaterP.x; [branch] if (_OgbWaterP.y <= .001 || abs(h) > 5) return 0; float2 o = max(_OgbWaterBox.xy-ws.xz, ws.xz-_OgbWaterBox.zw); float off = saturate(1-max(max(o.x, o.y), 0)*.22); if (off <= 0) return 0;
                float2 p = (ws.xz+(1-abs(n.y))*h*float2(.9, .6))*.33; float t = _OgbLit.z; half a = SAMPLE_TEXTURE2D_LOD(_OgbCausTex, sampler_OgbCausTex, p+t*float2(.021, .013), 0).r, b = SAMPLE_TEXTURE2D_LOD(_OgbCausTex, sampler_OgbCausTex, p*1.13-t*float2(.017, .023), 0).g; half m = min(a, b); m = m*m*m*14;
                return m*off*_OgbWaterP.y*(h < 0 ? exp(h*.5)*saturate(n.y+.4) : saturate(1-h*.3)*saturate(.75-n.y*.8));
            }
            half3 Black(half t) { return half3(1, .34*t+.02, .10*t*t)*t*t*(1+2.5*t); } // the colour of a hot thing, 0..1.3
            half4 frag(V i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i); float L = LAYER(i.mat); half3 on = normalize(i.on), gn = normalize(i.n), n = gn; float3 eye = _WorldSpaceCameraPos-i.ws; float dist = length(eye); half3 view = eye/dist; half3 dye = max(i.dye.rgb, 0); half paint = i.dye.a; if (_Tint.a > 0) { dye = lerp(dye, _Tint.rgb*(L == 104 ? 1 : .3+dye), _Tint.a); paint = max(paint, _Tint.a); }
                float pk = floor(i.mat.w*255+.5), axis = floor(pk/64), seed = frac((pk-axis*64)*.381966); half shut = i.ao.x, thin = i.ao.y; bool noisy = OGB_ON(1), mirrorPass = _OgbLampN.z > .5;
                half4 big = SAMPLE_TEXTURE2D_LOD(_OgbNoise, sampler_OgbNoise, i.ws.xz*.071+i.ws.y*.043, 0), mid = SAMPLE_TEXTURE2D_LOD(_OgbNoise, sampler_OgbNoise, i.ws.xz*.37+i.ws.y*float2(.29, .21), 0); if (!noisy) { big = .5; mid = .5; }
                half3 alb = dye, glow = 0, through = 0; half rough = .5, metal = 0, ao = 1, height = .5, wrap = 0, back = 0, rim = .55; int k = (int)(min(L, 15)+.5);
                if (L < 16)
                {
                    half4 a, b; half3 bn;
                    bool grain = L == 2 || L == 3 || L == 7 || L == 15;
                    half3 sw = grain ? half3(axis == 2, axis == 0, axis == 0) : half3(0, 0, 0);
                    float3 p = i.os, dx = ddx(p), dy = ddy(p); if (grain) p += seed*float3(3.71, 5.13, 7.77);
                    p /= TILE[k]; dx /= TILE[k]; dy /= TILE[k];
                    Tri(p, on, L, sw, dx, dy, a, b, bn);
                    #if !OGB_LOW
                    [branch] if (!mirrorPass && dist < 60 && (L == 5 || L == 6 || L == 8 || L == 9 || L == 10 || L == 12))
                    {   // the same picture once more, turned and larger, where the noise says so: nothing repeats
                        half4 a2, b2; half3 n2; float3 q = float3(p.x*.829-p.z*.559, p.y*.91+.37, p.x*.559+p.z*.829)*.63+.31; float3 qx = float3(dx.x*.829-dx.z*.559, dx.y*.91, dx.x*.559+dx.z*.829)*.63, qy = float3(dy.x*.829-dy.z*.559, dy.y*.91, dy.x*.559+dy.z*.829)*.63; half3 o2 = half3(on.x*.829-on.z*.559, on.y, on.x*.559+on.z*.829);
                        Tri(q, o2, L, 0, qx, qy, a2, b2, n2); n2 = half3(n2.x*.829+n2.z*.559, n2.y, -n2.x*.559+n2.z*.829); half t = smoothstep(.40, .60, big.r*.6+mid.b*.4+(a2.a-a.a)*.35); a = lerp(a, a2, t); b = lerp(b, b2, t); bn = lerp(bn, n2, t);
                    }
                    #endif
                    if (!noisy) { a = i.mean; b = half4(.5, .5, .6, 1); bn = 0; }
                    half lum = dot(a.rgb, half3(.3, .5, .2)), avg = dot(i.mean.rgb, half3(.3, .5, .2)); height = a.a; alb = lerp(a.rgb, dye*clamp(lum/max(avg, .02), .15, 2.2), paint); rough = b.b; ao = b.a; if (OGB_ON(2)) n = normalize(gn+TransformObjectToWorldDir(bn, false)*BUMP[k]);
                    metal = L == 7 ? 1 : L == 6 ? 1-smoothstep(.6, .8, b.b) : 0; metal *= 1-paint*.8;
                    alb *= .80+.42*big.b; // years of weather, metre by metre
                    if (L == 13) { wrap = .42; through = half3(.75, .30, .17); back = .30; rim = .6; rough = max(rough, .60); alb = lerp(alb, dot(alb, half3(.3, .5, .2))*half3(1.12, 1, .86), .38)*1.5; } else if (L == 11) { wrap = .18; rough = max(rough, .78); through = alb*.5; back = .25; rim = 1.0; } else if (L == 14) { wrap = .25; through = alb*half3(1.6, 1.8, .5); back = 1; rim = .8; } else if (L == 12) rim = .9;
                }
                else if (L == 100 || L == 101)
                {
                    half g = _Glow >= 0 ? _Glow : _OgbLit.x; if (L == 101 && _Glow < 0) g = smoothstep(seed*.9+.02, seed*.9+.10, _OgbLit.x); half fl = .93+.07*sin(_OgbLit.z*(5+seed*7)+seed*40)*sin(_OgbLit.z*3.1+seed*9);
                    if (L == 100) { half core = .55+.45*saturate(dot(gn, view)); glow = dye*(.03+5.5*g*fl*core); alb = dye*.35; rough = .35; } else { half pane = .55+.6*mid.b; half3 warm = lerp(half3(1, .52, .17), half3(1, .72, .36), frac(seed*7.3)); if (paint > .02) warm = dye; glow = warm*(g*2.6*fl*pane*(.6+.4*saturate(1-abs(frac(i.os.y*.4+.2)-.5)))); alb = half3(.010, .014, .020); rough = .10; rim = 1; }
                }
                else if (L == 102) { wrap = .6; through = max(dye, .02)*half3(1.2, .75, .42); back = 1.4; rough = .38+.12*mid.g; alb = dye*(.85+.3*mid.b); }
                else if (L == 103)
                {   // coals: skin of ash over a fire that breathes
                    float2 p = i.ws.xz*3.2+i.ws.y*2.3; float t = _OgbLit.z; half a = SAMPLE_TEXTURE2D(_OgbNoise, sampler_OgbNoise, p*.9+float2(0, t*.012)).g, b = SAMPLE_TEXTURE2D(_OgbNoise, sampler_OgbNoise, p*.27-t*float2(.03, .05)).b, c = SAMPLE_TEXTURE2D(_OgbNoise, sampler_OgbNoise, p*2.7).b; half h = saturate(.38+1.15*(1-a)*b+.35*b-.35*c*a); h *= .92+.08*sin(t*7.3+b*20); glow = Black(h*1.12)*5.5; alb = .03; rough = .9; rim = 0;
                }
                else if (L == 104) { rough = .06; alb = dye*.10; rim = 1.6; through = dye; back = 1.2; wrap = .5; }
                else { rough = .05; alb = max(dye, .004)*.25; rim = .8; } // 105 dark wet gloss
                if (!OGB_ON(3)) rough = L < 16 ? .62 : rough; if (!OGB_ON(9)) rim = 0;
                // rain: it runs off what stands up and stays in what is hollow
                half up = saturate(gn.y), pool = 0, wetness = 0; bool level = abs(i.ws.y-_OgbMirror.x) < .16;
                if (L < 16)
                {
                    half drink = DRINK[k]; wetness = _OgbWetP.x*_Wet*drink*saturate(.35+.8*up+.5*(mid.b-.5))*smoothstep(.08, .5, shut+.25*big.r); half lvl = _OgbWetP.y*_Wet*smoothstep(.34, .72, big.r*.62+big.b*.38+.10*(mid.b-.5)); pool = drink > .9 ? smoothstep(0, .16, lvl-height*.85)*smoothstep(.93, .985, up) : 0; if (!noisy) pool = 0;
                    alb *= lerp(1, .52, max(wetness, pool)*(1-metal)); rough = lerp(rough, rough*.42+.03, wetness*.85); n = normalize(lerp(n, gn, max(pool, wetness*.25)));
                    if (pool > .01) { float2 r = SAMPLE_TEXTURE2D_LOD(_OgbNoise, sampler_OgbNoise, i.ws.xz*.9+_OgbLit.z*.02, 0).rb-.5; n = normalize(n+half3(r.x, 0, r.y)*.02*pool); rough = lerp(rough, .025, pool); ao = lerp(ao, 1, pool); }
                    half frost = _OgbWetP.z*_Frost*saturate(up*1.3-.15)*smoothstep(.35, .75, mid.b+.5*(1-height)*.6+.2*big.r); if (L != 13 && L != 9) { alb = lerp(alb, half3(.42, .48, .58), frost*.75); rough = lerp(rough, .42, frost*.6); metal *= 1-frost; through += half3(.15, .22, .30)*frost; }
                    half moss = _OgbWetP.w*(L < 2 || L == 4 || L == 8)*saturate(up*.6+.35*(1-shut)+.1)*smoothstep(.52, .78, big.b*.55+mid.r*.35+(1-height)*.25); alb = lerp(alb, half3(.030, .045, .012)*(.5+mid.g), moss*.8); rough = lerp(rough, .9, moss*(1-pool));
                }
                half occ = 1; if (OGB_ON(4)) { occ = shut*lerp(1, ao, .85); }
                #if defined(_SCREEN_SPACE_OCCLUSION)
                if (OGB_ON(4) && !mirrorPass) { AmbientOcclusionFactor f = GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.cs)); occ *= f.indirectAmbientOcclusion; }
                #endif
                if (!OGB_ON(6)) { wrap = 0; back = 0; through = 0; }
                rough = max(rough, .025); half r2 = max(rough*rough, .0016), nv = saturate(dot(n, view)); half3 dif = alb*(1-metal), f0 = lerp(half3(.04, .04, .04), alb*1.15, metal), c = glow, spec = 0; if (L == 104 || L == 101) f0 = .07; half so = saturate(occ*1.6-.1); half vis = lerp(.25, .9, rough);
                // the one big light: the moon through a window, or low over the hill
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws), i.ws, half4(1, 1, 1, 1)); half sh = sun.shadowAttenuation; half3 S = _OgbSunCol.rgb*sh; half nl = dot(n, _OgbSunDir.xyz); half3 H = normalize(view+_OgbSunDir.xyz);
                c += dif*S*saturate((nl+wrap)/(1+wrap)); c += through*S*back*thin*pow(saturate(dot(-view, normalize(_OgbSunDir.xyz+n*.35))), 3); spec += S*min(GGX(saturate(dot(n, H)), r2)*.25/vis, 40)*saturate(nl);
                // every lamp in the place
                int N = (int)_OgbLampN.x; float3 R = reflect(-view, n);
                [loop] for (int j = 0; j < 32; j++)
                {
                    if (j >= N) break; float4 P = _OgbLampPos[j]; float3 t = P.xyz-i.ws; float d2 = dot(t, t), q = d2*P.w; if (q >= 1) continue; float d = sqrt(d2)+1e-4; half3 l = t/d; half3 C = _OgbLampCol[j].rgb*OgbFall(q); half a = dot(n, l); half gg = saturate(dot(gn, l)*4+1); // no light leaks through the back of a bump
                    c += dif*C*saturate((a+wrap)/(1+wrap))*lerp(gg, 1, step(.1, wrap))*lerp(occ, 1, .45); if (back > 0) c += through*C*back*(.12*thin+thin*pow(saturate(dot(-view, normalize(l+n*.3))), 2));
                    half3 h = normalize(l+view); half w = saturate(r2+.0025+.02/(1+d2*60)); spec += C*min(GGX(saturate(dot(n, h)), w)*.25/vis, 30)*(r2/w)*saturate(a)*gg*so*3;
                }
                // the light from everywhere else
                half3 amb = lerp(_OgbSide.rgb, n.y > 0 ? _OgbUp.rgb : _OgbDown.rgb, abs(n.y)); c += (dif+through*.25)*amb*occ;
                half fr = pow(1-nv, 5)*(1-rough*.75); half3 F = f0+(1-f0)*fr; half3 env = Env(R, rough);
                // the true mirror: only on wet level things, smeared downwards the rougher they are
                half mir = level ? saturate(max(pool, wetness*wetness*(1-rough)*1.3)+(L == 105))*_OgbMirror.y*smoothstep(.75, .95, n.y) : 0; if (!OGB_ON(7) || mirrorPass) mir = 0;
                [branch] if (mir > .01)
                {
                    float2 uv = GetNormalizedScreenSpaceUV(i.cs); uv.x = 1-uv.x; uv += half2(-n.x, n.z)*float2(.10, .22)*(1-pool*.6); half lod = min(rough*7, _OgbMirror.z); float st = rough*.075;
                    half3 m = SAMPLE_TEXTURE2D_LOD(_OgbMirrorTex, sampler_OgbMirrorTex, saturate(uv), lod).rgb*.4;
                    #if OGB_LOW
                    m *= 2.5;
                    #else
                    m += SAMPLE_TEXTURE2D_LOD(_OgbMirrorTex, sampler_OgbMirrorTex, saturate(uv+float2(0, st)), lod+.3).rgb*.25+SAMPLE_TEXTURE2D_LOD(_OgbMirrorTex, sampler_OgbMirrorTex, saturate(uv-float2(0, st)), lod+.3).rgb*.25+SAMPLE_TEXTURE2D_LOD(_OgbMirrorTex, sampler_OgbMirrorTex, saturate(uv+float2(0, st*2.4)), lod+.8).rgb*.10;
                    #endif
                    env = lerp(env, m, mir); F = max(F, lerp(.05, .16, pool)*mir); so = lerp(so, 1, pool);
                }
                c += spec*(f0+(1-f0)*pow(1-saturate(dot(H, view)), 5)*.6)+env*F*so;
                if (L == 104) { half3 q = Env(normalize(-view+n*.35), .15); c += q*dye*(1-fr)*.8+dye*amb*2; }
                if (OGB_ON(8)) { c += (dif+f0*.4)*GlassLight(i.ws, n)*lerp(occ, 1, .5); c += dif*WaterLight(i.ws, on)*(_OgbSunCol.rgb*.8+_OgbSide.rgb*3+_OgbGlowCol.rgb*.6)*occ; }
                if (rim > 0) { half e = pow(1-nv, 3.2)*saturate(.25+.75*dot(n, normalize(_OgbGlowDir.xyz+half3(0, .25, 0)))+.35); c += rim*e*(_OgbGlowCol.rgb*.55+_OgbUp.rgb*1.6)*(.25+sqrt(max(alb, 1e-4)))*occ*occ; }
                return half4(min(max(OgbFog(c, i.ws), 0), 80), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ZWrite On ZTest LEqual ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "WorldCore.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            float4 vert(Attributes v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); float3 p = Move(TransformObjectToWorld(v.pos), v.mat, v.pos); return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p, TransformObjectToWorldNormal(v.nor.xyz), _LightDirection))); }
            half4 frag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ZWrite On ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "WorldCore.hlsl"
            float4 vert(Attributes v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); return TransformWorldToHClip(Move(TransformObjectToWorld(v.pos), v.mat, v.pos)); }
            half4 frag(float4 p : SV_POSITION) : SV_Target { return p.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode"="DepthNormals" } ZWrite On Cull [_Cull]
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "WorldCore.hlsl"
            struct V { float4 cs : SV_POSITION; half3 n : TEXCOORD0; };
            V vert(Attributes v) { V o; UNITY_SETUP_INSTANCE_ID(v); o.cs = TransformWorldToHClip(Move(TransformObjectToWorld(v.pos), v.mat, v.pos)); o.n = TransformObjectToWorldNormal(v.nor.xyz); return o; }
            half4 frag(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
