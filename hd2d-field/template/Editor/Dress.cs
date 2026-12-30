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
// Trees, rock, ground, water, plants and air. How much of each there is comes from the kinds in plan.json.
public sealed partial class Maker
{
    const float Tile=64; // plants and rocks are cut into squares, so that only what the camera sees is drawn
    IEnumerable<Rect> Tiles()
    {
        for(float z=South;z<sheet.bounds[3];z+=Tile)for(float x=West;x<sheet.bounds[2];x+=Tile)
        {
            bool any=false;for(float b=0;b<=Tile && !any;b+=8)for(float a=0;a<=Tile && !any;a+=8)any=Out(x+a,z+b)<24;
            if(any)yield return new Rect(x,z,Min(Tile,sheet.bounds[2]-x),Min(Tile,sheet.bounds[3]-z));
        }
    }
    bool Free(float x,float z){foreach(var o in hero.terrain.obstacles)if((o.x-x)*(o.x-x)+(o.y-z)*(o.y-z)<o.z*o.z*.7f)return false;return true;}

    // ---- trees share six meshes ------------------------------------------------------------------------------
    void Trees()
    {
        R.InitState(3571);var wood=new List<(Vector2 at,int shape,float size,float turn)>();
        foreach(var t in Tiles())for(int i=0;i<1700;i++)
        {
            float x=R.Range(t.xMin,t.xMax),z=R.Range(t.yMin,t.yMax),d=Wild(x,z,out _,out var land);
            float gap=d<6?3.1f:4.6f;
            if(land.Rock || d<(land.water=="around"?9:land.ground=="camp"?4:2.2f) || d>17 || Pool(x,z)<1.6f || R.value>land.trees || !Free(x,z) || Hides(x,z) || wood.Exists(o=>(o.at-new Vector2(x,z)).magnitude<gap/Max(.35f,land.trees)*.6f+gap*.4f))continue;
            wood.Add((new Vector2(x,z),i%6,R.Range(.85f,1.35f),R.Range(0,360f)));pressed.Add(new Vector3(x,z,1.5f));hero.terrain.obstacles.Add(new Vector3(x,z,.7f));
        }
        var bark=Lay("Bark","Bark",new Color(.95f,.92f,1.05f),.6f,.3f,0,2);var shapes=new Mesh[6];
        for(int i=0;i<6;i++)shapes[i]=Save(Trees(new List<(Vector2,int,float)>{(Vector2.zero,new[]{3,8,14,31,42,47}[i],1)},(x,z)=>0),"Tree "+i);
        var group=new GameObject("Trees").transform;group.SetParent(root,false);
        foreach(var t in wood)
        {
            var g=new GameObject("Tree");g.transform.SetParent(group,false);
            g.transform.SetPositionAndRotation(new Vector3(t.at.x,Height(t.at.x,t.at.y),t.at.y),Quaternion.Euler(0,t.turn,0));g.transform.localScale=Vector3.one*t.size;
            g.AddComponent<MeshFilter>().sharedMesh=shapes[t.shape];var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=bark;
            if(Pools.Length>0 && Array.Exists(Pools,p=>(p.at-t.at).magnitude<Max(p.x,p.z)+14))Show(r,"Bark",2);
        }
        Debug.Log("Trees: "+wood.Count);
    }

