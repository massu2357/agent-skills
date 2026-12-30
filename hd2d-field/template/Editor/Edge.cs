using System.Collections.Generic;
using UnityEngine;
using static UnityEngine.Mathf;

namespace FIELDNAME.Making
{
// The edge of the walkable ground. The walking data has one cell per metre, so a slanted wall was a flight of steps
// and the hero stood still in every corner. Here the same edge becomes a smooth line, and the hollows between
// things that stand close together are filled. The line is a row of round obstacles, which the shared mover slides along exactly.
public sealed partial class Maker
{
    const float Fine=.25f,Body=.25f,Fillet=.30f,Soft=.50f;
    static int FineCells=>(Cells-1)*4+1;
    float[] room; // metres the middle of the hero can move before touching something, on the fine grid

    static float Probit(float p) // how many deviations from the edge a blurred step of this height lies
    {
        p=Clamp(p,.002f,.998f);float q=Min(p,1-p),t=Sqrt(-2*Log(q));
        float v=t-(2.515517f+.802853f*t+.010328f*t*t)/(1+1.432788f*t+.189269f*t*t+.001308f*t*t*t);
        return p<.5f?-v:v;
    }

    void Edge()
    {
        var t=hero.terrain;int n=FineCells;
        var flags=t.flagData.bytes;
        // 1. The cells, blurred: straight walls stay where they are and steps become slopes.
        var open=new float[n*n];
        for(int j=0;j<n;j++)for(int i=0;i<n;i++)
        {
            // A sample on the line between two cells belongs half to each.
            float s=0;foreach(float a in new[]{-.1f,.1f})foreach(float b in new[]{-.1f,.1f})
                s+=flags[Clamp(RoundToInt(j*Fine+b),0,Cells-1)*Cells+Clamp(RoundToInt(i*Fine+a),0,Cells-1)]&1;
            open[j*n+i]=s/4;
        }
        int reach=CeilToInt(Soft*3/Fine);var bell=new float[reach+1];float sum=0;
        for(int k=0;k<=reach;k++){bell[k]=Exp(-.5f*k*k*Fine*Fine/(Soft*Soft));sum+=k==0?bell[k]:2*bell[k];}
        var pass=new float[n*n];
        for(int axis=0;axis<2;axis++)
        {
            int step=axis==0?1:n;
            for(int j=0;j<n;j++)for(int i=0;i<n;i++)
            {
                int c=axis==0?i:j;float v=0;
                for(int k=-reach;k<=reach;k++)v+=bell[Abs(k)]*open[j*n+i+(Clamp(c+k,0,n-1)-c)*step];
                pass[j*n+i]=v/sum;
            }
            (open,pass)=(pass,open);
        }
        room=new float[n*n];
        for(int k=0;k<n*n;k++)room[k]=Probit(open[k])*Soft-Body;
        // 2. The things that stand on the ground, exactly.
        foreach(var o in t.obstacles)
        {
            float far=o.z+Body+1.6f;
            for(int j=Max(0,CeilToInt((o.y-far-South)/Fine));j<=Min(n-1,(o.y+far-South)/Fine);j++)
            for(int i=Max(0,CeilToInt((o.x-far-West)/Fine));i<=Min(n-1,(o.x+far-West)/Fine);i++)
                room[j*n+i]=Min(room[j*n+i],new Vector2(West+i*Fine-o.x,South+j*Fine-o.y).magnitude-o.z-Body);
        }
        // 3. A line with a little more room than needed. Rolling a ball of that size along it rounds what is left.
        var line=Contour(Fillet);var Gap=Finder(line);
        // 4. The largest circle that touches the edge here and does not reach through to the other side.
        var fence=new List<Vector3>();int bare_=0;
        var taken=new Dictionary<(int,int),List<Vector3>>();
        foreach(var (at,way) in line)
        {
            bool placed=false;
            foreach(float q in new[]{.9f,.55f,.3f,.15f,.06f})
            {
                float away=Fillet+Body+q;var c=at+way*away;
                if(Gap(c,away)<away-.012f)continue;
                placed=true;float space=q>.5f?.18f:q>.2f?.12f:.08f;
                var key=(RoundToInt(c.x*4),RoundToInt(c.y*4));bool same=false;
                for(int b=-1;b<=1 && !same;b++)for(int a=-1;a<=1 && !same;a++)
                    if(taken.TryGetValue((key.Item1+a,key.Item2+b),out var l))foreach(var o in l)if(o.z==q && (new Vector2(o.x,o.y)-c).sqrMagnitude<space*space){same=true;break;}
                if(!same)
                {
                    var o=new Vector3(c.x,c.y,q);fence.Add(o);
                    if(!taken.TryGetValue(key,out var l))taken[key]=l=new();l.Add(o);
                }
                break;
            }
            if(!placed)bare_++;
        }
        // 5. The fence now keeps the hero in, so the cells behind it only have to be out of its way.
        var wide=(byte[])flags.Clone();
        for(int j=2;j<Cells-2;j++)for(int i=2;i<Cells-2;i++)
            for(int b=-2;b<=2;b++)for(int a=-2;a<=2;a++)if((flags[(j+b)*Cells+i+a]&1)!=0)wide[j*Cells+i]|=1;
        int things=t.obstacles.Count;
        t.obstacles.AddRange(fence);
        System.IO.File.WriteAllBytes(Output+"Walk.bytes",wide);
        UnityEditor.AssetDatabase.ImportAsset(Output+"Walk.bytes");
        t.flagData=UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(Output+"Walk.bytes");
        Debug.Log($"Edge: {line.Count} points, {fence.Count} circles over {things} things, {bare_} without room");
    }

