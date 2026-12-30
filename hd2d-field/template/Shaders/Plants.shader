// Flat cards rooted at v=0. Vertex colour tints the art, alpha sets how far the tip bends.
Shader "FIELDNAME/Plants" {
Properties { _Map("Art",2D)="white"{} _Tint("Tint",Color)=(1,1,1,1) _Grey("Take colour from tint",Range(0,1))=0 _Wind("Tip travel",Float)=.06 _Lift("Glow of pale petals",Float)=0 _Petal("Art has coloured petals",Range(0,1))=0 }
SubShader {
Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" }
Cull Off
HLSLINCLUDE
#include "Common.hlsl"
TEXTURE2D(_Map); SAMPLER(sampler_Map);
CBUFFER_START(UnityPerMaterial)
float4 _Tint; float _Grey,_Wind,_Lift,_Petal;
CBUFFER_END
struct A {float4 v:POSITION;float2 uv:TEXCOORD0;float2 up:TEXCOORD1;float4 c:COLOR;};
struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 w:TEXCOORD1;float up:TEXCOORD2;float fog:TEXCOORD3;float4 c:COLOR;};
V Vert(A i){V o;o.w=TransformObjectToWorld(i.v.xyz);float g=Breeze(o.w.xz,_Time.y);
 o.w.x+=_Wind*i.c.a*i.up.x*i.up.x*g;o.w.y-=_Wind*.2*i.c.a*i.up.x*abs(g);
 o.pos=TransformWorldToHClip(o.w);o.uv=i.uv;o.up=i.up.x;o.c=i.c;o.fog=ComputeFogFactor(o.pos.z);return o;}
half4 Art(V i){half4 c=SAMPLE_TEXTURE2D(_Map,sampler_PointClamp,i.uv);clip(c.a-.5);return c;}
half4 Frag(V i):SV_Target{
 float3 c=Art(i).rgb;
 float l=dot(c,float3(.3,.59,.11));
 float pale=smoothstep(.35,.75,l);
 // Petals take the vertex colour, stems keep their green.
 float petal=_Petal*step(c.g,c.r+.015);
 c=lerp(c,l.xxx*float3(.97,.98,1.06),max(_Grey,petal*.75))*_Tint.rgb;
 c*=lerp(1,i.c.rgb,max(petal,1-_Petal));
 Light sun=GetMainLight(TransformWorldToShadowCoord(i.w));sun.color*=Clouds(i.w);
 float3 light=SampleSH(float3(0,1,0))*lerp(.55,1,i.up)+sun.color*sun.shadowAttenuation*lerp(.18,.72,i.up);
 light+=LampLight(i.w);
 float3 col=c*light+c*pale*_Lift*i.up;
 return half4(MixFog(col,i.fog),1);}
half4 Depth(V i):SV_Target{Art(i);return 0;}
half4 Normals(V i):SV_Target{Art(i);return half4(0,0,-1,0);}
ENDHLSL
Pass { Tags {"LightMode"="UniversalForward"}
HLSLPROGRAM
#pragma vertex Vert
#pragma fragment Frag
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
#pragma multi_compile_fog
ENDHLSL }
Pass { Name "ShadowCaster" Tags {"LightMode"="ShadowCaster"} ColorMask 0
HLSLPROGRAM
#pragma vertex Vert
#pragma fragment Depth
ENDHLSL }
Pass { Name "DepthOnly" Tags {"LightMode"="DepthOnly"} ColorMask 0
HLSLPROGRAM
#pragma vertex Vert
#pragma fragment Depth
ENDHLSL }
Pass { Name "DepthNormals" Tags {"LightMode"="DepthNormals"}
HLSLPROGRAM
#pragma vertex Vert
#pragma fragment Normals
ENDHLSL }
}}