    // ---- rock ------------------------------------------------------------------------------------------------
    void Rocks()
    {
        R.InitState(6113);int n=0;
        var library=JsonUtility.FromJson<QuarryLibrary>(AssetDatabase.LoadAssetAtPath<TextAsset>("Packages/KITPACKAGE/Art/Nature/Quarry.json").text);
        var stone=Lay("Rocks","Rock",new Color(.78f,.82f,1.02f),.4f,.9f,.85f);var cliff=Lay("Cliffs","Rock",Paint(sheet.light.rock)*1.2f,.45f,.9f,.18f);
        foreach(var t in Tiles())
        {
            var s=new Solid();var k=Outdoors();
            for(int i=0;i<900;i++)
            {
                float x=R.Range(t.xMin,t.xMax),z=R.Range(t.yMin,t.yMax),d=Wild(x,z,out _,out var land);
                // Twigs and pebbles underfoot. They block nothing, and take the emptiness off a wide way.
                if(d<.8f && Pool(x,z)>.6f && land.water!="over" && R.value<land.litter*.6f && PerlinNoise(x*.4f+8,z*.4f)>.42f)
                {
                    float tone=R.Range(.45f,.9f);
                    if(!land.Rock && R.value<.6f){float a=R.value*PI,l=R.Range(.2f,.6f);var o=new Vector3(Cos(a),0,Sin(a))*l;var p=k.On(x,z,.03f);k.wood.Tint=new Color(tone*.7f,tone*.7f,tone*.8f,1);k.Bough(p-o,p+o+Vector3.up*R.Range(0,.12f),R.Range(.02f,.05f),.03f,.4f,4);}
                    else{float size=R.Range(.07f,.24f);k.stone.Tint=new Color(tone+.15f,tone+.15f,tone+.18f,1);k.stone.Box(k.On(x,z,size*.15f),new Vector3(size*R.Range(.9f,1.5f),size*.7f,size),R.rotation,size*.2f);}
                    continue;
                }
                if(d<.35f || d>5 || land.water!="none" || R.value>land.boulders*.5f || Pool(x,z)<.2f || !Free(x,z) || PerlinNoise(x*.2f,z*.2f)<.42f)continue;
                bool near=Hides(x,z,4);float big=near?R.Range(.5f,.85f):R.Range(.5f,1.9f);
                var mesh=library.models[R.Range(0,library.models.Length)].Build(Vector3.one);var b=mesh.bounds;float y=Height(x,z)-big*.14f,shade=R.Range(.75f,1.1f);
                s.Floor=y;s.Shade=.5f;s.Fade=big*.4f;s.Tint=new Color(shade,shade,shade,1);
                s.Copy(mesh,Matrix4x4.Translate(new Vector3(x,y,z))*Matrix4x4.Rotate(Quaternion.Euler(0,R.Range(0,360f),0))*Matrix4x4.Scale(new Vector3(big/b.size.x,big*(near?.5f:.75f)/b.size.y,big*.85f/b.size.z))*Matrix4x4.Translate(new Vector3(-b.center.x,-b.min.y,-b.center.z)));
                Object.DestroyImmediate(mesh);pressed.Add(new Vector3(x,z,big*.55f));hero.terrain.obstacles.Add(new Vector3(x,z,big*.40f));
            }
            string at=$"{n++}";
            if(s.Triangles>0)Draw("Rocks "+at,s.Mesh(),stone,true);
            if(k.stone.Triangles+k.wood.Triangles>0)Stand(k,"Litter "+at);
            var c=Crags(t);if(c.Triangles>0)Draw("Cliffs "+at,c.Mesh(),cliff,true);
        }
    }
    // Cliffs grow from every closed metre next to rocky ground. None may hide a way that lies behind it.
    Solid Crags(Rect t)
    {
        var s=new Solid();
        for(int z=CeilToInt(t.yMin);z<t.yMax;z++)for(int x=CeilToInt(t.xMin);x<t.xMax;x++)
        {
            float d=Wild(x,z,out float h,out var land);
            if(!land.Rock || d<-.15f || d>8.5f || Pool(x,z)<1)continue;
            float cap=99,below=h;
            for(int gap=1;gap<=13;gap++)if(Open(x,z+gap)){cap=Level(x,z+gap)+.30f+.44f*(gap-1);break;}
            for(int gap=1;gap<=7;gap++)if(Open(x,z-gap)){below=Min(below,Level(x,z-gap));break;}
            if(hero.terrain.obstacles.Exists(o=>(o.x-x)*(o.x-x)+(o.y-z)*(o.y-z)<(o.z+.75f)*(o.z+.75f)))continue; // room for what stands here
            float tall=Lerp(2.4f,6.2f,Ease(.25f,.75f,PerlinNoise(x*.27f+5,z*.27f+9)))*Lerp(.72f,1.1f,Ease(0,4,d)),top=Min(h+tall,cap),low=below-1.4f;
            if(top-low<.5f)top=low+.5f;
            s.Floor=below;s.Shade=.45f;s.Fade=1.4f;
            for(int i=d<1.6f?2:1;i>0;i--)
            {
                float tone=R.Range(.82f,1.1f)*Lerp(1,.7f,Ease(2,6,d));s.Tint=new Color(tone,tone,tone,1);
                float w=R.Range(1.15f,1.65f),hh=(top-low)*(i==2?R.Range(.35f,.7f):1);
                s.Box(new Vector3(x+R.Range(-.18f,.18f),low+hh/2,z+(i==2?-.34f:R.Range(0,.15f))),new Vector3(w,hh,w*.95f),Quaternion.Euler(R.Range(-7f,7f),R.Range(-28f,28f),R.Range(-7f,7f)),.17f);
            }
        }
        s.Floor=float.NegativeInfinity;return s;
    }

