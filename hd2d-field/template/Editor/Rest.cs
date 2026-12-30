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
// Things for a resting place: a fire, tents, a kitchen, seats, a hammock and a warm pool.
public sealed partial class Maker
{
    sealed partial class Kit
    {
        public readonly Solid ember=new(),paper=new(),fabric=new();
        static readonly Color Cream=new(1.16f,1.00f,.84f,1),Indigo=new(.22f,.17f,.62f,1),Gold=new(1.45f,.98f,.36f,1),Rope=new(1.25f,.98f,.66f,1),Timber=new(.92f,.80f,.72f,1);
        static Color Times(Color c,float k)=>new(c.r*k,c.g*k,c.b*k,c.a);
        // Quarters of Art/Fabric.png, from the top left: two rugs, a quilt, a panel with a star.
        static Rect Cloth_(int n)=>new(n%2*.5f+.004f,n<2?.504f:.004f,.492f,.492f);

        // A sheet of cloth through a grid of points. Both sides are made; the inner one is darker.
        static void Sheet(Solid s,Vector3[,] g,Func<Vector3,Vector3> outward,Func<int,int,Color> tint,float inner=.55f)
        {
            for(int j=0;j+1<g.GetLength(1);j++)for(int i=0;i+1<g.GetLength(0);i++)
            {
                var o=outward((g[i,j]+g[i+1,j+1])/2);var c=tint(i,j);
                s.Tint=c;s.Quad(g[i,j],g[i,j+1],g[i+1,j+1],g[i+1,j],o);
                if(inner>0){s.Tint=Times(c,inner);s.Quad(g[i,j],g[i,j+1],g[i+1,j+1],g[i+1,j],-o);}
            }
        }
        void Line(Vector3 a,Vector3 b,float r,float sag,Color c)
        {
            var path=new List<Vector3>();for(int i=0;i<=8;i++){float t=i/8f;path.Add(Vector3.Lerp(a,b,t)-Vector3.up*sag*4*t*(1-t));}
            wood.Tint=c;wood.Limb(path,_=>r,5);
        }
        void Peg(Vector3 p){wood.Tint=Timber;wood.Box(p+Vector3.up*.10f,new Vector3(.08f,.34f,.08f),Quaternion.Euler(0,20,14),.01f);}
        void Cushion(Vector3 p,float w,float d,float turn,Color c)
        {
            cloth.Tint=c;cloth.Box(p+Vector3.up*.09f,new Vector3(w,.19f,d),Quaternion.Euler(R.Range(-3f,3f),turn,R.Range(-3f,3f)),.075f);
            cloth.Tint=Gold;foreach(int a in new[]{-1,1})foreach(int b in new[]{-1,1})cloth.Box(p+Quaternion.Euler(0,turn,0)*new Vector3(a*w*.5f,.09f,b*d*.5f),Vector3.one*.07f,Quaternion.identity,.02f);
        }
        void Spread(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int art,float tone,Vector3 up) // a painted cloth, a b along its left side
        {
            fabric.Tint=new Color(tone,tone,tone,1);fabric.Quad(a,b,c,d,up,Cloth_(art),1);
        }
        void Glow(Vector3 p,float reach,float k=1){bake.lamps.Add(new Vector4(p.x,p.y,p.z,reach));bake.lampColours.Add(new Color(2.6f,1.42f,.60f)*k);}
        // A lantern of iron and paper that hangs from this point.
        void Paper(Vector3 top,float size)
        {
            var p=top-Vector3.up*.62f*size;
            paper.Turned(p,Quaternion.identity,new[]{(0f,.11f*size),(.06f*size,.17f*size),(.30f*size,.18f*size),(.40f*size,.12f*size)},8);
            wood.Tint=new Color(.45f,.32f,.28f,1);
            foreach(float y in new[]{-.03f,.40f})wood.Turned(p+Vector3.up*y*size,Quaternion.identity,new[]{(0f,.13f*size),(.05f*size,.13f*size)},8);
            foreach(float y in new[]{.12f,.25f})wood.Turned(p+Vector3.up*y*size,Quaternion.identity,new[]{(0f,.186f*size),(.018f*size,.186f*size)},8);
            for(int i=0;i<4;i++){float a=i*PI/2+PI/4;wood.Box(p+new Vector3(Cos(a)*.178f,.18f,Sin(a)*.178f)*size,new Vector3(.02f,.34f,.02f)*size,Quaternion.identity,0);}
            wood.Box(p+Vector3.up*.53f*size,new Vector3(.02f,.18f*size,.02f),Quaternion.identity,0);
            cloth.Tint=new Color(.85f,.16f,.18f,1);cloth.Box(p-Vector3.up*.13f*size,new Vector3(.035f,.18f*size,.035f),Quaternion.identity,0);
        }
        public void Lamp(float x,float v,float up) // a small standing lantern
        {
            var p=On(x,v,up);Paper(p+Vector3.up*.60f,.92f);Glow(p+new Vector3(0,.4f,-.3f),4.2f,.8f);
        }

