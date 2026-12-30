// Solid pieces: masonry, graves, bark. The picture is laid on from the world axes at 32 dots a metre,
// or from the UVs where uv2.x is 1. Vertex colour: RGB tints, A is baked contact shade.
Shader "FIELDNAME/Stone" {
Properties {
 _Map("Surface",2D)="white"{} _Art("Painted front",2D)="white"{} _Tint("Tint",Color)=(1,1,1,1) _Tile("Metres per tile",Float)=4
 _Moss("Moss on ledges",Range(0,1))=.6 _WaterLevel("Water level",Float)=0 _Rim("Dawn rim",Float)=.35 _Grey("Take colour from tint",Range(0,1))=0
}
SubShader {
Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
HLSLINCLUDE
#include "Common.hlsl"
TEXTURE2D(_Map); TEXTURE2D(_Art);
CBUFFER_START(UnityPerMaterial)
float4 _Tint; float _Tile,_Moss,_WaterLevel,_Rim,_Grey;
CBUFFER_END
struct A {float4 v:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;float2 kind:TEXCOORD1;float4 c:COLOR;};
struct V {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float2 uv:TEXCOORD2;float2 kind:TEXCOORD3;float fog:TEXCOORD4;float4 c:COLOR;};
V Vert(A i){V o;o.w=TransformObjectToWorld(i.v.xyz);o.n=TransformObjectToWorldNormal(i.n);o.pos=TransformWorldToHClip(o.w);o.uv=i.uv;o.kind=i.kind;o.c=i.c;o.fog=ComputeFogFactor(o.pos.z);return o;}
ENDHLSL
Pass { Tags { "LightMode"="UniversalForward" }
HLSLPROGRAM
#pragma target 3.5
#pragma vertex Vert
#pragma fragment Frag
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
#pragma multi_compile_fragment _ _SHADOWS_SOFT
#pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
#pragma multi_compile_fog
half4 Frag(V i):SV_Target{
 float3 n=Facing(i.n),p=(floor(i.w*32+.01)+.5)/32,b=abs(n);
 float2 q=b.y>.62?p.xz:b.x>b.z?p.zy:p.xy;
 float3 c=SAMPLE_TEXTURE2D_LOD(_Map,sampler_PointRepeat,q/_Tile,0).rgb;
 if(i.kind.x>1.5)c=SAMPLE_TEXTURE2D_LOD(_Map,sampler_PointRepeat,(floor(i.uv*32)+.5)/32/_Tile,0).rgb;
 else if(i.kind.x>.5)c=SAMPLE_TEXTURE2D_LOD(_Art,sampler_PointClamp,i.uv,0).rgb;
 c=lerp(c,dot(c,float3(.3,.59,.11)).xxx,_Grey)*_Tint.rgb*i.c.rgb;
 if(i.kind.x<.5){float3 up=SAMPLE_TEXTURE2D_LOD(_Map,sampler_PointRepeat,(q+float2(-1,1)/32)/_Tile,0).rgb,at=SAMPLE_TEXTURE2D_LOD(_Map,sampler_PointRepeat,q/_Tile,0).rgb;c*=clamp(1+dot(at-up,float3(.3,.59,.11))*2.4,.62,1.5);}
 float broad=Noise(q*.8+p.y*.3),fine=Noise(q*5.1);
 c*=lerp(.78,1.12,broad);
 float ledge=smoothstep(.55,.85,n.y);
 float moss=_Moss*smoothstep(.52,.70,broad*.6+fine*.4+.16*ledge)*lerp(.25,1,ledge);
 c=lerp(c,float3(.16,.23,.13)*(.55+fine),moss*step(i.kind.x,.5));
 float wet=1-smoothstep(.02,.30,p.y-_WaterLevel+.12*(fine-.5));
 c*=lerp(1,.48,wet);
 Light sun=GetMainLight(TransformWorldToShadowCoord(p+n*.03));sun.color*=Clouds(p);
 float ao=i.c.a;
 #if defined(_SCREEN_SPACE_OCCLUSION)
 AmbientOcclusionFactor f=GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos));
 ao*=lerp(.35,1,f.indirectAmbientOcclusion);
 #endif
 float lit=saturate(dot(n,sun.direction))*sun.shadowAttenuation;
 float3 view=GetWorldSpaceNormalizeViewDir(i.w);
 float rim=pow(1-saturate(dot(n,view)),3)*saturate(dot(n,sun.direction)+.35);
 float3 col=c*(SampleSH(n)*ao+sun.color*(lit*1.15+rim*_Rim*sun.shadowAttenuation));
 for(int k=0;k<GetLamps();k++){float3 d=_FieldLamps[k].xyz-p;float r=length(d)/_FieldLamps[k].w;col+=c*_FieldLampColours[k].rgb*pow(saturate(1-r),2)*saturate(dot(n,normalize(d))*.7+.3);}
 col=Dots(col,floor(q*32));
 return half4(MixFog(col,i.fog),1);
}
ENDHLSL }
Pass { Name "ShadowCaster" Tags {"LightMode"="ShadowCaster"} ColorMask 0
HLSLPROGRAM
#pragma vertex Cast
#pragma fragment None
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
float3 _LightDirection;
float4 Cast(float4 v:POSITION,float3 n:NORMAL):SV_POSITION{float4 o=TransformWorldToHClip(ApplyShadowBias(TransformObjectToWorld(v.xyz),TransformObjectToWorldNormal(n),_LightDirection));return ApplyShadowClamping(o);}
half4 None():SV_Target{return 0;}
ENDHLSL }
Pass { Name "DepthOnly" Tags {"LightMode"="DepthOnly"} ColorMask R
HLSLPROGRAM
#pragma vertex Vert
#pragma fragment D
half4 D(V i):SV_Target{return i.pos.z;}
ENDHLSL }
Pass { Name "DepthNormals" Tags {"LightMode"="DepthNormals"}
HLSLPROGRAM
#pragma vertex Vert
#pragma fragment D
half4 D(V i):SV_Target{return half4(Facing(i.n),0);}
ENDHLSL }
}}