    // ---- ground and water ------------------------------------------------------------------------------------
    void Ground()
    {
        var mat=new Material(Shader.Find("FIELDNAME/Shore"));foreach(var n in new[]{"Turf","Salt","Soil","Rock"})mat.SetTexture("_"+n,Tex(n));
        mat.SetColor("_TurfTint",Paint(sheet.light.turf));mat.SetColor("_SoilTint",Paint(sheet.light.soil));mat.SetColor("_RockTint",Paint(sheet.light.rock));mat=Save(mat,"Shore");
        const int res=90;const float size=40;int count=0;
        for(float z0=South-20;z0<sheet.bounds[3]+20;z0+=size)for(float x0=West-20;x0<sheet.bounds[2]+20;x0+=size)
        {
            if(Out(x0+size/2,z0+size/2)>size*.75f+16)continue; // nobody can see it
            var box=new Rect(x0-8,z0-8,size+16,size+16);near_=pressed.FindAll(f=>box.Contains(new Vector2(f.x,f.y)));
            var p=new Vector3[(res+1)*(res+1)];var n=new Vector3[p.Length];var c=new Color[p.Length];var rest=new Vector2[p.Length];var t=new List<int>();
            for(int j=0;j<=res;j++)for(int i=0;i<=res;i++)
            {
                int k=j*(res+1)+i;float x=x0+size*i/res,z=z0+size*j/res;
                p[k]=new Vector3(x,Height(x,z),z);
                n[k]=new Vector3(Height(x-.3f,z)-Height(x+.3f,z),.6f,Height(x,z-.3f)-Height(x,z+.3f)).normalized;
                float d=Wild(x,z,out _,out var land);
                c[k]=new Color(trodden*(1-Ease(-1.2f,1.6f,d)),glowing*Ease(3,-2,d),craggy*(1-Ease(20,34,d)),Contact(x,z));
                rest[k]=new Vector2(resting*(1-Ease(-1.5f,2.5f,d)),Min(FromFire(x,z),60));
                if(i<res && j<res)t.AddRange(new[]{k,k+res+1,k+1,k+1,k+res+1,k+res+2});
            }
            near_=null;Draw($"Ground {count++}",new Mesh{indexFormat=IndexFormat.UInt32,vertices=p,normals=n,colors=c,uv=rest,triangles=t.ToArray()},mat);
        }
    }