        // Circles set close together, so that a hero slides along them without bumps.
        void Row(float x,float v,Quaternion spin,float from,float to,float z,float r)
        {
            int n=CeilToInt((to-from)/.17f);for(int i=0;i<=n;i++){var o=spin*new Vector3(Lerp(from,to,i/(float)n),0,z);Block(x+o.x,v+o.z,r);}
        }
        public void Bonfire(float x,float v)
        {
            var p=On(x,v);
            stone.Tint=new Color(.20f,.18f,.20f,1);stone.Turned(p-Vector3.up*.04f,Quaternion.identity,new[]{(0f,1.05f),(.07f,1.0f),(.12f,.6f)},18);
            for(int i=0;i<15;i++)
            {
                float a=i*2*PI/15+R.Range(-.05f,.05f),s=R.Range(.40f,.54f),tone=R.Range(.78f,1.12f);stone.Tint=new Color(tone,tone*.97f,tone,1);
                stone.Box(p+new Vector3(Cos(a)*1.20f,s*.30f,Sin(a)*1.20f),new Vector3(s*1.05f,s*.95f,s*.95f),Quaternion.Euler(R.Range(-8f,8f),-a*Rad2Deg+R.Range(-10f,10f),R.Range(-8f,8f)),.13f);
            }
            for(int i=0;i<8;i++) // logs leaning together, their inner ends alight
            {
                float a=i*PI/4+.2f;var from=p+new Vector3(Cos(a)*.86f,.10f,Sin(a)*.86f);var to=p+new Vector3(Cos(a)*.08f,.52f+.05f*(i%3),Sin(a)*.08f);
                wood.Tint=new Color(.46f,.34f,.30f,1);Bough(from,to,.105f,0,.8f,7);
                var end=(from-to).normalized;wood.Tint=new Color(1.3f,1.0f,.72f,1);wood.Turned(from,Quaternion.FromToRotation(Vector3.up,end),new[]{(0f,.10f),(.03f,.095f)},8);
            }
            for(int i=0;i<34;i++){var o=R.insideUnitCircle*.72f;ember.Box(p+new Vector3(o.x,.09f+.10f*(1-o.magnitude),o.y),Vector3.one*R.Range(.05f,.12f),R.rotation,.01f);}
            foreach(var (dx,dz,w,h) in new[]{(0f,-.10f,1.75f,2.0f),(-.34f,.14f,1.15f,1.45f),(.36f,.10f,1.10f,1.35f),(.08f,-.42f,.95f,.95f)})bake.blazes.Add((p+new Vector3(dx,.12f,dz),w,h));
            bake.lamps.Add(new Vector4(x,p.y+1.0f,p.z-.2f,15));bake.lampColours.Add(Torch*1.15f);
            // A pot hangs from three poles.
            var top=p+Vector3.up*2.95f;
            foreach(float a in new[]{-2.62f,-.52f,1.57f})
            {
                var foot=p+new Vector3(Cos(a)*1.62f,-.05f,Sin(a)*1.50f);wood.Tint=Timber;Bough(foot,top+(top-foot).normalized*.36f,.075f,0,.8f,7);
            }
            wood.Tint=Rope;for(int i=0;i<4;i++)wood.Turned(top+Vector3.up*(-.14f+i*.07f),Quaternion.Euler(6*(i%2),0,5),new[]{(0f,.14f),(.035f,.155f),(.07f,.14f)},9);
            gold.Tint=new Color(.26f,.25f,.30f,1);
            for(int i=0;i<9;i++)gold.Box(top-Vector3.up*(.18f+i*.105f),new Vector3(i%2==0?.07f:.025f,.12f,i%2==0?.025f:.07f),Quaternion.identity,.01f);
            var pot=p+Vector3.up*1.22f;
            gold.Tint=new Color(.17f,.16f,.20f,1);gold.Turned(pot,Quaternion.identity,new[]{(0f,.16f),(.07f,.33f),(.22f,.42f),(.38f,.40f),(.46f,.35f),(.50f,.41f),(.54f,.41f)},14);
            cloth.Tint=new Color(1.25f,.72f,.28f,1);cloth.Turned(pot+Vector3.up*.50f,Quaternion.identity,new[]{(0f,.37f),(.05f,.36f)},12);
            for(int i=0;i<7;i++){var o=R.insideUnitCircle*.26f;cloth.Tint=i%2==0?new Color(.95f,.30f,.16f,1):new Color(.45f,.75f,.25f,1);cloth.Box(pot+new Vector3(o.x,.56f,o.y),Vector3.one*.07f,R.rotation,.02f);}
            gold.Tint=new Color(.26f,.25f,.30f,1);for(int i=0;i<9;i++){float a=(i+.5f)*PI/9;gold.Box(pot+new Vector3(Cos(a)*.40f,.50f+Sin(a)*.44f,0),new Vector3(.035f,.17f,.035f),Quaternion.Euler(0,0,a*Rad2Deg),0);}
            Block(x,v,1.42f);Foot(x,v,1.3f);
        }
        public void Rug(float x,float v,float turn,float w,float d,int art)
        {
            var spin=Quaternion.Euler(0,turn,0);const int n=6;
            Vector3 P(float a,float b){var o=spin*new Vector3(a*w/2,0,b*d/2);return On(x+o.x,v+o.z,.045f);}
            var all=Cloth_(art);
            for(int i=0;i<n;i++)
            {
                float a=i*2f/n-1,b=(i+1)*2f/n-1;fabric.Tint=Color.white;
                fabric.Quad(P(a,-1),P(a,1),P(b,1),P(b,-1),Vector3.up,new Rect(all.x+all.width*i/n,all.y,all.width/n,all.height),1);
            }
            cloth.Tint=Cream;int f=RoundToInt(d/.10f);
            for(int i=0;i<=f;i++)foreach(int s in new[]{-1,1}){var q=P(s*(1+.10f/w),i*2f/f-1);cloth.Box(q,new Vector3(.15f,.02f,.04f),spin*Quaternion.Euler(0,R.Range(-14f,14f),0),0);}
        }
        public void Bench(float x,float v,float turn,bool blanket)
        {
            var spin=Quaternion.Euler(0,turn,0);const float l=1.25f,r=.31f;var c=On(x,v);
            wood.At=cloth.At=fabric.At=stone.At=Matrix4x4.TRS(c,spin,Vector3.one);
            wood.Tint=new Color(.74f,.60f,.54f,1);wood.Limb(new[]{new Vector3(-l,.34f,0),new Vector3(-.4f,.345f,.01f),new Vector3(.4f,.335f,-.01f),new Vector3(l,.34f,0)},t=>r*(1-.05f*t),12,.05f,1);
            foreach(int s in new[]{-1,1})
            {
                var q=Quaternion.FromToRotation(Vector3.up,Vector3.right*s);
                wood.Tint=new Color(1.35f,1.02f,.70f,1);wood.Turned(new Vector3(s*l,.34f,0),q,new[]{(0f,.27f),(.02f,.265f)},12);wood.Tint=new Color(1.0f,.72f,.48f,1);wood.Turned(new Vector3(s*(l+.021f),.34f,0),q,new[]{(0f,.17f),(.004f,.16f)},12);wood.Tint=new Color(1.4f,1.08f,.76f,1);wood.Turned(new Vector3(s*(l+.026f),.34f,0),q,new[]{(0f,.10f),(.004f,.09f)},10);
                stone.Tint=new Color(.8f,.8f,.86f,1);stone.Box(new Vector3(s*.72f,.08f,0),new Vector3(.34f,.24f,.74f),Quaternion.Euler(0,s*6,0),.07f);
            }
            wood.Tint=new Color(1.05f,.84f,.66f,1);wood.Box(0,.60f,0,2*l-.12f,.06f,.40f,.02f); // hewn flat on top
            float at=blanket?-.55f:.50f;Color one=blanket?Cream:Indigo,two=blanket?new Color(.70f,.20f,.26f,1):Cream;
            Cushion(new Vector3(at-.02f,.655f,0),.50f,.42f,8,one);Cushion(new Vector3(at+(blanket?-.0f:.0f)+(blanket?.0f:-.52f),blanket?.82f:.655f,.02f),.46f,.40f,-12,two);
            // A folded cloth hangs over the other end.
            float a=-at-.36f,b=-at+.36f;int art=blanket?0:1;var all=Cloth_(art);
            Rect Strip(float lo,float hi)=>new(all.x,all.y+all.height*lo,all.width,all.height*(hi-lo));
            fabric.Tint=Color.white;fabric.Quad(new(a,.675f,-.22f),new(a,.675f,.22f),new(b,.675f,.22f),new(b,.675f,-.22f),Vector3.up,Strip(.45f,1),1);
            fabric.Quad(new(a,.14f,-.36f),new(a,.675f,-.22f),new(b,.675f,-.22f),new(b,.14f,-.36f),Vector3.back,Strip(0,.45f),1);
            wood.At=cloth.At=fabric.At=stone.At=Matrix4x4.identity;
            Row(x,v,spin,-1.02f,1.02f,0,.38f);for(int i=-2;i<=2;i++){var o=spin*new Vector3(i*.5f,0,0);Foot(x+o.x,v+o.z,.46f);}
        }

