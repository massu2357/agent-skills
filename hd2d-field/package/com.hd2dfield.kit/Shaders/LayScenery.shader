// LayScenery.shader: used by OneDotScenery.cs. Every pixel of the small picture becomes a block of whole pixels, unblended, with its depth.
Shader "Hidden/HD2DKit/LayScenery"
{
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            ZWrite On ZTest LEqual Cull Off Blend Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_SceneryColour); TEXTURE2D_FLOAT(_SceneryDepth);
            float4 _SceneryPlace;   // first block from the left and from below, in pixels; pixels a block; metres back
            float4 _ScenerySize;    // screen, small picture
            float4 _ScenerySteps;   // light, tint

            float4 vert(uint i : SV_VertexID) : SV_POSITION { return float4(i == 1 ? 3 : -1, i == 2 ? 3 : -1, 0.5, 1); }

            // Even steps of light as the eye sees it, and of two differences of colour beside it.
            float3 Stepped(float3 c)
            {
                if (_ScenerySteps.x < 1) return c;
                c = sqrt(max(c, 0));
                float light = (c.r + 2 * c.g + c.b) / 4, warm = c.r - c.b, green = c.g - (c.r + c.b) / 2;
                light = round(light * _ScenerySteps.x) / _ScenerySteps.x;
                warm = round(warm * _ScenerySteps.y) / _ScenerySteps.y; green = round(green * _ScenerySteps.y) / _ScenerySteps.y;
                float rest = light - green / 2;
                c = max(float3(rest + warm / 2, light + green / 2, rest - warm / 2), 0);
                return c * c;
            }

            struct Out { float4 colour : SV_Target; float depth : SV_Depth; };
            Out frag(float4 pos : SV_POSITION)
            {
                // Rows are counted from below here, as they lie in the small picture (always drawn with the flip). Which row of a target is the lowest depends on the platform and on whether the projection is flipped.
                #if UNITY_UV_STARTS_AT_TOP
                bool screenFromTop = _ProjectionParams.x > 0;   // a flipped picture has its lowest row first
                #else
                bool screenFromTop = false;
                #endif
                float2 at = float2(pos.x, screenFromTop ? _ScenerySize.y - pos.y : pos.y);
                int2 dot_ = (int2)floor((at - _SceneryPlace.xy) / _SceneryPlace.z);

                float d = LOAD_TEXTURE2D(_SceneryDepth, dot_).r;
                #if UNITY_REVERSED_Z
                bool empty = d < 1e-9;
                #else
                bool empty = d > 1 - 1e-7;
                #endif
                float4 c = LOAD_TEXTURE2D(_SceneryColour, dot_);
                if (empty && c.a <= 0) discard;   // nothing here: the sky stays. Open water with nothing below has no depth, but alpha
                Out o;
                o.depth = d;
                if (!empty && _SceneryPlace.w > 0 && unity_OrthoParams.w == 0)
                {
                    float eye = LinearEyeDepth(d, _ZBufferParams) + _SceneryPlace.w;
                    o.depth = saturate((1 / eye - _ZBufferParams.w) / _ZBufferParams.z);
                }
                o.colour = float4(Stepped(c.rgb), 1);
                return o;
            }
            ENDHLSL
        }
        Pass   // a copy, for water that looks at what lies below it
        {
            ZWrite Off ZTest Always Cull Off Blend Off
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_SceneryColour);
            float4 vert(uint i : SV_VertexID) : SV_POSITION { return float4(i == 1 ? 3 : -1, i == 2 ? 3 : -1, 0.5, 1); }
            float4 frag(float4 pos : SV_POSITION) : SV_Target { return LOAD_TEXTURE2D(_SceneryColour, (int2)pos.xy); }
            ENDHLSL
        }
    }
}
