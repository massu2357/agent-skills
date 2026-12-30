// BeamCone.shader: a cone of light under a lamp or from a lighthouse. Additive, two-sided, writes no depth.
// Strongest where the cone faces the camera, and fading towards its end (uv.y: 0 at the root, 1 at the end). Dust drifts in world space.
// _SoftDepth fades it where it meets the ground or a wall. TimeOfDay and Spin change _BaseColor.
Shader "HD2DKit/BeamCone"
{
    Properties
    {
        _BaseColor ("Colour (a: strength)", Color) = (1, 0.85, 0.55, 0.5)
        _Edge ("Softness of the edge", Float) = 1.6
        _Fall ("Fade to the end", Float) = 1.4
        _Root ("Fade at the root, up to this uv.y", Float) = 0.04
        _Dust ("Dust, 0 to 1", Float) = 0.3
        _DustScale ("Dust scale", Float) = 0.6
        _SoftDepth ("Softness where it meets a surface (m)", Float) = 1.2
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" "IgnoreProjector" = "True" }
        Pass
        {
            Name "Beam"
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor;
                float _Edge, _Fall, _Root, _Dust, _DustScale, _SoftDepth;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; float2 uv : TEXCOORD2; float fog : TEXCOORD3; float4 screenPos : TEXCOORD4; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 wp = TransformObjectToWorld(i.positionOS.xyz);
                o.positionWS = wp; o.positionCS = TransformWorldToHClip(wp);
                o.normalWS = TransformObjectToWorldNormal(i.normalOS); o.uv = i.uv;
                o.fog = ComputeFogFactor(o.positionCS.z);
                o.screenPos = ComputeScreenPos(o.positionCS);
                return o;
            }

            float Hash(float3 p) { return frac(sin(dot(p, float3(12.9898, 78.233, 37.719))) * 43758.5453); }
            float Noise(float3 p)
            {
                float3 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
                float a = lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x), lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y);
                float b = lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x), lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y);
                return lerp(a, b, f.z);
            }

            half4 frag(Varyings i) : SV_Target
            {
                float3 v = normalize(GetWorldSpaceViewDir(i.positionWS));
                float edge = pow(saturate(abs(dot(normalize(i.normalWS), v))), _Edge);
                float t = i.uv.y;
                float along = pow(saturate(1 - t), _Fall) * smoothstep(0, _Root, t);
                float3 q = i.positionWS * _DustScale + float3(_Time.y * 0.25, _Time.y * 0.08, -_Time.y * 0.17);
                float dust = 1 - _Dust + _Dust * (Noise(q) * 0.65 + Noise(q * 2.3) * 0.35) * 1.4;
                float2 suv = i.screenPos.xy / i.screenPos.w;
                float sceneZ = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                float myZ = LinearEyeDepth(i.positionCS.z, _ZBufferParams);
                float soft = saturate((sceneZ - myZ) / max(0.01, _SoftDepth));
                float k = edge * along * dust * soft * _BaseColor.a;
                float3 c = _BaseColor.rgb * k;
                c = MixFogColor(c, float3(0, 0, 0), i.fog);
                return half4(c, 0);
            }
            ENDHLSL
        }
    }
}