        // A round pavilion: a cream roof that sags between its ribs, walls of cream and indigo, its front tied open.
        public void Pavilion(float x,float v)
        {
            var c=On(x,v);wood.At=cloth.At=fabric.At=gold.At=stone.At=paper.At=Matrix4x4.Translate(c);
            const int ribs=10,parts=4,around=ribs*parts,rows=9;const float eave=2.50f,peak=4.95f,open=39;
            Vector3 On_(float a,float r,float y)=>new(Cos(a)*r*1.05f,y,Sin(a)*r*.94f);
            float Rib(int i)=>-PI/2+PI/ribs+i*2*PI/around; // a panel, not a rib, faces the camera
            Vector3 Out(Vector3 p)=>new Vector3(p.x,0,p.z).normalized;
            float Sag(int i)=>Sin(PI*(((i%parts)+parts)%parts)/parts);
            Vector3 Roof(int i,float t)
            {
                float s=Sag(i),r=Lerp(3.42f,.24f,t)-.10f*s*Sin(PI*t);
                return On_(Rib(i),r-.10f*s*(1-t),Lerp(eave,peak,.62f*t+.38f*t*t*t)-.15f*s*Sin(PI*Min(1,t*1.1f+.12f)));
            }
            var roof=new Vector3[around+1,rows+1];for(int i=0;i<=around;i++)for(int j=0;j<=rows;j++)roof[i,j]=Roof(i,j/(float)rows);
            Sheet(cloth,roof,p=>Out(p)+Vector3.up*.9f,(i,j)=>{bool rim=j==0;float tone=(i/parts%2==0?1:.90f)*Lerp(.94f,1.08f,Sag(i));return rim?Times(Indigo,1.15f):j==1 && i%1==0 && false?Gold:Times(Cream,tone);},.42f);
            for(int i=0;i<around;i+=parts) // ribs, sewn over with rope
            {
                var path=new List<Vector3>();for(int j=0;j<=rows;j++)path.Add(Roof(i,j/(float)rows)+(Out(Roof(i,0))*.5f+Vector3.up)*.025f);
                wood.Tint=Rope;wood.Limb(path,_=>.040f,5);
            }
            for(int i=0;i<around;i++) // gold cord along the top of the hem
            {
                var a=Vector3.Lerp(roof[i,1],roof[i,0],.08f);var b=Vector3.Lerp(roof[i+1,1],roof[i+1,0],.08f);wood.Tint=Gold;wood.Limb(new[]{a+Out(a)*.02f+Vector3.up*.02f,b+Out(b)*.02f+Vector3.up*.02f},_=>.030f,4);
            }
            // The hem hangs in scallops with a gold edge and tassels.
            var hem=new Vector3[around*2+1,3];
            for(int i=0;i<=around*2;i++)
            {
                var p=Vector3.Lerp(roof[i/2,0],roof[Min(i/2+1,around),0],i%2*.5f);float drop=.20f+.13f*Abs(Sin(i*PI/4));
                hem[i,0]=p;hem[i,1]=p+Out(p)*.03f-Vector3.up*(drop-.065f);hem[i,2]=p+Out(p)*.035f-Vector3.up*drop;
            }
            Sheet(cloth,hem,Out,(i,j)=>j==1?Gold:i/8%2==0?Cream:Times(Cream,.90f),.5f);
            for(int i=0;i<around*2;i+=4){var p=hem[i,2];cloth.Tint=Gold;cloth.Box(p-Vector3.up*.07f,new Vector3(.05f,.15f,.05f),Quaternion.identity,.01f);}
            // Walls: from one side of the opening round the back to the other.
            const int sides=36;float from=(-90+open)*Deg2Rad,span=(360-2*open)*Deg2Rad;
            var wall=new Vector3[sides+1,6];
            for(int i=0;i<=sides;i++)for(int j=0;j<=5;j++){float a=from+span*i/sides,t=j/5f;wall[i,j]=On_(a,Lerp(3.42f,3.10f,t)-.10f*Sin(PI*t)-.035f*(i%2),eave*t+.02f);}
            bool Blue(int i)=>i/4%2==1;
            Sheet(cloth,wall,Out,(i,j)=>{var q=Blue(i)?Indigo:Cream;bool edge=Blue(i) && (i%4==0 || i%4==3) ;return j==0?Times(Indigo,.8f):Times(q,(i%2==0?1:.92f)*(edge?1.08f:1));},.62f);
            for(int i=4;i<sides;i+=4) // gold seams between the panels
            {
                var path=new List<Vector3>();for(int j=0;j<=5;j++)path.Add(wall[i,j]+Out(wall[i,j])*.02f);wood.Tint=Gold;wood.Limb(path,_=>.028f,4);
            }
            foreach(int s in new[]{-1,1}) // the lily and the moon, on the panels beside the door
            {
                float a=(-90+s*62)*Deg2Rad;var mid=On_(a,3.36f,1.12f);var o=Out(mid);var side=Vector3.Cross(Vector3.up,o);var up=(Vector3.up-o*.14f).normalized;
                fabric.Tint=new Color(1.0f,.96f,.90f,1);const float h=.62f;fabric.Quad(mid-side*h-up*h,mid-side*h+up*h,mid+side*h+up*h,mid+side*h-up*h,o,Cloth_(3),1);
                foreach(int e in new[]{-1,1}){wood.Tint=Gold;wood.Limb(new[]{mid+side*h*e-up*h+o*.01f,mid+side*h*e+up*h+o*.01f},_=>.028f,4);wood.Limb(new[]{mid-side*h+up*h*e+o*.01f,mid+side*h+up*h*e+o*.01f},_=>.028f,4);}
            }
            // Curtains, drawn aside and tied.
            foreach(int s in new[]{-1,1})
            {
                const int cols=9,down=10;var drape=new Vector3[cols+1,down+1];
                for(int i=0;i<=cols;i++)for(int j=0;j<=down;j++)
                {
                    float y=eave*j/down,u=i/(float)cols;const float tie=.95f;
                    float inner=y>tie?Lerp(31,4,Pow((y-tie)/(eave-tie),1.5f)):Lerp(26,31,y/tie),outer=y>tie?40:Lerp(42,38,y/tie);
                    float a=(-90+s*Lerp(outer,inner,u))*Deg2Rad;drape[i,j]=On_(a,3.26f+.075f*Sin(i*2.1f)*(1-.4f*y/eave)-.06f*y/eave,y+.03f);
                }
                Sheet(cloth,drape,Out,(i,j)=>i==cols-1?Gold:Times(Indigo,(i%2==0?1.35f:.95f)*Lerp(.8f,1.1f,j/(float)down)),.6f);
                var knot=On_((-90+s*35)*Deg2Rad,3.30f,.97f);cloth.Tint=Gold;cloth.Box(knot,new Vector3(.40f,.07f,.20f),Quaternion.Euler(0,-s*35,0),.02f);cloth.Box(knot+new Vector3(s*-.05f,-.17f,-.06f),new Vector3(.05f,.26f,.05f),Quaternion.identity,.02f);
                wood.Tint=Timber;var post=On_((-90+s*41)*Deg2Rad,3.22f,0);wood.Turned(post-Vector3.up*.1f,Quaternion.identity,new[]{(0f,.085f),(eave+.15f,.075f)},8);
            }
            { // a small banner over the door
                var a=Roof(-parts/2+0,0);float z=On_(-PI/2,3.55f,0).z;
                cloth.Tint=Indigo;cloth.Quad(new(-.62f,eave-.02f,z),new(-.62f,eave+.10f,z+.04f),new(.62f,eave+.10f,z+.04f),new(.62f,eave-.02f,z),Vector3.back);
                cloth.Tri(new(-.62f,eave-.02f,z),new(0,eave-.46f,z-.02f),new(.62f,eave-.02f,z),Vector3.back);
                foreach(int s in new[]{-1,1}){wood.Tint=Gold;wood.Limb(new[]{new Vector3(s*.62f,eave-.02f,z-.01f),new Vector3(0,eave-.46f,z-.03f)},_=>.026f,4);}
                gold.Tint=Color.white;gold.Turned(new Vector3(0,eave-.19f,z-.06f),Quaternion.Euler(-90,0,0),new[]{(0f,.13f),(.03f,.12f)},4);
            }
            // The crown: a collar of rope, a gold finial and a pennant.
            wood.Tint=Rope;for(int i=0;i<4;i++)wood.Turned(new Vector3(0,peak-.12f+i*.06f,0),Quaternion.identity,new[]{(0f,.27f-.02f*i),(.03f,.30f-.02f*i),(.06f,.27f-.02f*i)},12);
            wood.Tint=Timber;wood.Turned(new Vector3(0,peak,0),Quaternion.identity,new[]{(0f,.07f),(1.0f,.05f)},8);
            gold.Tint=Color.white;gold.Turned(new Vector3(0,peak+.95f,0),Quaternion.identity,new[]{(0f,.05f),(.05f,.12f),(.14f,.14f),(.22f,.09f),(.42f,0f)},10);
            var flag=new Vector3[7,2];for(int i=0;i<=6;i++){float t=i/6f;flag[i,0]=new(.05f+t*.95f,peak+.52f+.17f*t-.05f*Sin(t*5),.09f*Sin(t*6));flag[i,1]=new(.05f+t*.95f,peak+.88f-.17f*t-.05f*Sin(t*5),.09f*Sin(t*6));}
            Sheet(cloth,flag,_=>Vector3.back,(i,j)=>i==0?Gold:Indigo,.8f);
            // Guy ropes.
            foreach(int i in new[]{1,2,3,6,7,8})
            {
                var a=roof[i*parts,0];var o=Out(a);var g=a+o*1.35f;g.y=0;Line(a,g,.022f,.04f,Rope);Peg(g);
            }
            // Inside: a bed with furs, a chest, a rug and a lantern.
            stone.Tint=new Color(.34f,.30f,.32f,1);stone.Turned(new Vector3(0,-.02f,0),Quaternion.identity,new[]{(0f,3.1f),(.035f,3.1f)},24);
            Spread(new(-1.45f,.06f,-3.35f),new(-1.45f,.06f,-1.15f),new(1.45f,.06f,-1.15f),new(1.45f,.06f,-3.35f),0,1.05f,Vector3.up);
            wood.Tint=Timber;wood.Box(-.55f,.02f,.35f,2.9f,.34f,1.45f,.04f);foreach(int s in new[]{-1,1})wood.Box(-.55f+s*1.42f,.02f,.35f,.13f,.78f,1.5f,.03f);
            cloth.Tint=Cream;cloth.Box(-.55f,.34f,.35f,2.66f,.20f,1.32f,.07f);
            Spread(new(-.75f,.552f,-.34f),new(-.75f,.552f,1.0f),new(.78f,.552f,1.0f),new(.78f,.552f,-.34f),2,1.05f,Vector3.up);Spread(new(-.75f,.16f,-.36f),new(-.75f,.552f,-.34f),new(.78f,.552f,-.34f),new(.78f,.16f,-.36f),2,.95f,Vector3.back);
            Cushion(new Vector3(-1.52f,.55f,.12f),.52f,.46f,84,Times(Indigo,1.2f));Cushion(new Vector3(-1.50f,.55f,.66f),.52f,.46f,95,Cream);Cushion(new Vector3(-1.22f,.60f,.36f),.40f,.36f,70,new Color(.80f,.24f,.28f,1));
            for(int i=0;i<44;i++){float a=R.value*2*PI,q=Sqrt(R.value);float tone=R.Range(.95f,1.3f);cloth.Tint=new Color(tone,tone*.95f,tone*.86f,1);cloth.Box(new Vector3(.42f+Cos(a)*q*.52f,.60f+.05f*(1-q),-.05f+Sin(a)*q*.36f),new Vector3(.20f,.08f,.13f),Quaternion.Euler(R.Range(-15f,15f),R.value*360,R.Range(-15f,15f)),.03f);}
            wood.Tint=Timber;wood.Box(-2.1f,.02f,-1.0f,.62f,.50f,.55f,.03f);cloth.Tint=new Color(.70f,.20f,.24f,1);cloth.Box(-2.1f,.52f,-1.0f,.30f,.07f,.24f,.01f); // a side table with a book
            var lamp=new Vector3(.0f,eave-.12f,-1.55f);Paper(lamp,1.25f);
            wood.At=cloth.At=fabric.At=gold.At=stone.At=paper.At=Matrix4x4.identity;
            Chest(x+1.55f,v-.55f,-14);
            Glow(c+new Vector3(0,1.55f,-1.75f),7.6f,1.35f);
            Block(x,v,3.42f);Block(x-1.9f,v-1.4f,1.4f);Block(x+1.9f,v-1.4f,1.4f);
            for(int i=0;i<12;i++){float a=i*PI/6;Foot(x+Cos(a)*3.1f,v+Sin(a)*2.8f,.8f);}
        }

