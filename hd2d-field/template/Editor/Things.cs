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
// Things to stand on any ground: x, z, and mostly a turn or a size. Each blocks the hero, darkens the ground under it and may carry a lamp.
public sealed partial class Maker
{
    sealed partial class Kit
    {
        public readonly Solid stone=new(),wood=new(),gold=new(),cloth=new(),gems=new(),bone=new();
        public readonly List<(Vector3 at,float size)> flames=new();
        public Maker bake;public Func<float,float,float> floor;public Func<float,float,bool> open;public float zero;
        static readonly Color Torch=new(4.6f,2.35f,.95f);
        public void Block(float x,float v,float r)=>bake.hero.terrain.obstacles.Add(new Vector3(x,zero+v,r));
        public void Foot(float x,float v,float r)=>pressed.Add(new Vector3(x,zero+v,r));
        void Fire(Vector3 at,float size,float reach,Color colour)
        {
            flames.Add((at,size));
            bake.lamps.Add(new Vector4(at.x,at.y+.35f,at.z-.1f,reach));bake.lampColours.Add(colour);
        }
        public Vector3 On(float x,float v,float up=0)=>new(x,floor(x,v)+up,zero+v);
        public void Column(float x,float v,float h,bool broken=false)
        {
            var p=On(x,v);
            stone.Floor=p.y;stone.Shade=.5f;stone.Fade=.8f;
            stone.Tint=new Color(.85f,.85f,.92f,1);stone.Box(p.x,p.y-.05f,p.z,1.25f,.36f,1.25f,.06f);
            stone.Tint=Color.white;
            stone.Turned(p+Vector3.up*.3f,Quaternion.identity,broken
                ?new[]{(0f,.54f),(.12f,.56f),(.24f,.44f),(.34f,.40f),(h,.385f)}
                :new[]{(0f,.54f),(.12f,.56f),(.24f,.44f),(.34f,.40f),(h*.5f,.395f),(h-.5f,.36f),(h-.42f,.43f),(h-.34f,.40f),(h,.62f)},16);
            if(!broken){stone.Tint=new Color(1.12f,1.12f,1.12f,1);stone.Box(p.x,p.y+.3f+h,p.z,1.3f,.24f,1.3f,.06f);}
            else stone.Box(p+new Vector3(.08f,.3f+h,0),new Vector3(.5f,.3f,.55f),Quaternion.Euler(14,25,-12),.06f);
            stone.Floor=float.NegativeInfinity;
            Block(x,v,.62f);Foot(x,v,.75f);
        }
        public void Brazier(float x,float v,float size=1,float reach=8f)
        {
            var p=On(x,v);
            stone.Tint=new Color(.75f,.75f,.85f,1);stone.Box(p.x,p.y-.05f,p.z,.62f,.2f,.62f,.04f);
            gold.Tint=new Color(.42f,.36f,.34f,1);
            gold.Turned(p+Vector3.up*.14f,Quaternion.identity,new[]{(0f,.16f),(.08f,.07f),(.62f,.06f),(.70f,.14f),(.78f,.33f),(.92f,.40f),(.96f,.42f),(1.0f,.36f)},12);
            Fire(p+Vector3.up*1.1f,size*1.15f,reach,Torch);
            Block(x,v,.36f);Foot(x,v,.45f);
        }
        public void Sconce(float x,float v) // on a pilaster of the wall just north of v
        {
            var p=On(x,v);p.y+=1.75f;p.z+=.28f-.36f;
            gold.Tint=new Color(.42f,.36f,.34f,1);
            gold.Box(p.x,p.y-.28f,p.z+.10f,.14f,.34f,.10f,.02f);
            gold.Box(new Vector3(p.x,p.y-.16f,p.z-.04f),new Vector3(.07f,.07f,.34f),Quaternion.Euler(-24,0,0),.01f);
            gold.Turned(p+new Vector3(0,-.12f,-.14f),Quaternion.identity,new[]{(0f,.05f),(.08f,.13f),(.18f,.17f),(.2f,.13f)},8);
            Fire(p+new Vector3(0,.06f,-.14f),.85f,7.4f,Torch*.9f);
        }
        public void Candles(float x,float v,int count,float up=0)
        {
            var c=On(x,v,up);
            for(int i=0;i<count;i++)
            {
                var o=R.insideUnitCircle*.34f;float h=R.Range(.10f,.34f);
                var q=c+new Vector3(o.x,0,o.y*.7f);
                bone.Tint=new Color(1.05f,1,.9f,1);bone.Turned(q,Quaternion.identity,new[]{(0f,.075f),(.03f,.055f),(h,.05f)},7);
                flames.Add((q+Vector3.up*h,.26f));
            }
            bake.lamps.Add(new Vector4(c.x,c.y+.6f,c.z-.2f,3.2f));bake.lampColours.Add(new Color(1.9f,1.05f,.45f));
        }
        public void Post(float x,float v) // a stone lantern
        {
            var p=On(x,v);
            stone.Tint=new Color(.85f,.85f,.93f,1);stone.Box(p.x,p.y-.1f,p.z,.72f,.32f,.72f,.05f);stone.Tint=Color.white;stone.Box(p.x,p.y+.2f,p.z,.40f,.78f,.40f,.04f);stone.Box(p.x,p.y+.96f,p.z,.60f,.12f,.60f,.03f);
            bake.Lantern(stone,p.x,p.y+1.08f,p.z);Block(x,v,.42f);Foot(x,v,.55f);
        }
        public void Stake(float x,float v)
        {
            for(int i=0;i<3;i++){var p=On(x+(i-1)*.42f,v+R.Range(-.1f,.1f),-.1f);float h=R.Range(1.1f,1.6f);wood.Tint=new Color(.8f,.76f,.78f,1)*R.Range(.8f,1.1f);wood.Turned(p,Quaternion.Euler(R.Range(-5f,5f),0,R.Range(-7f,7f)),new[]{(0f,.13f),(h,.11f),(h+.32f,0f)},7);}
            Block(x,v,.6f);Foot(x,v,.6f);
        }
        public void Coffin(float x,float v,float turn,bool ajar=false)
        {
            var p=On(x,v);
            var spin=Quaternion.Euler(0,turn,0);
            stone.At=Matrix4x4.TRS(p,spin,Vector3.one);
            stone.Floor=0;stone.Shade=.5f;stone.Fade=.5f;
            stone.Tint=new Color(.80f,.80f,.88f,1);stone.Box(0,-.05f,0,1.18f,.24f,2.42f,.05f);
            stone.Tint=Color.white;stone.Box(0,.17f,0,.98f,.50f,2.2f,.05f);
            stone.Tint=new Color(1.13f,1.13f,1.13f,1);
            var shift=ajar?new Vector3(.34f,.75f,.12f):new Vector3(0,.75f,0);var tilt=ajar?Quaternion.Euler(0,9,-7):Quaternion.identity;
            stone.Box(shift,new Vector3(1.12f,.17f,2.34f),tilt,.06f);
            stone.Tint=new Color(1.2f,1.2f,1.24f,1);
            stone.Box(shift+tilt*new Vector3(0,.11f,0),new Vector3(.16f,.09f,1.7f),tilt,.03f);stone.Box(shift+tilt*new Vector3(0,.11f,.42f),new Vector3(.66f,.09f,.16f),tilt,.03f);
            stone.At=Matrix4x4.identity;stone.Floor=float.NegativeInfinity;
            for(int i=-1;i<=1;i++){var o=spin*new Vector3(0,0,i*.75f);Block(x+o.x,v+o.z,.52f);Foot(x+o.x,v+o.z,.62f);}
        }
        public void Chest(float x,float v,float turn,bool open=false)
        {
            var place=Matrix4x4.TRS(On(x,v),Quaternion.Euler(0,turn,0),Vector3.one*1.12f);
            wood.At=gold.At=place;
            wood.Floor=0;wood.Shade=.5f;wood.Fade=.35f;
            wood.Tint=Color.white;wood.Box(0,0,0,.92f,.46f,.60f,.03f);
            gold.Tint=Color.white;
            foreach(float k in new[]{-.40f,.40f})gold.Box(k,-.01f,0,.11f,.49f,.64f,.02f);
            gold.Box(0,.41f,0,.97f,.07f,.64f,.02f);
            var lid=open?Matrix4x4.TRS(new Vector3(0,.47f,.30f),Quaternion.Euler(-72,0,0),Vector3.one)*Matrix4x4.Translate(new Vector3(0,0,-.30f)):Matrix4x4.Translate(new Vector3(0,.47f,0));
            wood.At=gold.At=place*lid;
            for(int i=0;i<5;i++) // staves of the rounded lid
            {
                float a=(i-2)*34*Deg2Rad;
                var turnBy=Quaternion.Euler(a*Rad2Deg,0,0);
                wood.Box(new Vector3(0,.23f*Cos(a)-.02f,.27f*Sin(a)),new Vector3(.90f,.06f,.19f),turnBy,.02f);
                foreach(float k in new[]{-.40f,.40f})gold.Box(new Vector3(k,.23f*Cos(a),.27f*Sin(a)),new Vector3(.11f,.075f,.20f),turnBy,.015f);
            }
            foreach(float k in new[]{-.43f,.43f})wood.Box(k,-.01f,0,.05f,.20f,.52f,.02f);
            gold.Box(0,-.10f,-.31f,.18f,.22f,.07f,.02f);
            wood.At=gold.At=Matrix4x4.identity;wood.Floor=float.NegativeInfinity;
            Block(x,v,.50f);Foot(x,v,.62f);
        }
        public void Urn(float x,float v,float size)
        {
            float tone=R.Range(.62f,.98f);
            stone.Tint=new Color(tone*1.05f,tone*.92f,tone*.86f,1);
            stone.Turned(On(x,v),Quaternion.Euler(R.Range(-3f,3f),0,R.Range(-3f,3f)),new[]{(0f,.17f*size),(.10f*size,.25f*size),(.32f*size,.32f*size),(.50f*size,.25f*size),(.60f*size,.14f*size),(.66f*size,.19f*size),(.70f*size,.19f*size)},10);
            Block(x,v,.26f*size);Foot(x,v,.34f*size);
        }
        public void Rubble(float x,float v,int count,float spread)
        {
            for(int i=0;i<count;i++)
            {
                var o=R.insideUnitCircle*spread;
                if(!open(x+o.x,v+o.y))continue;
                float size=R.Range(.10f,.42f);float tone=R.Range(.75f,1.05f);
                stone.Tint=new Color(tone,tone,tone,1);
                stone.Box(On(x+o.x,v+o.y,size*.25f),new Vector3(size*R.Range(.8f,1.5f),size*.75f,size),R.rotation,.05f);
                if(size>.3f)Foot(x+o.x,v+o.y,size*.6f);
            }
        }
        public void Banner(float x,float v)
        {
            var p=On(x,v);float z=p.z+.5f-.05f;
            gold.Tint=new Color(.8f,.8f,.8f,1);gold.Box(new Vector3(p.x,p.y+2.45f,z-.08f),new Vector3(1.25f,.07f,.07f),Quaternion.identity,.02f);
            const int folds=6;
            for(int i=0;i<folds;i++)
            {
                float a=-.5f+i/(float)folds,b=a+1f/folds,za=z-.06f-.05f*Sin(i*1.9f),zb=z-.06f-.05f*Sin((i+1)*1.9f);
                float drop(float q)=>p.y+.62f+.42f*Abs(q)*2;
                bool trim=i==0 || i==folds-1;
                cloth.Tint=trim?new Color(1.35f,.95f,.40f,1):new Color(.10f,.14f,.80f,1);
                cloth.Quad(new(p.x+a,drop(a),za),new(p.x+a,p.y+2.42f,za),new(p.x+b,p.y+2.42f,zb),new(p.x+b,drop(b),zb),Vector3.back);
            }
            gold.Tint=Color.white; // a dragon's eye
            gold.Turned(new Vector3(p.x,p.y+1.62f,z-.17f),Quaternion.Euler(-90,0,0),new[]{(0f,.20f),(.03f,.20f)},4);
        }
        public void Gem(float x,float v,float size,bool lamp=true,float down=0)
        {
            var p=On(x,v,-.1f-down);
            gems.At=Matrix4x4.TRS(p,Quaternion.Euler(0,R.Range(0,360f),0),Vector3.one*size);
            gems.Shard(Vector3.zero,Quaternion.Euler(R.Range(-6f,6f),0,R.Range(-6f,6f)),.27f,1.75f,.9f);
            for(int i=0;i<8;i++)
            {
                float a=i*45+R.Range(-14f,14f),lean=R.Range(20f,55f);
                var turn=Quaternion.Euler(0,a,0)*Quaternion.Euler(lean,0,0);
                gems.Shard(Quaternion.Euler(0,a,0)*Vector3.forward*R.Range(.08f,.34f),turn,R.Range(.09f,.19f),R.Range(.5f,1.15f),R.Range(.3f,1f));
            }
            gems.At=Matrix4x4.identity;
            if(down==0){Block(x,v,.6f*size);Foot(x,v,.8f*size);}
            if(lamp){bake.lamps.Add(new Vector4(p.x,p.y+.8f*size,p.z-.3f,4.4f*size));bake.lampColours.Add(new Color(1.7f,.10f,.17f)*size);}
        }
        public void Skull(float x,float v,float up=0,float turn=0)
        {
            var p=On(x,v,up);var spin=Quaternion.Euler(0,turn,0);
            float tone=R.Range(.8f,1.05f);bone.Tint=new Color(tone,tone*.97f,tone*.9f,1);
            bone.Turned(p,spin,new[]{(0f,.06f),(.05f,.085f),(.12f,.12f),(.20f,.115f),(.26f,.07f),(.28f,.0f)},8);
            bone.Tint=new Color(.08f,.07f,.08f,1);
            foreach(float k in new[]{-.045f,.045f})bone.Box(p+spin*new Vector3(k,.13f,-.11f),new Vector3(.05f,.055f,.04f),spin,.01f);
        }

