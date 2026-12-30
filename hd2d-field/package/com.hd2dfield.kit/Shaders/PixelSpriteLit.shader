// PixelSpriteLit.shader: a lit picture that stands in the 3D world.
// - Turns to the camera about the vertical axis, around the foot of the object. Therefore no batching.
// - Light: the normal lies between the camera and straight up, and leans outward left and right like a cylinder. Wrapped sunlight.
// - Casts a shadow as a board that faces the sun. Receives it at one point a little above the foot and towards the sun, so it never shades itself.
// - No SSAO, which would draw a dark rim. _EmissionMap times _EmissionColor blooms.
// - _Opacity and _SeeThrough belong to the copies that SeeThrough.cs makes.
Shader "HD2DKit/PixelSpriteLit"
{
    Properties
    {
        [MainTexture] _BaseMap ("Picture", 2D) = "white" {}
        [MainColor] _BaseColor ("Colour", Color) = (1, 1, 1, 1)
        _Cutoff ("Cut-out", Range(0, 1)) = 0.5
        _EmissionMap ("Glow map", 2D) = "black" {}
        [HDR] _EmissionColor ("Glow colour", Color) = (0, 0, 0, 0)
        _NormalToCamera ("Normal: towards the camera", Range(0, 2)) = 1
        _NormalUp ("Normal: up", Range(0, 2)) = 1
        _NormalRound ("Normal: roundness", Range(0, 2)) = 1
        _RoundRadius ("Radius of the roundness (m)", Float) = 0.6
        _Wrap ("Wrap of the sunlight", Range(0, 1)) = 0.5
        _WindStrength ("Sway of the top (m)", Float) = 0
        _SwayHeight ("Height of the sway (m)", Float) = 1
        _GustStrength ("Gust: strength", Range(0, 1)) = 0
        _GustDir ("Gust: direction (xz)", Vector) = (1, 0, 0.35, 0)
        _GustScale ("Gust: spacing (m)", Float) = 14
        _GustSpeed ("Gust: speed (m/s)", Float) = 3
        _GustBright ("Gust: light", Range(0, 0.3)) = 0.06
        _ShadowSampleHeight ("Shadow is read at this height (m)", Float) = 0.8
        _ShadowSampleToLight ("Shadow is read this far towards the sun (m)", Float) = 0.3
        _Opacity ("Opacity (SeeThrough.cs)", Range(0, 1)) = 1
        _SeeThrough ("Window around the hero (SeeThrough.cs): 0 to 1, boards on walls 2 to 3", Range(0, 3)) = 0
        [HideInInspector] _SrcBlend ("", Float) = 1
        [HideInInspector] _DstBlend ("", Float) = 0
        [HideInInspector] _ZWrite ("", Float) = 1
    }

    SubShader
    {
        // DisableBatching: the rotation needs the origin of the object
        Tags { "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" "RenderPipeline" = "UniversalPipeline" "DisableBatching" = "True" "IgnoreProjector" = "True" }
        Cull Off

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half _Cutoff;
            float4 _EmissionMap_ST;
            half4 _EmissionColor;
            half _NormalToCamera;
            half _NormalUp;
            half _NormalRound;
            float _RoundRadius;
            half _Wrap;
            float _WindStrength;
            float _SwayHeight;
            float _GustStrength;
            float4 _GustDir;
            float _GustScale;
            float _GustSpeed;
            float _GustBright;
            float _ShadowSampleHeight;
            float _ShadowSampleToLight;
            half _Opacity;
            half _SeeThrough;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_EmissionMap); SAMPLER(sampler_EmissionMap);

        struct Attributes
        {
            float4 positionOS : POSITION;
            float2 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        float3 PivotWS() { return TransformObjectToWorld(float3(0, 0, 0)); }
        float2 ObjectScaleXY() { return float2(length(UNITY_MATRIX_M._m00_m10_m20), length(UNITY_MATRIX_M._m01_m11_m21)); }
        float3 CameraForwardWS() { return -UNITY_MATRIX_V[2].xyz; }

        // band of a gust, 0 to 1, at the foot of the object
        float GustAmount(float3 pivot)
        {
            float2 gd = normalize(_GustDir.xz + float2(1e-5, 0));
            float wave = sin((dot(pivot.xz, gd) - _Time.y * _GustSpeed) * 6.2831853 / max(_GustScale, 0.1));
            return pow(saturate(wave * 0.5 + 0.5), 4);
        }

        // A corner of the board, turned about the vertical axis to face lookDir.
        float3 BoardPositionWS(float3 positionOS, float3 lookDir)
        {
            float3 f = float3(lookDir.x, 0, lookDir.z);
            f = dot(f, f) > 1e-6 ? normalize(f) : float3(0, 0, 1);
            float3 right = cross(float3(0, 1, 0), f);
            float2 s = ObjectScaleXY();
            float3 pivot = PivotWS();
            // Wind: more towards the top, with a shift for each object.
            float h = saturate(positionOS.y * s.y / max(_SwayHeight, 1e-3));
            float ph = dot(pivot.xz, float2(0.37, 0.61));
            float sway = _WindStrength * h * h * (sin(_Time.y * 1.2 + ph) * 0.7 + sin(_Time.y * 1.9 + ph * 1.7) * 0.3);
            // Gust: inside a narrow band that travels with the wind, the grass leans over.
            float2 gd = normalize(_GustDir.xz + float2(1e-5, 0));
            float gust = GustAmount(pivot);
            sway += _WindStrength * h * h * _GustStrength * gust * sign(dot(right.xz, gd) + 1e-5);
            return pivot + right * (positionOS.x * s.x + sway) + float3(0, positionOS.y * s.y, 0);
        }

        // Normal: camera and up, leaning outward left and right.
        float3 BoardNormalWS(float3 positionOS, float3 cameraForward)
        {
            float3 f = float3(cameraForward.x, 0, cameraForward.z);
            f = dot(f, f) > 1e-6 ? normalize(f) : float3(0, 0, 1);
            float3 right = cross(float3(0, 1, 0), f);
            float side = clamp(positionOS.x * ObjectScaleXY().x / max(_RoundRadius, 1e-3), -1, 1);
            return -cameraForward * _NormalToCamera + float3(0, 1, 0) * _NormalUp + right * (side * _NormalRound);
        }

        // Window around the hero, from _HD2DSeeThrough (xyz the chest, w the radius as the tangent of an angle).
        // Only for the blended copies made by SeeThrough.cs. Clear in the middle, 4 x 4 dither at the edge. Not below 0.9 m, nor behind the hero.
        float4 _HD2DSeeThrough;
        void SeeThroughClip(float3 positionWS, float4 positionCS, float heightAbovePivot)
        {
            // 2 and more: a board on a wall, without the height rule
            float amount = _SeeThrough >= 1.5 ? _SeeThrough - 2 : _SeeThrough;
            if (amount <= 0 || _HD2DSeeThrough.w <= 0 || (_SeeThrough < 1.5 && heightAbovePivot < 0.9)) return;
            float3 v = TransformWorldToView(positionWS);
            float3 h = TransformWorldToView(_HD2DSeeThrough.xyz);
            if (-v.z > -h.z - 1.0) return;
            float r = length(v.xy / -v.z - h.xy / -h.z) / (_HD2DSeeThrough.w * amount);
            if (r >= 1) return;
            static const float bayer[16] = { 0, 8, 2, 10, 12, 4, 14, 6, 3, 11, 1, 9, 15, 7, 13, 5 };
            uint2 px = (uint2)positionCS.xy % 4;
            clip(smoothstep(0.35, 1, r) - (bayer[px.y * 4 + px.x] + 0.5) / 16);
        }

        half AlphaTest(float2 uv)
        {
            half a = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, uv).a * _BaseColor.a;
            clip(a - _Cutoff);
            return a;
        }
        ENDHLSL

        // ---- colour
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            ZWrite [_ZWrite]
            Blend [_SrcBlend] [_DstBlend]

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _LIGHT_COOKIES
            #pragma multi_compile _ _LIGHT_LAYERS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RenderingLayers.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/ProbeVolumeVariants.hlsl"
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                half3 normalWS : TEXCOORD2;
                float3 anchorWS : TEXCOORD3;
                half fogFactor : TEXCOORD4;
                half gust : TEXCOORD5;   // inside the gust, for the light
                float tall : TEXCOORD6;   // height above the foot, m
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings vert(Attributes v)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_TRANSFER_INSTANCE_ID(v, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 fwd = CameraForwardWS();
                o.positionWS = BoardPositionWS(v.positionOS.xyz, fwd);
                o.gust = _GustStrength > 0 ? GustAmount(PivotWS()) : 0;
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.tall = v.positionOS.y * ObjectScaleXY().y;
                o.normalWS = BoardNormalWS(v.positionOS.xyz, fwd);   // normalise per pixel, because it is interpolated
                o.anchorWS = PivotWS() + float3(0, _ShadowSampleHeight, 0) + _MainLightPosition.xyz * _ShadowSampleToLight;
                o.fogFactor = ComputeFogFactor(o.positionCS.z);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half3 SpriteGI(float3 positionWS, half3 normalWS, half3 viewWS, float2 positionSS)
            {
                half3 gi = EvaluateAmbientProbe(normalWS);
            #if defined(PROBE_VOLUMES_L1) || defined(PROBE_VOLUMES_L2)
                if (_EnableProbeVolumes)
                {
                    float4 occ = 1;
                    EvaluateAdaptiveProbeVolume(GetAbsolutePositionWS(positionWS), normalWS, viewWS, positionSS, GetMeshRenderingLayer(), gi, occ);
                }
            #endif
                return gi;
            }

            half4 frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                half4 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv) * _BaseColor;
                clip(albedo.a - _Cutoff);
                SeeThroughClip(i.positionWS, i.positionCS, i.tall);
                albedo.rgb *= 1 + _GustBright * i.gust;   // bent grass shines a little

                InputData d = (InputData)0;
                d.positionWS = i.positionWS;
                d.positionCS = i.positionCS;
                d.normalWS = normalize(i.normalWS);
                d.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
            #if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
                d.shadowCoord = TransformWorldToShadowCoord(i.anchorWS);   // one shadow value for the whole board
            #endif
                d.fogCoord = InitializeInputDataFog(float4(i.positionWS, 1.0), i.fogFactor);
                d.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
                d.shadowMask = half4(1, 1, 1, 1);
                d.bakedGI = SpriteGI(i.anchorWS, d.normalWS, d.viewDirectionWS, i.positionCS.xy);

                // ambient, wrapped sunlight (N.L + w) / (1 + w), and other lights
                InputData inputData = d;   // LIGHT_LOOP_BEGIN of URP expects the name inputData
                half3 light = d.bakedGI;
                Light mainLight = GetMainLight(d.shadowCoord, d.positionWS, d.shadowMask);
                half wrapMain = saturate((dot(d.normalWS, mainLight.direction) + _Wrap) / (1 + _Wrap));
                light += mainLight.color * (mainLight.distanceAttenuation * mainLight.shadowAttenuation * wrapMain);
            #if defined(_ADDITIONAL_LIGHTS)
                uint lightCount = GetAdditionalLightsCount();
            #if USE_CLUSTER_LIGHT_LOOP
                [loop] for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)   // has to be called lightIndex: a macro of URP 17.7 uses the name
                {
                    CLUSTER_LIGHT_LOOP_SUBTRACTIVE_LIGHT_CHECK
                    Light al = GetAdditionalLight(lightIndex, d.positionWS, d.shadowMask);
                    light += al.color * (al.distanceAttenuation * al.shadowAttenuation * saturate((dot(d.normalWS, al.direction) + _Wrap) / (1 + _Wrap)));
                }
            #endif
                LIGHT_LOOP_BEGIN(lightCount)
                    Light al = GetAdditionalLight(lightIndex, d.positionWS, d.shadowMask);
                    light += al.color * (al.distanceAttenuation * al.shadowAttenuation * saturate((dot(d.normalWS, al.direction) + _Wrap) / (1 + _Wrap)));
                LIGHT_LOOP_END
            #endif
                half4 em = SAMPLE_TEXTURE2D(_EmissionMap, sampler_EmissionMap, i.uv);   // glow, not where it is cut out
                half4 c = half4(albedo.rgb * light + em.rgb * em.a * _EmissionColor.rgb, 1);
                c.rgb = MixFog(c.rgb, d.fogCoord);
                return half4(c.rgb, _Opacity);
            }
            ENDHLSL
        }

        // ---- shadow: a board that faces the sun
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;   // towards the light, set by URP
            float3 _LightPosition;

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 pivot = PivotWS();
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 look = pivot - _LightPosition;
            #else
                float3 look = -_LightDirection;
            #endif
                float3 positionWS = BoardPositionWS(v.positionOS.xyz, look);
                float3 h = float3(-look.x, 0, -look.z);
                float3 normalWS = dot(h, h) > 1e-6 ? normalize(h) : float3(0, 0, -1);
            #if _CASTING_PUNCTUAL_LIGHT_SHADOW
                float3 lightDirectionWS = normalize(_LightPosition - positionWS);
            #else
                float3 lightDirectionWS = _LightDirection;
            #endif
                float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
                o.positionCS = ApplyShadowClamping(positionCS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                AlphaTest(i.uv);
                return 0;
            }
            ENDHLSL
        }

        // ---- depth, for depth of field and SSAO
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.positionCS = TransformWorldToHClip(BoardPositionWS(v.positionOS.xyz, CameraForwardWS()));
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half frag(Varyings i) : SV_Target
            {
                AlphaTest(i.uv);
                return i.positionCS.z;
            }
            ENDHLSL
        }

        // ---- depth and normals, for SSAO
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On

            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #pragma multi_compile_instancing

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
            };

            Varyings vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 fwd = CameraForwardWS();
                o.positionCS = TransformWorldToHClip(BoardPositionWS(v.positionOS.xyz, fwd));
                o.normalWS = BoardNormalWS(v.positionOS.xyz, fwd);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                AlphaTest(i.uv);
                float3 n = normalize(i.normalWS);
            #if defined(_GBUFFER_NORMALS_OCT)
                float2 oct = PackNormalOctQuadEncode(n);
                return half4(PackFloat2To888(saturate(oct * 0.5 + 0.5)), 0);
            #else
                return half4(n, 0);
            #endif
            }
            ENDHLSL
        }
    }
}