        // A small tent for two, its ridge pointing at the camera.
        public void Tent(float x,float v,float turn)
        {
            var at=Matrix4x4.TRS(On(x,v),Quaternion.Euler(0,turn,0),Vector3.one);wood.At=cloth.At=fabric.At=paper.At=at;
            const float w=1.62f,h=2.42f,l=1.75f;const int rows=9,cols=8;
            foreach(int s in new[]{-1,1})
            {
                Vector3 P(float t,float z){float sag=Sin(PI*(z+l)/(2*l));return new(s*(w*(1-t)*(1-.15f*Sin(PI*t))-.05f*sag*Sin(PI*t)),h*t-.09f*sag*t+.02f,z*(1+.03f*(1-t)));}
                var g=new Vector3[cols+1,rows+1];for(int i=0;i<=cols;i++)for(int j=0;j<=rows;j++)g[i,j]=P(j/(float)rows,Lerp(-l,l,i/(float)cols));
                Sheet(cloth,g,_=>new Vector3(s,.7f,0),(i,j)=>j==0?Times(Indigo,.9f):i==0?Gold:i==1?Indigo:Times(Cream,(i%2==0?1:.91f)*(j%3==0?.95f:1)),.5f);
                // The flap, folded back against its side.
                var f=new Vector3[4,7];for(int i=0;i<4;i++)for(int j=0;j<7;j++){float t=j/6f,u=i/3f;var a=P(t,-l);f[i,j]=new Vector3(a.x-s*u*.52f*(1-t)*(.55f+.45f*Abs(t-.45f)*2),a.y,-l-.06f-.09f*Sin(u*3+1));}
                Sheet(cloth,f,_=>Vector3.back,(i,j)=>i==2?Gold:Times(Cream,i%2==0?1.02f:.86f),.6f);
                foreach(float z in new[]{-l*.5f,l*.5f}){var a=P(.42f,z);var b=new Vector3(s*(w+.95f),0,z*1.25f);Line(a,b,.018f,.03f,Rope);Peg(b);}
                foreach(float z in new[]{-l-.10f,l+.10f}){wood.Tint=Timber;Bough(new Vector3(s*(w+.05f),-.05f,z),new Vector3(-s*.26f,h+.38f,z),.062f,0,.85f,7);}
            }
            wood.Tint=Timber;wood.Box(new Vector3(0,h+.02f,0),new Vector3(.10f,.10f,2*l+.5f),Quaternion.identity,.02f);
            wood.Tint=Rope;foreach(float z in new[]{-l-.10f,l+.10f})wood.Turned(new Vector3(0,h-.02f,z),Quaternion.identity,new[]{(0f,.12f),(.07f,.14f),(.15f,.12f)},8);
            cloth.Tint=Times(Cream,.42f);cloth.Tri(new(-w,0,l-.05f),new(0,h,l-.05f),new(w,0,l-.05f),Vector3.back);
            cloth.Tint=Cream;cloth.Tri(new(-w,0,l),new(0,h,l),new(w,0,l),Vector3.forward);
            Spread(new(-1.0f,.05f,-l-1.05f),new(-1.0f,.05f,-l+.25f),new(1.0f,.05f,-l+.25f),new(1.0f,.05f,-l-1.05f),1,1,Vector3.up);
            Spread(new(-.62f,.20f,-l+.45f),new(-.62f,.20f,l-.2f),new(.62f,.20f,l-.2f),new(.62f,.20f,-l+.45f),2,1,Vector3.up);cloth.Tint=Cream;cloth.Box(0,.02f,.3f,1.3f,.17f,2.5f,.05f);
            Cushion(new Vector3(0,.18f,l-.6f),.62f,.40f,0,Indigo);
            Paper(new Vector3(0,h-.22f,-l+.25f),.95f);
            wood.At=cloth.At=fabric.At=paper.At=Matrix4x4.identity;
            var spin=Quaternion.Euler(0,turn,0);var g_=at.MultiplyPoint3x4(new Vector3(0,1.3f,-l-.1f));Glow(g_,5.2f);
            for(int i=0;i<=16;i++)foreach(int k in new[]{-1,1}){var o=spin*new Vector3(k*.95f,0,-1.35f+i*.169f);Block(x+o.x,v+o.z,.88f);}Row(x,v,spin,-.95f,.95f,-1.35f,.88f);
            foreach(float a in new[]{-1.35f,-.45f,.45f,1.35f})foreach(int k in new[]{-1,1}){var o=spin*new Vector3(k*.95f,0,a);Foot(x+o.x,v+o.z,.95f);}
        }