    MirrorWater Water()
    {
        var p=new List<Vector3>();var c=new List<Color>();var t=new List<int>();
        foreach(var pool in Pools)
        {
            const int around=48,across=6;int first=p.Count;
            for(int j=0;j<=across;j++)for(int i=0;i<=around;i++)
            {
                float a=i*2*PI/around,r=(1+.10f*Sin(3*a+1)+.05f*Sin(7*a)+.32f)*j/across;
                p.Add(new Vector3(pool.at.x+Cos(a)*pool.x*r,0,pool.at.y+Sin(a)*pool.z*r));c.Add(new Color(Clamp01((1-(float)j/across)*1.4f),0,0,1));
                if(i==around || j==across)continue;
                int k=first+j*(around+1)+i;t.AddRange(new[]{k,k+1,k+around+1,k+1,k+around+2,k+around+1});
            }
        }
        // Marshes and flooded floors, on a grid of half metres.
        int w=RoundToInt((sheet.bounds[2]-West)*2),h=RoundToInt((sheet.bounds[3]-South)*2);
        if(Array.Exists(sheet.kinds,k=>k.water!="none"))
        {
            var at=new int[(w+1)*(h+1)];
            for(int j=0;j<=h;j++)for(int i=0;i<=w;i++)
            {
                float x=West+i*.5f,z=South+j*.5f,wet=Wet(x,z);at[j*(w+1)+i]=-1;if(wet<-.8f)continue;
                at[j*(w+1)+i]=p.Count;p.Add(new Vector3(x,0,z));c.Add(new Color(Clamp01(wet/2.2f),0,0,1));
            }
            for(int j=0;j<h;j++)for(int i=0;i<w;i++){int a=at[j*(w+1)+i],b=at[j*(w+1)+i+1],d=at[(j+1)*(w+1)+i],e=at[(j+1)*(w+1)+i+1];if(a>=0 && b>=0 && d>=0 && e>=0)t.AddRange(new[]{a,b,d,b,e,d});}
        }
        GameObject go;
        if(p.Count==0){go=new GameObject("Water");go.transform.SetParent(root,false);}
        else
        {
            var mesh=new Mesh{indexFormat=IndexFormat.UInt32};mesh.SetVertices(p);mesh.SetColors(c);mesh.SetTriangles(t,0);mesh.RecalculateNormals();
            if(mesh.normals[t[0]].y<0){t.Reverse();mesh.SetTriangles(t,0);mesh.RecalculateNormals();}
            var mat=new Material(Shader.Find("FIELDNAME/Mere"));mat.SetTexture("_Salt",Tex("Salt"));go=Draw("Water",mesh,Save(mat,"Mere")).gameObject;
        }
        // Also carries the lamps to every shader, so it is needed in a dry field too.
        var water=go.AddComponent<MirrorWater>();water.imageShader=Shader.Find("Hidden/FIELDNAME/Image");return water;
    }