    List<(Vector2 at,Vector2 way)> Contour(float level)
    {
        int n=FineCells;var line=new List<(Vector2 at,Vector2 way)>();
        for(int j=1;j<n-2;j++)for(int i=1;i<n-2;i++)
        {
            float a=room[j*n+i]-level,b=room[j*n+i+1]-level,c=room[(j+1)*n+i]-level,d=room[(j+1)*n+i+1]-level;
            if(a>0==b>0 && b>0==c>0 && c>0==d>0)continue;
            var cut=new List<Vector2>(4);
            void Cross(float p,float q,Vector2 from,Vector2 to){if(p>0!=q>0)cut.Add(Vector2.Lerp(from,to,p/(p-q)));}
            Cross(a,b,new(0,0),new(1,0));Cross(b,d,new(1,0),new(1,1));Cross(c,d,new(0,1),new(1,1));Cross(a,c,new(0,0),new(0,1));
            for(int k=0;k+1<cut.Count;k+=2)
            {
                var p=cut[k];var q=cut[k+1];int parts=Max(1,CeilToInt((q-p).magnitude*Fine/.09f));
                for(int m=0;m<parts;m++)
                {
                    var at=Vector2.Lerp(p,q,(m+.5f)/parts)*Fine+new Vector2(West+i*Fine,South+j*Fine);
                    var way=-Slope(at);
                    if(way.sqrMagnitude>.01f)line.Add((at,way.normalized));
                }
            }
        }
        return line;
    }
    static System.Func<Vector2,float,float> Finder(List<(Vector2 at,Vector2 way)> line)
    {
        var near=new Dictionary<(int,int),List<Vector2>>();
        foreach(var (at,_) in line){var key=(FloorToInt(at.x),FloorToInt(at.y));if(!near.TryGetValue(key,out var l))near[key]=l=new();l.Add(at);}
        return (p,most)=>
        {
            float best=most*most;int r=CeilToInt(most);int u=FloorToInt(p.x),v=FloorToInt(p.y);
            for(int b=-r;b<=r;b++)for(int a=-r;a<=r;a++)if(near.TryGetValue((u+a,v+b),out var l))foreach(var q in l)best=Min(best,(q-p).sqrMagnitude);
            return Sqrt(best);
        };
    }
    Vector2 Slope(Vector2 p)=>new((Room(p+Vector2.right*.1f)-Room(p-Vector2.right*.1f))*5,(Room(p+Vector2.up*.1f)-Room(p-Vector2.up*.1f))*5);
    float Room(Vector2 p)
    {
        float x=(p.x-West)/Fine,y=(p.y-South)/Fine;int n=FineCells,i=Clamp((int)x,0,n-2),j=Clamp((int)y,0,n-2);x-=i;y-=j;
        return Lerp(Lerp(room[j*n+i],room[j*n+i+1],x),Lerp(room[(j+1)*n+i],room[(j+1)*n+i+1],x),y);
    }
}
}