        // An awning over a table: bread, bottles, herbs drying in the smoke.
        public void Kitchen(float x,float v)
        {
            var c=On(x,v);wood.At=cloth.At=fabric.At=gold.At=stone.At=paper.At=Matrix4x4.Translate(c);
            const float w=2.35f,front=-1.25f,back=1.35f,hf=2.75f,hb=2.05f;const int cols=20,rows=6;
            foreach(int s in new[]{-1,1})
            {
                wood.Tint=Timber;Bough(new Vector3(s*w,-.1f,front),new Vector3(s*w,hf+.24f,front),.095f,0,.9f,8);Bough(new Vector3(s*w,-.1f,back),new Vector3(s*w,hb+.24f,back),.095f,0,.9f,8);
                Bough(new Vector3(s*w,hf,front-.25f),new Vector3(s*w,hb,back+.2f),.06f,0,1,6);
                foreach(var (y,z) in new[]{(hf,front),(hb,back)}){wood.Tint=Rope;wood.Turned(new Vector3(s*w,y-.10f,z),Quaternion.identity,new[]{(0f,.13f),(.10f,.15f),(.20f,.13f)},8);}
                Line(new Vector3(s*w,hf,front),new Vector3(s*(w+1.0f),0,front-.35f),.02f,.03f,Rope);Peg(new Vector3(s*(w+1.0f),0,front-.35f));
            }
            wood.Tint=Timber;Bough(new Vector3(-w-.25f,hf,front),new Vector3(w+.25f,hf,front),.07f,0,1,7);Bough(new Vector3(-w-.25f,hb,back),new Vector3(w+.25f,hb,back),.07f,0,1,7);
            var top=new Vector3[cols+1,rows+1];
            for(int i=0;i<=cols;i++)for(int j=0;j<=rows;j++){float u=i/(float)cols,t=j/(float)rows;top[i,j]=new(Lerp(-w-.12f,w+.12f,u),Lerp(hf,hb,t)+.08f-.17f*Sin(PI*t)*(.6f+.4f*Sin(PI*u)),Lerp(front-.12f,back+.12f,t));}
            Color Stripe(int i)=>i/2%2==0?Times(Indigo,1.1f):Cream;
            Sheet(cloth,top,_=>Vector3.up+Vector3.back*.2f,(i,j)=>Times(Stripe(i),j%2==0?1:.95f),.5f);
            var hem=new Vector3[cols*2+1,3];for(int i=0;i<=cols*2;i++){var p=Vector3.Lerp(top[i/2,0],top[Min(i/2+1,cols),0],i%2*.5f);float drop=.17f+.15f*Abs(Sin(i*PI/4));hem[i,0]=p;hem[i,1]=p-Vector3.up*(drop-.05f)+Vector3.back*.02f;hem[i,2]=p-Vector3.up*drop+Vector3.back*.025f;}
            Sheet(cloth,hem,_=>Vector3.back,(i,j)=>j==1?Gold:Stripe(i/2),.6f);
            // Herbs, sausages and a cloth hang from the front beam.
            for(int i=0;i<9;i++)
            {
                float hx=-1.75f+i*.44f;var p=new Vector3(hx,hf-.10f,front+.12f);wood.Tint=Rope;wood.Box(p-Vector3.up*.17f,new Vector3(.02f,.32f,.02f),Quaternion.identity,0);
                if(i%3==0)for(int j=0;j<3;j++){cloth.Tint=new Color(.92f,.22f,.16f,1);cloth.Turned(p+new Vector3((j-1)*.08f,-.66f-.05f*(j%2),0),Quaternion.Euler(0,0,(j-1)*7),new[]{(0f,0f),(.05f,.045f),(.30f,.05f),(.36f,0f)},7);}
                else for(int j=0;j<9;j++){cloth.Tint=i%3==1?new Color(.42f*R.Range(.8f,1.2f),.82f,.30f,1):new Color(.62f,.36f*R.Range(.8f,1.2f),1.0f,1);var lean=Quaternion.Euler(R.Range(-14f,14f),0,R.Range(-20f,20f));cloth.Turned(p-Vector3.up*.34f,lean*Quaternion.Euler(180,0,0),new[]{(0f,.015f),(.24f,.045f),(R.Range(.34f,.46f),0f)},4);}
            }
            // The table.
            for(int i=0;i<4;i++){float tone=R.Range(.95f,1.18f);wood.Tint=new Color(tone,tone*.86f,tone*.74f,1);wood.Box(new Vector3(0,.86f,-.42f+i*.24f),new Vector3(3.5f+R.Range(-.06f,.06f),.09f,.23f),Quaternion.identity,.02f);}
            foreach(int s in new[]{-1,1})foreach(float z in new[]{-.38f,.24f}){wood.Tint=Timber;wood.Box(new Vector3(s*1.5f,.42f,z),new Vector3(.13f,.84f,.13f),Quaternion.Euler(0,0,s*4),.02f);}
            wood.Box(new Vector3(0,.30f,-.05f),new Vector3(3.1f,.08f,.10f),Quaternion.identity,.02f);
            Spread(new(-.42f,.912f,-.55f),new(-.42f,.912f,.42f),new(.42f,.912f,.42f),new(.42f,.912f,-.55f),1,1.05f,Vector3.up);Spread(new(-.42f,.42f,-.57f),new(-.42f,.912f,-.55f),new(.42f,.912f,-.55f),new(.42f,.42f,-.57f),1,.95f,Vector3.back);
            float y0=.91f;
            wood.Tint=new Color(1.15f,.85f,.52f,1);wood.Turned(new Vector3(.95f,y0,-.12f),Quaternion.identity,new[]{(0f,.27f),(.05f,.33f),(.14f,.36f),(.17f,.33f)},12); // bread in a basket
            for(int i=0;i<5;i++){float a=i*1.26f;cloth.Tint=new Color(1.25f*R.Range(.9f,1.1f),.74f,.34f,1);cloth.Turned(new Vector3(.95f+Cos(a)*.16f,y0+.12f,-.12f+Sin(a)*.15f),Quaternion.Euler(R.Range(-15f,15f),0,R.Range(-15f,15f)),new[]{(0f,.10f),(.05f,.14f),(.12f,.11f),(.17f,0f)},9);}
            foreach(var (bx,bz,s,q) in new[]{(-1.42f,.12f,1f,new Color(.18f,.62f,.60f,1)),(-1.18f,.20f,1.15f,new Color(.55f,.18f,.22f,1)),(-1.28f,-.10f,.8f,new Color(.26f,.42f,.90f,1)),(1.45f,.16f,.95f,new Color(.40f,.66f,.30f,1))})
            {cloth.Tint=q;cloth.Turned(new Vector3(bx,y0,bz),Quaternion.identity,new[]{(0f,.08f*s),(.02f,.10f*s),(.20f*s,.10f*s),(.27f*s,.04f*s),(.36f*s,.035f*s),(.37f*s,.05f*s),(.40f*s,.05f*s)},9);wood.Tint=Rope;wood.Box(new Vector3(bx,y0+.42f*s,bz),new Vector3(.05f,.06f,.05f),Quaternion.identity,.01f);}
            foreach(var (bx,bz) in new[]{(-.80f,-.20f),(-.62f,.10f),(.55f,.16f)}){wood.Tint=new Color(1.05f,.78f,.55f,1);wood.Turned(new Vector3(bx,y0,bz),Quaternion.identity,new[]{(0f,.06f),(.03f,.075f),(.16f,.08f)},9);}
            wood.Tint=new Color(1.2f,.9f,.6f,1);wood.Box(new Vector3(-.02f,y0+.03f,-.05f),new Vector3(.52f,.05f,.34f),Quaternion.Euler(0,12,0),.02f);cloth.Tint=new Color(1.5f,1.15f,.42f,1);cloth.Box(new Vector3(.03f,y0+.11f,-.03f),new Vector3(.24f,.12f,.18f),Quaternion.Euler(0,30,0),.03f); // cheese
            Paper(new Vector3(-1.02f,y0+.62f,-.02f),.9f);
            // Stores at the back, sacks of grain and a stool.
            foreach(var (bx,s) in new[]{(-1.5f,1f),(-.95f,.85f),(1.35f,1.05f)}){cloth.Tint=new Color(1.05f,.86f,.62f,1)*R.Range(.9f,1.05f);cloth.Turned(new Vector3(bx,0,1.0f),Quaternion.identity,new[]{(0f,.26f*s),(.12f,.35f*s),(.42f*s,.31f*s),(.58f*s,.11f*s),(.70f*s,.17f*s)},10);}
            wood.At=cloth.At=fabric.At=gold.At=stone.At=paper.At=Matrix4x4.identity;
            Glow(c+new Vector3(-.5f,1.5f,-1.0f),6.0f,1.1f);
            Row(x,v,Quaternion.identity,-1.74f,1.74f,0,.62f);Row(x,v,Quaternion.identity,-1.74f,1.74f,.9f,.62f);for(int i=-3;i<=3;i++)Foot(x+i*.58f,v,.8f);
            foreach(int s in new[]{-1,1}){Block(x+s*w,v+front,.22f);Block(x+s*w,v+back,.22f);Block(x+s*w,v,.4f);}
        }