    // ---- plants ----------------------------------------------------------------------------------------------
    static Material Blossom()=>Leaves("Flowers","Lily",new Color(1.04f,1.04f,1.04f),0,.05f,.30f,1);
    void Plants()
    {
        R.InitState(5503);int n=0,all=0;var green=Leaves("Grass","Tuft",Color.white,1,.09f,.02f);var reed=Leaves("Reeds","Reed",new Color(.92f,.95f,1.05f),0,.16f,.10f);
        foreach(var tile in Tiles())
        {
            var grass=new Cards();var flowers=new Cards();var reeds=new Cards();
            for(int i=0;i<tile.width*tile.height*10;i++)
            {
                float x=R.Range(tile.xMin,tile.xMax),z=R.Range(tile.yMin,tile.yMax),d=Wild(x,z,out _,out var land);
                if(d>19 || Pool(x,z)<.7f || Wet(x,z)>.1f && land.reeds<=0)continue;
                float fine=PerlinNoise(x*.7f+2,z*.8f+8),broad=PerlinNoise(x*.13f+9,z*.17f+3),drift=PerlinNoise(x*.19f+71,z*.26f+15)*.72f+PerlinNoise(x*.63f+5,z*.7f+31)*.28f;
                // Grass thins out toward the middle of a trodden way, but covers a meadow.
                float patch=d<-6 && land.ground=="path"?Ease(-6,-9,d)*Ease(.50f,.62f,broad):0; // wide trodden ground keeps islands of grass
                float edge=Lerp(Lerp(.8f,1,Ease(-9,1.5f,d)),Max(Ease(-2.2f,1.0f,d+2.2f*(fine-.5f)),patch*.8f),trodden);
                bool wet=Wet(x,z)>.1f;
                if(land.reeds>0 && d>.5f && R.value<land.reeds*.3f*Ease(.47f,.60f,drift) && Free(x,z))
                {
                    float s=Hides(x,z,3)?R.Range(.9f,1.2f):R.Range(1.6f,2.5f);int side=R.value<.5f?0:1;
                    reeds.Add(new Vector3(x,Max(Height(x,z),-.15f)-.05f,z),s*.72f,s,new Rect(side*.5f,0,.5f,1),Color.white*R.Range(.8f,1.05f)+new Color(0,0,0,1),R.Range(-.2f,.2f),0,R.value<.5f);continue;
                }
                if(wet || land.Rock && d>1)continue;
                if(R.value<edge*land.grass*(land.Rock?.30f*Ease(.45f,.7f,broad):1) && Free(x,z))
                {
                    var turf=Drifts.Turf(x,z);float tone=R.Range(.86f,1.08f)*Lerp(.86f,1.04f,fine)*turf.y,tall=R.Range(.34f,.60f)*turf.x*Lerp(.6f,1,Ease(-6,1,d));var q=Paint(land.grassColour)*tone;q.a=1;
                    grass.Add(new Vector3(x,Height(x,z)-.03f,z),R.Range(.6f,1f),tall,new Rect(0,0,1,1),q,R.Range(-.15f,.18f),R.Range(-.15f,.15f),R.value<.5f);
                }
                // A whole bed has one colour and one shape. Between the beds the turf stays bare.
                float bed=Drifts.Flowers(x,z,land.flowers,land.stained,out bool stain,out int kind);
                if(R.value>bed*.75f || !(land.ground=="grass" || d>-.5f || patch>.5f) || !Free(x,z))continue;
                {
                    float size=R.Range(.78f,1f)*(kind==2?.92f:1);var rect=Lily(kind);var q=Paint(stain?land.stainColour:land.flowerColour)*R.Range(.86f,1.05f);q.a=1;
                    flowers.Add(new Vector3(x,Height(x,z)-.03f,z),rect.width*4*size,rect.height*2*size,rect,q,R.Range(-.07f,.07f),0,R.value<.5f);
                }
            }
            for(int j=Drifts.Square(tile.yMin);j<=Drifts.Square(tile.yMax);j++)for(int i=Drifts.Square(tile.xMin);i<=Drifts.Square(tile.xMax);i++)
            {
                foreach(var b in Drifts.Bushes(i,j,1))
                {
                    if(!tile.Contains(new Vector2(b.x,b.y)))continue;
                    float d=Wild(b.x,b.y,out _,out var land);
                    if(Drifts.Bushes(i,j,land.bushes).Length==0 || land.Rock || d<b.z*.8f+.2f || d>16 || Pool(b.x,b.y)<b.z+.4f || Wet(b.x,b.y)>.05f || !Free(b.x,b.y))continue;
                    Bush(grass,b.x,b.y,b.z,Hides(b.x,b.y,3)?.6f:1,Paint(land.grassColour));
                }
            }
            all+=grass.Count+flowers.Count+reeds.Count;string at=" "+n++;
            if(grass.Count>0)Draw("Grass"+at,grass.Mesh(),green);if(flowers.Count>0)Draw("Flowers"+at,flowers.Mesh(),Blossom());if(reeds.Count>0)Draw("Reeds"+at,reeds.Mesh(),reed);
        }
        Debug.Log("Plants: "+all);
    }

