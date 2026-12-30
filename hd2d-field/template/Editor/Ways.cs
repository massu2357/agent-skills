using System;
using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace FIELDNAME.Making
{
// The shape of the land. Everything follows from one list of ways, each a capsule: two ends, a half width and a height at each end.
// Where one can walk, how high the ground is, what grows there and what the map shows all ask Wild().
public sealed partial class Maker
{
    readonly struct Way
    {
        public readonly Vector2 a,b;public readonly float ra,rb,ha,hb;public readonly Plan.Kind land;
        public Way(Plan.Way w,Plan.Kind k){a=new(w.from[0],w.from[1]);b=new(w.to[0],w.to[1]);ra=w.half[0];rb=w.half[1];ha=w.height[0];hb=w.height[1];land=k;}
    }
    static Way[] Ways;
    static (Vector2 at,float x,float z)[] Pools;
    static int West,South,Cells; // the walking data covers every place, one cell per metre
    static bool Resting;static Vector2 Hearth;

    static void Survey()
    {
        Ways=Array.ConvertAll(sheet.ways,w=>new Way(w,Array.Find(sheet.kinds,k=>k.name==w.kind)??throw new InvalidOperationException("No kind "+w.kind)));
        West=FloorToInt(sheet.bounds[0]);South=FloorToInt(sheet.bounds[1]);Cells=CeilToInt(Max(sheet.bounds[2]-West,sheet.bounds[3]-South))+1;
        Resting=sheet.hearth!=null && sheet.hearth.Length==2;if(Resting)Hearth=new(sheet.hearth[0],sheet.hearth[1]);
        var pools=new List<(Vector2,float,float)>();
        if(Resting)pools.Add((Hearth+new Vector2(16.4f,4.6f),2.1f,1.6f)); // the warm pool of the resting place is always the first
        foreach(var p in sheet.pools)pools.Add((new(p.at[0],p.at[1]),p.rx,p.rz));Pools=pools.ToArray();
    }

    static float Ease(float a,float b,float v)=>SmoothStep(0,1,InverseLerp(a,b,v));
    static float Pool(float x,float z)
    {
        float best=99;
        foreach(var p in Pools){var o=new Vector2((x-p.at.x)/p.x,(z-p.at.y)/p.z);float a=Atan2(o.y,o.x);best=Min(best,(o.magnitude-1-.10f*Sin(3*a+1)-.05f*Sin(7*a))*Min(p.x,p.z));}
        return best;
    }
    // Metres outside the nearest way, negative on it; its height and kind.
    // Of the last place asked for: shares of rocky, trodden, resting and glowing ways around it, so that one ground melts into the next; and 1 where it lies in front of its way.
    static float craggy,trodden,resting,glowing,nearSide;
    static float Wild(float x,float z,out float high,out Plan.Kind land)
    {
        var p=new Vector2(x,z);float best=999,sum=0,total=0,rock=0,path=0,camp=0,ember=0;land=Ways[0].land;
        foreach(var w in Ways)
        {
            var along=w.b-w.a;float t=along.sqrMagnitude<.0001f?0:Clamp01(Vector2.Dot(p-w.a,along)/along.sqrMagnitude);
            var off=p-w.a-along*t;float d=off.magnitude-Lerp(w.ra,w.rb,t);
            if(w.ra>14)d+=5.2f*(PerlinNoise(x*.085f+31,z*.085f+47)-.5f)+1.6f*(PerlinNoise(x*.21f+7,z*.21f+3)-.5f); // wide ground has bays, not a drawn curve
            float weight=1/Pow(Max(d,-1.5f)+2,4); // heights and kinds blend by weight; taking the nearest alone leaves a sheer step
            sum+=weight*Lerp(w.ha,w.hb,t);total+=weight;if(w.land.Rock)rock+=weight;if(w.land.ground is "path" or "camp")path+=weight;if(w.land.ground=="camp")camp+=weight;if(w.land.ember)ember+=weight;
            if(d<best){best=d;land=w.land;nearSide=Ease(.1f,.7f,-off.y/Max(off.magnitude,.01f));}
        }
        high=sum/total;craggy=rock/total;trodden=path/total;resting=camp/total;glowing=ember/total;
        return best+.34f*(PerlinNoise(x*.45f+20,z*.45f+60)-.5f)*2;
    }
    static float Out(float x,float z)=>Wild(x,z,out _,out _);
    static bool Open(float x,float z)=>x>West+4 && z>South+4 && x<West+Cells-5 && z<South+Cells-5 && Out(x,z)<-.15f && Pool(x,z)>.5f;
    static float Level(float x,float z){Wild(x,z,out float h,out _);return h;}
    // Where still water lies. Positive in the water, in metres.
    static float Wet(float x,float z)
    {
        float d=Wild(x,z,out _,out var land);
        return land.water=="around"?Min(d-.5f,(9.5f-d)*.7f):land.water=="over"?Min(3,1.2f-d):-9;
    }
    static float Height(float x,float z)
    {
        float d=Wild(x,z,out float h,out var land),bump=PerlinNoise(x*.21f+40,z*.21f+40)-.5f;
        h+=bump*.10f+Lerp((.95f+bump*1.2f)*Ease(1.2f,11,d)+Ease(14,34,d)*1.6f,3.4f*Ease(2,9,d)*Lerp(1,.12f+.3f*Ease(12,20,d),nearSide),Ease(.2f,.8f,craggy));
        if(land.water=="around")h=Lerp(h,-.42f,Ease(-.3f,.9f,Wet(x,z)));
        float pool=Pool(x,z);
        return pool<3?Lerp(-.5f,h,Ease(-1.6f,2.6f,pool)):h;
    }
    static float FromFire(float x,float z)=>Resting?(new Vector2(x,z)-Hearth).magnitude:99;

    // Would something tall here stand between the camera and a way behind it? The camera looks north, 25 degrees down.
    static bool Hides(float x,float z,int far=14){for(int s=1;s<=far;s++)if(Out(x,z+s)<0)return true;return false;}
    // Walks a thing off the ways, to where the ground is this far outside their edge.
    static void Aside(float x,float z,float keep,Action<float,float> put)
    {
        for(int i=0;i<60;i++)
        {
            float d=Out(x,z);if(d>=keep)break;
            var way=new Vector2(Out(x+.4f,z)-Out(x-.4f,z),Out(x,z+.4f)-Out(x,z-.4f));
            if(way.sqrMagnitude<.0004f)way=Vector2.up;
            way=way.normalized*Min(.35f,keep-d+.05f);x+=way.x;z+=way.y;
        }
        put(x,z);
    }
    // The one great thing of an area, on its far side. It moves round the rim to the nearest stretch of this width that no way leads through.
    static void Far(Plan.Area area,float turn,float far,float wide,Action<float,float> put)
    {
        for(int i=0;i<=16;i++)
        {
            float t=turn+(i%2==0?1:-1)*(i+1)/2*7;if(t<35 || t>145)continue;
            bool clear=false;Rim(area,t,far,(x,z)=>{clear=true;for(float o=-wide/2;o<=wide/2 && clear;o+=1)clear=Out(x+o,z+3)>.2f;});
            if(clear){Rim(area,t,far,put);return;}
        }
        Debug.LogError($"{area.name}: no room for its landmark on the far side. Lead the ways out to the east, west or south");
    }
    // Something on the rim of an open place. turn runs round it in degrees (0 east, 90 the far side), far is measured outward from its edge.
    static bool Rim(Plan.Area area,float turn,float far,Action<float,float> put)
    {
        // The widest way at the middle of the area is the open place itself.
        var at=new Vector2(area.at[0],area.at[1]);Way w=Ways[0];float most=-1;
        foreach(var o in Ways){var d=o.b-o.a;float s=d.sqrMagnitude<.0001f?0:Clamp01(Vector2.Dot(at-o.a,d)/d.sqrMagnitude);if((at-o.a-d*s).magnitude<Lerp(o.ra,o.rb,s) && o.ra>most){most=o.ra;w=o;}}
        if(w.land.Rock)far=Min(far,-.7f); // beyond the edge of rocky ground stand the cliffs, and would swallow it
        var way=new Vector2(Cos(turn*Deg2Rad),Sin(turn*Deg2Rad));var from=(w.a+w.b)/2;float r=w.ra,lo=0,hi=80;var along=w.b-w.a;
        for(int i=0;i<18;i++){float m=(lo+hi)/2;var q=from+way*m;float t=along.sqrMagnitude<.0001f?0:Clamp01(Vector2.Dot(q-w.a,along)/along.sqrMagnitude);if((q-w.a-along*t).magnitude-r<far)lo=m;else hi=m;}
        // The real edge wanders in and out of that curve. Where a way leads out there is none.
        for(float o=Max(0,lo-5);o<lo+5.5f;o+=.2f)
        {
            var p=from+way*o;if(Out(p.x,p.y)<far)continue;
            put(p.x,p.y);return true;
        }
        return false;
    }
}
}
