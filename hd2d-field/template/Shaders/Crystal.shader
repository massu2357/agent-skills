// Faceted blood crystal: dark edges, lit faces, a glow that climbs from the root. Vertex colour R is height along the shard, G its own shade.
Shader "FIELDNAME/Crystal" {
SubShader { Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
Pass { Tags { "LightMode"="UniversalForward" }
HLSLPROGRAM
#pragma vertex Vert
#pragma fragment Frag
#pragma multi_compile_fog
#include "Common.hlsl"
struct A {float4 v:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;float4 c:COLOR;};
struct V {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;float fog:TEXCOORD3;float4 c:COLOR;};
V Vert(A i){V o;o.w=TransformObjectToWorld(i.v.xyz);o.n=TransformObjectToWorldNormal(i.n);o.pos=TransformWorldToHClip(o.w);o.uv=i.uv;o.c=i.c;o.fog=ComputeFogFactor(o.pos.z);return o;}
half4 Frag(V i):SV_Target{
 float3 n=Facing(i.n),p=floor(i.w*32)/32;Light sun=GetMainLight();
 float face=saturate(dot(n,sun.direction)*.6+.4);
 float3 view=GetWorldSpaceNormalizeViewDir(i.w);
 float edge=min(i.uv.x,1-i.uv.x);
 float grain=Noise(p.xy*7+p.z*3);
 float3 c=lerp(float3(.07,.002,.014),float3(.62,.025,.055),floor(pow(face,2.2)*5+.5)/5*(.65+.35*grain));
 c+=float3(.95,.10,.12)*pow(saturate(1-i.c.r),2)*.38*(.88+.12*sin(_Time.y*1.1+i.c.g*20));
 c+=float3(1,.34,.38)*(1-smoothstep(.05,.10,edge))*.7*face;
 c+=float3(1.3,.75,.8)*pow(saturate(dot(reflect(-sun.direction,n),view)),14);
 return half4(MixFog(c*lerp(.8,1.1,i.c.g),i.fog),1);
}
ENDHLSL }
UsePass "FIELDNAME/Stone/ShadowCaster"
UsePass "FIELDNAME/Stone/DepthOnly"
UsePass "FIELDNAME/Stone/DepthNormals"
}}
