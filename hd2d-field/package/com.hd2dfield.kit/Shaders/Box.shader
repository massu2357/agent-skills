// Box.shader: faces of buildings and props.
// _UseUV 0: a tile in world space, 32 dots = 1 m, from the front, the side or above by the direction of the face. Walls, roofs, stonework.
// _UseUV 1: one picture on the mesh uv, with cut-out. Crates, doors, windows.
// _Peek opens a window of dots where a face hides the hero (HD2DPeek.hlsl), in the colour and depth passes but not in the shadow.
Shader "HD2DKit/Box"
{
    Properties
    {
        _Map("Tile or picture", 2D) = "white" {} _Tint("Colour", Color) = (1, 1, 1, 1) _TileM("Metres per tile", Float) = 4 _Lift("Sky light on shaded faces", Float) = 0.3
        _UseUV("One picture on the uv", Float) = 0 _Cutoff("Cut-out", Range(0, 1)) = 0.5 _Peek("Window for the hero", Float) = 1
        _Emit("Glow", Float) = 0 [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2 _Sat("Saturation", Float) = 1 _Vary("Variation by roof tile", Float) = 0
    }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    TEXTURE2D(_Map); SAMPLER(sampler_Map);
    CBUFFER_START(UnityPerMaterial)
    float4 _Map_ST; float4 _Tint; float _TileM, _Lift, _UseUV, _Cutoff, _Peek, _Emit, _Cull, _Sat, _Vary;
    CBUFFER_END
    #include "HD2DPeek.hlsl"
    half4 SampleMap(float3 w, float3 n, float2 uv)
    {
        float3 an = abs(n);
        float2 tuv = an.y > max(an.x, an.z) ? w.xz : an.x > an.z ? w.zy : w.xy;
        float2 suv = _UseUV > 0.5 ? uv : floor(tuv * 32) / 32 / _TileM + 1. / 512;
        return SAMPLE_TEXTURE2D(_Map, sampler_Map, suv);
    }
    ENDHLSL
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" }
        Cull [_Cull]
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include "HD2DAddLights.hlsl"
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float fog : TEXCOORD2; float2 uv : TEXCOORD3; };
            V vert(A i) { V o; o.w = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); o.fog = ComputeFogFactor(o.p.z); o.uv = i.uv; return o; }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float3 n = normalize(i.n); if (!front) n = -n;
                half4 m = SampleMap(i.w, n, i.uv);
                clip(m.a - _Cutoff);
                HD2DPeekClip(i.w, i.p, _Peek);
                half3 col = m.rgb * _Tint.rgb; col = lerp(dot(col, half3(.3, .59, .11)), col, _Sat);
                // Uneven roof: sun-bleached patches of 1 to 2 m and moss, both cut on the grid of dots.
                if (_Vary > 0.5)
                {
                    float3 an = abs(n); float2 tuv = an.y > max(an.x, an.z) ? i.w.xz : an.x > an.z ? i.w.zy : i.w.xy;
                    float2 pc = floor(tuv * 32) / 32; float hp = frac(sin(dot(pc * 32, float2(127.1, 311.7))) * 43758.5453);
                    float2 q = pc * .7; float2 qi = floor(q), qf = frac(q); qf = qf * qf * (3 - 2 * qf);
                    float h00 = frac(sin(dot(qi, float2(41.3, 289.1))) * 43758.5453), h10 = frac(sin(dot(qi + float2(1, 0), float2(41.3, 289.1))) * 43758.5453);
                    float h01 = frac(sin(dot(qi + float2(0, 1), float2(41.3, 289.1))) * 43758.5453), h11 = frac(sin(dot(qi + float2(1, 1), float2(41.3, 289.1))) * 43758.5453);
                    float nv = lerp(lerp(h00, h10, qf.x), lerp(h01, h11, qf.x), qf.y);
                    col *= 0.88 + 0.2 * nv + (hp - .5) * .05;
                }
                float4 sc = TransformWorldToShadowCoord(i.w); Light L = GetMainLight(sc);
                float nl = saturate(dot(n, L.direction));
                half3 lit = col * (L.color * nl * L.shadowAttenuation + SampleSH(n)) + col * _Lift * (1 - nl) + col * _Emit;
                lit += col * HD2DAddLights(i.w, n, i.p);
                return half4(MixFog(lit, i.fog), 1);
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct VV { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; };
            VV v(A i) { VV o; o.w = TransformObjectToWorld(i.p.xyz); o.n = TransformObjectToWorldNormal(i.n); o.p = TransformWorldToHClip(ApplyShadowBias(o.w, o.n, _LightDirection)); o.uv = i.uv; return o; }
            half4 f(VV i) : SV_Target { clip(SampleMap(i.w, i.n, i.uv).a - _Cutoff); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals" Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct VV { float4 p : SV_POSITION; float3 n : TEXCOORD0; float3 w : TEXCOORD1; float2 uv : TEXCOORD2; };
            VV v(A i) { VV o; o.w = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; return o; }
            half4 f(VV i) : SV_Target { clip(SampleMap(i.w, i.n, i.uv).a - _Cutoff); HD2DPeekClip(i.w, i.p, _Peek); return half4(NormalizeNormalPerPixel(i.n), 0); }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex v
            #pragma fragment f
            struct A { float4 p : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; };
            struct VV { float4 p : SV_POSITION; float3 w : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; };
            VV v(A i) { VV o; o.w = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.w); o.n = TransformObjectToWorldNormal(i.n); o.uv = i.uv; return o; }
            half4 f(VV i) : SV_Target { clip(SampleMap(i.w, i.n, i.uv).a - _Cutoff); HD2DPeekClip(i.w, i.p, _Peek); return 0; }
            ENDHLSL
        }
    }
}
