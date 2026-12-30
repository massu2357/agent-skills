Shader "HD2D/Nature/Grass" {
SubShader {
Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
Cull Off
HLSLINCLUDE
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Color.hlsl"
#include "FieldWind.hlsl"
struct A { float4 p:POSITION; float4 color:COLOR; float2 data:TEXCOORD0; };
struct V { float4 clip:SV_POSITION; half3 color:TEXCOORD0; half fog:TEXCOORD1; };
V Vert(A i) {
    float3 w=TransformObjectToWorld(i.p.xyz);
    float2 root=float2(i.data.x,w.z);
    float gust=FieldWind(root,_Time.y);
    float flutter=sin(dot(root,float2(14.7,11.3))-_Time.y*5.6);
    float lift=i.data.y;
    // All vertices at one height on a stalk receive the same displacement.
    float bend=(.24+.72*gust+.12*flutter)*lift*lift;
    w.x+=round(bend*32)/32;
    w.y-=.32*abs(bend)*lift;
    V o;
    o.clip=TransformWorldToHClip(w);
    o.fog=ComputeFogFactor(o.clip.z);
    float glint=smoothstep(.24,1.0,gust+.15*flutter)*smoothstep(.10,.42,lift);
    o.color=SRGBToLinear(i.color.rgb)*(.95+.24*gust+.45*lift)+glint*float3(1.5,.92,.32);
    return o;
}
half4 Frag(V i):SV_Target {return half4(MixFog(i.color,i.fog),1);}
half4 GrassDepth(V i):SV_Target {return 0;}
half4 GrassNormals(V i):SV_Target {return half4(0,0,-1,0);}
ENDHLSL
Pass {
Tags {"LightMode"="UniversalForward"}
HLSLPROGRAM
#pragma vertex Vert
#pragma fragment Frag
#pragma multi_compile_fog
ENDHLSL
}
Pass {
Tags {"LightMode"="DepthOnly"}
ColorMask 0
HLSLPROGRAM
#pragma vertex Vert
#pragma fragment GrassDepth
ENDHLSL
}
Pass {
Tags {"LightMode"="DepthNormals"}
HLSLPROGRAM
#pragma vertex Vert
#pragma fragment GrassNormals
ENDHLSL
}
}}