        // Two poles and a slack line of paper lanterns between them.
        public void Garland(Vector2 a,Vector2 b,int count)
        {
            Vector3 A=On(a.x,a.y,3.55f),B=On(b.x,b.y,3.55f);
            foreach(var p in new[]{a,b})
            {
                wood.Tint=Timber;Bough(On(p.x,p.y,-.2f),On(p.x,p.y,3.75f),.10f,0,.8f,8);wood.Tint=Rope;wood.Turned(On(p.x,p.y,3.42f),Quaternion.identity,new[]{(0f,.12f),(.10f,.145f),(.22f,.12f)},8);
                Block(p.x,p.y,.2f);Foot(p.x,p.y,.4f);
            }
            Line(A,B,.020f,.55f,Rope);
            for(int i=0;i<count;i++)
            {
                float t=(i+.6f)/(count+.2f);var p=Vector3.Lerp(A,B,t)-Vector3.up*.55f*4*t*(1-t);Paper(p,i%2==0?1.12f:.90f);
                if(i%2==count/2%2)Glow(p-new Vector3(0,.6f,.5f),4.6f,.62f);
            }
        }
        public void Hammock(float x,float v,float turn)
        {
            wood.At=cloth.At=fabric.At=paper.At=Matrix4x4.TRS(On(x,v),Quaternion.Euler(0,turn,0),Vector3.one);const float l=1.95f;const int n=16,m=6;
            foreach(int s in new[]{-1,1})
            {
                wood.Tint=Timber;Bough(new Vector3(s*l,-.15f,0),new Vector3(s*(l+.10f),2.15f,0),.12f,0,.85f,8);wood.Tint=Rope;wood.Turned(new Vector3(s*(l+.06f),1.52f,0),Quaternion.identity,new[]{(0f,.13f),(.10f,.155f),(.20f,.13f)},8);
                Line(new Vector3(s*(l+.08f),1.9f,0),new Vector3(s*(l+.95f),0,.1f),.022f,.03f,Rope);Peg(new Vector3(s*(l+.95f),0,.1f));
                for(int j=-2;j<=2;j++)Line(new Vector3(s*l,1.60f,0),new Vector3(s*1.42f,1.10f,j*.21f),.012f,.0f,Rope);
            }
            var g=new Vector3[n+1,m+1];
            for(int i=0;i<=n;i++)for(int j=0;j<=m;j++){float u=i*2f/n-1,q=j*2f/m-1;g[i,j]=new(u*1.42f,.46f+.62f*u*u+.20f*q*q,q*.52f*(1-.18f*u*u));}
            Sheet(cloth,g,_=>Vector3.up,(i,j)=>i/2%4==1?Indigo:i/2%4==3?new Color(.72f,.24f,.28f,1):Times(Cream,j%2==0?1:.93f),.7f);
            for(int i=0;i<=n;i++){var p=g[i,0];cloth.Tint=Cream;cloth.Box(p-Vector3.up*.09f,new Vector3(.03f,.20f,.03f),Quaternion.identity,0);}
            Cushion(new Vector3(-1.0f,.80f,0),.46f,.52f,0,Cream);
            Spread(new(.22f,.68f,-.55f),new(.22f,.53f,.18f),new(.88f,.70f,.18f),new(.88f,.88f,-.55f),0,1.05f,Vector3.up);Spread(new(.26f,.16f,-.60f),new(.22f,.68f,-.55f),new(.88f,.88f,-.55f),new(.84f,.36f,-.60f),0,.95f,Vector3.back);
            wood.Tint=Timber;wood.Box(new Vector3(l+.05f,2.02f,-.24f),new Vector3(.07f,.07f,.56f),Quaternion.identity,.01f);Paper(new Vector3(l+.05f,2.0f,-.46f),1);
            var at=wood.At.MultiplyPoint3x4(new Vector3(l,1.5f,-.8f));wood.At=cloth.At=fabric.At=paper.At=Matrix4x4.identity;Glow(at,4.8f,.9f);
            var spin=Quaternion.Euler(0,turn,0);Row(x,v,spin,-1.96f,1.96f,0,.46f);for(int i=-4;i<=4;i++){var o=spin*new Vector3(i*.49f,0,0);Foot(x+o.x,v+o.z,.6f);}
        }
        // Rocks around the warm pool; the pool itself is one of Pools.
        public void Spring(Vector2 at,float rx,float rz)
        {
            for(int i=0;i<19;i++)
            {
                float a=i*2*PI/19+R.Range(-.06f,.06f),s=R.Range(.55f,.98f)*(Sin(a)<-.4f?.86f:1);if(i==14)continue; // a gap to step in
                float px=at.x+Cos(a)*(rx+.42f),pz=at.y+Sin(a)*(rz+.42f),tone=R.Range(.74f,1.08f);var p=On(px,pz);p.y=Max(p.y,.05f);
                stone.Tint=new Color(tone*.96f,tone*.98f,tone,1);stone.Floor=p.y;stone.Shade=.55f;stone.Fade=.4f;
                stone.Box(p+Vector3.up*s*.26f,new Vector3(s*1.12f,s*.86f,s),Quaternion.Euler(R.Range(-9f,9f),-a*Rad2Deg+R.Range(-25f,25f),R.Range(-9f,9f)),.19f*s);
                stone.Floor=float.NegativeInfinity;Foot(px,pz,.6f*s);
            }
            for(int i=0;i<48;i++){float a=i*PI/24;Block(at.x+Cos(a)*(rx+.42f),at.y+Sin(a)*(rz+.42f),.45f);}
            Glow(new Vector3(at.x,.9f,at.y),4.4f,.35f);
        }
        public void Bucket(float x,float v)
        {
            var p=On(x,v);wood.Tint=new Color(1.05f,.82f,.62f,1);wood.Turned(p,Quaternion.identity,new[]{(0f,.17f),(.30f,.22f),(.31f,.18f),(.26f,.17f)},11);gold.Tint=new Color(.35f,.34f,.40f,1);foreach(float y in new[]{.05f,.22f})gold.Turned(p+Vector3.up*y,Quaternion.identity,new[]{(0f,.195f+.1f*y),(.04f,.20f+.1f*y)},11);
            for(int i=0;i<7;i++){float a=(i+.5f)*PI/7;wood.Tint=Rope;wood.Box(p+new Vector3(Cos(a)*.21f,.30f+Sin(a)*.22f,0),new Vector3(.03f,.11f,.03f),Quaternion.Euler(0,0,a*Rad2Deg),0);}
            Block(x,v,.24f);Foot(x,v,.3f);
        }
        // Spears, a sword and a round shield on a frame, a quiver beside it.
        public void Rack(float x,float v)
        {
            wood.At=cloth.At=gold.At=stone.At=Matrix4x4.Translate(On(x,v));
            wood.Tint=Timber;foreach(int k in new[]{-1,1})foreach(int z in new[]{-1,1})Bough(new Vector3(k*1.15f,-.05f,z*.34f),new Vector3(k*1.15f,1.62f,-z*.06f),.065f,0,.85f,7);
            foreach(float y in new[]{.42f,1.36f})Bough(new Vector3(-1.35f,y,-.10f),new Vector3(1.35f,y,-.10f),.055f,0,1,7);
            foreach(int k in new[]{-1,1}){wood.Tint=Rope;wood.Turned(new Vector3(k*1.15f,1.28f,-.03f),Quaternion.identity,new[]{(0f,.11f),(.08f,.13f),(.16f,.11f)},8);}
            for(int i=0;i<3;i++)
            {
                var foot=new Vector3(-.95f+i*.34f,0,-.34f);var tip=foot+new Vector3(R.Range(-.05f,.05f),2.35f-.12f*i,.28f);wood.Tint=new Color(1.2f,.88f,.62f,1);wood.Limb(new[]{foot,tip},_=>.034f,6);
                stone.Tint=new Color(1.7f,1.75f,1.95f,1);stone.Turned(tip,Quaternion.FromToRotation(Vector3.up,tip-foot),new[]{(0f,.035f),(.10f,.105f),(.46f,0f)},4);
                cloth.Tint=i%2==0?new Color(.85f,.16f,.2f,1):Indigo;cloth.Box(tip-Vector3.up*.06f,new Vector3(.12f,.10f,.12f),Quaternion.identity,.02f);
            }
            // The shield.
            var face=Quaternion.Euler(-80,0,0);gold.Tint=Color.white;gold.Turned(new Vector3(.62f,.88f,-.24f),face,new[]{(0f,.47f),(.05f,.47f)},18);
            cloth.Tint=Indigo;cloth.Turned(new Vector3(.62f,.885f,-.28f),face,new[]{(0f,.40f),(.05f,.38f),(.09f,.20f)},18);gold.Turned(new Vector3(.62f,.90f,-.36f),face,new[]{(0f,.15f),(.07f,.10f),(.10f,0f)},10);
            // A quiver.
            wood.Tint=new Color(1.0f,.62f,.42f,1);wood.Turned(new Vector3(1.55f,0,-.15f),Quaternion.Euler(4,0,-6),new[]{(0f,.13f),(.06f,.16f),(.72f,.18f),(.74f,.14f)},9);
            for(int i=0;i<6;i++){var o=R.insideUnitCircle*.10f;var q=new Vector3(1.62f+o.x,.70f,-.12f+o.y);wood.Tint=Cream;wood.Box(q+Vector3.up*.14f,new Vector3(.02f,.34f,.02f),Quaternion.identity,0);cloth.Tint=i%2==0?Cream:new Color(.85f,.2f,.22f,1);cloth.Box(q+Vector3.up*.29f,new Vector3(.08f,.14f,.02f),Quaternion.Euler(0,i*40,0),0);}
            wood.At=cloth.At=gold.At=stone.At=Matrix4x4.identity;
            Row(x,v,Quaternion.identity,-1.1f,1.5f,0,.36f);Foot(x-.5f,v,.8f);Foot(x+.6f,v,.8f);
        }
        public void Woodpile(float x,float v,float turn)
        {
            wood.At=Matrix4x4.TRS(On(x,v),Quaternion.Euler(0,turn,0),Vector3.one);
            for(int row=0;row<4;row++)for(int i=0;i<6-row;i++)
            {
                float r=R.Range(.135f,.165f);var a=new Vector3((i-(5-row)/2f)*.32f,.16f+row*.275f,-.5f+R.Range(-.06f,.06f));var along=Quaternion.FromToRotation(Vector3.up,Vector3.forward);
                float tone=R.Range(.8f,1.05f);wood.Tint=new Color(.74f*tone,.56f*tone,.48f*tone,1);wood.Turned(a,along,new[]{(0f,r),(1.0f,r*.95f)},9);
                wood.Tint=new Color(1.38f*tone,1.02f*tone,.70f*tone,1);wood.Turned(a,Quaternion.FromToRotation(Vector3.up,Vector3.back),new[]{(0f,r*.9f),(.02f,r*.86f)},9);wood.Tint=new Color(1.0f*tone,.70f*tone,.46f*tone,1);wood.Turned(a+Vector3.back*.021f,Quaternion.FromToRotation(Vector3.up,Vector3.back),new[]{(0f,r*.45f),(.004f,r*.4f)},8);
            }
            foreach(int s in new[]{-1,1}){wood.Tint=Timber;foreach(float z in new[]{-.35f,.35f})wood.Box(new Vector3(s*1.02f,.48f,z),new Vector3(.09f,1.1f,.09f),Quaternion.Euler(0,0,-s*5),.02f);}
            wood.At=Matrix4x4.identity;var spin=Quaternion.Euler(0,turn,0);Row(x,v,spin,-.65f,.65f,0,.56f);for(int i=-1;i<=1;i++){var o=spin*new Vector3(i*.65f,0,0);Foot(x+o.x,v+o.z,.7f);}
        }
        public void Flowerpot(float x,float v,float size)
        {
            var p=On(x,v);stone.Tint=new Color(.42f,.36f,.78f,1);stone.Turned(p,Quaternion.identity,new[]{(0f,.17f*size),(.05f,.22f*size),(.22f*size,.27f*size),(.36f*size,.23f*size),(.40f*size,.27f*size),(.45f*size,.27f*size)},11);
            gold.Tint=Color.white;gold.Turned(p+Vector3.up*.19f*size,Quaternion.identity,new[]{(0f,.272f*size),(.04f,.278f*size)},11);
            bake.potted.Add((p+Vector3.up*.38f*size,size));Block(x,v,.28f*size);Foot(x,v,.4f*size);
        }
    }
}
}
