// Foam.shader: foam along quays, piers and rocks, on a strip 0.9 m wide just above the water. uv.y: 0 at the shore, 1 at the outer edge.
// Cut on the grid of 1/32 m. The reach swings with time, and torn dots scatter outward.
// A vertical strip (y above 0.06) draws a breaking wave against a quay instead.
Shader "HD2DKit/Foam"
{
    Properties { _Color("Foam colour", Color) = (0.97, 0.99, 1, 1) _Speed("Speed", Float) = 0.7 }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "Queue" = "Transparent+10" "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color; float _Speed;
            CBUFFER_END
            struct A { float4 p : POSITION; float2 uv : TEXCOORD0; };
            struct V { float4 p : SV_POSITION; float3 w : TEXCOORD0; float2 uv : TEXCOORD1; };
            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p) { float2 i = floor(p), f = frac(p); float2 u = f * f * (3 - 2 * f); return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), u.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), u.x), u.y); }
            V vert(A i) { V o; o.w = TransformObjectToWorld(i.p.xyz); o.p = TransformWorldToHClip(o.w); o.uv = i.uv; return o; }
            half4 frag(V i) : SV_Target
            {
                float2 cell = floor(i.w.xz * 32) / 32;   // grid of dots
                // The crest rises and falls along the wall, with a ragged top, holes, and drops above.
                if (i.w.y > 0.06)
                {
                    float tt = _Time.y * _Speed; float al = floor((i.w.x + i.w.z) * 32) / 32; float hy = floor(i.w.y * 32) / 32;
                    float swell = 0.5 + 0.5 * sin(tt * 1.3 + al * 0.45);
                    float top = 0.08 + 0.45 * swell * (0.45 + 0.55 * Noise(float2(al * 2.4, tt * 0.7))) + (Hash(float2(al * 32, floor(tt * 4))) - .5) * .06;
                    float lump = Noise(float2(al * 6, hy * 7 - tt * 1.5));
                    float crest = step(hy, top) * step(0.30 + 0.40 * hy / max(top, .05), lump + 0.2);
                    float spray = step(0.965, Hash(float2(al * 32, hy * 32) + floor(tt * 5))) * step(hy, top + 0.18) * step(top, hy);
                    if (crest + spray < 0.5) discard;
                    return half4(lerp(half3(.80, .92, .95), _Color.rgb, saturate(hy / max(top, .05) + .3)), 0.95);
                }
                float d = floor(i.uv.y * 29) / 29;   // distance from the shore, 29 dots over 0.9 m
                float t = _Time.y * _Speed;
                float along = cell.x + cell.y;   // place along the strip
                // a thin line at the shore, torn foam, and dots
                float reach = 0.42 + 0.22 * sin(t * 1.4 + along * 0.6) + 0.12 * Noise(float2(along * 1.7, t * 0.8));
                float edgeL = step(d, 0.10 + 0.08 * Noise(float2(along * 3.1, t * 1.3)));
                float n = Noise(cell * 5 + float2(t * 0.6, -t * 0.4)) * 0.65 + Noise(cell * 11 + float2(-t * 0.5, t * 0.7)) * 0.35;
                float body = step(d, reach) * step(0.34 + d * 0.45, n);
                float spray = step(0.985, Hash(cell * 32 + floor(t * 3))) * step(d, reach + 0.25);
                float a = saturate(edgeL + body + spray);
                if (a < 0.5) discard;
                // white near the shore, tinted with water further out
                half3 fc = (edgeL > .5 || d < reach * 0.45) ? _Color.rgb : lerp(_Color.rgb, half3(.55, .82, .86), .55);
                return half4(fc, 0.9);
            }
            ENDHLSL
        }
    }
}
