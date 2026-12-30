// Low mist (mode 0), slanted light (mode 1) and discs of light near the lens (mode 2) on plain sheets. Both fade out toward every edge.
Shader "FIELDNAME/Haze" {
Properties { _Colour("Colour",Color)=(.6,.6,.8,.5) _Mode("0 mist, 1 light, 2 disc",Float)=0 }
SubShader { Tags { "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" "RenderType"="Transparent" }
Pass { ZWrite Off Cull Off Blend SrcAlpha OneMinusSrcAlpha
HLSLPROGRAM
#pragma vertex Vert
#pragma fragment Frag
#include "Common.hlsl"
float4 _Colour; float _Mode;
struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 w:TEXCOORD1;float4 c:COLOR;};
V Vert(float3 v:POSITION,float2 uv:TEXCOORD0,float4 c:COLOR){V o;o.c=c;o.w=TransformObjectToWorld(v);o.pos=TransformWorldToHClip(o.w);o.uv=uv;return o;}
half4 Frag(V i):SV_Target{
 if(_Mode>1.5){float r=length(i.uv-.5)*2;return half4(i.c.rgb*_Colour.rgb,_Colour.a*i.c.a*(smoothstep(1,.62,r)*(.75+.25*smoothstep(.3,.7,r))));}
 float2 e=min(i.uv,1-i.uv);
 float3 p=floor(i.w*16)/16;float a;
 if(_Mode<.5){
  float n=Noise(float2(p.x*.16-_Time.y*.09,p.y*.6+p.z))*.6+Noise(float2(p.x*.45+_Time.y*.06,p.y*1.3-_Time.y*.05+p.z*3))*.4;
  a=smoothstep(.25,.8,n)*smoothstep(0,.12,e.x)*smoothstep(0,.18,i.uv.y)*pow(saturate(1-i.uv.y),1.4)*1.9;
 }else{
  float x=i.uv.x;
  a=(.45+.55*Noise(float2(x*9,_Time.y*.12+p.z)))*smoothstep(0,.35,e.x)*smoothstep(0,.35,i.uv.y)*smoothstep(0,.1,1-i.uv.y)*smoothstep(15,23,distance(i.w,_WorldSpaceCameraPos)); // never a curtain in front of the lens
 }
 return half4(_Colour.rgb,saturate(a*_Colour.a));
}
ENDHLSL
}}}