    // A round bush of small tufts: a dark foot, a bright crown. The middle size between the grass and the trees.
    void Bush(Cards on,float x,float z,float r,float low,Color green)
    {
        float y=Height(x,z);int n=RoundToInt(95*r*r)+16;
        for(int i=0;i<n;i++)
        {
            float a=R.value*2*PI,up=R.value,out_=Sqrt(1-up*up)*r;var at=new Vector3(x+Cos(a)*out_,y-.05f+up*r*1.05f*low,z+Sin(a)*out_*.8f);
            var q=green*(Drifts.Crown(up,Cos(a)*out_/r)*R.Range(.9f,1.1f));q.a=1;
            on.Add(at,R.Range(.34f,.55f),R.Range(.22f,.34f),new Rect(0,0,1,1),q,R.Range(-.2f,.2f),R.Range(-.3f,.3f),R.value<.5f);
        }
        // The shade it stands in: dark tufts along the foot on the side of the camera.
        for(int i=RoundToInt(r*16);i>0;i--)
        {
            float u=R.Range(-1.05f,1.05f)*r;var q=green*R.Range(.26f,.40f);q.a=1;
            on.Add(new Vector3(x+u,y-.03f,z-Sqrt(Max(0,1.1f*r*r-u*u))*.8f-R.Range(.02f,.16f)),R.Range(.4f,.7f),R.Range(.16f,.26f),new Rect(0,0,1,1),q,0,R.Range(-.1f,.1f),R.value<.5f);
        }
    }

