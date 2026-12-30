// Water.shader: the sea of the sample harbour.
// 1 Depth: turquoise shallows to deep blue, from the real distance to the bottom.
// 2 Reflection: a reflection probe and the clouds, shaken by the waves, stronger at a flat angle.
// 3 Waves: two drifting patterns on the grid of 1/32 m tilt the surface.
// 4 Sparkle: only where a wave throws the sun back. Brighter than 1, so it blooms.
// 5 Bottom: the opaque picture, shifted a little by the waves. Ground.shader draws the caustics.
// Foam and rings are HD2DKit/Foam. Vertex alpha: 0 at the shore, 1 deep.
Shader "HD2DKit/Water"
{
    Properties
    {
        _SkyMap("Clouds for the reflection", 2D) = "white" {}
        _Shallow("Shallow", Color) = (0.20, 0.72, 0.70, 1) _Deep("Deep", Color) = (0.03, 0.30, 0.46, 1) _Sky("Sky", Color) = (0.72, 0.87, 0.96, 1)
        _DepthFar("Depth of the deep colour (m)", Float) = 3.0 _Clear("Clear to (m)", Float) = 1.6
        _Reflect("Reflection", Range(0, 1)) = 0.45 _Wave("Waves", Range(0, 1)) = 0.35 _Refract("Refraction", Range(0, 0.05)) = 0.012
        _Sparkle("Sparkle", Float) = 2.2 _Flow("Flow (x, z, m/s)", Vector) = (0.35, 0.12, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile _ _REFLECTION_PROBE_BOX_PROJECTION
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            TEXTURE2D(_SkyMap); SAMPLER(sampler_SkyMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _Shallow, _Deep, _Sky, _Flow; float _DepthFar, _Clear, _Reflect, _Wave, _Refract, _Sparkle;
            CBUFFER_END
            struct A { float4 p : POSITION; float4 c : COLOR; };
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float4 c : COLOR; float fog : TEXCOORD1; float4 sp : TEXCOORD2; };
            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p) { float2 i = floor(p), f = frac(p); float2 u = f * f * (3 - 2 * f); return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), u.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), u.x), u.y); }
            // height of the waves: two of them, crossing
            float WaveH(float2 p, float t)
            {
                return Noise(float2(p.x * .55 + t * .35, p.y * 1.6 - t * .12)) * .6
                     + Noise(float2(p.x * 1.3 - t * .22 + 7.1, p.y * .8 + t * .28)) * .4
                     + Noise(p * 3.1 + float2(t * .5, -t * .4)) * .18;
            }
            V vert(A i) { V o; o.w = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.w); o.c = i.c; o.fog = ComputeFogFactor(o.p.z); o.sp = ComputeScreenPos(o.p); return o; }
            half4 frag(V i) : SV_Target
            {
                float t = _Time.y * 1.6; float2 cell = floor(i.w.xz * 32) / 32;   // grid of dots
                float2 fw = cell + _Flow.xy * t;
                // tilt of the surface, by square
                float e = 1. / 32, h0 = WaveH(fw, t);
                float3 n = normalize(float3((h0 - WaveH(fw + float2(e, 0), t)) * _Wave * 8, 1, (h0 - WaveH(fw + float2(0, e), t)) * _Wave * 8));
                // 1 depth: along the view, taken as vertical
                float2 suv = i.sp.xy / i.sp.w;
                float2 ruv = suv + n.xz * _Refract;   // 5 refraction
                float rawB = SampleSceneDepth(ruv); float eyeB = LinearEyeDepth(rawB, _ZBufferParams);
                float eyeW = LinearEyeDepth(i.p.z, _ZBufferParams);
                if (eyeB < eyeW) { ruv = suv; rawB = SampleSceneDepth(suv); eyeB = LinearEyeDepth(rawB, _ZBufferParams); }   // not onto things in front of the water
                float depth = max(0, eyeB - eyeW) * 0.75;
                // The floor of the harbour is flat, so the distance from the shore deepens it too.
                float off = i.c.a; depth = max(depth, 0.1) + off * off * 5.0;
                float dk = saturate(depth / _DepthFar);
                half3 water = lerp(_Shallow.rgb, _Deep.rgb, smoothstep(0, 1, dk));
                half3 bottom = SampleSceneColor(ruv);
                half3 col = lerp(bottom * lerp(1, _Shallow.rgb * 1.3, 0.7), water, smoothstep(0, 1, saturate(depth / _Clear)));   // the bottom shows in the shallows
                // 2 reflection, with Fresnel
                float3 vdir = normalize(_WorldSpaceCameraPos - i.w);
                float fres = 0.12 + 0.88 * pow(1 - saturate(dot(vdir, n)), 4);
                float3 rv = reflect(-vdir, n);
                half3 probe = GlossyEnvironmentReflection(rv, i.w, 0.05, 1, suv);
                half3 sky = SAMPLE_TEXTURE2D(_SkyMap, sampler_SkyMap, floor((i.w.xz * .015 + rv.xz * .05 + _Flow.xy * t * .006) * 256) / 256).rgb * _Sky.rgb;
                half3 refl = lerp(sky, probe, 0.65);
                col = lerp(col, refl, saturate(_Reflect * fres * 2.2) * smoothstep(0, .35, depth + .1));
                // 4 sparkle
                Light L = GetMainLight(TransformWorldToShadowCoord(i.w));
                // Shadows of piers, boats and quays on the surface. Nothing sparkles there.
                float shw = lerp(1, L.shadowAttenuation, 0.85);
                col *= lerp(0.62, 1, shw);
                float spec = pow(saturate(dot(reflect(-L.direction, n), vdir)), 220);
                float tw = step(.55, Hash(cell * 32 + floor(t * 4 + Hash(cell * 17) * 4)));
                col += L.color * _Sparkle * step(.35, spec) * tw * shw;
                // Glints on the crests, seen with the sun behind the camera as well. Two dots square, only inside bright patches a few metres wide.
                float2 gc = floor(i.w.xz * 16) / 16;
                float sunny = smoothstep(.55, .72, Noise(i.w.xz * .09 + float2(t * .02, 0))) * shw;
                float glint = step(.982, Hash(gc * 16 + floor(t * 3 + Hash(gc * 7) * 3))) * step(.52, WaveH(gc + _Flow.xy * t, t)) * sunny;
                col += half3(1, .97, .88) * _Sparkle * glint;
                // Stars: rare, inside the bright patches, each with its own place, size of 1 to 4 dots and pace.
                float2 sc = floor(i.w.xz * 1.6) / 1.6; float sh = Hash(sc * 4.1);
                float2 sp0 = sc + (0.12 + 0.38 * float2(Hash(sc * 7.3), Hash(sc * 9.1))); float2 sd = abs(cell + 0.5 / 32 - floor(sp0 * 32) / 32);
                float arm = (1 + floor(Hash(sc * 5.7) * 4)) / 32;
                float sunny2 = smoothstep(.42, .62, Noise(i.w.xz * .09 + float2(t * .02, 0))) * shw;
                float star = step(.88, Hash(sc * 4 + floor(t * (0.8 + sh) + sh * 4))) * step(min(sd.x, sd.y), 0.6 / 32) * step(max(sd.x, sd.y), arm + 0.5 / 32) * sunny2;
                col += half3(1, .98, .9) * _Sparkle * 1.3 * star;
                // light streaks on the waves, one dot wide
                float r1 = Noise(float2(fw.x * .7, fw.y * 2.6));
                if (abs(r1 - .5) < .015 && h0 > .55) col = lerp(col, _Sky.rgb * 1.1, .45);
                col *= lerp(.88, 1.05, saturate(L.direction.y + .3));
                col = MixFog(col, i.fog);
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
