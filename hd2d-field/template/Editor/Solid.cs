using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using R=UnityEngine.Random;

namespace FIELDNAME.Making
{
// Collects real volumes into one mesh for FIELDNAME/Stone and FIELDNAME/Crystal.
// Every face knows its outward direction, so callers never think about winding.
sealed class Solid
{
    readonly List<Vector3> p=new(),n=new();
    readonly List<Vector2> uv=new(),kind=new();
    readonly List<Color> c=new();
    readonly List<int> t=new();
    public Matrix4x4 At=Matrix4x4.identity; // applied to everything added next
    public Color Tint=Color.white;
    public float Floor=float.NegativeInfinity,Shade=.5f,Fade=.7f; // darker near this height, in local space
    public Func<Vector3,float> Dark; // extra shade by place, in world space; it dims lamps and sun too
    public int Triangles=>t.Count/3;

    void Point(Vector3 v,Vector3 normal,Vector2 at,float type,Color? own=null)
    {
        var colour=own??Tint;
        if(own==null && !float.IsNegativeInfinity(Floor))colour.a*=Lerp(Shade,1,Clamp01((v.y-Floor)/Fade));
        var world=At.MultiplyPoint3x4(v);
        if(Dark!=null && own==null){float d=Dark(world);colour=new Color(colour.r*d,colour.g*d,colour.b*d,colour.a);}
        p.Add(world);
        n.Add(At.MultiplyVector(normal).normalized);
        uv.Add(at);kind.Add(new Vector2(type,0));c.Add(colour);
    }
    void Triangle(int a,int b,int d,Vector3 outward)
    {
        if(Vector3.Dot(Vector3.Cross(p[b]-p[a],p[d]-p[a]),At.MultiplyVector(outward))<0)(b,d)=(d,b);
        t.Add(a);t.Add(b);t.Add(d);
    }
    // Four corners in order around the face. Without a normal the face is flat.
    public void Quad(Vector3 a,Vector3 b,Vector3 d,Vector3 e,Vector3 outward,Rect? art=null,float type=0)
    {
        var flat=Vector3.Cross(b-a,d-a);
        if(flat.sqrMagnitude<1e-12f)flat=Vector3.Cross(d-a,e-a);
        flat=flat.normalized*(Vector3.Dot(flat,outward)<0?-1:1);
        int i=p.Count;
        var r=art??new Rect(0,0,1,1);
        Point(a,flat,new(r.xMin,r.yMin),type);Point(b,flat,new(r.xMin,r.yMax),type);Point(d,flat,new(r.xMax,r.yMax),type);Point(e,flat,new(r.xMax,r.yMin),type);
        Triangle(i,i+1,i+2,flat);Triangle(i,i+2,i+3,flat);
    }
    public void Tri(Vector3 a,Vector3 b,Vector3 d,Vector3 outward)
    {
        var flat=Vector3.Cross(b-a,d-a).normalized;
        if(Vector3.Dot(flat,outward)<0)flat=-flat;
        int i=p.Count;
        Point(a,flat,default,0);Point(b,flat,default,0);Point(d,flat,default,0);
        Triangle(i,i+1,i+2,flat);
    }

    // y is the underside. The bevel is what catches the light along the edges.
    public void Box(float x,float y,float z,float w,float h,float d,float bevel=.04f)=>
        Box(new Vector3(x,y+h/2,z),new Vector3(w,h,d),Quaternion.identity,bevel);
    public void Box(Vector3 middle,Vector3 size,Quaternion turn,float bevel=.04f)
    {
        var half=size/2;
        bevel=Min(bevel,Min(half.x,Min(half.y,half.z))*.8f);
        Vector3 Corner(int axis,Vector3 s)
        {
            var v=Vector3.zero;
            for(int i=0;i<3;i++)v[i]=s[i]*(half[i]-(i==axis?0:bevel));
            return middle+turn*v;
        }
        for(int a=0;a<3;a++)
        {
            int b=(a+1)%3,d=(a+2)%3;
            for(int s=-1;s<=1;s+=2)
            {
                Vector3 S(int u,int v){var q=Vector3.zero;q[a]=s;q[b]=u;q[d]=v;return q;}
                var o=Vector3.zero;o[a]=s;
                Quad(Corner(a,S(-1,-1)),Corner(a,S(-1,1)),Corner(a,S(1,1)),Corner(a,S(1,-1)),turn*o);
                if(bevel<=0)continue;
                for(int u=-1;u<=1;u+=2)
                {
                    var e=o;e[b]=u; // the chamfer between faces a and b, along d
                    Quad(Corner(a,S(u,-1)),Corner(a,S(u,1)),Corner(b,S(u,1)),Corner(b,S(u,-1)),turn*e);
                }
            }
        }
        if(bevel>0)
            for(int i=0;i<8;i++)
            {
                var s=new Vector3((i&1)*2-1,(i&2)-1,(i&4)/2-1);
                Tri(Corner(0,s),Corner(1,s),Corner(2,s),turn*s);
            }
    }

