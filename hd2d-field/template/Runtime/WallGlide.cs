using System.Collections.Generic;
using HD2DKit;
using UnityEngine;
using UnityEngine.InputSystem;

namespace FIELDNAME
{
    // Walking against walls. The shared mover keeps a fixed share of the speed along a wall, so a hero who walks almost straight into one
    // hops left and right every frame, and turns and starts to run each time. Here the speed along the wall fades out as the push gets
    // square to it, and the hero comes to rest. It takes the place of the step that the shared mover has just made.
    [DefaultExecutionOrder(50),DisallowMultipleComponent,RequireComponent(typeof(HD2DHero))]
    public sealed class WallGlide : MonoBehaviour
    {
        const float Cell=4,Near=.10f,Blend=.045f;
        const float Square=.10f,Slanted=.42f,Least=.75f; // how far from straight on: no slide, full slide; and its least speed
        HD2DHero hero;
        readonly Dictionary<(int,int),List<Vector3>> things=new();
        Grip grip;

        // What the last steps found out: standing against something, or on the way round it.
        public struct Grip{public bool rest;public int side;public Vector2 push;public float ask;}

        void Start()
        {
            hero=GetComponent<HD2DHero>();
            foreach(var o in hero.terrain.obstacles)
                for(int a=Mathf.FloorToInt((o.x-o.z-1)/Cell);a<=Mathf.FloorToInt((o.x+o.z+1)/Cell);a++)
                for(int b=Mathf.FloorToInt((o.y-o.z-1)/Cell);b<=Mathf.FloorToInt((o.y+o.z+1)/Cell);b++)
                {
                    if(!things.TryGetValue((a,b),out var list))things[(a,b)]=list=new();
                    list.Add(o);
                }
        }

        Vector2 Wanted(out bool run)
        {
            run=false;
            if(hero.useScripted){run=hero.scriptedRun;return Vector2.ClampMagnitude(hero.scriptedInput,1);}
            var v=Vector2.zero;var k=Keyboard.current;
            if(k!=null)
            {
                v.x=(k.dKey.isPressed || k.rightArrowKey.isPressed?1:0)-(k.aKey.isPressed || k.leftArrowKey.isPressed?1:0);
                v.y=(k.wKey.isPressed || k.upArrowKey.isPressed?1:0)-(k.sKey.isPressed || k.downArrowKey.isPressed?1:0);
                run=k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
            }
            var pad=Gamepad.current;
            if(pad!=null)
            {
                var s=pad.leftStick.ReadValue();if(s.sqrMagnitude<=.04f)s=pad.dpad.ReadValue();
                if(s.sqrMagnitude>.04f)v=s;
                run|=pad.leftStickButton.isPressed;
            }
            return Vector2.ClampMagnitude(v,1);
        }

        // Metres to the nearest thing, and the way out from everything near, the nearest counting most.
        float Gap(Vector2 p,out Vector2 way)
        {
            float best=9;Vector2 sum=default;float radius=hero.radius;
            void Add(Vector2 from,float r)
            {
                var d=p-from;float far=d.magnitude,gap=far-r-radius;
                if(gap>Near+.1f || far<1e-4f)return;
                best=Mathf.Min(best,gap);
                sum+=d/far*Mathf.Exp(-gap/Blend);
            }
            if(things.TryGetValue((Mathf.FloorToInt(p.x/Cell),Mathf.FloorToInt(p.y/Cell)),out var list))foreach(var o in list)Add(new Vector2(o.x,o.y),o.z);
            foreach(var c in hero.circles)Add(new Vector2(c.x,c.y),c.z);
            foreach(var b in hero.boxes)Add(new Vector2(Mathf.Clamp(p.x,b.x,b.z),Mathf.Clamp(p.y,b.y,b.w)),0);
            way=sum.sqrMagnitude>1e-10f?sum.normalized:default;
            return best;
        }

        Vector2 Clear(Vector2 p){for(int k=0;k<4;k++){float deep=Gap(p,out var up);if(deep>=0 || up==default)break;p+=up*(-deep+.0005f);}return p;}
        bool Free(Vector2 p)
        {
            var t=hero.terrain;if(!t.GroundWalkable(p.x,p.y))return false;
            float a=t.Ground(floor.x,floor.y),b=t.Ground(p.x,p.y);
            return !float.IsNaN(b) && b-a<=hero.maxStep && a-b<=2*hero.maxStep;
        }
        Vector2 floor; // where this step began
        bool Open(Vector2 p,Vector2 way,float far){for(float r=.1f;r<=far+.01f;r+=.1f)if(Gap(p+way*r,out _)<0)return false;return true;}
        static Vector2 Across(Vector2 way,int side)=>new Vector2(-way.y,way.x)*side;

