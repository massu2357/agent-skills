#ifndef FIELD_COMMON
#define FIELD_COMMON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/KITPACKAGE/Shaders/FieldWind.hlsl"
// Thin slivers in baked stone can have no direction. normalize() of nothing is 0/0: one broken dot, which bloom and lens spread into a great round light for a single frame.
float3 Facing(float3 n){float l=dot(n,n);return l>1e-8?n/sqrt(l):float3(0,1,0);}
float Hash(float2 p){float3 h=frac(p.xyx*float3(.1031,.1030,.0973));h+=dot(h,h.yzx+33.33);return frac((h.x+h.y)*h.z);}
float Noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);}
// One slow gust shared by the grass, the lilies and the glints on the water.
float Breeze(float2 p,float t){return FieldWind(p*.5,t*.55);}
// Small lamps and glowing crystals, set by MirrorWater.cs: position and reach, then colour.
float4 _FieldLamps[16],_FieldLampColours[16]; float _FieldLampCount;
int GetLamps(){return (int)_FieldLampCount;}
// The look of drawn dots. Light and shadow are worked out once per dot of the art, and fall in steps with a dither between them.
float Bayer(float2 dot_){int2 p=int2(dot_)&3;const float m[16]={0,8,2,10,12,4,14,6,3,11,1,9,15,7,13,5};return (m[p.y*4+p.x]+.5)/16;}
#define DOT_STEPS 9.0
float3 Dots(float3 c,float2 dot_){float l=max(dot(c,float3(.3,.59,.11)),1e-4),s=sqrt(l)*DOT_STEPS,d=floor(s+lerp(.5,Bayer(dot_),.38))/DOT_STEPS;return c*lerp(1,d*d/l,saturate(s-.35));}
// Shadows of clouds drift over the open ground, never over rooms underground (z>VAULT).
#define VAULT 9000 // move this when the field gets rooms underground
float Clouds(float3 w){float2 p=(floor(w.xz*32)+.5)/32,m=float2(.42,.17)*_Time.y;float n=Noise((p-m)*.062)*.68+Noise((p-m*1.25)*.17+9)*.32;return w.z>VAULT?1:lerp(.62,1.10,smoothstep(.34,.62,n));}
// A net of light on a floor under water.
float Caustics(float2 q,float t){float2 b=q+.35*float2(Noise(q*1.3+t*.25),Noise(q*1.3+7-t*.22));float a=abs(Noise(b*1.15+t*.16)-.5),c=abs(Noise(b*1.5+13-t*.19)-.5);return pow(saturate(1-min(a,c)*5.5),2.2);}
float3 LampLight(float3 w){float3 sum=0;for(int k=0;k<GetLamps();k++){float r=length(_FieldLamps[k].xyz-w)/_FieldLamps[k].w;sum+=_FieldLampColours[k].rgb*pow(saturate(1-r),2);}return sum;}
#endif