    // A turned shaft: radius for each height, smooth around.
    public void Turned(Vector3 foot,Quaternion turn,(float y,float r)[] profile,int sides=14)
    {
        for(int j=0;j+1<profile.Length;j++)
        {
            var (y0,r0)=profile[j];var (y1,r1)=profile[j+1];
            for(int i=0;i<sides;i++)
            {
                float a=i*2*PI/sides,b=(i+1)*2*PI/sides;
                Vector3 Ring(float q,float r,float y)=>foot+turn*new Vector3(Cos(q)*r,y,Sin(q)*r);
                Vector3 Out(float q)=>turn*new Vector3(Cos(q)*(y1-y0),r0-r1,Sin(q)*(y1-y0)).normalized;
                int k=p.Count;
                Point(Ring(a,r0,y0),Out(a),default,0);Point(Ring(a,r1,y1),Out(a),default,0);Point(Ring(b,r1,y1),Out(b),default,0);Point(Ring(b,r0,y0),Out(b),default,0);
                var o=Out((a+b)/2);
                if(r1>.001f)Triangle(k,k+1,k+2,o);
                if(r0>.001f)Triangle(k,k+2,k+3,o);
            }
        }
        var (top,wide)=profile[^1];
        for(int i=0;i<sides && wide>.001f;i++)
        {
            float a=i*2*PI/sides,b=(i+1)*2*PI/sides;
            Tri(foot+turn*new Vector3(0,top,0),foot+turn*new Vector3(Cos(a)*wide,top,Sin(a)*wide),foot+turn*new Vector3(Cos(b)*wide,top,Sin(b)*wide),turn*Vector3.up);
        }
    }

    // A wall standing on y with a pointed opening through it. Front faces -z.
    public void Arch(float x,float y,float z,float width,float height,float depth,float half,float spring,float rise,int steps=9)
    {
        float Top(float u)=>spring+rise*Pow(1-Pow(Abs(u)/half,1.7f),.62f);
        float front=z-depth/2,back=z+depth/2;
        foreach(int s in new[]{-1,1})
        {
            Quad(new(x+s*half,y,front),new(x+s*half,y+height,front),new(x+s*width/2,y+height,front),new(x+s*width/2,y,front),Vector3.back);
            Quad(new(x+s*width/2,y,front),new(x+s*width/2,y+height,front),new(x+s*width/2,y+height,back),new(x+s*width/2,y,back),Vector3.right*s);
            Quad(new(x+s*half,y,front),new(x+s*half,y+spring,front),new(x+s*half,y+spring,back),new(x+s*half,y,back),Vector3.left*s);
        }
        for(int i=0;i<2*steps;i++)
        {
            float a=half*(i/(float)steps-1),b=half*((i+1)/(float)steps-1),ya=y+Top(a),yb=y+Top(b);
            Quad(new(x+a,ya,front),new(x+a,y+height,front),new(x+b,y+height,front),new(x+b,yb,front),Vector3.back);
            Quad(new(x+a,ya,front),new(x+b,yb,front),new(x+b,yb,back),new(x+a,ya,back),Vector3.down);
            // A raised moulding follows the opening.
            const float lip=.24f,proud=.13f;
            Vector3 Outer(float u,float v)=>new(x+u*(1+lip/half),v+lip*(1-Abs(u)/half*.4f),front-proud);
            var oa=Outer(a,ya);var ob=Outer(b,yb);
            Quad(new(x+a,ya,front-proud),oa,ob,new(x+b,yb,front-proud),Vector3.back);
            Quad(oa,oa+Vector3.forward*proud,ob+Vector3.forward*proud,ob,Vector3.up+Vector3.right*a);
            Quad(new(x+a,ya,front-proud),new(x+b,yb,front-proud),new(x+b,yb,front),new(x+a,ya,front),Vector3.down);
        }
        Quad(new(x-width/2,y+height,front),new(x-width/2,y+height,back),new(x+width/2,y+height,back),new(x+width/2,y+height,front),Vector3.up);
    }

