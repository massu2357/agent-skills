Shader "HD2D/Nature/Meadow" {
Properties { _WaterLevel("Water level",Float)=-1000
    _GrassDetail("Blades",2D)="white"{} _TrailDetail("Pebbles",2D)="white"{}
    _Moss("Moss",2D)="white"{} _Rock("Basalt",2D)="white"{} _Path("Trail",2D)="white"{}
    _TextureWeight("Paint",Range(0,1))=1
}
SubShader {
Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
Pass {
Tags { "LightMode"="UniversalForward" }
HLSLPROGRAM
#pragma vertex Vert
#pragma fragment Frag
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
#pragma multi_compile_fragment _ _SHADOWS_SOFT
#pragma multi_compile_fog
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "FieldWind.hlsl"
sampler2D _GrassDetail,_TrailDetail,_Moss,_Rock,_Path;
float _TextureWeight,_WaterLevel;
struct A {float4 v:POSITION;float3 n:NORMAL;float4 c:COLOR;};
struct V {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float4 c:COLOR;float fog:TEXCOORD2;};
V Vert(A i){V o;o.w=TransformObjectToWorld(i.v.xyz);o.n=TransformObjectToWorldNormal(i.n);o.pos=TransformWorldToHClip(o.w);o.c=i.c;o.fog=ComputeFogFactor(o.pos.z);return o;}
float Hash(float2 p){float3 h=frac(p.xyx*float3(.1031,.1030,.0973));h+=dot(h,h.yzx+33.33);return frac((h.x+h.y)*h.z);}
float Noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);}
half4 Frag(V i):SV_Target {
 float3 p=floor(i.w*32)/32,n=normalize(i.n);
 float2 q=p.xz;
 float broad=Noise(q*.63), fine=Noise(q*3.8);
 float patch=broad+.21*fine;
 float breeze=FieldWind(q,_Time.y);
 float2 tuft=floor(q*16)/16;
 float trail=smoothstep(.32,.56,i.c.r+.46*(fine-.5)+.27*(Noise(q*12)-.5));
 float3 moss=tex2Dlod(_Moss,float4(q*.26,0,0)).rgb;
 float3 dirt=tex2Dlod(_Path,float4(q*.24,0,0)).rgb;
 float3 blades=tex2Dlod(_GrassDetail,float4(q*.48+.014*fine,0,0)).rgb;
 float3 stones=tex2Dlod(_TrailDetail,float4(q*.51,0,0)).rgb;
 moss*=clamp(.55+blades*2.2,.58,1.70);
 dirt=lerp(dirt,stones*float3(.82,1.12,1.15),.24+.21*smoothstep(.44,.76,patch));
 float2 rockUV=float2(p.x+p.z*.44,p.y+p.z*.17);
 float3 rock=tex2Dlod(_Rock,float4(rockUV*.29,0,0)).rgb;
 float vein=frac(p.y*1.78+.25*Noise(rockUV*1.8)+.13*sin(p.x*.9));
 rock=rock*float3(.58,.65,.71)*(.75+.30*smoothstep(.08,.34,vein));
 float3 grass=moss*lerp(float3(.67,.85,.70),float3(1.15,1.03,.66),smoothstep(.30,.92,patch));
 float tuftPhase=tuft.x*9.3-tuft.y*4.1;
 float blade=step(.62,frac(tuftPhase+.19*breeze))*step(.30,frac(q.y*5.4))*step(.41,Hash(floor(q*4)));
 float windBand=smoothstep(.48,.89,breeze)*smoothstep(.33,.75,patch);
 grass+=float3(.12,.13,.031)*blade*smoothstep(.35,.68,patch);
 grass*=1+windBand*(.24+.34*blade);
 // Broad canopy shadows with small openings blown across the trail.
 float2 shadowUV=q+float2(-.17,.052)*breeze;
 float gaps=Noise(shadowUV*1.54+.32*broad);
 float dapple=Noise(shadowUV*.24+2.3)+.24*broad+.11*fine;
 float cover=smoothstep(.59,.72,dapple);
 grass*=lerp(float3(.72,.64,.67),float3(1.26,1.04,.81),smoothstep(.36,.66,patch));
 float3 ground=lerp(grass,dirt*float3(1.42,.90,1.14),trail);
 ground*=lerp(float3(1.13,1.06,1),float3(.16,.23,.43),cover);
 float l=dot(ground,float3(.28,.59,.13));
 ground=lerp(ground,l.xxx,.22)*float3(1.10,.94,1.10);
 float exposure=saturate((.95-n.y)*3+i.c.b*.83);
 ground*=lerp(float3(1,1,1),float3(1.56,1.27,1.10),trail);
 ground=lerp(ground,rock,exposure);
 ground=lerp(ground,rock*.72,saturate(_WaterLevel+.72-i.w.y));
 float3 albedo=lerp(lerp(float3(.46,.46,.46),float3(.27,.27,.27),exposure),ground,_TextureWeight);
 Light light=GetMainLight(TransformWorldToShadowCoord(i.w));
 float canopy=smoothstep(.54,.88,dapple)*(1-.68*trail);
 float3 lit=float3(.35,.40,.46)+light.color*saturate(dot(n,light.direction))*light.shadowAttenuation*(.85-.42*canopy);
 float broken=smoothstep(.41,.77,gaps+.13*(fine-.5));
 float shafts=smoothstep(.27,.65,dapple)*broken;
 float3 col=albedo*lit;
 float sun=saturate(light.shadowAttenuation*n.y);
 col*=lerp(float3(.69,.88,1.14),float3(1.07,1.04,1.03),sun);
 col*=1+sun*shafts*float3(1.05,.67,.52)*(1-.76*trail);
 col*=1-.34*sun*(1-broken)*smoothstep(.35,.61,dapple);
 // Reflected light on the wet edge, following the river's height.
 float wet=1-smoothstep(.08,.45,p.y-_WaterLevel+.09*(fine-.5));
 float fringe=smoothstep(0,.13,p.y-_WaterLevel)*wet;
 col*=lerp(float3(1,1,1),float3(.39,.66,.78),wet);
 col+=fringe*float3(.023,.065,.073)*smoothstep(.56,.82,gaps+.14*breeze);
 return half4(MixFog(col*i.c.a,i.fog),1);
}
ENDHLSL
}
UsePass "Universal Render Pipeline/Lit/ShadowCaster"
UsePass "Universal Render Pipeline/Lit/DepthOnly"
UsePass "Universal Render Pipeline/Lit/DepthNormals"
}}