        // Is there a way on within a metre to one side? 1 is left, -1 is right, 0 is neither.
        int Round(Vector2 p,Vector2 way)
        {
            Vector2 a=p,b=p;bool left=true,right=true;
            for(int i=0;i<20 && (left || right);i++)
            {
                if(left){var q=Clear(a+Across(way,1)*.05f);left=Vector2.Dot(q-a,Across(way,1))>.008f;a=q;if(left && Open(a,way,.6f))return 1;}
                if(right){var q=Clear(b+Across(way,-1)*.05f);right=Vector2.Dot(q-b,Across(way,-1))>.008f;b=q;if(right && Open(b,way,.6f))return -1;}
            }
            return 0;
        }

        // One step from here. Returns where the hero ends up.
        public Vector2 Walk(Vector2 p,Vector2 step,ref Grip g)
        {
            var start=floor=p;var way=step.normalized;
            if(g.push==default || Vector2.Dot(g.push,way)<.985f)g=new Grip{push=way,rest=g.rest};
            if(g.side!=0)
            {
                if(Open(p,way,.6f))g.side=0;
                else
                {
                    var q=Clear(p+Across(way,g.side)*(step.magnitude*.8f));
                    if((q-p).magnitude>step.magnitude*.2f && Gap(q,out _)>-.004f && Free(q)){g.rest=false;return q;}
                    g.side=0;g.rest=true;g.ask=.5f;return p;
                }
            }
            int parts=Mathf.Max(1,Mathf.CeilToInt(step.magnitude/.05f));var d=step/parts;float full=d.magnitude;
            for(int i=0;i<parts;i++)
            {
                float gap=Gap(p,out var n);var move=d;
                float into=n==default?0:-Vector2.Dot(d,n);
                if(into>0 && gap<Near)
                {
                    var along=d+n*into;float slant=along.magnitude/full; // 0 when the push is square to the wall
                    float speed=Mathf.Max(slant,Least)*Mathf.SmoothStep(0,1,Mathf.InverseLerp(Square,Slanted,slant));
                    var slide=slant>1e-4f?along.normalized*(full*speed):default;
                    move=Vector2.Lerp(slide-n*Mathf.Min(into,Mathf.Max(gap,0)*.5f),d,Mathf.Clamp01(gap/Near)*Mathf.Clamp01(gap/Near));
                }
                var next=Clear(p+move);
                if(Gap(next,out _)<-.004f || !Free(next))break; // never squeeze through a gap that is too narrow
                p=next;
            }
            // Too slow to be worth a stride: go round if that is near, or stand still, and set off again only for a clearly longer one.
            float share=(p-start).magnitude/Mathf.Max(step.magnitude,1e-6f);
            bool touching=Gap(start,out _)<Near;
            if(!touching || share>=(g.rest?.30f:.14f)){g.rest=false;return p;}
            g.ask-=Time.deltaTime;
            if(!g.rest || g.ask<=0){g.ask=.25f;g.side=Round(start,way);} // things may have moved
            g.rest=g.side==0;
            return start;
        }

        void Update()
        {
            if(!hero.isActiveAndEnabled || Time.deltaTime<=0)return;
            var input=Wanted(out bool run);
            if(input.sqrMagnitude<1e-4f){grip=default;return;}
            var from=transform.position-hero.lastVelocity*Time.deltaTime; // before the shared mover's step
            var step=input*((run?hero.runSpeed:hero.speed)*Time.deltaTime);
            var to=Walk(new Vector2(from.x,from.z),step,ref grip);
            float next=hero.terrain.Ground(to.x,to.y);if(float.IsNaN(next))return;
            var place=new Vector3(to.x,next,to.y);
            hero.lastBlocked=(to-new Vector2(from.x,from.z)-step).sqrMagnitude>1e-10f;
            hero.lastVelocity=(place-from)/Time.deltaTime;
            transform.position=place;
        }
    }
}
