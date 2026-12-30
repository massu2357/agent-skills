// Combined foliage sheets. Pin stems, move crowns with the same travelling gust as the meadow.
Shader "HD2D/Nature/Foliage" {
Properties {
 _Map("Leaf sprite",2D)="white"{} _Tint("Season",Color)=(1,1,1,1)
 _Rows("Vertical art pixels",Float)=64 _Wind("Tip travel",Float)=.08 _Sat("Chroma",Float)=1
 _Lift("Shadow lift",Float)=.47 _Grain("Seed heads",Float)=0
 _Crown("Wind in upper branches only",Float)=0
}
SubShader {
Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest"}
Cull Off
HLSLINCLUDE
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "FieldWind.hlsl"
TEXTURE2D(_Map); SAMPLER(sampler_Map);
CBUFFER_START(UnityPerMaterial)
float4 _Map_TexelSize,_Tint;
float _Rows,_Wind,_Sat,_Lift,_Grain,_Crown;
CBUFFER_END
struct A {float4 v:POSITION;float2 uv:TEXCOORD0;};
struct V {float4 clip:SV_POSITION;float2 uv:TEXCOORD0;float3 w:TEXCOORD1;float gust:TEXCOORD2;float fog:TEXCOORD3;};
V Vert(A i){
 V o; o.w=TransformObjectToWorld(i.v.xyz);o.uv=i.uv;
 float swell=FieldWind(o.w.xz,_Time.y);
 o.gust=saturate(.55+.45*swell);
 // Tree cards have only four vertices. Swaying their top vertices tilts
 // the whole trunk, so move only the upper leaf clusters in texture space.
 float travel=_Wind*(1-_Crown);
 o.w.x+=travel*i.uv.y*i.uv.y*swell;
 o.w.y-=travel*.19*i.uv.y*abs(swell);
 o.clip=TransformWorldToHClip(o.w);o.fog=ComputeFogFactor(o.clip.z);return o;
}
float2 LeafUV(float2 uv){
 float2 grid=min(_Map_TexelSize.zw,float2(_Rows*_Map_TexelSize.z/_Map_TexelSize.w,_Rows));
 return (min(floor(uv*grid),ceil(grid)-1)+.5)/grid;
}
half4 Leaf(V i){
 float2 uv=i.uv;
 // Widen the lowest bark texels around the centre line to meet the root footprint.
 float base=saturate(1-uv.y*8);
 uv.x=lerp(uv.x,.5,.54*_Crown*base*base);
 if (_Crown>.5) {
    // Anchor the trunk. Smaller boughs trail the gust and twist independently.
    float weight=smoothstep(.39,.92,uv.y);
    float2 p=i.w.xy;
    float wind=FieldWind(i.w.xz,_Time.y-.14*uv.y);
    float flutter=sin(p.y*5.9+p.x*2.5-_Time.y*3.7+wind);
    float tip=sin(p.x*8.1-p.y*5.4-_Time.y*4.4);
    uv+=weight*_Wind*float2(.20*wind+.069*flutter+.041*tip,.033*tip+.044*abs(wind));
 }
 return SAMPLE_TEXTURE2D(_Map,sampler_PointClamp,LeafUV(uv));
}
half4 Depth(V i):SV_Target{clip(Leaf(i).a-.48);return 0;}
half4 Normals(V i):SV_Target{clip(Leaf(i).a-.48);return half4(0,0,-1,0);}
ENDHLSL
Pass {
Name "Forward" Tags {"LightMode"="UniversalForward"}
HLSLPROGRAM
#pragma vertex Vert
#pragma fragment Frag
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
#pragma multi_compile_fog
half4 Frag(V i):SV_Target{
 half4 leaf=Leaf(i);clip(leaf.a-.48);
 float lum=dot(leaf.rgb,float3(.27,.61,.12));
 // Quantize luminance, preserving the original hue of petals, leaf backs and bark.
 float value=lerp(lum,floor(sqrt(saturate(lum))*16+.5)*floor(sqrt(saturate(lum))*16+.5)/256,.66);
 float3 c=lerp(lum.xxx,leaf.rgb,_Sat)*_Tint.rgb*(value+.015)/(lum+.015);
 c*=1-_Crown*(.52*(1-smoothstep(.02,.21,i.uv.y))+.13);
 float cap=smoothstep(.52,.89,i.uv.y)*smoothstep(.09,.43,lum)*_Grain;
 c=lerp(c,float3(.85,.69,.35)*( .68+.32*i.gust),cap*.64);
 float bright=smoothstep(.18,.61,lum);
 c*=lerp(float3(.74,.83,.89),float3(1.13,1.09,.96),bright);
 Light sun=GetMainLight(TransformWorldToShadowCoord(i.w));
 float3 lighting=float3(.32,.38,.40)*(_Lift+.62)+sun.color*(.39+.15*i.gust*i.uv.y)*sun.shadowAttenuation;
 float3 lit=c*lighting;
 // The leaf tips transmit sunlight. Keep shaded greens and bark cool.
 float canopy=smoothstep(.30,.78,i.uv.y)*_Crown;
 float leafLight=smoothstep(.13,.55,lum)*canopy;
 float sunlight=saturate(.25+.73*sun.shadowAttenuation+.20*i.gust);
 float honey=leafLight*sunlight;
 lit*=lerp(float3(.71,.89,1.16),float3(1.36,1.02,.82),bright);
 lit+=honey*float3(1.24,.34,.054)*(.52+.58*bright);
 lit+=cap*float3(.94,.51,.16)*smoothstep(.36,.88,i.gust);
 return half4(MixFog(lit,i.fog),1);
}
ENDHLSL
}
Pass { Name "ShadowCaster" Tags {"LightMode"="ShadowCaster"} ColorMask 0
HLSLPROGRAM
#pragma vertex Vert
#pragma fragment Depth
ENDHLSL
}
Pass { Name "DepthOnly" Tags {"LightMode"="DepthOnly"} ColorMask 0
HLSLPROGRAM
#pragma vertex Vert
#pragma fragment Depth
ENDHLSL
}
Pass { Name "DepthNormals" Tags {"LightMode"="DepthNormals"}
HLSLPROGRAM
#pragma vertex Vert
#pragma fragment Normals
ENDHLSL
}
}}
