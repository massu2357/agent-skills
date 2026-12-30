// A living fire on an upright card: drawn in dots, twelve pictures a second. Vertex colour: R is its own seed, G the size in metres / 4.
Shader "FIELDNAME/Flame" {
Properties { _Power("Brightness",Float)=1 }
SubShader { Tags { "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest+30" "RenderType"="TransparentCutout" }
Pass { Cull Off
HLSLPROGRAM
#pragma vertex Vert
#pragma fragment Frag
#include "Common.hlsl"
float _Power;
struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 c:COLOR;};
V Vert(float3 v:POSITION,float2 uv:TEXCOORD0,float4 c:COLOR){V o;o.pos=TransformWorldToHClip(TransformObjectToWorld(v));o.uv=uv;o.c=c;return o;}
half4 Frag(V i):SV_Target{
 float dots=max(8,round(i.c.g*4*28)),t=floor(_Time.y*12)/12,s=i.c.r*37;
 float2 d=(floor(i.uv*dots)+.5)/dots;float x=d.x*2-1,y=d.y;
 float n=Noise(float2(x*2.1+s,y*2.6-t*2.3))*.62+Noise(float2(x*4.9-s,y*5.4-t*4.1))*.38;
 float bend=(Noise(float2(s,y*1.6-t*1.5))-.5)*.75*y;
 float wide=.78*pow(saturate(1-y),.75)*smoothstep(-.10,.16,y);
 float heat=1-abs(x+bend)/max(wide,.02);
 heat=heat*.80+(n-.5)*1.35-y*.30+.12;
 clip(heat-.10);
 float3 c=heat>.74?float3(7.0,5.4,2.5):heat>.48?float3(6.4,3.1,.66):heat>.27?float3(4.4,1.35,.22):float3(2.2,.40,.10);
 return half4(c*_Power,1);
}
ENDHLSL
}}}