    // Overlapping slates up one slope. along runs with the eaves, up runs to the ridge.
    public void Slates(Vector3 corner,Vector3 along,Vector3 up,int courses,Func<float,Vector2> span=null)
    {
        float wide=along.magnitude,high=up.magnitude,row=high/courses;
        var right=along/wide;var rise=up/high;var normal=Vector3.Cross(right,rise).normalized;
        if(normal.y<0)normal=-normal;
        var saved=Tint;
        for(int j=0;j<courses;j++)
        {
            var limit=span==null?new Vector2(0,wide):span((j+.5f)/courses);
            float x=limit.x;
            while(x<limit.y-.05f)
            {
                float w=Min(R.Range(.34f,.62f),limit.y-x);
                if(limit.y-x-w<.2f)w=limit.y-x;
                var turn=Quaternion.LookRotation(rise,normal)*Quaternion.Euler(-7+R.Range(-1.5f,1.5f),R.Range(-1.4f,1.4f),0);
                float tone=R.Range(.66f,1.02f);
                Tint=new Color(saved.r*tone,saved.g*tone,saved.b*tone,saved.a);
                Box(corner+right*(x+w/2)+rise*(row*(j+.5f)+R.Range(-.03f,.03f))+normal*.05f,new Vector3(w-.025f,.085f,row*1.3f),turn,.02f);
                x+=w;
            }
        }
        Tint=saved;
    }

    // A bent limb. Its grain runs with it: UVs are metres around and along.
    public void Limb(IReadOnlyList<Vector3> path,Func<float,float> radius,int sides,float ridges=0,float twist=0)
    {
        int first=p.Count;float run=0;
        var side=Vector3.Cross(path[1]-path[0],Vector3.forward).normalized;
        if(side.sqrMagnitude<.1f)side=Vector3.right;
        for(int j=0;j<path.Count;j++)
        {
            var along=(path[Min(j+1,path.Count-1)]-path[Max(j-1,0)]).normalized;
            side=Vector3.ProjectOnPlane(side,along).normalized;
            var other=Vector3.Cross(along,side);
            if(j>0)run+=(path[j]-path[j-1]).magnitude;
            float s=j/(path.Count-1f),r=radius(s);
            for(int i=0;i<=sides;i++)
            {
                float a=i*2*PI/sides,wave=ridges*Sin(5*a+twist*run)+ridges*.5f*Sin(3*a-twist*.7f*run+1);
                float slope=ridges*5*Cos(5*a+twist*run)+ridges*1.5f*Cos(3*a-twist*.7f*run+1);
                var o=side*Cos(a)+other*Sin(a);var tangent=-side*Sin(a)+other*Cos(a);
                Point(path[j]+o*(r*(1+wave)),(o-tangent*slope).normalized,new(i/(float)sides*Max(.5f,Round(2*PI*r*2)/2),run),2);
            }
        }
        for(int j=0;j+1<path.Count;j++)for(int i=0;i<sides;i++)
        {
            int k=first+j*(sides+1)+i;
            var o=n[k]+n[k+1]+n[k+sides+1];
            Face(k,k+sides+1,k+1,o);Face(k+1,k+sides+1,k+sides+2,o);
        }
    }
    void Face(int a,int b,int d,Vector3 outward)
    {
        if(Vector3.Dot(Vector3.Cross(p[b]-p[a],p[d]-p[a]),outward)<0)(b,d)=(d,b);
        t.Add(a);t.Add(b);t.Add(d);
    }

    // One shard: six sides and an off-centre point. R is height, G its own shade.
    public void Shard(Vector3 foot,Quaternion turn,float r,float h,float tone)
    {
        const int sides=6;
        var tip=foot+turn*new Vector3(R.Range(-.25f,.25f)*r,h,R.Range(-.25f,.25f)*r);
        float cut=R.Range(.62f,.74f);
        for(int i=0;i<sides;i++)
        {
            float a=i*2*PI/sides,b=(i+1)*2*PI/sides;
            Vector3 Ring(float q,float s,float y)=>foot+turn*new Vector3(Cos(q)*r*s,y*h,Sin(q)*r*s);
            Vector3 a0=Ring(a,.72f,0),b0=Ring(b,.72f,0),a1=Ring(a,1,cut),b1=Ring(b,1,cut);
            var o=turn*new Vector3(Cos((a+b)/2),0,Sin((a+b)/2));
            var flat=Vector3.Cross(a1-a0,b0-a0).normalized;if(Vector3.Dot(flat,o)<0)flat=-flat;
            int k=p.Count;
            Color C(float y)=>new(y,tone,0,1);
            Point(a0,flat,new(0,0),0,C(0));Point(a1,flat,new(0,1),0,C(cut));Point(b1,flat,new(1,1),0,C(cut));Point(b0,flat,new(1,0),0,C(0));
            Triangle(k,k+1,k+2,flat);Triangle(k,k+2,k+3,flat);
            var cap=Vector3.Cross(tip-a1,b1-a1).normalized;if(Vector3.Dot(cap,o+turn*Vector3.up)<0)cap=-cap;
            k=p.Count;
            Point(a1,cap,new(0,0),0,C(cut));Point(tip,cap,new(.5f,1),0,C(1));Point(b1,cap,new(1,0),0,C(cut));
            Triangle(k,k+1,k+2,cap);
        }
    }

