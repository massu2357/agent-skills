// FxUnlit.shader: unlit boards for motes, shafts, lamp glow and contact shadows. Needs no keywords.
// _Blend 0 blends, 1 adds. Multiplies the vertex colour. Fog fades an additive board to black. _BaseColor may exceed 1 and will bloom.
Shader "HD2DKit/FxUnlit"
{
    Properties
    {
        _BaseMap("Picture", 2D) = "white" {} [HDR] _BaseColor("Colour", Color) = (1, 1, 1, 1)
        [Enum(Alpha,0,Additive,1)] _Blend("Blend", Float) = 0 [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 0
        [HideInInspector] _SrcBlend("", Float) = 5 [HideInInspector] _DstBlend("", Float) = 10
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Blend [_SrcBlend] [_DstBlend]
            ZWrite Off Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST; float4 _BaseColor; float _Blend, _Cull, _SrcBlend, _DstBlend;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; };
            struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; float4 c : COLOR; float fog : TEXCOORD1; };
            V vert(A i) { V o; o.p = TransformObjectToHClip(i.p.xyz); o.uv = TRANSFORM_TEX(i.uv, _BaseMap); o.c = i.c; o.fog = ComputeFogFactor(o.p.z); return o; }
            half4 frag(V i) : SV_Target
            {
                half4 c = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor * i.c;
                c.rgb = _Blend > 0.5 ? MixFogColor(c.rgb * c.a, half3(0, 0, 0), i.fog) / max(c.a, 1e-4) : MixFog(c.rgb, i.fog);
                return c;
            }
            ENDHLSL
        }
    }
}
