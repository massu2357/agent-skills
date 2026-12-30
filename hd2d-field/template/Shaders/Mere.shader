// Ankle-deep water over white salt, drawn as one opaque sheet: the bed, then the mirrored picture
// that MirrorWater.cs renders, then the sky's own light: a pale aurora and stars, which are far away and so
// keep their place on the screen, and glints that wander over the swell.
// Vertex colour R is the distance to the shore (1 = 3 m or more).
Shader "FIELDNAME/Mere" {
Properties {
 _Salt("Salt",2D)="white"{}
 _Rose("One great picture on the bed",2D)="black"{} _RoseAt("Its middle and width",Vector)=(0,0,0,0)
 _Bed("Bed colour",Color)=(.53,.58,.63,1)
 _Sky("Mirrored sky, low",Color)=(.36,.35,.50,1)
 _High("Mirrored sky, high",Color)=(.12,.14,.20,1)
 _Mirror("Mirror strength",Range(0,1))=.55
 _Aurora("Aurora strength",Range(0,2))=1
 _Sparkle("Sparkle strength",Range(0,2))=1
}
SubShader {
Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10" }
Pass {
Tags { "LightMode"="UniversalForward" }
HLSLPROGRAM
#pragma vertex Vert
#pragma fragment Frag
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
#pragma multi_compile_fragment _ _SHADOWS_SOFT
#pragma multi_compile_fog
#include "Common.hlsl"
sampler2D _Salt,_Rose; float4 _RoseAt; TEXTURE2D(_MereMirror); float4 _MereMirror_TexelSize;
float4 _Bed,_Sky,_High; float _Mirror,_Aurora,_Sparkle;
float4 _MereRings[24]; // xz, birth time, strength
float4 _MereFeet[8];   // xz, radius, strength
struct A {float4 v:POSITION;float4 c:COLOR;};
struct V {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float shore:TEXCOORD1;float fog:TEXCOORD2;};
V Vert(A i){V o;o.w=TransformObjectToWorld(i.v.xyz);o.pos=TransformWorldToHClip(o.w);o.shore=i.c.r;o.fog=ComputeFogFactor(o.pos.z);return o;}
// One lit texel with arms, twinkling on its own beat. p is in cells, dots is texels per cell.
float Glint(float2 p,float dots,float t,float amount,float arm){
 float2 cell=floor(p);float s=Hash(cell+17);
 float pulse=pow(saturate(sin(t*(.7+1.3*s)+s*70)),3);
 float2 at=floor((.15+.7*float2(Hash(cell+3),Hash(cell+8)))*dots);
 float2 d=abs(floor(frac(p)*dots)-at);
 float reach=arm*pulse;
 return step(1-amount,Hash(cell+31))*pulse*max(step(max(d.x,d.y),.1),.55*max(step(d.x,.1)*step(d.y,reach),step(d.y,.1)*step(d.x,reach)));
}
half4 Frag(V i):SV_Target {
 float2 q=(floor(i.w.xz*32)+.5)/32;
 float t=floor(_Time.y*20)/20;
 // Slopes of the surface: a faint swell everywhere, and rings where something stepped.
 float gust=Breeze(q,t);
 float2 slope=float2(Noise(q*float2(.9,2.6)+float2(-.22,.13)*t)-.5,Noise(q*float2(1.1,3.1)+float2(.17,-.21)*t+9)-.5)*(.34+.16*gust);
 float crest=0;
 for(int k=0;k<24;k++){
  float age=t-_MereRings[k].z;
  if(_MereRings[k].w<=0||age<0||age>2.6)continue;
  float2 d=q-_MereRings[k].xy;float r=length(d);
  float front=.22+age*1.35,band=(r-front)*7;
  float ring=exp(-band*band)*(1-age/2.6)*_MereRings[k].w;
  float ring2=exp(-(band+3.4)*(band+3.4))*(1-age/2.6)*.6*_MereRings[k].w;
  slope+=d/max(r,.05)*(ring-ring2)*.9;crest+=ring+.6*ring2;
 }
 float3 salt=tex2Dlod(_Salt,float4(q*.25,0,0)).rgb;
 if(_RoseAt.z>0){float2 r=(q-_RoseAt.xy)/_RoseAt.z+.5;if(all(r>0&&r<1)){float4 rose=tex2Dlod(_Rose,float4(r,0,0));salt=lerp(salt,rose.rgb,step(.5,rose.a));}}
 float broad=Noise(q*.23+3),mid=Noise(q*.9);
 float bedTone=lerp(.78,1.12,smoothstep(.2,.8,.65*broad+.35*mid));
 float shallow=1-i.shore;
 float3 bed=salt*salt*_Bed.rgb*bedTone*lerp(1,1.32,shallow*shallow);
 Light sun=GetMainLight(TransformWorldToShadowCoord(i.w));float cloudy=Clouds(i.w);sun.color*=cloudy;
 float3 up=float3(0,1,0);
 float3 light=SampleSH(up)+sun.color*saturate(sun.direction.y)*lerp(.45,1,sun.shadowAttenuation);
 bed*=light;
 float net=_RoseAt.z>0?saturate(1.35-length(q-_RoseAt.xy)/34):0;
 float web=Caustics(q,t);
 bed+=(salt*.7+.12)*float3(.55,1.05,1.0)*web*cloudy*sun.shadowAttenuation*lerp(.07,.36,net);
 // What the water reflects. Still water keeps vertical shapes sharp, so shift mostly up and down the screen.
 float3 view=normalize(q.xyy*0+float3(q.x,i.w.y,q.y)-_WorldSpaceCameraPos);
 float2 uv=GetNormalizedScreenSpaceUV(i.pos);
 float2 off=float2(slope.x*.010,slope.y*.034);
 float4 image=SAMPLE_TEXTURE2D(_MereMirror,sampler_PointClamp,uv+off);
 float3 ray=float3(view.x,-view.y,view.z);
 float2 at=float2(ray.x/ray.z,ray.y/ray.z);
 at+=float2(slope.x*.03,slope.y*.11);
 float3 sky=lerp(_Sky.rgb,_High.rgb,smoothstep(.2,.75,at.y));
 float cloud=Noise(at*float2(5,15)+float2(t*.012,0))*.6+Noise(at*float2(11,34)+4)*.4;
 sky*=.86+.34*smoothstep(.35,.75,cloud);
 // A slow pale aurora: teal, lilac and rose in soft folds.
 float fold=at.x*2.6+at.y*1.5+1.1*Noise(at*float2(2.2,3)+float2(t*.03,0))+t*.012;
 float veil=pow(saturate(.5+.5*sin(fold*4.2+2.4*Noise(at*float2(3,2)-t*.025))),2)*smoothstep(.18,.34,at.y)*smoothstep(1.0,.5,at.y);
 float3 hue=lerp(float3(.12,.46,.52),float3(.46,.28,.68),smoothstep(.25,.7,Noise(at*float2(2.6,1.5)+7+t*.01)));
 hue=lerp(hue,float3(.66,.34,.50),smoothstep(.55,.85,Noise(at*float2(2,2.4)+21))*.7);
 float aurora=veil*(.65+.35*Noise(float2(q.x*1.4,q.y*5-t*.5)))*_Aurora;
 sky+=hue*aurora*.62;
 // Stars, in screen texels so that they stay fine at every distance.
 float3 far=normalize(i.w-_WorldSpaceCameraPos);
 float2 g=float2(far.x,-far.y)/far.z*20+slope*float2(.10,.22);
 float2 sc=floor(g),sd=abs(frac(g)-.2-.6*float2(Hash(sc+5),Hash(sc+11)))*_ScreenParams.y/(20*2*.2493);
 float sh=Hash(sc+43),star=step(.52,sh)*step(max(sd.x,sd.y),lerp(1.0,2.0,step(.88,sh)))*(.35+.65*pow(.5+.5*sin(t*(.8+sh*2)+sh*90),2));
 // Dawn light runs down the swell on the left.
 float path=smoothstep(.055,.0,abs(at.x+.27+.02*sin(q.y*.7)))*smoothstep(.2,.3,at.y)*smoothstep(.8,.45,at.y);
 path*=step(.60,Noise(float2(q.x*2.1,q.y*8-t*.8)));
 sky+=float3(1.0,.86,.88)*path*.6;
 float3 seen=lerp(sky,image.rgb,image.a);
 float fresnel=lerp(.75,1.2,saturate((view.y+.75)*1.7));
 float mirror=saturate(_Mirror*fresnel)*lerp(1,.45,shallow*shallow);
 float glow=max(path,aurora*.8)*(1-image.a);
 bed+=salt*LampLight(i.w)*.5;
 float3 col=lerp(bed,seen,saturate(mirror+glow*.16));
 // Rings and glints
 col+=float3(.55,.62,.80)*saturate(crest)*.26;
 float glint=Noise(float2(q.x*2.3,q.y*11)+float2(.4,-.9)*t);
 col+=float3(.52,.50,.66)*smoothstep(.93,.96,glint+.05*gust)*smoothstep(.45,.7,broad)*.20;
 // Sparkle gathers in patches that drift with the wind, so the lake shimmers in waves instead of evenly.
 float drift=smoothstep(.38,.72,Noise(q*float2(.13,.24)+float2(-.05,.03)*t)*.7+Noise(q*float2(.5,.9)+float2(.06,-.04)*t+5)*.3);
 drift=saturate(drift+smoothstep(.10,.0,abs(at.x+.27))*.55+aurora*.35); // and where the sky is brightest
 float open=(1-.75*image.a)*smoothstep(0,.25,i.shore);
 float tint=Hash(floor(q*1.5)+61);
 float3 ice=tint<.5?float3(1.0,1.25,1.7):tint<.8?float3(1.35,1.05,1.7):float3(1.7,1.35,1.0);
 float fine=Glint(q*2,16,t,.05+.75*drift,0)+.8*Glint(q*4+.37,8,t*1.3,.55*drift*drift,0);
 float large=Glint(q*.5+.21,64,t*.8,.10+.5*drift,6);
 col+=ice*(fine*1.15+large*2.6)*open*_Sparkle;
 col+=float3(.75,.85,1.15)*star*(1-image.a)*smoothstep(.1,.5,i.shore)*1.0*_Sparkle;
 // Something standing in the water darkens it and wears a thin bright rim.
 for(int f=0;f<8;f++){
  if(_MereFeet[f].w<=0)continue;
  float2 e=q-_MereFeet[f].xy;float l=length(e)/_MereFeet[f].z;
  col*=1-.38*_MereFeet[f].w*(1-smoothstep(.35,1.05,l));
  col+=float3(.5,.56,.7)*_MereFeet[f].w*.35*(1-smoothstep(0,.13,abs(l-1.12-.07*sin(t*3+f))));
 }
 // Salt scum gathers along the shore.
 float edge=shallow+.22*(Noise(q*2.4+.1*t)-.5)+.10*(Noise(q*7)-.5);
 col=lerp(col,salt*light*float3(.62,.66,.78),smoothstep(.93,.97,edge));
 col+=float3(.30,.33,.42)*(1-smoothstep(.0,.028,abs(edge-.86-.03*sin(t*.9+q.x))))*.55;
 return half4(MixFog(col,i.fog),1);
}
ENDHLSL
}
UsePass "Universal Render Pipeline/Lit/DepthOnly"
UsePass "Universal Render Pipeline/Lit/DepthNormals"
}}