    // Gives a painted cut-out real thickness: its own picture in front, stone around the edge.
    public void Carve(Texture2D art,RectInt cell,float depth,float dots=32)
    {
        bool Full(int x,int y)=>x>=0 && y>=0 && x<cell.width && y<cell.height && art.GetPixel(cell.x+x,cell.y+y).a>.5f;
        Vector3 Slope(int x,int y)
        {
            var g=Vector3.zero;
            for(int j=-3;j<=3;j++)for(int i=-3;i<=3;i++)if(!Full(x+i,y+j))g+=new Vector3(i,j,0)/(1f+i*i+j*j);
            return g.sqrMagnitude<.0001f?Vector3.up:g.normalized;
        }
        float X(int x)=>(x-cell.width/2f)/dots;float Y(int y)=>y/dots;
        float front=-depth/2,back=depth/2,round=.05f;
        for(int y=0;y<cell.height;y++)
            for(int x=0;x<cell.width;x++)
            {
                if(!Full(x,y))continue;
                if(!Full(x-1,y))
                {
                    int e=x;while(Full(e+1,y))e++;
                    var r=Rect.MinMaxRect((cell.x+x)/(float)art.width,(cell.y+y)/(float)art.height,(cell.x+e+1)/(float)art.width,(cell.y+y+1)/(float)art.height);
                    Quad(new(X(x),Y(y),front),new(X(x),Y(y+1),front),new(X(e+1),Y(y+1),front),new(X(e+1),Y(y),front),Vector3.back,r,1);
                }
                void Edge(Vector3 a,Vector3 b,Vector3 o)
                {
                    var s=Slope(x,y);if(Vector3.Dot(s,o)<.05f)s=o;
                    var d=Vector3.forward*(back-front);
                    int k=p.Count;
                    var soft=(s+Vector3.back*.5f).normalized;var lip=Vector3.forward*round;
                    Point(a,soft,default,0);Point(b,soft,default,0);Point(b+lip,s,default,0);Point(a+lip,s,default,0);
                    Triangle(k,k+1,k+2,o);Triangle(k,k+2,k+3,o);
                    Point(a+d,s,default,0);Point(b+d,s,default,0);
                    Triangle(k+3,k+2,k+5,o);Triangle(k+3,k+5,k+4,o);
                }
                if(!Full(x-1,y))Edge(new(X(x),Y(y),front),new(X(x),Y(y+1),front),Vector3.left);
                if(!Full(x+1,y))Edge(new(X(x+1),Y(y),front),new(X(x+1),Y(y+1),front),Vector3.right);
                if(!Full(x,y+1))Edge(new(X(x),Y(y+1),front),new(X(x+1),Y(y+1),front),Vector3.up);
            }
    }

    // A ready mesh, such as a rock from the kit.
    public void Copy(Mesh source,Matrix4x4 place)
    {
        var v=source.vertices;var normals=source.normals;var indices=source.triangles;int k=p.Count;
        for(int i=0;i<v.Length;i++)Point(place.MultiplyPoint3x4(v[i]),place.inverse.transpose.MultiplyVector(normals[i]),default,0);
        foreach(int i in indices)t.Add(k+i);
    }

    public static Texture2D Read(string file)
    {
        var art=new Texture2D(2,2,TextureFormat.RGBA32,false);
        art.LoadImage(File.ReadAllBytes(file));
        return art;
    }
    public Mesh Mesh()
    {
        var m=new Mesh{indexFormat=IndexFormat.UInt32};
        m.SetVertices(p);m.SetNormals(n);m.SetUVs(0,uv);m.SetUVs(1,kind);m.SetColors(c);m.SetTriangles(t,0);
        m.RecalculateBounds();
        return m;
    }
}
}
