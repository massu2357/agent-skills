using System;
using System.Collections.Generic;
using HD2DKit;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;
using R=UnityEngine.Random;

namespace FIELDNAME.Making
{
// Meshes, materials and the little helpers everything else is drawn with.
public sealed partial class Maker
{
    readonly List<(Renderer r,string art,int mode)> shown=new(); // what the water mirrors
    readonly List<Vector4> lamps=new();
    readonly List<Color> lampColours=new();
    static readonly List<Vector3> pressed=new(); // x, z, radius of the shade around each foot
    static List<Vector3> near_; // the few that matter to the piece of ground being drawn
    readonly List<(Vector3 at,float wide,float high)> blazes=new(); // living flames, see Flame.shader
    readonly List<(Vector3 at,float size)> potted=new();
    readonly List<Vector3> lanterns=new();
    void Show(Renderer r,string art,int mode)=>shown.Add((r,art,mode));
    static float Contact(float x,float z)
    {
        float v=1;
        foreach(var f in near_??pressed)
        {
            float dx=x-f.x,dz=z-f.y,far=f.z*1.9f;
            if(Abs(dx)>far || Abs(dz)>far)continue;
            v*=Lerp(.42f,1,Ease(f.z*.7f,far,Sqrt(dx*dx+dz*dz)));
        }
        return v;
    }
    static Material Stone(string key,string map,Color tint,float moss,float rim=.35f,string art=null,float grey=0,float tile=4)
    {
        var m=new Material(Shader.Find("FIELDNAME/Stone"));
        m.SetTexture("_Map",Tex(map));m.SetColor("_Tint",tint);m.SetFloat("_Moss",moss);m.SetFloat("_Rim",rim);m.SetFloat("_Grey",grey);m.SetFloat("_Tile",tile);
        if(art!=null)m.SetTexture("_Art",Tex(art));
        return Save(m,key);
    }
    static Material Lay(string key,string map,Color tint,float rim=.4f,float grey=0,float moss=0,float tile=4)
    {
        var m=Stone(key,map,tint,moss,rim,null,grey,tile);
        m.SetFloat("_WaterLevel",-60);EditorUtility.SetDirty(m);
        return m;
    }
    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    struct Corner{public Vector3 at;public uint normal;public ushort r,g,b,a,u,v,s,t;}
    static Mesh Packed(Mesh m)
    {
        var p=m.vertices;var n=m.normals;var c=m.colors;var uv=m.uv;var uw=m.uv2;
        var all=new Corner[p.Length];
        uint Byte(float v)=>(uint)(byte)(sbyte)RoundToInt(Clamp(v,-1,1)*127);
        for(int i=0;i<p.Length;i++)
        {
            var o=n.Length>0?n[i]:Vector3.up;var q=c.Length>0?c[i]:Color.white;var a=uv.Length>0?uv[i]:Vector2.zero;var b=uw.Length>0?uw[i]:Vector2.zero;
            all[i]=new Corner{at=p[i],normal=Byte(o.x)|Byte(o.y)<<8|Byte(o.z)<<16,r=FloatToHalf(q.r),g=FloatToHalf(q.g),b=FloatToHalf(q.b),a=FloatToHalf(q.a),u=FloatToHalf(a.x),v=FloatToHalf(a.y),s=FloatToHalf(b.x),t=FloatToHalf(b.y)};
        }
        var mesh=new Mesh();
        mesh.SetVertexBufferParams(all.Length,new VertexAttributeDescriptor(VertexAttribute.Position,VertexAttributeFormat.Float32,3),new VertexAttributeDescriptor(VertexAttribute.Normal,VertexAttributeFormat.SNorm8,4),
            new VertexAttributeDescriptor(VertexAttribute.Color,VertexAttributeFormat.Float16,4),new VertexAttributeDescriptor(VertexAttribute.TexCoord0,VertexAttributeFormat.Float16,2),new VertexAttributeDescriptor(VertexAttribute.TexCoord1,VertexAttributeFormat.Float16,2));
        mesh.SetVertexBufferData(all,0,0,all.Length);
        mesh.indexFormat=all.Length>65000?IndexFormat.UInt32:IndexFormat.UInt16;
        mesh.SetTriangles(m.triangles,0,false);
        mesh.bounds=m.bounds;
        return mesh;
    }
    static T Save<T>(T source,string key) where T:Object
    {
        if(source is Mesh shape)return (T)(Object)Keep(shape,key);
        string path=Output+key+".mat";
        source.name=key;
        var old=AssetDatabase.LoadAssetAtPath<T>(path);
        if(!old){AssetDatabase.CreateAsset(source,path);return source;}
        EditorUtility.CopySerialized(source,old);
        EditorUtility.SetDirty(old);
        Object.DestroyImmediate(source);
        return old;
    }
    MeshRenderer Draw(string name,Mesh mesh,Material mat,bool shadows=false)
    {
        var g=new GameObject(name);
        g.transform.SetParent(root,false);
        g.AddComponent<MeshFilter>().sharedMesh=Save(mesh,name);
        var r=g.AddComponent<MeshRenderer>();
        r.sharedMaterial=mat;
        r.shadowCastingMode=shadows?ShadowCastingMode.On:ShadowCastingMode.Off;
        return r;
    }
    sealed class Cards
    {
        readonly List<Vector3> p=new();readonly List<Vector2> uv=new(),up=new();readonly List<Color> c=new();readonly List<int> t=new();
        public Func<float,float,bool> Skip; // leaves a place empty without disturbing the rest
        public int Count=>p.Count/4;
        // rect is the piece of the picture in 0..1
        public void Add(Vector3 at,float w,float h,Rect rect,Color tint,float lean=0,float turn=0,bool mirror=false)
        {
            if(Skip!=null && Skip(at.x,at.z))return;
            int n=p.Count;
            var side=new Vector3(w*.5f,0,turn);var top=new Vector3(lean,h,0);
            p.Add(at-side);p.Add(at-side+top);p.Add(at+side+top);p.Add(at+side);
            float a=mirror?rect.xMax:rect.xMin,b=mirror?rect.xMin:rect.xMax;
            uv.Add(new(a,rect.yMin));uv.Add(new(a,rect.yMax));uv.Add(new(b,rect.yMax));uv.Add(new(b,rect.yMin));
            up.Add(Vector2.zero);up.Add(Vector2.right);up.Add(Vector2.right);up.Add(Vector2.zero);
            for(int i=0;i<4;i++)c.Add(tint);
            t.AddRange(new[]{n,n+1,n+2,n+2,n+3,n});
        }
        public Mesh Mesh()
        {
            var m=new Mesh{indexFormat=IndexFormat.UInt32};
            m.SetVertices(p);m.SetUVs(0,uv);m.SetUVs(1,up);m.SetColors(c);m.SetTriangles(t,0);
            m.RecalculateNormals();
            var b=m.bounds;b.Expand(.5f);m.bounds=b;
            return m;
        }
    }
    static Material Leaves(string key,string art,Color tint,float grey,float wind,float lift,float petal=0)
    {
        var m=new Material(Shader.Find("FIELDNAME/Plants"));
        m.SetTexture("_Map",Tex(art));m.SetColor("_Tint",tint);m.SetFloat("_Grey",grey);m.SetFloat("_Wind",wind);m.SetFloat("_Lift",lift);m.SetFloat("_Petal",petal);
        return Save(m,key);
    }
    static Rect Lily(int kind)=>kind switch{0=>new(0,0,32/128f,36/64f),1=>new(36/128f,0,32/128f,36/64f),_=>new(72/128f,0,48/128f,54/64f)};
    void Lantern(Solid s,float x,float y,float z)
    {
        s.Box(x,y,z,.46f,.10f,.46f,.02f);
        foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})s.Box(x+i*.17f,y+.1f,z+j*.17f,.07f,.36f,.07f,.01f);
        s.Box(x,y+.46f,z,.54f,.09f,.54f,.03f);s.Box(x,y+.55f,z,.34f,.12f,.34f,.05f);s.Box(x,y+.67f,z,.12f,.14f,.12f,.03f);
        var at=s.At.MultiplyPoint3x4(new Vector3(x,y+.28f,z));
        lanterns.Add(at);
        lamps.Add(new Vector4(at.x,at.y,at.z,5.2f));lampColours.Add(new Color(2.7f,1.55f,.70f));
    }
    static Mesh Trees(List<(Vector2 at,int seed,float size)> trees,System.Func<float,float,float> ground)
    {
        var s=new Solid();
        var keep=R.state;
        foreach(var (at,seed,size) in trees)
        {
            R.InitState(seed*977);
            s.At=Matrix4x4.TRS(new Vector3(at.x,ground(at.x,at.y)-.15f,at.y),Quaternion.identity,Vector3.one*size);
            s.Tint=Color.white;s.Floor=0;s.Shade=.5f;s.Fade=1.2f;
            float sway=R.value<.5f?-1:1,high=R.Range(2.5f,3.1f);
            var trunk=new List<Vector3>();
            for(int i=0;i<=12;i++)
            {
                float v=i/12f;
                trunk.Add(new Vector3(sway*(.55f*Sin(v*3.6f)-.1f*v),v*high,.22f*Sin(v*4+seed)));
            }
            s.Limb(trunk,v=>Lerp(.60f,.40f,v)+.42f*Pow(1-v,6),18,.11f,1.6f);
            for(int i=0;i<7;i++) // roots grip the ground
            {
                float a=(i+R.Range(-.25f,.25f))*2*PI/7,l=R.Range(1.0f,1.7f);
                var path=new List<Vector3>();
                for(int j=0;j<=6;j++){float v=j/6f;path.Add(new Vector3(Cos(a+.4f*v*sway)*(.35f+l*v),.62f*Pow(1-v,2.2f)+.10f-.16f*v,Sin(a+.4f*v*sway)*(.35f+l*v)));}
                s.Limb(path,v=>Lerp(.27f,.05f,v),8,.06f,2);
            }
            s.Floor=float.NegativeInfinity;
            int boughs=R.Range(4,6);
            for(int i=0;i<boughs;i++)
            {
                float spread=Lerp(-1.15f,1.15f,(i+R.Range(.2f,.8f))/boughs);
                Grow(s,trunk[^1]-Vector3.up*(.25f+.12f*Abs(spread)*3),new Vector3(Sin(spread),Cos(spread)*.8f+.12f,R.Range(-.42f,.42f)).normalized,R.Range(2.1f,2.8f),R.Range(.24f,.33f),0);
            }
        }
        R.state=keep;
        return s.Mesh();
    }
    static void Grow(Solid s,Vector3 from,Vector3 way,float length,float r,int depth)
    {
        int parts=depth==0?9:depth==1?6:4;
        var path=new List<Vector3>{from};
        var at=from;var go=way;
        var bend=new Vector3(R.Range(-.5f,.5f),R.Range(-.12f,.34f),R.Range(-.3f,.3f));
        for(int i=1;i<=parts;i++)
        {
            go=(go+bend*(1.5f/parts)+R.insideUnitSphere*.16f).normalized;
            at+=go*(length/parts);path.Add(at);
        }
        float tip=depth>=3?.014f:r*.45f;
        s.Limb(path,v=>Lerp(r,tip,v),depth==0?9:depth==1?6:4,depth==0?.06f:0,2);
        if(depth>=3)return;
        int twigs=depth==0?5:depth==1?4:3;
        for(int i=0;i<twigs;i++)
        {
            float v=Lerp(.35f,1,(i+R.value*.6f)/(twigs-.4f));
            int k=Clamp(RoundToInt(v*parts),1,parts);
            var dir=(path[k]-path[k-1]).normalized;
            float open=(i%2==0?1:-1)*R.Range(24f,58f);
            var next=Quaternion.AngleAxis(open,Vector3.forward)*Quaternion.AngleAxis(R.Range(-32f,32f),Vector3.up)*dir;
            next.y=next.y*.85f+.12f;
            Grow(s,path[k],next.normalized,length*R.Range(.42f,.62f),Lerp(r,tip,k/(float)parts)*.78f,depth+1);
        }
    }
    void Stand(Kit kit,string name)
    {
        Draw(name+" stone",kit.stone.Mesh(),Lay("Kit stone","Ashlar",new Color(.78f,.77f,.82f),.5f,.35f),true);
        Draw(name+" wood",kit.wood.Mesh(),Lay("Weathered wood","Soil",new Color(.52f,.37f,.33f),.5f,.95f),true);
        Draw(name+" gold",kit.gold.Mesh(),Lay("Kit gold","Soil",new Color(1.55f,1.05f,.42f),1.4f,1),true);
        Draw(name+" cloth",kit.cloth.Mesh(),Lay("Kit cloth","Weave",new Color(1.12f,1.12f,1.12f),.35f,1),true);
        Draw(name+" bones",kit.bone.Mesh(),Lay("Kit bones","Soil",new Color(2.5f,2.35f,2.1f),.4f,1),true);
        Draw(name+" crystals",kit.gems.Mesh(),Save(new Material(Shader.Find("FIELDNAME/Crystal")),"Crystal"),true);
        void Extra(string part,Solid s,Color colour)
        {
            if(s.Triangles==0)return;
            var m=new Material(Shader.Find("Universal Render Pipeline/Unlit"));m.SetColor("_BaseColor",colour);
            Draw(name+" "+part,s.Mesh(),Save(m,"Kit "+part));
        }
        if(kit.glow.Triangles>0)Draw(name+" glow",kit.glow.Mesh(),Lay("Kit glow","Soil",new Color(.55f,3.0f,3.3f),1.3f,1));Extra("dark",kit.dark,new Color(.004f,.004f,.008f));
        var fire=new Material(Shader.Find("Universal Render Pipeline/Unlit"));
        fire.SetColor("_BaseColor",new Color(6.2f,3.0f,1.0f));
        var tongues=new Solid();
        foreach(var (at,size) in kit.flames)
            for(int i=0;i<3;i++)
                tongues.Turned(at+new Vector3((i-1)*.085f*size,0,(i==1?-.04f:.03f)*size),Quaternion.Euler(R.Range(-6f,6f),0,(1-i)*9),new[]{(0f,.05f*size),(.09f*size,.12f*size),(.22f*size,.09f*size),((i==1?.52f:.36f)*size,.0f)},6);
        if(kit.fabric.Triangles>0){var m=Stone("Kit fabric","Soil",Color.white,0,.2f,"Fabric");m.SetFloat("_WaterLevel",-60);EditorUtility.SetDirty(m);Draw(name+" fabric",kit.fabric.Mesh(),m);}
        Extra("embers",kit.ember,new Color(5.2f,1.25f,.22f));Extra("paper",kit.paper,new Color(3.3f,1.75f,.62f));
        Draw(name+" flames",tongues.Mesh(),Save(fire,"Kit flames"));
    }
}
}