    // ---- air -------------------------------------------------------------------------------------------------
    static Material Haze(string key,float mode,Color colour)
    {
        var m=new Material(Shader.Find("FIELDNAME/Haze"));m.SetFloat("_Mode",mode);m.SetColor("_Colour",colour);if(mode>1.5f)m.renderQueue=3100;return Save(m,key);
    }
    // Points of light that rise slowly and fade by shrinking.
    void Motes(string name,Vector3 at,Vector3 size,Color a,Color b,float rate,float up,float life=9)
    {
        var g=new GameObject(name);g.transform.SetParent(root,false);g.transform.position=at;var ps=g.AddComponent<ParticleSystem>();var main=ps.main;
        main.startLifetime=new ParticleSystem.MinMaxCurve(life*.55f,life);main.startSpeed=0;main.startSize=new ParticleSystem.MinMaxCurve(.04f,.075f);main.maxParticles=CeilToInt(rate*life)+10;main.prewarm=true;
        main.simulationSpace=ParticleSystemSimulationSpace.World;main.startColor=new ParticleSystem.MinMaxGradient(a,b);
        var emission=ps.emission;emission.rateOverTime=rate;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=size;
        var v=ps.velocityOverLifetime;v.enabled=true;v.space=ParticleSystemSimulationSpace.World;v.x=new ParticleSystem.MinMaxCurve(-.08f,.16f);v.y=new ParticleSystem.MinMaxCurve(up*.4f,up);v.z=new ParticleSystem.MinMaxCurve(-.08f,.08f);
        var fade=ps.sizeOverLifetime;fade.enabled=true;fade.size=new ParticleSystem.MinMaxCurve(1,new AnimationCurve(new Keyframe(0,0),new Keyframe(.2f,1),new Keyframe(.45f,.6f),new Keyframe(.65f,1),new Keyframe(1,0)));
        var m=new Material(Shader.Find("Universal Render Pipeline/Particles/Unlit"));m.SetColor("_BaseColor",new Color(2.6f,2.6f,2.8f));
        var r=g.GetComponent<ParticleSystemRenderer>();r.sharedMaterial=Save(m,"Motes");r.shadowCastingMode=ShadowCastingMode.Off;
    }
    void Air()
    {
        var doors=root.gameObject.AddComponent<Passages>();var moods=new List<Passages.Mood>();int n=0;
        foreach(var a in sheet.areas)
        {
            n++;var at=new Vector2(a.at[0],a.at[1]);float r=a.radius*.72f,y=Max(Height(at.x,at.y),0);
            moods.Add(new Passages.Mood{name=a.name,area=Rect.MinMaxRect(at.x-r,at.y-r,at.x+r,at.y+r),edge=11,fog=Paint(a.fog??sheet.light.fog),start=a.fogStart,end=a.fogEnd,sun=Paint(a.sun??sheet.light.sun),sunlight=a.sunlight,ambient=Paint(a.ambient)});
            if(a.mote!=null && a.mote.Length>=3)Motes($"Motes {n}",new Vector3(at.x,y+1.6f,at.y+2),new Vector3(a.radius*2,2.8f,a.radius*1.7f),Paint(a.mote),Color.Lerp(Paint(a.mote),Color.white,.35f),a.motes,.2f);
        }
        doors.moods=moods.ToArray();CampAir();
    }
    // What makes a scene look like a lit miniature: the lens, shafts of light on the far side of each area, and discs of light near the glass.
    void Lens()
    {
        int n=0;
        foreach(var a in sheet.areas)
        {
            n++;if(a.shaft==null || a.shaft.Length<3)continue;
            var sheet_=new Cards();float r=a.radius;
            foreach(var (x,z,w) in new[]{(-.42f,.62f,3.4f),(-.12f,.70f,4.2f),(.2f,.60f,2.8f),(.46f,.68f,3.4f)})sheet_.Add(new Vector3(a.at[0]+x*r,Level(a.at[0]+x*r,a.at[1]+z*r)-.1f,a.at[1]+z*r),w,14,new Rect(0,0,1,1),Color.white,-8);
            Draw($"Shafts {n}",sheet_.Mesh(),Haze($"Shafts {n}",1,Paint(a.shaft,.18f)));
        }
        var go=new GameObject("Lens light");go.transform.SetParent(root,false);
        var ps=go.AddComponent<ParticleSystem>();var main=ps.main;
        main.startLifetime=new ParticleSystem.MinMaxCurve(6,10);main.startSpeed=0;main.startSize=new ParticleSystem.MinMaxCurve(.18f,.52f);main.maxParticles=22;main.prewarm=false;main.simulationSpace=ParticleSystemSimulationSpace.World;
        var emission=ps.emission;emission.rateOverTime=1.8f;var shape=ps.shape;shape.shapeType=ParticleSystemShapeType.Box;shape.scale=new Vector3(11,6,4);
        var drift=ps.velocityOverLifetime;drift.enabled=true;drift.space=ParticleSystemSimulationSpace.World;drift.x=new ParticleSystem.MinMaxCurve(-.05f,.22f);drift.y=new ParticleSystem.MinMaxCurve(.02f,.14f);drift.z=new ParticleSystem.MinMaxCurve(-.03f,.03f);
        var fade=ps.colorOverLifetime;fade.enabled=true;var g=new Gradient();
        g.SetKeys(new[]{new GradientColorKey(Color.white,0),new GradientColorKey(Color.white,1)},new[]{new GradientAlphaKey(0,0),new GradientAlphaKey(1,.3f),new GradientAlphaKey(1,.7f),new GradientAlphaKey(0,1)});fade.color=g;
        var pr=go.GetComponent<ParticleSystemRenderer>();pr.sharedMaterial=Haze("Lens light",2,new Color(1.2f,1.2f,1.2f,.085f));pr.shadowCastingMode=ShadowCastingMode.Off;pr.maxParticleSize=2;
        var lens=root.gameObject.AddComponent<FieldLens>();lens.discs=ps;lens.volume=Object.FindAnyObjectByType<TimeOfDay>().volume;
    }
}
}
