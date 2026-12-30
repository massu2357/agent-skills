Shader "HD2D/Nature/Basalt" {
Properties { _WaterLevel("Water level",Float)=-1000  _Map("Basalt",2D)="white"{} }
SubShader {
Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
Pass {
Tags { "LightMode"="UniversalForward" }
HLSLPROGRAM
#pragma vertex Vert
#pragma fragment Frag
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
#pragma multi_compile_fog
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
float _WaterLevel; sampler2D _Map;
struct A {float4 p:POSITION;float3 n:NORMAL;float2 facet:TEXCOORD1;};
struct V {float4 clip:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float fog:TEXCOORD2;float2 facet:TEXCOORD3;};
V Vert(A i){
    V o;o.facet=i.facet;o.w=TransformObjectToWorld(i.p.xyz);
    o.n=TransformObjectToWorldNormal(i.n);
    o.clip=TransformWorldToHClip(o.w);o.fog=ComputeFogFactor(o.clip.z);return o;
}
float Hash(float2 p){float3 a=frac(p.xyx*float3(.1031,.11369,.13787));a+=dot(a,a.yzx+19.19);return frac((a.x+a.y)*a.z);}
float Noise(float2 p){
    float2 k=floor(p), f=smoothstep(0,1,frac(p));
    return lerp(lerp(Hash(k),Hash(k+float2(1,0)),f.x),lerp(Hash(k+float2(0,1)),Hash(k+1),f.x),f.y);
}
half4 Frag(V i):SV_Target{
    float3 p=floor(i.w*32)/32, n=normalize(i.n);
    float3 b=pow(abs(n),4);b/=max(.001,b.x+b.y+b.z);
    float scale=i.facet.y>.5?.25:.43;
    float3 stone=tex2Dlod(_Map,float4(p.zy*scale,0,0)).rgb*b.x
                +tex2Dlod(_Map,float4(p.xz*scale,0,0)).rgb*b.y
                +tex2Dlod(_Map,float4(p.xy*scale,0,0)).rgb*b.z;
    float2 q=b.y>.5?p.xz:(b.x>b.z?p.zy:p.xy);
    float grit=Noise(q*14);
    float clump=Noise(q*2.15+.26*grit);
    float seam=frac(p.y*1.63+.34*Noise(q*.94)+.087*clump+.096*p.x);
    float fissure=(1-smoothstep(.015,.063,seam))*smoothstep(.18,.6,clump);
    float rim=smoothstep(.9,.98,seam)*smoothstep(.29,.61,clump);
    float top=saturate(n.y);
    float moss=smoothstep(.74,.88,clump*.72+grit*.23+top*.19+.1*Noise(p.xz*4));
    float wet=1-smoothstep(.08,.66,p.y-_WaterLevel+.18*grit);
    float value=dot(stone,float3(.27,.58,.15));
    float3 rock=lerp(float3(.023,.035,.053),float3(.27,.225,.165),saturate(value*.98+.17*clump));
    rock*=.74+.46*grit+.27*clump;
    rock=lerp(rock,lerp(float3(.045,.07,.018),float3(.23,.22,.058),grit),moss);
    if(i.facet.y>.5){
        // Tile, 128 pixels over four metres. Preserve its quartz veins.
        float3 grain=stone*float3(1.14,1.06,.74);
        float mineral=smoothstep(.085,.22,value);
        rock=lerp(grain*.83,grain*1.28,top);
        rock*=.76+.31*grit+.23*clump;
        rock+=float3(.084,.067,.035)*mineral;
        rock=lerp(rock,float3(.17,.19,.038)*(.36+grit),moss*.92);
        rock*=i.facet.x*(.78+.46*top+.17*n.x);
    }
    rock*=lerp(float3(1,1,1),float3(.32,.56,.66),wet)*(1-.56*fissure);
    rock+=float3(.055,.048,.028)*rim;
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.w));
    float ndl=saturate(dot(n,sun.direction));
    float3 lit=rock*(float3(.34,.43,.55)+sun.color*(.12+.77*ndl)*sun.shadowAttenuation);
    lit+=wet*float3(.036,.12,.14)*smoothstep(.44,.87,grit+.15*sin(q.x*6+_Time.y*2));
    return half4(MixFog(lit,i.fog),1);
}
ENDHLSL
}
UsePass "Universal Render Pipeline/Lit/ShadowCaster"
UsePass "Universal Render Pipeline/Lit/DepthOnly"
UsePass "Universal Render Pipeline/Lit/DepthNormals"
}}
