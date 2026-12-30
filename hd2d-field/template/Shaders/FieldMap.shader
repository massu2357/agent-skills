// One page of the map. The painting carries, in its alpha, the ground the hero can really reach: the rest is dimmed.
Shader "FIELDNAME/FieldMap" {
Properties {
 [PerRendererData] _MainTex("Map",2D)="black"{}
 _View("Middle and half size",Vector)=(.5,.5,.5,.5)
 _Round("Round",Float)=0
 _Fade("Opacity",Float)=1
}
SubShader {
Tags { "Queue"="Overlay" "RenderType"="Transparent" }
ZWrite Off Cull Off ZTest Always Blend SrcAlpha OneMinusSrcAlpha
Pass {
HLSLPROGRAM
#pragma vertex Vert
#pragma fragment Frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
TEXTURE2D(_MainTex);SAMPLER(sampler_MainTex);
CBUFFER_START(UnityPerMaterial)
float4 _View;float _Round,_Fade;
CBUFFER_END
struct V {float4 pos:SV_POSITION;float2 p:TEXCOORD0;};
V Vert(float4 v:POSITION,float2 uv:TEXCOORD0){V o;o.pos=TransformObjectToHClip(v.xyz);o.p=uv*2-1;return o;}
half4 Frag(V i):SV_Target {
 float2 uv=_View.xy+i.p*_View.zw;
 float4 m=SAMPLE_TEXTURE2D(_MainTex,sampler_MainTex,uv);
 float2 off=max(abs(uv-.5)-.5,0);
 float3 rock=float3(.0060,.0042,.0125);
 float w=max(fwidth(m.a),.02);
 float open=smoothstep(.5-w,.5+w,m.a);
 float rim=saturate(1-abs(m.a-.5)/(w*2.2));
 float3 c=lerp(m.rgb*.24,m.rgb*1.12,open);
 c=lerp(c,float3(.96,.92,.82),rim*.75);
 c=lerp(c,rock,saturate(dot(off,1)*400));
 float a=1;
 if(_Round>.5){float r=length(i.p),e=fwidth(r);a=1-smoothstep(1-e*1.5,1,r);c*=1-.35*smoothstep(.72,1,r);}
 else {float2 e=1-smoothstep(.86,1,abs(i.p));a=e.x*e.y;}
 return half4(c,a*_Fade);
}
ENDHLSL
}}}
