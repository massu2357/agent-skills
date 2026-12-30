// The banks: wet salt at the waterline, then dark turf. Vertex colour R is trodden path, G is stained red, B is bare rock, A is contact shade.
// First texture coordinate: how much of the resting place this is, and the metres to its fire. Both come from plan.json.
Shader "FIELDNAME/Shore" {
Properties { _Turf("Turf",2D)="white"{} _Salt("Salt",2D)="white"{} _Soil("Soil",2D)="white"{} _Rock("Rock",2D)="white"{} _WaterLevel("Water level",Float)=0 _TurfTint("Turf, a: how strong",Color)=(.55,.86,.86,.7) _SoilTint("Soil",Color)=(.62,.62,.80,1) _RockTint("Rock",Color)=(.66,.56,.72,1) }
SubShader {
Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
Pass {
Tags { "LightMode"="UniversalForward" }
HLSLPROGRAM
#pragma vertex Vert
#pragma fragment Frag
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
#pragma multi_compile_fragment _ _SHADOWS_SOFT
#pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
#pragma multi_compile_fog
#include "Common.hlsl"
sampler2D _Turf,_Salt,_Soil,_Rock; float _WaterLevel; float4 _TurfTint,_SoilTint,_RockTint;
struct A {float4 v:POSITION;float3 n:NORMAL;float4 c:COLOR;float2 rest:TEXCOORD0;};
struct V {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float4 c:COLOR;float fog:TEXCOORD2;float2 rest:TEXCOORD3;};
V Vert(A i){V o;o.w=TransformObjectToWorld(i.v.xyz);o.n=TransformObjectToWorldNormal(i.n);o.pos=TransformWorldToHClip(o.w);o.c=i.c;o.rest=i.rest;o.fog=ComputeFogFactor(o.pos.z);return o;}
half4 Frag(V i):SV_Target {
 float3 p=floor(i.w*32)/32;float2 q=p.xz;
 float broad=Noise(q*.31),mid=Noise(q*1.1+7),fine=Noise(q*4.3);
 float3 turf=tex2Dlod(_Turf,float4(q*.25,0,0)).rgb;
 float3 soil=tex2Dlod(_Soil,float4(q*.25,0,0)).rgb;
 float3 salt=tex2Dlod(_Salt,float4(q*.25,0,0)).rgb;
 float shade=dot(turf,float3(.3,.59,.11));
 turf=lerp(turf,shade*_TurfTint.rgb,_TurfTint.a)*.62*lerp(.62,1.12,smoothstep(.2,.8,.6*broad+.4*mid));
 float dirt=dot(soil,float3(.3,.59,.11));
 // The resting place: warm trodden earth without cracks, moss where nobody walks.
 float camp=smoothstep(.25,.75,i.rest.x+.5*(mid-.5));
 soil=dirt*lerp(_SoilTint.rgb,float3(.80,.58,.50),camp);
 float path=smoothstep(.36,.62,i.c.r+.34*(mid-.5)+.12*(fine-.5));
 path*=1-.8*camp*smoothstep(5,8,i.rest.y)*smoothstep(.57,.64,broad*.35+Noise(q*.75+31)*.5+fine*.15);
 float3 c=lerp(turf,soil,path*.85);
 float2 lit_=q+float2(-1,1)/32;float ridge=lerp(shade-dot(tex2Dlod(_Turf,float4(lit_*.25,0,0)).rgb,float3(.3,.59,.11)),dirt-dot(tex2Dlod(_Soil,float4(lit_*.25,0,0)).rgb,float3(.3,.59,.11)),path);
 float3 rock=dot(tex2Dlod(_Rock,float4(q*.25,0,0)).rgb,float3(.3,.59,.11))*_RockTint.rgb*lerp(.72,1.1,broad);
 c=lerp(c,rock,smoothstep(.25,.6,i.c.b+.3*(mid-.5)));
 // Worn ground: broad patches in three flat tones, and long cracks one dot wide with a lit lip.
 float bareness=max(path,smoothstep(.25,.6,i.c.b+.3*(mid-.5)));
 float patch=Noise(q*.17+5)*.62+Noise(q*.55+2)*.38;
 c*=lerp(1,patch<.40?.70:patch<.56?.90:patch<.68?1.06:1.24,bareness*.85);
 float2 bend=q+float2(Noise(q*1.7+3),Noise(q*1.7+11))*.9;
 float run=min(abs(Noise(bend*.42)-.5)*2.6,abs(Noise(bend*.42+40)-.5)*2.6),lip=min(abs(Noise((bend+float2(-.03,.04))*.42)-.5)*2.6,abs(Noise((bend+float2(-.03,.04))*.42+40)-.5)*2.6);
 float cracked=smoothstep(.42,.60,Noise(q*.23+17))*bareness*(1-camp),seam=step(run,.030)*cracked;
 c*=lerp(1,1.35,step(lip,.030)*(1-step(run,.030))*cracked);c*=lerp(1,.34,seam);
 // Salt left by the water, broken into tongues that reach up between the flowers.
 float rise=p.y-_WaterLevel+.17*(mid-.5)+.10*(fine-.5)+.12*(broad-.5);
 float crust=1-smoothstep(.035,.075,rise);
 float worn=smoothstep(.07,.20,rise);
 c=lerp(c*lerp(.62,1,worn),salt*float3(.70,.73,.86),crust);
 float wet=1-smoothstep(.0,.045,rise);
 c=lerp(c,salt*float3(.45,.52,.68),wet*.7);
 c*=clamp(1-ridge*1.5,.7,1.35);
 float3 spot=float3((floor(i.w.x*32)+.5)/32,i.w.y,(floor(i.w.z*32)+.5)/32);
 Light sun=GetMainLight(TransformWorldToShadowCoord(spot));
 sun.color*=Clouds(i.w);
 float3 n=Facing(i.n);
 float lit=saturate(dot(n,sun.direction))*sun.shadowAttenuation;
 float ao=i.c.a;
 #if defined(_SCREEN_SPACE_OCCLUSION)
 ao*=lerp(.35,1,GetScreenSpaceAmbientOcclusion(GetNormalizedScreenSpaceUV(i.pos)).indirectAmbientOcclusion);
 #endif
 float3 col=c*(SampleSH(n)*ao+sun.color*lit*lerp(.6,1,i.c.a)+LampLight(spot));
 col=Dots(col,floor(i.w.xz*32));
 float heat=.62+.38*sin(_Time.y*.9+Noise(q*.6)*9); // embers under the floor of the nest
 col+=i.c.g*seam*float3(2.6,.42,.10)*heat+i.c.g*cracked*smoothstep(.22,.0,run)*float3(.30,.035,.02)*heat;
 return half4(MixFog(col,i.fog),1);
}
ENDHLSL
}
UsePass "Universal Render Pipeline/Lit/ShadowCaster"
UsePass "Universal Render Pipeline/Lit/DepthOnly"
UsePass "Universal Render Pipeline/Lit/DepthNormals"
}}
