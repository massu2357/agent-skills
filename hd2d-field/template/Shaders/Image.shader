// Pass 0 draws one object into the mirror. The view is flipped at the water, so anything under it is cut.
Shader "Hidden/FIELDNAME/Image" {
Properties { _BaseMap("Art",2D)="white"{} _Tint("Tint",Color)=(1,1,1,1) _Mode("0 art, 1 vertex colour, 2 world stone",Float)=0 }
SubShader {
Tags { "RenderPipeline"="UniversalPipeline" }
Pass {
Cull Off ZWrite On ZTest LEqual
HLSLPROGRAM
#pragma vertex Vert
#pragma fragment Frag
#include "Common.hlsl"
sampler2D _BaseMap; float4 _Tint; float _Mode,_MereLevel; float4x4 _MereView,_MereProjection;
struct A {float4 v:POSITION;float2 uv:TEXCOORD0;float3 n:NORMAL;float4 c:COLOR;};
struct V {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float3 w:TEXCOORD1;float3 n:TEXCOORD2;float4 c:COLOR;};
V Vert(A i){V o;o.w=TransformObjectToWorld(i.v.xyz);o.n=TransformObjectToWorldNormal(i.n);o.uv=i.uv;o.c=i.c;
 o.pos=mul(_MereProjection,mul(_MereView,float4(o.w,1)));return o;}
half4 Frag(V i):SV_Target{
 clip(i.w.y-_MereLevel-.01);
 half4 c=1;
 if(_Mode<.5)c=tex2D(_BaseMap,i.uv);
 else if(_Mode<1.5)c=half4(lerp(float3(.75,.05,.09),float3(.4,.02,.06),i.c.r),1);
 else {float3 n=abs(Facing(i.n));float2 at=n.x>.6?i.w.zy:n.y>.6?i.w.xz:i.w.xy;c=half4(tex2D(_BaseMap,at*.25).rgb,1);}
 clip(c.a-.5);
 float3 n=Facing(i.n);
 float lit=_Mode<.5?1:.35+1.5*saturate(dot(n,_MainLightPosition.xyz));if(_Mode>1.5)c.rgb*=i.c.rgb*(.5+.5*i.c.a)*1.5;
 float3 lamp=LampLight(i.w);
 if(_Mode>2.5)return half4(2.2,1.45,.8,1);
 return half4(c.rgb*(_Tint.rgb*lit+lamp*(_Mode>1.5?.9:.35)),1);
}
ENDHLSL
}}}
