// Ground.shader: the ground of the sample harbour. Tiles in world space, 32 dots = 1 m, laid so that the repeat does not show.
// Vertex colour, the weight of each ground: r street paving, g grass, b deck planks, a wet; the rest is quay paving. HD2DKitSample bakes it.
// Faces steeper than _WallSlope become stonework, or bare rock by uv2.x. uv2.y is the shade at the foot of walls.
// Variation at three sizes: bands of light over ten metres and more, patches of sand and moss, single pebbles and blades.
Shader "HD2DKit/Ground"
{
    Properties
    {
        _HarborMap("Quay paving", 2D) = "white" {} _StreetMap("Street paving", 2D) = "white" {} _GrassMap("Grass", 2D) = "white" {} _WallMap("Stonework", 2D) = "white" {} _DeckMap("Deck planks", 2D) = "white" {} _RockMap("Rock", 2D) = "white" {}
        _GrassTint("Grass, sunlit", Color) = (1, 1, 1, 1) _GrassShade("Grass, deep", Color) = (0.8, 0.86, 0.7, 1) _GrassSat("Grass saturation", Range(0, 1.5)) = 1
        _WallSlope("Slope that becomes a wall (normal y)", Range(0.3, 0.95)) = 0.6 _Bright("Brightness", Float) = 1.0 _WallLift("Sky light on walls", Float) = 0.45
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "HD2DAddLights.hlsl"
            TEXTURE2D(_HarborMap); SAMPLER(sampler_HarborMap); TEXTURE2D(_StreetMap); TEXTURE2D(_GrassMap); TEXTURE2D(_WallMap); TEXTURE2D(_DeckMap); TEXTURE2D(_RockMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _HarborMap_ST; float _WallSlope, _Bright, _WallLift; float4 _GrassTint, _GrassShade; float _GrassSat;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; float2 uv2 : TEXCOORD1; };
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float4 c : COLOR; float fog : TEXCOORD2; float rock : TEXCOORD3; float ao : TEXCOORD4; };
            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p) { float2 i = floor(p), f = frac(p); float2 u = f * f * (3 - 2 * f); return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), u.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), u.x), u.y); }
            float Fbm(float2 p) { return Noise(p) * .55 + Noise(p * 2.3 + 7.1) * .3 + Noise(p * 5.1 + 3.3) * .15; }
            // Hides the repeat: each corner of a 5 m lattice turns the tile by quarter turns and shifts it by whole dots.
            float2 StochUV(float2 cell, float seed, float tileM)
            {
                float2 g = cell / 5., gi = floor(g), gf = frac(g);
                float cx = step(Hash(cell * 32 + seed), smoothstep(.2, .8, gf.x)), cz = step(Hash(cell * 32 + seed + 3.7), smoothstep(.2, .8, gf.y));
                float2 c = gi + float2(cx, cz); float k = floor(Hash(c + seed * 1.3) * 4);
                float2 q = k < 1 ? cell : k < 2 ? float2(-cell.y, cell.x) : k < 3 ? -cell : float2(cell.y, -cell.x);
                float2 o = floor(float2(Hash(c + 11.1 + seed), Hash(c + 23.7 + seed)) * tileM * 32) / 32;
                return (q + o) / tileM + 1. / 512;
            }
            // Steep faces: stonework, or rock. ruv is the plane of the face.
            half3 WallCol(float2 ruv, float rock)
            {
                float2 wuv = floor(ruv * 32) / 32 / 4 + 1. / 512;
                half3 col = SAMPLE_TEXTURE2D(_WallMap, sampler_HarborMap, wuv).rgb;
                if (rock > .5)
                {
                    col = SAMPLE_TEXTURE2D(_RockMap, sampler_HarborMap, wuv).rgb;
                    // blocks of 1 to 2 m, light on top, with dark cracks one or two dots wide
                    float2 rq = floor(ruv * 32) / 32; float blk = Fbm(float2(rq.x * .6, rq.y * .9) + 4.4);
                    col *= 0.78 + 0.42 * blk;
                    float crk = abs(Noise(float2(rq.x * 1.3, rq.y * .25) + 9.1) - .5);
                    col *= crk < .025 ? .5 : crk < .045 ? .78 : 1;
                    // ledges every 0.7 to 1 m: a light edge above, a dark one below, blades of grass on top
                    float lay = rq.y * 1.25 + Noise(float2(rq.x * .5, 3.3)) * .8; float lf = frac(lay);
                    col *= lf < .06 ? .55 : lf < .12 ? .8 : lf > .94 ? 1.18 : 1;
                    if (lf > .9 && Hash(floor(ruv * 32)) > .72) col = lerp(col, half3(.42, .56, .26), .8);
                }
                return col;
            }
            V vert(A i) { V o; o.w = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; o.rock = i.uv2.x; o.ao = i.uv2.y; o.fog = ComputeFogFactor(o.p.z); return o; }
            half4 frag(V i) : SV_Target
            {
                float2 w = i.w.xz; float2 cell = floor(w * 32) / 32; float jit = (Hash(cell * 32 + 5.5) - .5) * .03;
                float3 n = normalize(i.n);
                // Decide floor or wall by the triangle itself. The smoothed normal calls the flat ground beside a cliff a slope.
                float3 gn = normalize(cross(ddy(i.w), ddx(i.w))); if (dot(gn, n) < 0) gn = -gn;
                // Paving is laid as it is. Hiding the repeat would break the stones into dots.
                half3 harbor = SAMPLE_TEXTURE2D(_HarborMap, sampler_HarborMap, cell / 4 + 1. / 512).rgb;
                half3 street = SAMPLE_TEXTURE2D(_StreetMap, sampler_HarborMap, cell / 4 + 1. / 512).rgb;
                half3 grass = SAMPLE_TEXTURE2D(_GrassMap, sampler_HarborMap, StochUV(cell, 2.1, 4)).rgb;
                // patches of deep and sunlit green with a ragged edge
                float gv = Fbm(w * .07 + 17.3) + (Hash(cell * 32 + 6.1) - .5) * .06;
                grass *= lerp(_GrassShade.rgb, _GrassTint.rgb, step(.47, gv));
                grass = lerp(dot(grass, half3(.3, .59, .11)).xxx, grass, _GrassSat);
                float4 c = i.c; float r = saturate(Fbm(w * .45 + 2.2) * .85 + Hash(cell * 32 + 2.2) * .15);   // choice of ground: patches of 1 to 3 m with a ragged edge
                half3 col = harbor;
                col = lerp(col, street, step(r, c.r + (Fbm(w * .08 + 3.1) - .5) * .4 * c.r));
                float gk = step(r, c.g + (Fbm(w * .09 + 9.4) - .5) * .5 * c.g);
                col = lerp(col, grass, gk);
                // deck planks, never turned
                col = lerp(col, SAMPLE_TEXTURE2D(_DeckMap, sampler_HarborMap, cell / 4 + 1. / 512).rgb, step(.5, c.b));
                // large: bands of sun and shade
                float nb = Fbm(w * .04 + 5.1) + jit;
                col *= nb > .6 ? half3(1.08, 1.06, 1.0) : nb < .4 ? half3(.88, .88, .9) : 1;
                // paving: warm and cool patches, and a difference between stones
                float wc = Fbm(w * .11 + 12.7) + jit;
                half3 tintS = wc > .58 ? half3(1.06, .98, .88) : wc < .42 ? half3(.90, .93, .97) : half3(1, 1, 1);
                col = lerp(col, col * tintS * (0.9 + .2 * Hash(floor(w * 2.2) + 7.7)), (1 - gk) * (1 - step(.5, c.b)));
                // middle: sand, damp stone, moss in the joints
                float ns = Fbm(w * .3 + 31.1) + jit;
                if (ns > .74 && gk < .5 && c.b < .5) col = lerp(col, half3(.86, .74, .52), .45 * step(.3, Hash(cell * 32 + 9.9)));
                else if (ns < .24 && gk < .5) col *= half3(.82, .84, .86);
                // small: pebbles and blades
                float2 c2 = floor(cell * 16);
                if (Hash(c2 + 3.3) > .993) col = lerp(half3(.5, .48, .45), half3(.8, .76, .7), Hash(c2 + 1.1));
                // wet edge of the sea
                col = lerp(col, col * half3(.66, .72, .74), saturate(c.a) * step(.25, Hash(cell * 32 + 41.1)));
                // Gentle slopes of paving get steps every 0.25 m: a dark riser and a light edge.
                if (gn.y > _WallSlope && gn.y < .965 && gk < .5 && c.b < .5 && i.w.y > 0.1)
                {
                    float ph = frac(i.w.y * 4);
                    float st = smoothstep(.965, .9, gn.y);
                    // laid from the side the slope faces most, so that it stretches 1.7 times at most
                    float3 an2 = abs(gn); float2 sv = floor((an2.y > max(an2.x, an2.z) ? i.w.xz : an2.x > an2.z ? i.w.zy : i.w.xy) * 32) / 32;
                    half3 side = c.r > .5 ? SAMPLE_TEXTURE2D(_StreetMap, sampler_HarborMap, sv / 4 + 1. / 512).rgb : SAMPLE_TEXTURE2D(_HarborMap, sampler_HarborMap, sv / 4 + 1. / 512).rgb;
                    col = lerp(col, side * (0.9 + .2 * Fbm(w * .3)), step(.4, st));
                    col = lerp(col, col * .58, step(ph, .16) * st);
                    col = lerp(col, col * 1.14, step(.84, ph) * st);
                    // banks of about 45 degrees: stonework instead of paving
                    if (gn.y < .85)
                    {
                        float2 bu = floor((an2.x > an2.z ? i.w.zy : i.w.xy) * 32) / 32;
                        col = SAMPLE_TEXTURE2D(_WallMap, sampler_HarborMap, bu / 4 + 1. / 512).rgb * (0.86 + .18 * Fbm(i.w.xy * .2 + i.w.zy * .1));
                    }
                }
                // steep faces, on the grid of 1/32 m
                float up = gn.y; float wk = step(up, _WallSlope);
                if (wk > .5)
                {
                    // Blend front and side by the smooth normal. Switching by triangle draws a seam every few metres on a curved cliff.
                    float3 an = abs(n); float sw = smoothstep(.42, .58, an.x / max(an.x + an.z, 1e-4));
                    col = lerp(WallCol(i.w.xy, i.rock), WallCol(i.w.zy, i.rock), sw);
                    col *= 0.9 + .2 * Fbm(i.w.xy * .2 + i.w.zy * .1);
                    // wet band and moss just above the water
                    float wy = i.w.y;
                    if (wy < 0.7 && wy > -0.6)
                    {
                        float2 mc = floor(float2(i.w.x + i.w.z, wy) * 32);
                        float moss = step(.45, Noise(float2(i.w.x + i.w.z, wy * 3) * 2.5) + (Hash(mc) - .5) * .3) * step(wy, .6 - Hash(float2(mc.x, 1)) * .3);
                        col *= lerp(.62, 1, smoothstep(-.1, .7, wy));
                        col = lerp(col, half3(.30, .40, .22), moss * .75);
                    }
                }
                // sea bed: sand and rocks
                if (i.w.y < -0.15)
                {
                    // round rocks, dots of weed, streaks of sand
                    float2 rc = floor(w * .9); float2 rf = frac(w * .9) - .5 - (float2(Hash(rc + 1.3), Hash(rc + 2.9)) - .5) * .5;
                    float ang = atan2(rf.y, rf.x); float rr = length(rf * float2(1, 1.3)) * (1 + .25 * sin(ang * 3 + Hash(rc) * 6) + .15 * sin(ang * 5 + 2)), rsz = .14 + .26 * Hash(rc + 8.1), isRock = step(Hash(rc + 4.2), .22);
                    float sr = 0.5 + 0.5 * sin(w.x * 2.1 + Fbm(w * .5) * 6);
                    col = half3(.80, .74, .56) * (0.92 + .1 * step(.8, sr));
                    if (isRock > .5 && rr < rsz) col = (rr > rsz - .05 && rf.y < 0) ? half3(.20, .26, .23) : lerp(half3(.40, .45, .38), half3(.28, .34, .29), saturate(rf.y + .5));   // shade on the lower edge only
                    if (Hash(cell * 32 + 6.6) > .985) col = half3(.22, .40, .26);
                    // clumps of weed: at most one in a square of 2.4 m
                    float2 kc = floor(w / 2.4); float2 kf = (w - (kc + .5) * 2.4) - (float2(Hash(kc + 3.1), Hash(kc + 5.3)) - .5) * 1.0;
                    float ka = atan2(kf.y, kf.x); float kr = length(kf) * (1 + .18 * sin(ka * 4 + Hash(kc) * 6)) + (Hash(cell * 32 + 7.7) - .5) * .08, ksz = .45 + .4 * Hash(kc + 9.2);
                    if (Hash(kc + 1.7) < .5)
                    {
                        float2 kf2 = kf + float2(0, .14); float kr2 = length(kf2) * (1 + .18 * sin(atan2(kf2.y, kf2.x) * 4 + Hash(kc) * 6));
                        if (kr >= ksz && kr2 < ksz) col *= .55;   // its shade
                        if (kr < ksz)
                        {
                            float leaf = Hash(cell * 32 + 2.4);
                            col = lerp(half3(.20, .40, .26), half3(.36, .58, .32), saturate(.5 - kf.y / ksz * .6));
                            if (leaf > .7) col = half3(.50, .70, .36); else if (leaf < .18) col = half3(.14, .30, .20);
                            if (kr > ksz - .07 && kf.y > -ksz * .3) col = half3(.62, .78, .42);   // lit upper edge
                        }
                    }
                    col *= (0.9 + .2 * Hash(cell * 32 + 3.1)); wk = 0;
                    // Caustics: bright where two drifting patterns meet. Stronger in shallow water.
                    float tt = _Time.y; float2 cw = cell * 1.6;
                    float cn = abs(Noise(cw + float2(tt * .35, tt * .12)) - Noise(cw * 1.3 + float2(-tt * .21, tt * .3) + 5.7));
                    col += half3(.95, 1, .9) * step(cn, .045) * .55 * saturate(1 + i.w.y / 2.5);
                    col *= lerp(.4, 1, smoothstep(.45, .85, n.y));   // the bank under water is dark
                }
                // Foot of walls and steps, from the baked shade: soil and moss gather there with a ragged edge, and it darkens a little.
                {
                    float ao = saturate(i.ao);
                    float isFloor = step(.8, gn.y);
                    float jag = Hash(cell * 32 + 4.4) * .3 + Fbm(w * 1.6 + 8.8) * .45;
                    float band = step(jag + .12, ao) * isFloor;
                    half3 dirt = lerp(half3(.34, .36, .22), half3(.40, .33, .24), step(.5, Fbm(w * .9 + 3.3)));
                    col = lerp(col, col * .5 + dirt * .5, band * .8);
                    // soil and moss climb the foot of a bank
                    float creep = step(jag * .7 + .32, ao) * (1 - isFloor);
                    col *= lerp(half3(1, 1, 1), half3(.56, .64, .42) * (.85 + .3 * Hash(floor(w * 32) + floor(i.w.y * 32) * 7.7)), creep);
                    col *= 1 - .42 * ao * ao;
                }
                col *= _Bright;
                float4 sc = TransformWorldToShadowCoord(i.w); Light L = GetMainLight(sc);
                float nl = saturate(dot(n, L.direction));
                half3 lit = col * (L.color * nl * L.shadowAttenuation + SampleSH(n));
                lit += col * _WallLift * wk * (0.6 + 0.4 * L.shadowAttenuation);
                lit += col * HD2DAddLights(i.w, n, i.p);   // lamps and windows. A wall facing the camera gets no sun, so the sky has to light it
                lit = MixFog(lit, i.fog);
                return half4(lit, 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            float4 v(A i) : SV_POSITION { float3 w = TransformObjectToWorld(i.p.xyz); float3 n = TransformObjectToWorldNormal(i.n); return TransformWorldToHClip(ApplyShadowBias(w, n, _LightDirection)); }
            half4 f() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; };
            struct VV { float4 p : SV_POSITION; float3 n : TEXCOORD0; };
            VV v(A i) { VV o; o.p = TransformObjectToHClip(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); return o; }
            half4 f(VV i) : SV_Target { return half4(NormalizeNormalPerPixel(i.n), 0); }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 p : POSITION; };
            float4 v(A i) : SV_POSITION { return TransformObjectToHClip(i.p.xyz); }
            half4 f() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
