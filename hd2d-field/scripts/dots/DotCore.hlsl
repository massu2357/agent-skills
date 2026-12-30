// The shading of the pixel art, by count: every dot is a colour number (which ramp, which step). Light, shadow, lamps and water move the step; nothing ever mixes two colours.
// The preview (view.py) draws with this very file, so keep to what HLSL and GLSL both understand. The numbers are those of rule.py.
// Given from outside: AT (ticks of time in seconds), Sunny(p), GroundAt(cell,half), SurfaceAt(cell), LampAt(k) with xyz and reach, LAMPS, and the numbers of the place: _Water _Deep _Drift _Moon.
#define AC_DOTS 36.0
#define AC_FLAT 13.5
#define AC_SIN .375
#define AC_COS .927
#define AC_CORNER float2(-64.0,-44.0)
#define AC_WIDE 4608
#define AC_LONG 1350
float AHash(float2 p){float3 h=frac(float3(p.x,p.y,p.x)*float3(.1031,.1030,.0973));h+=dot(h,h.yzx+33.33);return frac((h.x+h.y)*h.z);}
float ANoise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3.0-2.0*f);return lerp(lerp(AHash(i),AHash(i+float2(1,0)),f.x),lerp(AHash(i+float2(0,1)),AHash(i+float2(1,1)),f.x),f.y);}
float Steady(float rate){return floor(AT*rate)/rate;} // time goes in ticks, as frames of drawn art
// Shadows of clouds: one step darker, with an edge of dots.
int ACloud(float3 p)
{
    float2 s=float2(AC_DOTS,AC_FLAT),q=floor(p.xz*s)/s-Steady(4.0)*_Drift.xy;q+=1.3*float2(ANoise(q*.7),ANoise(q*.7+31.0));
    return ANoise(q*.085+float2(3.1,7.7))*.62+ANoise(q*.31+9.0)*.26+ANoise(q*1.1)*.12>_Drift.z?1:0;
}
int ALamp(float3 p,float3 n)
{
    int l=0;float beat=Steady(8.0);
    for(int k=0;k<LAMPS;k++){float4 a=LampAt(k);float3 d=a.xyz-p;float r=length(d)/(a.w*(.94+.08*ANoise(float2(beat*3.0,float(k)*7.0))));if(dot(n,d)>-.02)l=max(l,r<.22?3:r<.45?2:r<.8?1:0);}
    return l;
}
// d: 0 at the shore, 1 deep. far: metres before the eye; the lattice grows with it, so that a dot never becomes smaller than a point of the screen.
int2 AWater(float2 at,float y,float d,float far)
{
    float g=far>140.0?8.0:far>70.0?4.0:far>36.0?2.0:1.0;float2 s=float2(AC_DOTS,AC_FLAT)/g,p=(floor(at*s)+.5)/s;float t=Steady(6.0);
    float e=d+.10*(ANoise(p*1.3+t*.15)-.5),wide=1.0+far*.012;float2 q=p/wide;
    float n=ANoise(float2(q.x*.55-t*.16,q.y*2.1+t*.10))*.6+ANoise(float2(q.x*1.7+t*.21,q.y*5.3))*.4;
    int ramp=e<.30?_Water.x:_Deep.x,level=e<.12?_Water.y+1:e<.30?_Water.y:e<.55?_Deep.y+1:_Deep.y;
    if(far>95.0)level+=1;if(far>150.0)level+=1;if(n>.66)level+=1;if(n>.76)level+=1;if(n<.27)level-=1;
    // foam that comes and goes along the shore
    float f=ANoise(p*2.3+float2(t*.2,0));if(e<.035+.03*f)return int2(_Water.x,7);if(e>.07 && e<.085+.02*sin(t*1.2+p.x*.4) && f>.45)return int2(_Water.x,6);
    // the road of light under the sun or the moon, and sparks
    float across=(p.x-_Moon.x)/(_Moon.y*(1.0+far*.02));float road=exp(-across*across)*_Moon.z;
    float h=AHash(floor(at*s)+floor(t*3.0)*float2(17,59));
    if(n+road*.42>.86){level+=2;}if(n+road*.36>.98)return int2(int(_Moon.w),7);
    if(h>.9985-.004*road && n>.5)return int2(int(_Moon.w),7);
    return int2(ramp,min(level,7));
}
int2 AGround(float3 w,float far)
{
    float2 size=float2(AC_DOTS,AC_FLAT);int2 c=int2(floor((w.xz-AC_CORNER)*size));
    if(c.x<0||c.y<0||c.x>=AC_WIDE||c.y>=AC_LONG){float away=max(max(AC_CORNER.x-w.x,w.x-AC_CORNER.x-128.0),max(AC_CORNER.y-w.z,w.z-AC_CORNER.y-100.0));return AWater(w.xz,w.y,.5+.5*min(1.0,away/12.0),far);}
    int4 a=GroundAt(c,far>36.0);if(a.b>=64)return AWater(w.xz,w.y,float(a.b-64)/190.0,far);
    float3 p=w;p.xz=(float2(c)+.5)/size+AC_CORNER;int level=a.g;
    if(a.b==3){return int2(a.r,min(level+int(floor(1.7*ANoise(p.xz*.8+Steady(5.0)*float2(.5,.3)))),7));} // shines by itself, and breathes
    if(a.b==1||!Sunny(p+float3(0,.04,0)))level-=2;else level-=ACloud(p);
    return int2(a.r,max(level+ALamp(p,float3(0,0,0)),0));
}
// k: ramp, step, surface, flags (2 shines by itself). g: true side of the face; n: rounded.
int2 ASolid(float3 w,float3 g,float3 n,int4 k,float far)
{
    if((k.w&2)!=0)return k.xy;
    float dots=far>36.0?AC_DOTS*.5:AC_DOTS;bool side=abs(g.x)>.80;
    float2 q=side?float2(w.z,w.y*AC_COS)*dots:float2(w.x,w.y*AC_COS+w.z*AC_SIN)*dots;int2 cell=int2(floor(q));float2 e=(float2(cell)+.5-q)/dots;
    float3 m; // the middle of the dot, on the face
    if(side)m=float3(-(g.y*e.y/AC_COS+g.z*e.x)/g.x,e.y/AC_COS,e.x);
    else{float D=AC_COS*g.z-AC_SIN*g.y;D=abs(D)<.12?-.12:D;m=float3(e.x,(e.y*g.z+AC_SIN*g.x*e.x)/D,(-g.x*AC_COS*e.x-g.y*e.y)/D);}
    m*=min(1.0,.08/max(length(m),1e-5));float3 p=w+m;int level=k.y;
    int2 s=cell;if(far>36.0)s=s*2;s.x=(s.x+144000)%144;int row=k.z*198+(g.y>.72?144+(s.y+54000)%54:(s.y+144000)%144);level+=SurfaceAt(int2(s.x,row));
    float f=dot(n,_DotSun.xyz);int add=f>.72?1:f>.30?0:-1;
    if(f<=.02)add=-2-(f<-.45?1:0);else if((k.w&1)!=0||!Sunny(p+g*.06))add=-2;else add-=ACloud(p);
    int l=ALamp(p,n);add=max(add+l,min(add,0)+l);
    return int2(k.x,max(level+add,0));
}
// a: colour number of the picture. kind: 0 stands still, 1 leaves, 2 grass and flowers, 5 fire, 6 falling water, 7 cloth, 8 far away (no light falls on it)
int2 ACard(float3 w,int2 a,int offset,int kind)
{
    if(kind==5||kind==8||kind==6)return int2(a.x,clamp(a.y+offset,0,7));
    float2 q=(floor(float2(w.x,w.y*AC_COS+w.z*AC_SIN)*AC_DOTS)+.5)/AC_DOTS;float3 p=float3(q.x,(q.y-w.z*AC_SIN)/AC_COS,w.z+.004);if(kind==2)p.y=w.y;
    int level=a.y+offset;level-=ACloud(p);return int2(a.x,max(level+ALamp(p,float3(0,0,0)),0));
}
