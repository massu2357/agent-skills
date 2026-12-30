Shader "HD2D/Nature/Cascade" {
Properties { [Enum(Fall,0,Spray,1,Rings,2,Brook,3,Source,4)] _Impact("Section",Float)=3 _Pool("Ring center XZ and inverse radii",Vector)=(0,0,1,1) _Shallow("Shallow",Color)=(.303,.849,.708,1) _Deep("Deep",Color)=(.051,.428,.475,1) }
SubShader {
Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+12"}
Pass {
Blend SrcAlpha OneMinusSrcAlpha
Cull Off ZWrite Off
HLSLPROGRAM
#pragma vertex Vert
#pragma fragment Frag
#pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
#include "FieldWind.hlsl"
float4 _Pool,_Shallow,_Deep; float _Impact;
struct A {float4 vertex:POSITION;float2 uv:TEXCOORD0;float4 color:COLOR;float2 eddy:TEXCOORD1;float2 banks:TEXCOORD2;};
struct V {float4 clip:SV_POSITION;float2 uv:TEXCOORD0;float3 w:TEXCOORD1;float depth:TEXCOORD2;float3 wave:TEXCOORD3;float3 current:TEXCOORD4;float2 eddy:TEXCOORD5;float2 banks:TEXCOORD6;};
// Elevation and its two local slopes. The shore and waterfall seam stay pinned.
float3 Surface(float2 p,float2 uv,float t,bool upper){
    float2 q=upper ? float2(-p.y,p.x) : p;
    float edge=upper ? min(uv.x,1-uv.x):min(uv.y,1-uv.y);
    float mask=smoothstep(.12,.32,edge);
    if(upper) mask*=smoothstep(.01,.12,uv.y)*(1-smoothstep(.86,.97,uv.y));
    float3 a=float3(dot(q,float2(3.6,2.1)),dot(q,float2(5.7,-4.8)),dot(q,float2(1.7,8.2)));
    a-=t*float3(3.9,5.1,2.6);
    float3 amp=float3(.054,.033,.019)*mask*(upper?.76:1);
    float3 d=cos(a)*amp;
    float2 slope=float2(dot(d,float3(3.6,5.7,1.7)),dot(d,float3(2.1,-4.8,8.2)));
    return float3(upper?float2(slope.y,-slope.x):slope,dot(sin(a),amp));
}
V Vert(A i){
    V o;o.w=TransformObjectToWorld(i.vertex.xyz);
    o.eddy=i.eddy;o.banks=i.banks;
    o.current=float3((i.color.r*255-128)/180,i.color.gb);
    o.wave=0;
    if(_Impact>2.5){
        bool upper=_Impact>3.5;
        float2 channel=o.w.xz;
        if(!upper)channel.y-=i.banks.x+o.current.x;
        o.wave=Surface(channel,i.uv,_Time.y,upper);
        if(!upper)o.wave.z+=.044*o.current.z;
        o.w.y+=o.wave.z;
    }
    o.clip=TransformWorldToHClip(o.w);o.uv=i.uv;o.depth=i.color.a;return o;
}
float Hash(float2 q){float3 h=frac(q.xyx*float3(.1031,.1030,.0973));h+=dot(h,h.yzx+33.33);return frac((h.x+h.y)*h.z);}
float Noise(float2 p){float2 k=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(Hash(k),Hash(k+float2(1,0)),f.x),lerp(Hash(k+float2(0,1)),Hash(k+1),f.x),f.y);}
// Moving bands on the stream bed, snapped to the field pixel grid.
float Caustic(float2 p, float t) {
    float2 a = p * float2(6.7, 8.4) + float2(-.77, .51) * t;
    a += 1.35 * sin(a.yx * .84 + float2(.65, -.72) * t);
    float2 d = abs(sin(a) + .47 * sin(a.yx * 1.52 + t * .55));
    return 1 - smoothstep(.025, .16, min(d.x, d.y));
}

// Fine wave facets catch the sun; a few drifting glints stay legible
// in backlight. Quantize to the same 32 dots/m as the bank.
float3 Sunflecks(V i, Light sun, float2 p, float2 stream, float t, float sunlit, float chop, float swell) {
    float2 fine=float2(chop-.5,swell-.5);
    float3 normal=normalize(float3(-i.wave.x+fine.x*1.34,1,-i.wave.y+fine.y*2.48));
    float alignment=saturate(dot(reflect(-sun.direction,normal),GetWorldSpaceNormalizeViewDir(i.w)));
    float spec=smoothstep(.945,.998,alignment)*saturate(dot(normal,sun.direction)*3);
    float2 cell=floor(stream*float2(16,12));
    float seed=Hash(cell);
    float flash=smoothstep(.68,.99,sin(t*7+seed*62))*step(.83,seed);
    float fleck=flash*smoothstep(.43,.73,chop+.16*swell);

    // Cross arms stretch across the stream to compensate for foreshortening.
    float2 tile=floor(p*float2(1.16,.85));
    float phase=Hash(tile+4.1);
    float cycle=t*(.68+.47*phase)+phase*12;
    float2 id=tile+floor(cycle)*float2(3,5);
    float2 center=(tile+.22+.56*float2(Hash(id+7),Hash(id+23)))/float2(1.16,.85);
    float life=frac(cycle);
    center.x+=.32*(life-.5);
    float2 d=abs(floor(p*32)-floor(center*32));
    float pulse=smoothstep(.23,.48,life)*(1-smoothstep(.48,.76,life));
    float star=step(.76,Hash(id+12))*pulse*max(step(d.x,.1)*step(d.y,5*pulse),step(d.y,1)*step(d.x,2.75*pulse));
    return sunlit*(sun.color*spec*2.4+float3(1,.88,.56)*(4.1*fleck+10.0*star));
}

half4 Brook(V i, float t) {
    float2 p = (floor(i.w.xz * 32) + .5) / 32;
    float x = p.x;
    // Main flow travels east along the bends, crossed by shorter oblique ripples.
    float course = i.banks.x;
    float z = p.y - course;
    float drift = .09*sin(1.65*x - 1.23*t + z) + .047*sin(3.6*x + 2.7*z - .75*t);
    float lee=i.current.y;
    float2 eddy=floor(i.eddy*12+.5)/12;
    float radius=length(eddy);
    float angle=t*3.25-4.3*radius;
    float spin=dot(eddy,float2(cos(angle),sin(angle)));
    float curl=lee*(.52*sin(7.6*x-5.1*t+3*z)+spin*(1-smoothstep(.65,1.5,radius)));
    float2 flow=float2(x-.86*t+.075*curl, z-drift-i.current.x+.14*curl);
    float swell = Noise(flow * float2(1.28, 5.8));
    float chop = Noise(float2(3.7*x-2.8*t, 14*flow.y+2.2*x-1.7*t) + swell);
    float wave = .64*swell + .36*chop;
    float plane = floor(wave*7 + .5)/7;
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.w));
    float gust=FieldWind(p,t);
    float leaf=Noise(p*1.63+float2(-.17,.052)*gust);
    float openSky=smoothstep(.28,.73,Noise(p*.47+.085*gust)+.33*(leaf-.36));
    float light=sun.shadowAttenuation*lerp(.23,1,openSky);
    float depth = smoothstep(.06, .96, i.depth);
    float shallow = 1 - depth;

    // Fetch refraction and a distorted reflection of the opposite bank from the
    // existing opaque texture. No second camera or per-frame reflection texture.
    float2 screenUV = GetNormalizedScreenSpaceUV(i.clip);
    float2 ripple = float2(chop-.5, wave-.5)+i.wave.xy*.89+float2(.19*curl,.21*i.current.x);
    float2 displaced = saturate(screenUV+ripple*float2(.006,.012));
    // Keep refraction on submerged objects, even beside the deck or a sprite.
    float surface = -TransformWorldToView(i.w).z;
    float bottom = LinearEyeDepth(SampleSceneDepth(displaced),_ZBufferParams);
    float3 bed = SampleSceneColor(bottom>surface ? displaced : screenUV);
    float bank = course + i.banks.y;
    float reach = max(0, bank - p.y);
    float3 mirror = float3(x + ripple.x*.48, i.w.y + reach*.66 + ripple.y*.86, bank + .55);
    float4 projected = ComputeScreenPos(TransformWorldToHClip(mirror));
    float2 uv = projected.xy / max(projected.w, .01);
    float3 reflection = SampleSceneColor(saturate(uv));
    float inside = saturate(16*min(min(uv.x,1-uv.x),min(uv.y,1-uv.y)));
    // The field has a solid camera background. Supply the off-screen morning
    // sky procedurally, with golden cloud edges on the east-facing ripples.
    float clouds=Noise(p*float2(.43,1.6)+ripple*.96-float2(.038,0)*t);
    float3 skyTint=lerp(float3(.41,.82,1.04),float3(1.65,1.24,.68),smoothstep(.47,.81,clouds));
    float sky=smoothstep(.48,.85,plane+.09*(chop-.5)-i.wave.y*.41);
    float3 tint = lerp(_Shallow.rgb,_Deep.rgb,depth);
    float3 water = tint * (.66+.72*plane);
    water = lerp(water,reflection*float3(.67,.87,.94),inside*(.17+.51*smoothstep(.26,.92,i.uv.y))*(1-.76*sky));
    water = lerp(water,skyTint,sky*(.08+.19*light));
    float net=Caustic(p+.066*ripple,t)*smoothstep(.03,.18,i.depth)*(1-smoothstep(.59,1,i.depth));
    water = lerp(water, bed*float3(.62,1.04,.92), shallow*.73);
    water += float3(.54,.77,.36)*net*light*(.45+.72*leaf);
    water *= lerp(float3(.29,.57,.69),float3(1,1,1),light);
    float crestLight=smoothstep(.024,.091,i.wave.z+.024*(chop-.5));
    water*=clamp(1+.54*i.wave.x-.46*i.wave.y,.63,1.38);
    water+=float3(.07,.29,.25)*crestLight;

    float crest = 1-smoothstep(.016,.066,abs(frac(4*flow.y + .76*swell + .31*chop)-.5));
    // Animated contact ripples track actual underwater geometry.
    float gap=LinearEyeDepth(SampleSceneDepth(screenUV),_ZBufferParams)-surface;
    float contact=(1-smoothstep(.04,.91,gap))*step(0,gap);
    float ring=abs(frac(gap*1.86-.61*t+.21*chop)-.5);
    float foam = contact*(1-smoothstep(.01,.14,ring))*(.25+.7*chop);
    float whirl=abs(frac(3.6*flow.y+.27*sin(x*6-4*t)+.41*chop)-.5);
    float arc=abs(radius-.68-.31*spin+.14*(chop-.5));
    float eddyFoam=(1-smoothstep(.03,.22,arc))*smoothstep(-.36,.46,spin+chop-.5);
    foam+=i.current.z*smoothstep(.26,.77,chop)*.89;
    foam+=lee*(.86*eddyFoam+(1-smoothstep(.018,.15,whirl))*(.19+.35*chop));
    foam+=crestLight*smoothstep(.57,.91,chop)*.46;
    water = lerp(water,float3(.64,.93,.89),saturate(foam));

    float gleam=smoothstep(.69,.89,wave)*smoothstep(.5,.82,chop)+.12*crest*smoothstep(.52,.8,swell);
    water+=float3(1.42,1.23,.85)*gleam*light;
    float sunny=light*smoothstep(.18,.69,openSky)*smoothstep(.054,.26,i.depth);
    water+=Sunflecks(i,sun,p,flow,t,sunny*(1-.8*saturate(foam)),chop,swell);
    return half4(water, lerp(.67,.96,depth));
}
// Follow the time of flight stored in v. Long threads stay anchored to
// their points on the lip while glints and short streaks accelerate below.
half4 Cascade(V i,float t) {
    float2 p=(floor(i.w.xy*32)+.5)/32;
    float fall=saturate(i.uv.y);
    float v=lerp(i.uv.y,sqrt(fall),smoothstep(.1,.26,i.uv.y));
    float down=v-t*.77;
    float x=p.x+.021*sin(p.y*2.3+p.x*3.1)+.026*sin(down*12+p.x*6);
    float edge=min(i.uv.x,1-i.uv.x);
    float foam=Noise(float2(p.x*11,down*9));
    float spine=Noise(float2(x*6.3,v*1.8));
    float veil=Noise(float2(x*14.7,down*3.8));
    float silk=Noise(float2(x*29,down*8.6));
    float thread=.27*spine+.44*veil+.29*silk;
    float lip=1-smoothstep(.015,.16,v);
    float impact=smoothstep(.74,.99,v);
    float density=smoothstep(.17,.69,thread+.13*lip+.13*impact);
    float strands=floor(density*6+.5)/6;
    float3 c=lerp(float3(.022,.17,.24),float3(.19,.65,.73),strands);
    float lace=smoothstep(.43,.68,thread+.09*(foam-.5));
    float white=saturate(.73*lace+lip*(.49+.36*foam)+impact*(.19+.45*silk));
    c=lerp(c,float3(1.03,1.23,1.31),white);
    float rim=smoothstep(.55,.81,veil)*smoothstep(.41,.69,silk);
    float flakes=step(.69,foam)*smoothstep(.46,.81,silk);
    c+=float3(1.77,1.45,.91)*(rim+1.18*flakes+.53*lip*foam);
    float broken=smoothstep(.15,.42,thread+.24*impact);
    float mask=smoothstep(.0,.105,edge+.20*(foam-.54)+.052*(silk-.5));
    float alpha=lerp(mask*broken*(.57+.41*density),.99,lip);
    return half4(c,alpha);
}
half4 Frag(V i):SV_Target{
 float t=floor(_Time.y*18)/18;
 float2 uv=i.uv;float edge=min(uv.x,1-uv.x);
 if(_Impact>2.5) {
    if(_Impact<3.5) return Brook(i,t);
    // Keep streaks aligned to the bend. v increases upstream.
    float2 p=floor(i.w.xz*32)/32;
    float crossFlow=floor(uv.x*92)/92;
    float rush=Noise(float2(crossFlow*27,p.y*3+4*t));
    float wave=Noise(float2(crossFlow*6,p.y*9+10*t)+rush*.48);
    float crest=1-smoothstep(0,.037,uv.y+.015*(.5-rush));
    float rapids=smoothstep(.4,.5,uv.y)*(1-smoothstep(.6,.72,uv.y));
    float3 feed=lerp(float3(.012,.129,.152),float3(.27,.68,.62),rush*rush);
    feed*=1+.68*i.wave.y;
    wave+=i.wave.z*2.65;
    feed+=float3(.78,1.04,1.02)*smoothstep(.68,.94,wave+.23*rapids);
    feed*=lerp(.36,1.0,smoothstep(0,.29,edge))*(1-.76*smoothstep(.7,.95,uv.y));
    Light sun=GetMainLight(TransformWorldToShadowCoord(i.w));
    float sunlit=sun.shadowAttenuation*smoothstep(.04,.36,edge)*(1-smoothstep(.62,.9,uv.y));
    feed+=Sunflecks(i,sun,p,float2(-p.y-1.24*t,p.x),t,.54*sunlit,rush,wave);
    return half4(lerp(feed,float3(1.21,1.32,1.29),crest),.92);
 }
 if(_Impact>1.5){
    float2 world=floor(i.w.xz*32)/32;
    float2 d=(world-_Pool.xy)*_Pool.zw;
    float r=length(d);
    float eddy=Noise(world*3.1+t*.28);
    float rim=abs(frac(r*1.84-t*.39+eddy*.15)-.5);
    float ring=(1-smoothstep(.015,.13,rim))*smoothstep(.18,.68,eddy);
    float fade=smoothstep(.38,.88,r)*(1-smoothstep(1.75,3.15,r));
    return half4(.73,.91,.89,ring*fade*smoothstep(0,.08,edge)*smoothstep(0,.09,min(uv.y,1-uv.y))*.80);
 }
 if(_Impact>.5){
    float2 p=floor(i.w.xz*32)/32;
    float swirl=Noise(p*5-float2(.8,1.3)*t);
    float crest=sin(uv.y*15-2.7*t+swirl*4+abs(uv.x-.5)*3);
    float cap=smoothstep(.18,.63,swirl+(.49-uv.y)*.52+crest*.16);
    float flecks=Noise(p*17-float2(2.7,-1.2)*t);
    float head=1-smoothstep(.10,.55,uv.y);
    float fade=smoothstep(0,.17,edge)*smoothstep(0,.12,uv.y)*saturate((1-uv.y)*1.6);
    float alpha=fade*max(.84*head,cap*smoothstep(.32,.72,flecks+swirl*.20));
    float froth=saturate(.41*head+.92*cap*flecks+.33*swirl);
    return half4(lerp(float3(.052,.38,.49),float3(1.44,1.61,1.66),froth),alpha);
 }
 return Cascade(i,t);
}
ENDHLSL
}}}