        public void Knight(float x,float v,float turn) // a hooded guard leaning on a sword
        {
            var p=On(x,v);
            stone.At=Matrix4x4.TRS(p,Quaternion.Euler(0,turn,0),Vector3.one);
            stone.Floor=0;stone.Shade=.55f;stone.Fade=.7f;
            stone.Tint=new Color(.80f,.80f,.88f,1);stone.Box(0,-.05f,0,1.05f,.30f,.95f,.05f);stone.Tint=new Color(1.1f,1.1f,1.12f,1);stone.Box(0,.25f,0,.92f,.38f,.82f,.05f);stone.Box(0,.63f,0,1.0f,.09f,.9f,.03f);
            stone.Tint=new Color(1.02f,1.02f,1.08f,1);
            var foot=new Vector3(0,.72f,.04f);
            stone.Turned(foot,Quaternion.identity,new[]{(0f,.36f),(.12f,.33f),(.75f,.23f),(1.0f,.27f),(1.22f,.33f),(1.34f,.26f),(1.42f,.12f)},12);
            stone.Turned(foot+new Vector3(0,1.38f,-.03f),Quaternion.Euler(-10,0,0),new[]{(0f,.13f),(.08f,.19f),(.22f,.20f),(.34f,.12f),(.42f,.0f)},10);
            foreach(int k in new[]{-1,1})
            {
                stone.Turned(foot+new Vector3(k*.33f,1.10f,0),Quaternion.identity,new[]{(-.10f,.10f),(0f,.17f),(.12f,.16f),(.20f,.06f)},9);
                stone.Box(foot+new Vector3(k*.20f,.92f,-.20f),new Vector3(.13f,.46f,.14f),Quaternion.Euler(38,0,k*34),.04f);
            }
            stone.Tint=new Color(.10f,.10f,.13f,1);stone.Box(foot+new Vector3(0,1.55f,-.18f),new Vector3(.18f,.20f,.08f),Quaternion.identity,.03f);
            stone.Tint=new Color(1.2f,1.2f,1.26f,1);
            stone.Box(foot+new Vector3(0,.42f,-.36f),new Vector3(.12f,.88f,.05f),Quaternion.identity,.02f);stone.Box(foot+new Vector3(0,.84f,-.36f),new Vector3(.46f,.07f,.08f),Quaternion.identity,.02f);stone.Box(foot+new Vector3(0,.98f,-.36f),new Vector3(.07f,.24f,.07f),Quaternion.identity,.02f);
            stone.At=Matrix4x4.identity;stone.Floor=float.NegativeInfinity;
            Block(x,v,.58f);Foot(x,v,.72f);
        }
        public void Barrel(float x,float v,float size=1,bool down=false)
        {
            var p=On(x,v);var turn=down?Quaternion.Euler(0,R.Range(-30f,30f),90):Quaternion.identity;
            if(down)p+=new Vector3(.42f,.30f*size,0);
            wood.Tint=Color.white;wood.Turned(p,turn,new[]{(0f,.26f*size),(.2f*size,.32f*size),(.42f*size,.34f*size),(.64f*size,.32f*size),(.84f*size,.26f*size)},12);
            gold.Tint=new Color(.30f,.30f,.36f,1);
            foreach(float y in new[]{.12f,.66f})gold.Turned(p+turn*new Vector3(0,y*size,0),turn,new[]{(0f,.315f*size),(.07f*size,.325f*size)},12);
            Block(x,v,.36f*size);Foot(x,v,.46f*size);
        }
        public void Crate(float x,float v,float size,float turn)
        {
            wood.At=Matrix4x4.TRS(On(x,v),Quaternion.Euler(0,turn,0),Vector3.one*size);
            wood.Tint=new Color(.8f,.8f,.8f,1);wood.Box(0,0,0,.74f,.70f,.74f,.02f);wood.Tint=new Color(1.25f,1.2f,1.15f,1);
            foreach(float y in new[]{0f,.60f})wood.Box(0,y,0,.82f,.11f,.82f,.02f);
            foreach(int i in new[]{-1,1})foreach(int j in new[]{-1,1})wood.Box(i*.36f,0,j*.36f,.12f,.70f,.12f,.02f);
            wood.At=Matrix4x4.identity;Block(x,v,.46f*size);Foot(x,v,.56f*size);
        }

    }
    sealed partial class Kit
    {
        public readonly Solid glow=new(),dark=new();
        public void Mushrooms(float x,float v,int count,float spread,bool lamp=true)
        {
            for(int i=0;i<count;i++)
            {
                var o=R.insideUnitCircle*spread;float s=R.Range(.10f,.26f)*(i==0?1.7f:1);
                var p=On(x+o.x,v+o.y*.7f,-.02f);var lean=Quaternion.Euler(R.Range(-12f,12f),0,R.Range(-14f,14f));
                bone.Tint=new Color(.42f,.62f,.66f,1);bone.Turned(p,lean,new[]{(0f,s*.30f),(s*1.3f,s*.20f)},6);
                glow.Turned(p+lean*Vector3.up*s*1.2f,lean,new[]{(-.12f*s,s*.95f),(.10f*s,s),(.42f*s,s*.72f),(.66f*s,s*.30f),(.72f*s,0f)},9);
            }
            if(lamp){var c=On(x,v,.45f);bake.lamps.Add(new Vector4(c.x,c.y,c.z-.3f,4.2f));bake.lampColours.Add(new Color(.10f,.95f,1.05f));}
        }
        public void Bough(Vector3 from,Vector3 to,float r,float sag=0,float tip=.6f,int sides=8)
        {
            var path=new List<Vector3>();
            for(int i=0;i<=6;i++){float t=i/6f;path.Add(Vector3.Lerp(from,to,t)+Vector3.up*sag*4*t*(1-t)+R.insideUnitSphere*r*.25f);}
            wood.Limb(path,t=>r*Lerp(1,tip,t),sides,.07f,1);
        }
        public void FallenTree(float x,float v,float turn,float length)
        {
            var way=Quaternion.Euler(0,turn,0)*Vector3.right*length/2;
            var a=On(x-way.x,v-way.z,.34f);var b=On(x+way.x,v+way.z,.24f);
            wood.Tint=new Color(.55f,.60f,.72f,1);Bough(a,b,.42f,.05f,.55f,12);
            wood.Tint=new Color(1.25f,1.05f,.85f,1);wood.Turned(a,Quaternion.FromToRotation(Vector3.up,(a-b).normalized),new[]{(0f,.36f),(.04f,.33f),(.05f,0f)},12);
            wood.Tint=new Color(.55f,.60f,.72f,1);
            for(int i=0;i<4;i++){float t=.35f+i*.16f;var p=Vector3.Lerp(a,b,t);Bough(p,p+new Vector3(R.Range(-.4f,.6f),R.Range(.5f,1.2f),(i%2==0?1:-1)*R.Range(.3f,.8f)),.12f,.05f,.2f,6);}
            int n=CeilToInt(length/.7f);
            for(int i=0;i<=n;i++){float t=i/(float)n;Block(Lerp(a.x,b.x,t),Lerp(a.z,b.z,t)-zero,.44f);Foot(Lerp(a.x,b.x,t),Lerp(a.z,b.z,t)-zero,.6f);}
        }
        public void Stump(float x,float v,float r)
        {
            var p=On(x,v,-.08f);
            wood.Tint=new Color(.55f,.60f,.72f,1);wood.Turned(p,Quaternion.Euler(R.Range(-4f,4f),0,R.Range(-4f,4f)),new[]{(0f,r*1.6f),(.12f,r*1.2f),(.34f,r),(.62f,r*.96f)},11);
            for(int i=0;i<5;i++){float a=i*1.26f+R.value;Bough(p+new Vector3(Cos(a)*r*.8f,.22f,Sin(a)*r*.8f),p+new Vector3(Cos(a)*r*2.6f,.02f,Sin(a)*r*2.6f),r*.32f,.02f,.3f,6);}
            wood.Tint=new Color(1.3f,1.1f,.9f,1);wood.Turned(p+Vector3.up*.60f,Quaternion.identity,new[]{(0f,r*.86f),(.05f,r*.84f),(.06f,0f)},11);
            Block(x,v,r*1.15f);Foot(x,v,r*1.7f);
        }
        public void Sign(float x,float v,params float[] ways)
        {
            var p=On(x,v,-.1f);
            wood.Tint=new Color(.8f,.75f,.75f,1);wood.Box(p+Vector3.up*.95f,new Vector3(.16f,1.9f,.16f),Quaternion.Euler(0,8,2),.02f);
            for(int i=0;i<ways.Length;i++)
            {
                float side=ways[i]<0?-1:1;wood.Tint=new Color(1.35f,1.2f,1.05f,1);
                var c=p+new Vector3(side*.36f,1.72f-i*.40f,-.11f);var turn=Quaternion.Euler(0,ways[i]*.25f,side*R.Range(-3f,5f));
                wood.Box(c,new Vector3(1.0f,.27f,.07f),turn,.02f);
                wood.Box(c+turn*new Vector3(side*.5f,0,0),new Vector3(.19f,.19f,.07f),turn*Quaternion.Euler(0,0,45),.01f);
            }
            Block(x,v,.28f);Foot(x,v,.4f);
        }
        public void Pave(Vector2 a,Vector2 b,float half,float gaps)
        {
            var way=(b-a).normalized;var side=new Vector2(way.y,-way.x);float length=(b-a).magnitude;
            var turn=Quaternion.LookRotation(new Vector3(way.x,0,way.y));
            for(float run=.35f;run<length;run+=.72f)
                for(float u=-half+R.Range(0,.3f);u<half-.2f;)
                {
                    float w=Min(R.Range(.7f,1.35f),half-u);var q=a+way*run+side*(u+w/2);u+=w;
                    float edge=Abs(u-w/2)/half;
                    if(w<.3f || PerlinNoise(q.x*.55f+4,q.y*.55f+6)+edge*.16f>.78f-gaps || R.value<gaps*.35f)continue;
                    float tone=R.Range(.72f,1.02f);stone.Tint=new Color(tone,tone,tone*1.03f,1);
                    stone.Box(On(q.x,q.y,R.Range(-.075f,-.045f)),new Vector3(w-.05f,.22f,.67f),turn*Quaternion.Euler(R.Range(-1.6f,1.6f),R.Range(-2f,2f),R.Range(-1.6f,1.6f)),.045f);
                }
        }
        public void Gate(float x,float v,float half,float high,bool broken)
        {
            foreach(int k in new[]{-1,1})
            {
                var p=On(x+k*(half+.6f),v);float h=broken && k>0?high*.55f:high;
                stone.Floor=p.y;stone.Shade=.5f;stone.Fade=1;
                stone.Tint=new Color(.84f,.84f,.92f,1);stone.Box(p.x,p.y-.2f,p.z,1.55f,.75f,1.55f,.07f);
                stone.Tint=Color.white;stone.Box(p.x,p.y+.5f,p.z,1.15f,h-.5f,1.15f,.05f);
                stone.Tint=new Color(1.1f,1.1f,1.12f,1);
                stone.Box(p.x,p.y+1.6f,p.z,1.3f,.16f,1.3f,.05f);
                if(h==high){stone.Box(p.x,p.y+h,p.z,1.45f,.26f,1.45f,.07f);stone.Turned(p+Vector3.up*(h+.26f),Quaternion.identity,new[]{(0f,.34f),(.16f,.40f),(.4f,.26f),(1.1f,0f)},8);}
                else stone.Box(p+new Vector3(.1f,h+.05f,0),new Vector3(.8f,.4f,.8f),Quaternion.Euler(12,20,-14),.07f);
                stone.Floor=float.NegativeInfinity;
                Block(x+k*(half+.6f),v,.85f);Foot(x+k*(half+.6f),v,1.0f);
            }
            var c=On(x,v);
            for(int i=0;i<13;i++) // the ring of the arch, open where it fell
            {
                float a=PI*(i+.5f)/13;if(broken && i<9)continue;
                stone.Tint=new Color(1.05f,1.05f,1.08f,1);
                stone.Box(new Vector3(c.x-Cos(a+PI)*-1*(half+.3f)*-1,c.y+high-.5f+Sin(a)*(half*.62f),c.z),new Vector3((half+.6f)*PI/13*1.02f,.62f,.95f),Quaternion.Euler(0,0,90-(PI-a)*Rad2Deg),.05f);
            }
        }
        public void Mouth(float x,float v) // a way into the rock, facing the camera
        {
            var p=On(x,v);
            stone.Tint=new Color(.9f,.9f,.98f,1);stone.Arch(p.x,p.y-.2f,p.z,4.4f,3.9f,1.1f,1.15f,1.75f,1.15f);
            dark.Tint=new Color(.03f,.03f,.05f,.1f);dark.Box(p.x,p.y-.3f,p.z+.85f,3.4f,3.8f,.5f,.02f);
            stone.Tint=new Color(1.1f,1.1f,1.12f,1);stone.Box(p.x,p.y+3.66f,p.z,4.8f,.28f,1.5f,.06f);
            foreach(int k in new[]{-1,1}){stone.Box(p.x+k*1.75f,p.y-.2f,p.z-.55f,.8f,.6f,.7f,.06f);Block(x+k*1.8f,v,.75f);Candles(x+k*1.55f,v-1.5f,3);}
            Block(x,v+1.1f,1f);
        }
        public void Seat(float x,float v,float turn)
        {
            var o=Quaternion.Euler(0,turn,0)*Vector3.right*.95f;wood.Tint=new Color(.85f,.78f,.75f,1);
            Bough(On(x-o.x,v-o.z,.24f),On(x+o.x,v+o.z,.24f),.27f,0,.95f,10);
            for(int i=-1;i<=1;i++){Block(x+o.x*i*.8f,v+o.z*i*.8f,.32f);Foot(x+o.x*i*.8f,v+o.z*i*.8f,.42f);}
        }
        public void Cart(float x,float v,float turn)
        {
            var at=Matrix4x4.TRS(On(x,v),Quaternion.Euler(0,turn,4),Vector3.one);wood.At=gold.At=cloth.At=at;
            wood.Tint=new Color(.9f,.82f,.78f,1);wood.Box(0,.62f,0,2.3f,.12f,1.25f,.02f);
            foreach(int k in new[]{-1,1}){wood.Box(0,.74f,k*.60f,2.3f,.42f,.08f,.02f);wood.Box(k*1.12f,.74f,0,.08f,.42f,1.2f,.02f);wood.Box(new Vector3(1.9f,.55f,k*.42f),new Vector3(1.6f,.09f,.09f),Quaternion.Euler(0,0,-12),.02f);}
            foreach(int k in new[]{-1,1})
            {
                for(int i=0;i<12;i++){float a=i*PI/6;wood.Box(new Vector3(-.3f+Cos(a)*.56f,.58f+Sin(a)*.56f,k*.76f),new Vector3(.31f,.10f,.11f),Quaternion.Euler(0,0,a*Rad2Deg+90),.02f);}
                for(int i=0;i<4;i++)wood.Box(new Vector3(-.3f,.58f,k*.76f),new Vector3(1.08f,.07f,.06f),Quaternion.Euler(0,0,i*45),.01f);
            }
            for(int i=0;i<5;i++){cloth.Tint=new Color(.62f,.52f,.44f,1)*R.Range(.8f,1.1f);cloth.Turned(new Vector3(-.8f+i*.4f,.72f,R.Range(-.25f,.25f)),Quaternion.identity,new[]{(0f,.22f),(.12f,.30f),(.34f,.24f),(.44f,.09f),(.52f,.13f)},8);}
            wood.At=gold.At=cloth.At=Matrix4x4.identity;
            for(int i=-1;i<=2;i++){var o=Quaternion.Euler(0,turn,0)*new Vector3(i*.75f,0,0);Block(x+o.x,v+o.z,.72f);Foot(x+o.x,v+o.z,.9f);}
        }
        public void Ribs(float x,float v,float turn,float size,int pairs)
        {
            var at=Matrix4x4.TRS(On(x,v),Quaternion.Euler(0,turn,0),Vector3.one*size);bone.At=at;bone.Tint=new Color(.40f,.37f,.35f,1);
            var spine=new List<Vector3>();for(int i=0;i<=8;i++)spine.Add(new Vector3((i/8f-.5f)*(pairs*.62f+1.2f),.12f+.10f*Sin(i*1.4f),0));
            bone.Limb(spine,t=>.16f*(1-.5f*t),8,.2f,6);
            for(int i=0;i<pairs;i++)foreach(int k in new[]{-1,1})
            {
                if(k<0 && i==pairs/2)continue;
                float rx=(i-(pairs-1)/2f)*.62f,h=1.5f*(1-.5f*Abs(i-(pairs-1)/2f)/pairs);var path=new List<Vector3>();
                for(int j=0;j<=8;j++){float a=j/8f*2.3f;path.Add(new Vector3(rx+.10f*j/8f,.12f+Sin(a*.95f)*h*.95f,k*(1-Cos(a))*.72f));}
                bone.Limb(path,t=>Lerp(.10f,.03f,t),7,.05f,1);
            }
            bone.At=Matrix4x4.identity;
            for(int i=-1;i<=1;i++){var o=Quaternion.Euler(0,turn,0)*new Vector3(i*pairs*.26f*size,0,0);Block(x+o.x,v+o.z,.8f*size);Foot(x+o.x,v+o.z,1.0f*size);}
        }
        public void BeastSkull(float x,float v,float turn,float size)
        {
            bone.At=Matrix4x4.TRS(On(x,v,-.05f),Quaternion.Euler(0,turn,0),Vector3.one*size);bone.Tint=new Color(.45f,.41f,.37f,1);
            bone.Turned(new Vector3(0,.42f,.45f),Quaternion.Euler(-96,0,0),new[]{(-.35f,.12f),(-.2f,.36f),(.05f,.46f),(.32f,.40f),(.55f,.27f),(1.05f,.20f),(1.35f,.15f),(1.42f,0f)},12);
            bone.Box(new Vector3(0,.10f,-.35f),new Vector3(.42f,.14f,1.25f),Quaternion.Euler(4,0,0),.05f);
            foreach(int k in new[]{-1,1})
            {
                var horn=new List<Vector3>();for(int i=0;i<=7;i++){float t=i/7f;horn.Add(new Vector3(k*(.28f+.75f*Sin(t*1.7f)),.65f+.55f*t*t+.15f*t,.55f+.55f*t));}
                bone.Limb(horn,t=>Lerp(.13f,.015f,t),8,.06f,3);
                for(int i=0;i<4;i++)bone.Turned(new Vector3(k*(.14f+.02f*i),.30f,-.82f+i*.20f),Quaternion.Euler(180,0,0),new[]{(0f,.045f),(.17f,0f)},5);
            }
            bone.Tint=new Color(.05f,.04f,.05f,1);foreach(int k in new[]{-1,1})bone.Box(new Vector3(k*.33f,.58f,.02f),new Vector3(.16f,.18f,.26f),Quaternion.Euler(0,k*18,0),.05f);
            bone.At=Matrix4x4.identity;Block(x,v,.75f*size);Foot(x,v,.9f*size);
        }
        public void Sword(float x,float v)
        {
            var turn=Quaternion.Euler(R.Range(-16f,16f),R.Range(0,180f),R.Range(-18f,18f));var p=On(x,v);
            stone.Tint=new Color(1.2f,1.25f,1.4f,1);stone.Box(p+turn*Vector3.up*.45f,new Vector3(.12f,1.0f,.035f),turn,.01f);
            gold.Tint=new Color(.7f,.7f,.7f,1);gold.Box(p+turn*Vector3.up*.97f,new Vector3(.42f,.07f,.08f),turn,.02f);wood.Tint=new Color(.5f,.35f,.35f,1);wood.Box(p+turn*Vector3.up*1.15f,new Vector3(.06f,.30f,.06f),turn,.01f);
            Foot(x,v,.22f);
        }
        public void Hoard(float x,float v,float spread,int count)
        {
            var p=On(x,v,-.05f);gold.Tint=new Color(.75f,.75f,.75f,1);
            gold.Turned(p,Quaternion.identity,new[]{(0f,spread*.75f),(.10f,spread*.6f),(.24f,spread*.32f),(.32f,0f)},14);
            for(int i=0;i<count;i++){var o=R.insideUnitCircle*spread;float r=o.magnitude/spread;gold.Tint=Color.white*R.Range(.7f,1.15f);gold.Turned(On(x+o.x,v+o.y,Max(0,.27f*(1-r*1.35f))),Quaternion.Euler(R.Range(-25f,25f),0,R.Range(-25f,25f)),new[]{(0f,.085f),(.03f,.085f),(.031f,0f)},7);}
            Block(x,v,spread*.55f);Foot(x,v,spread*.8f);
        }
        public void Nest(float x,float v,float r)
        {
            for(int i=0;i<150;i++)
            {
                float a=R.value*2*PI,layer=R.value,q=r*(1+.18f*(layer-.5f)),bend=R.Range(.25f,.5f);
                Vector3 P(float t,float up)=>On(x,v)+new Vector3(Cos(a+t)*q,up+layer*.62f,Sin(a+t)*q*.82f);
                float tone=R.Range(.45f,1.0f);wood.Tint=new Color(tone*.75f,tone*.72f,tone*.80f,1);
                Bough(P(-bend,R.Range(-.05f,.25f)),P(bend,R.Range(-.05f,.35f)),R.Range(.06f,.13f),.05f,.4f,6);
            }
            for(int i=0;i<20;i++){float a=i*PI/10+.1f;if(Sin(a)<-.72f)continue;Block(x+Cos(a)*r,v+Sin(a)*r*.82f,.55f);Foot(x+Cos(a)*r,v+Sin(a)*r*.82f,.8f);}
        }
        public void Egg(float x,float v,float size)
        {
            float tone=R.Range(.85f,1.1f);cloth.Tint=new Color(.36f*tone,.10f*tone,.14f*tone,1);
            var turn=Quaternion.Euler(R.Range(-14f,14f),0,R.Range(-14f,14f));var p=On(x,v,-.06f);
            cloth.Turned(p,turn,new[]{(0f,.16f*size),(.10f*size,.29f*size),(.28f*size,.36f*size),(.48f*size,.33f*size),(.66f*size,.22f*size),(.78f*size,.09f*size),(.81f*size,0f)},14);
            for(int i=0;i<16;i++){float y=R.Range(.12f,.62f),a=R.Range(PI,2*PI),q=.36f*Sqrt(Max(.05f,1-Pow((y-.32f)/.48f,2)));gold.Tint=new Color(.9f,.35f,.30f,1);gold.Box(p+turn*new Vector3(Cos(a)*q*size,y*size,Sin(a)*q*size),Vector3.one*R.Range(.04f,.08f)*size,Quaternion.Euler(0,-a*Rad2Deg,0),.01f);}
            Block(x,v,.36f*size);Foot(x,v,.5f*size);
        }
        public void Scaffold(float x,float v,int floors) // against a cliff on its north side
        {
            var p=On(x,v);const float w=2.6f,d=1.1f,high=1.55f;
            foreach(int i in new[]{-1,1})foreach(float z in new[]{0,d}){wood.Tint=new Color(.8f,.76f,.76f,1);wood.Box(p+new Vector3(i*w/2,floors*high/2+.3f,z),new Vector3(.13f,floors*high+.9f,.13f),Quaternion.Euler(R.Range(-1.5f,1.5f),0,R.Range(-2f,2f)),.02f);}
            for(int f=1;f<=floors;f++)
            {
                for(int i=0;i<8;i++){if(f==floors && i==5)continue;float tone=R.Range(.8f,1.3f);wood.Tint=new Color(tone,tone*.93f,tone*.9f,1);wood.Box(p+new Vector3(-w/2+.17f+i*.33f,f*high,d/2),new Vector3(.30f,.08f,d+.35f),Quaternion.Euler(R.Range(-2f,2f),R.Range(-2f,2f),0),.015f);}
                wood.Tint=new Color(.9f,.84f,.82f,1);wood.Box(p+new Vector3(0,f*high+.75f,-.06f),new Vector3(w+.3f,.09f,.08f),Quaternion.Euler(0,0,R.Range(-2f,2f)),.02f);
                float slope=Atan2(high,w)*Rad2Deg*(f%2==0?1:-1);wood.Box(p+new Vector3(0,(f-.5f)*high,-.08f),new Vector3(Sqrt(w*w+high*high),.08f,.07f),Quaternion.Euler(0,0,slope),.02f);
                float lx=f%2==0?-.75f:.75f; // a ladder to each floor
                foreach(float k in new[]{-.2f,.2f})wood.Box(p+new Vector3(lx+k,(f-.5f)*high+.12f,-.34f),new Vector3(.06f,high+.55f,.06f),Quaternion.Euler(9,0,0),.01f);
                for(int i=0;i<5;i++)wood.Box(p+new Vector3(lx,(f-1)*high+.25f+i*.32f,-.47f+i*.053f),new Vector3(.42f,.05f,.05f),Quaternion.identity,.01f);
            }
            bake.Lantern(stone,p.x-w/2+.35f,p.y+high+.04f,p.z+.3f);
            Block(x-.8f,v+.3f,.7f);Block(x+.8f,v+.3f,.7f);Block(x,v+.5f,.7f);Foot(x-.7f,v+.4f,1);Foot(x+.7f,v+.4f,1);
        }
        public void Reeds(float x,float v,int count)
        {
            for(int i=0;i<count;i++)
            {
                var o=R.insideUnitCircle*.75f;float h=R.Range(.55f,1.25f),lean=R.Range(-13f,13f),tone=R.Range(.7f,1.1f);var turn=Quaternion.Euler(R.Range(-6f,6f),R.Range(-40f,40f),lean);
                var p=On(x+o.x*1.4f,v+o.y*.6f,-.05f);p.y=Max(p.y,-.12f);
                wood.Tint=new Color(.42f*tone,.80f*tone,.86f*tone,1);wood.Tri(p+turn*new Vector3(-.045f,0,0),p+turn*new Vector3(.02f,h,0),p+turn*new Vector3(.045f,0,0),Vector3.back);
                if(i%4==0){wood.Box(p+turn*Vector3.up*h*.55f,new Vector3(.022f,h*1.1f,.022f),turn,0);wood.Tint=new Color(1.0f,.62f,.50f,1);wood.Turned(p+turn*Vector3.up*h*1.02f,turn,new[]{(0f,.02f),(.03f,.05f),(.20f,.05f),(.24f,.0f)},6);}
            }
        }
        public void Colonnade(float x,float v,float turn,int count,float gap) // what is left of a row of columns
        {
            var way=Quaternion.Euler(0,turn,0)*Vector3.right;const float h=2.5f;
            for(int i=0;i<count;i++)
            {
                var q=way*(i*gap);bool whole=i<2 || i==count-1;Column(x+q.x,v+q.z,whole?h:.8f+.5f*(i%2),!whole);
            }
            var a=On(x,v,h+.55f);var b=On(x+way.x*gap,v+way.z*gap,h+.55f);
            stone.Tint=new Color(1.02f,1.02f,1.05f,1);stone.Box((a+b)/2+Vector3.up*.20f,new Vector3(gap+1.1f,.42f,.92f),Quaternion.Euler(0,turn,0),.06f);stone.Tint=new Color(1.13f,1.13f,1.14f,1);stone.Box((a+b)/2+Vector3.up*.48f,new Vector3(gap+1.4f,.16f,1.12f),Quaternion.Euler(0,turn,0),.04f);
            var f=way*(gap*2.4f);stone.Tint=Color.white;stone.Turned(On(x+f.x,v+f.z-1.3f,.34f),Quaternion.Euler(0,turn+20,90),new[]{(0f,0f),(.001f,.38f),(1.5f,.37f),(1.501f,0f)},14);Block(x+f.x-.5f,v+f.z-1.3f,.6f);
            Rubble(x+f.x,v+f.z,10,1.8f);
        }
        public void OldPier(float x,float v,float turn)
        {
            var spin=Quaternion.Euler(0,turn,0);
            for(int i=0;i<4;i++)foreach(int k in new[]{-1,1})
            {
                var o=spin*new Vector3(k*.62f,0,i*1.25f);float h=R.Range(.45f,.95f)*(i==3?.6f:1);
                wood.Tint=new Color(.62f,.62f,.70f,1);wood.Turned(new Vector3(x+o.x,-.35f,v+o.z),Quaternion.Euler(R.Range(-7f,7f),0,R.Range(-9f,9f)),new[]{(0f,.13f),(.35f+h,.12f),(.40f+h,0f)},8);Block(x+o.x,v+o.z,.2f);
            }
            for(int i=0;i<9;i++)
            {
                if(i==4 || i==6 || i==7)continue;
                var o=spin*new Vector3(R.Range(-.06f,.06f),0,i*.42f-.3f);float tone=R.Range(.7f,1.1f);wood.Tint=new Color(tone*.8f,tone*.8f,tone*.86f,1);
                wood.Box(new Vector3(x+o.x,.36f-(i>4?.22f:0),v+o.z),new Vector3(1.55f,.08f,.36f),spin*Quaternion.Euler(R.Range(-3f,3f),R.Range(-4f,4f),i>4?R.Range(6f,14f):R.Range(-2f,2f)),.02f);Block(x+o.x,v+o.z,.75f);
            }
        }
        public void Boat(float x,float v,float turn) // drawn up on the bank, long past use
        {
            wood.At=Matrix4x4.TRS(On(x,v,.02f),Quaternion.Euler(0,turn,7),Vector3.one);
            const int n=9;
            float Half(float t)=>.62f*Pow(Max(0,1-Pow(Abs(t*2-1),2.4f)),.6f)+.03f;
            for(int i=0;i<n;i++)for(int s=-1;s<=1;s+=2)for(int j=0;j<3;j++)
            {
                if(s>0 && j==2 && (i==5 || i==6))continue;
                float a=i/(float)n,b=(i+1f)/n,l=3.4f;float w=.55f+.225f*j,tone=R.Range(.7f,1.05f);
                var p=new Vector3((a-.5f)*l,.12f+j*.19f+.22f*Pow(Abs(a*2-1),3),s*Half(a)*w);var q=new Vector3((b-.5f)*l,.12f+j*.19f+.22f*Pow(Abs(b*2-1),3),s*Half(b)*w);
                wood.Tint=new Color(tone,tone*.95f,tone*.95f,1);
                wood.Box((p+q)/2,new Vector3((q-p).magnitude+.03f,.205f,.06f),Quaternion.LookRotation(Vector3.Cross(q-p,Vector3.up),Vector3.up),.015f);
            }
            wood.Tint=new Color(.6f,.58f,.6f,1);wood.Box(0,0,0,2.7f,.10f,.62f,.02f);wood.Tint=new Color(1.15f,1.05f,1,1);
            foreach(float t in new[]{-.7f,.55f})wood.Box(t,.42f,0,.26f,.06f,1.0f,.02f);
            wood.Box(new Vector3(.2f,.62f,.5f),new Vector3(2.6f,.06f,.06f),Quaternion.Euler(0,14,5),.01f);wood.Box(new Vector3(-1.2f,.52f,.18f),new Vector3(.5f,.03f,.18f),Quaternion.Euler(0,14,5),.01f);
            wood.At=Matrix4x4.identity;
            var way=Quaternion.Euler(0,turn,0)*Vector3.right;for(int i=-1;i<=1;i++){Block(x+way.x*i,v+way.z*i,.6f);Foot(x+way.x*i,v+way.z*i,.8f);}
        }
        public void Bridge(float x0,float x1,float v,float y,float half)
        {
            for(float x=x0;x<x1;x+=.31f)
            {
                float t=(x-x0)/(x1-x0),sag=-.10f*4*t*(1-t),tone=R.Range(.7f,1.2f);
                wood.Tint=new Color(tone,tone*.92f,tone*.88f,1);
                wood.Box(new Vector3(x+.14f,y+sag-.05f,zero+v+R.Range(-.06f,.06f)),new Vector3(.27f,.10f,half*2+R.Range(-.05f,.25f)),Quaternion.Euler(R.Range(-1.5f,1.5f),R.Range(-2.5f,2.5f),0),.02f);
            }
            wood.Tint=new Color(.75f,.7f,.72f,1);
            foreach(int k in new[]{-1,1})
            {
                foreach(float x in new[]{x0-.1f,x1+.1f}){wood.Box(new Vector3(x,y+.45f,zero+v+k*(half+.12f)),new Vector3(.19f,1.5f,.19f),Quaternion.identity,.03f);Block(x,v+k*(half+.25f),.26f);}
                foreach(float up in new[]{1.05f,.55f}){wood.Tint=new Color(1.1f,.95f,.75f,1);Bough(new Vector3(x0-.1f,y+up,zero+v+k*(half+.12f)),new Vector3(x1+.1f,y+up,zero+v+k*(half+.12f)),.045f,-.16f,1,6);}
                for(float x=x0+.7f;x<x1;x+=.8f){float t=(x-x0)/(x1-x0);wood.Box(new Vector3(x,y+.42f-.16f*4*t*(1-t),zero+v+k*(half+.12f)),new Vector3(.035f,.95f,.035f),Quaternion.identity,0);}
            }
            wood.Tint=new Color(.55f,.5f,.55f,1);foreach(int k in new[]{-1,1})Bough(new Vector3(x0-.6f,y-.22f,zero+v+k*half*.7f),new Vector3(x1+.6f,y-.22f,zero+v+k*half*.7f),.15f,-.08f,1,8);
        }
    }
    sealed partial class Kit
    {
        public void Standard(float x,float v,float high) // a torn banner on a leaning spear
        {
            var p=On(x,v,-.1f);var turn=Quaternion.Euler(R.Range(-7f,7f),R.Range(-25f,25f),R.Range(-11f,11f));
            wood.Tint=new Color(.62f,.55f,.55f,1);wood.Box(p+turn*Vector3.up*high/2,new Vector3(.09f,high,.09f),turn,.02f);
            stone.Tint=new Color(1.2f,1.2f,1.3f,1);stone.Turned(p+turn*Vector3.up*high,turn,new[]{(0f,.04f),(.10f,.11f),(.5f,0f)},4);
            const int n=7;float w=R.Range(1.0f,1.5f),tone=R.Range(.75f,1.1f);
            for(int i=0;i<n;i++)
            {
                float a=i/(float)n,b=(i+1f)/n,long_=high*.42f*(1-.45f*a)*R.Range(.7f,1.05f);
                Vector3 P(float t,float down)=>p+turn*new Vector3(.05f+t*w,high-.18f-down-.10f*t*t,.13f*Sin(t*5));
                cloth.Tint=new Color(.50f*tone,.50f*tone,.58f*tone,1)*(i%2==0?1:.84f);
                foreach(var o in new[]{Vector3.back,Vector3.forward})cloth.Quad(P(a,long_),P(a,0),P(b,0),P(b,long_*R.Range(.85f,1.1f)),o);
            }
            Block(x,v,.2f);Foot(x,v,.35f);
        }
        public void Wheel(float x,float v,float size)
        {
            var at=Matrix4x4.TRS(On(x,v,size*.42f),Quaternion.Euler(R.Range(-22f,-8f),R.Range(-35f,35f),0),Vector3.one*size);wood.At=at;wood.Tint=new Color(.78f,.70f,.68f,1);
            for(int i=0;i<16;i++){float a=i*PI/8;if(i==5)continue;wood.Box(new Vector3(Cos(a)*.9f,Sin(a)*.9f,0),new Vector3(.38f,.17f,.18f),Quaternion.Euler(0,0,a*Rad2Deg+90),.03f);}
            for(int i=0;i<4;i++)wood.Box(Vector3.zero,new Vector3(1.75f,.10f,.10f),Quaternion.Euler(0,0,i*45),.02f);
            wood.Turned(new Vector3(0,0,-.16f),Quaternion.Euler(90,0,0),new[]{(0f,.17f),(.32f,.17f)},10);
            wood.At=Matrix4x4.identity;for(int i=-1;i<=1;i++)Block(x+i*.55f*size,v,.42f*size);Foot(x,v,size);
        }
        // A stone knight as tall as a house, sunk to the waist, leaning on a sword.
        public void Colossus(float x,float v,float turn,float size)
        {
            var at=Matrix4x4.TRS(On(x,v,-.3f),Quaternion.Euler(0,turn,-5),Vector3.one*size);stone.At=at;
            stone.Tint=new Color(1.35f,1.36f,1.46f,1);
            stone.Turned(new Vector3(0,-.2f,0),Quaternion.identity,new[]{(0f,1.35f),(.5f,1.42f),(1.2f,1.2f),(2.0f,1.38f),(2.5f,1.2f),(2.8f,.55f)},12);
            for(int i=0;i<4;i++)stone.Box(new Vector3(0,.35f+i*.42f,-1.22f+.05f*i),new Vector3(1.9f-.14f*i,.36f,.42f),Quaternion.Euler(-6,0,0),.08f);
            stone.Tint=new Color(1.55f,1.55f,1.64f,1);
            foreach(int k in new[]{-1,1})
            {
                for(int i=0;i<3;i++)stone.Turned(new Vector3(k*(1.35f+.10f*i),2.42f-i*.30f,-.05f),Quaternion.Euler(0,0,-k*24),new[]{(-.30f,.74f-.05f*i),(.0f,.72f-.05f*i),(.26f,.42f),(.36f,0f)},12);
                stone.Limb(new[]{new Vector3(k*1.55f,2.0f,-.1f),new Vector3(k*1.85f,1.25f,-.5f),new Vector3(k*1.2f,1.05f,-1.45f),new Vector3(k*.35f,1.35f,-1.95f)},t=>Lerp(.44f,.32f,t),9);
                stone.Box(new Vector3(k*.22f,1.42f,-2.02f),new Vector3(.42f,.46f,.52f),Quaternion.Euler(0,k*14,0),.10f);
            }
            // The helm: a dome, a brow, a dark slit and a ridge.
            stone.Turned(new Vector3(0,2.55f,-.25f),Quaternion.Euler(9,0,0),new[]{(0f,.44f),(.18f,.60f),(.62f,.64f),(.95f,.55f),(1.18f,.32f),(1.26f,0f)},14);
            stone.Box(new Vector3(0,3.28f,-.86f),new Vector3(1.05f,.13f,.24f),Quaternion.Euler(9,0,0),.04f);stone.Box(new Vector3(0,3.02f,-.93f),new Vector3(.15f,.62f,.18f),Quaternion.Euler(9,0,0),.04f);
            stone.Box(new Vector3(0,3.5f,-.25f),new Vector3(.12f,.66f,1.15f),Quaternion.Euler(9,0,0),.04f);
            stone.Tint=new Color(.08f,.08f,.12f,1);foreach(int k in new[]{-1,1})stone.Box(new Vector3(k*.28f,3.16f,-.86f),new Vector3(.40f,.09f,.08f),Quaternion.Euler(9,0,0),.01f);
            stone.Tint=new Color(1.12f,1.14f,1.22f,1);
            stone.Box(new Vector3(0,.55f,-2.1f),new Vector3(.52f,2.1f,.15f),Quaternion.Euler(3,0,0),.06f);stone.Box(new Vector3(0,1.72f,-2.05f),new Vector3(1.75f,.24f,.28f),Quaternion.Euler(3,0,0),.06f);
            stone.Box(new Vector3(0,2.12f,-2.03f),new Vector3(.17f,.72f,.17f),Quaternion.Euler(3,0,0),.04f);stone.Turned(new Vector3(0,2.46f,-2.01f),Quaternion.identity,new[]{(0f,.10f),(.10f,.19f),(.24f,.17f),(.32f,0f)},10);
            stone.At=Matrix4x4.identity;
            for(int i=-2;i<=2;i++){Block(x+i*.72f*size,v-.2f*size,.95f*size);Foot(x+i*.72f*size,v-.2f*size,1.1f*size);}
            Block(x,v-1.7f*size,.8f*size);Foot(x,v-1.6f*size,1.1f*size);
        }
        // What stands of the great west wall: an empty rose window over a pointed door.
        public void RoseWall(float x,float v)
        {
            var c=On(x,v);c.y=Max(c.y,0);float mid=5.1f;const float r=2.7f;
            stone.Tint=new Color(.92f,.95f,1.02f,1);
            foreach(int k in new[]{-1,1})
            {
                for(int i=0;i<6;i++)stone.Box(new Vector3(c.x+k*4.1f,c.y+.62f+i*1.22f-.1f,c.z),new Vector3(1.75f-.07f*i,1.2f,1.5f),Quaternion.Euler(0,R.Range(-1.5f,1.5f),0),.07f);
                stone.Turned(new Vector3(c.x+k*4.1f,c.y+7.1f,c.z),Quaternion.identity,new[]{(0f,.6f),(.3f,.72f),(.5f,.4f),(k<0?2.0f:.9f,0f)},8);
                stone.Arch(c.x+k*7.0f,c.y-.2f,c.z,4.2f,k<0?4.6f:3.3f,1.0f,1.15f,1.5f,1.1f);
                for(int i=0;i<4;i++)stone.Box(new Vector3(c.x+k*(5.4f+i*1.1f),c.y+(k<0?4.6f:3.3f)+R.Range(-.1f,.3f),c.z),new Vector3(R.Range(.7f,1.1f),R.Range(.4f,1.1f),.95f),Quaternion.Euler(0,0,R.Range(-7f,7f)),.08f);
            }
            stone.Box(c.x,c.y-.1f,c.z,6.6f,2.0f,1.1f,.08f);
            for(int i=0;i<28;i++){float a=(i+.5f)*PI/14;stone.Tint=new Color(1.05f,1.08f,1.14f,1);if(i==3 || i==4)continue;stone.Box(new Vector3(c.x+Cos(a)*r,c.y+mid+Sin(a)*r,c.z),new Vector3(.66f,.58f,1.0f),Quaternion.Euler(0,0,a*Rad2Deg+90),.07f);}
            stone.Tint=new Color(1.0f,1.03f,1.1f,1);
            for(int i=0;i<8;i++)
            {
                float a=i*PI/4;if(i!=1)stone.Box(new Vector3(c.x+Cos(a)*1.55f,c.y+mid+Sin(a)*1.55f,c.z),new Vector3(1.75f,.17f,.36f),Quaternion.Euler(0,0,a*Rad2Deg),.04f);
                float b=a+PI/8;for(int j=0;j<7;j++){float q=j*2*PI/7;if(i!=1)stone.Box(new Vector3(c.x+Cos(b)*1.75f+Cos(q)*.50f,c.y+mid+Sin(b)*1.75f+Sin(q)*.50f,c.z),new Vector3(.46f,.13f,.30f),Quaternion.Euler(0,0,q*Rad2Deg+90),.03f);}
            }
            stone.Turned(new Vector3(c.x,c.y+mid,c.z-.2f),Quaternion.Euler(90,0,0),new[]{(0f,.62f),(.4f,.62f)},12);
            for(float u=-8.6f;u<=8.7f;u+=.8f){Block(x+u,v,.8f);Foot(x+u,v,1.0f);}
        }
        // Planks laid across the way on two beams, with posts along the sides.
        // Planks end where an open place begins.
        static bool Ashore(Vector2 q)
        {
            foreach(var w in Ways){if(Max(w.ra,w.rb)<9)continue;var d=w.b-w.a;float t=d.sqrMagnitude<.01f?0:Clamp01(Vector2.Dot(q-w.a,d)/d.sqrMagnitude);if((q-w.a-d*t).magnitude<Lerp(w.ra,w.rb,t)-.2f)return true;}
            return false;
        }
        public void Deck(Vector2 a,Vector2 b,float half)
        {
            var way=(b-a).normalized;var side=new Vector2(way.y,-way.x);float length=(b-a).magnitude;var turn=Quaternion.LookRotation(new Vector3(way.x,0,way.y));
            for(float run=0;run<length;run+=.37f)
            {
                var q=a+way*run;float tone=R.Range(.95f,1.45f);if(R.value<.035f || Ashore(q))continue;
                // Two or three planks end to end, their joints never in one line.
                for(float u=-half+R.Range(-.15f,.15f);u<half-.4f;)
                {
                    float w=R.Range(2.6f,4.6f);if(u+w>half-1.2f)w=half+R.Range(-.15f,.15f)-u;var o=q+side*(u+w/2);u+=w;tone*=R.Range(.88f,1.12f);
                    wood.Tint=new Color(tone,tone*.93f,tone*.92f,1);wood.Box(On(o.x,o.y,.02f),new Vector3(w-.03f,.10f,.33f),turn*Quaternion.Euler(R.Range(-1.2f,1.2f),R.Range(-1.2f,1.2f),R.Range(-.6f,.6f)),.02f);
                }
            }
            int posts=0;
            for(float run=.6f;run<length;run+=2.6f,posts++)foreach(int k in new[]{-1,1})
            {
                var q=a+way*run+side*k*(half+.12f);if(Ashore(q))continue;wood.Tint=new Color(.62f,.58f,.60f,1);var foot=On(q.x,q.y);foot.y=-.5f;
                wood.Turned(foot,Quaternion.Euler(R.Range(-3f,3f),0,R.Range(-3f,3f)),new[]{(0f,.13f),(1.45f,.12f),(1.5f,0f)},8);Block(q.x,q.y,.14f);
                if(posts%4==1 && k<0)bake.Lantern(stone,q.x,On(q.x,q.y).y+.62f,zero+q.y);
            }
        }
    }
}
}
