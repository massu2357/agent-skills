using System;
using UnityEngine;
using static UnityEngine.Mathf;
using R=UnityEngine.Random;

namespace FIELDNAME.Making
{
// The resting place: one fire in the middle, three metres and more free around it, tall things along the far side, low ones in front.
// Made for a clearing of 14 by 0 m with a half width of 13 (see plan.json). All places are metres from the fire.
public sealed partial class Maker
{
    void Camp()
    {
        R.InitState(2203);var k=Outdoors();float cx=Hearth.x,cz=Hearth.y;
        k.Bonfire(cx,cz);
        k.Rug(cx,cz-3.5f,0,3.4f,1.9f,0);k.Rug(cx-5.6f,cz+.5f,8,2.3f,1.5f,1);k.Rug(cx+5.6f,cz+.5f,-8,2.3f,1.5f,1);
        k.Bench(cx-3.9f,cz+2.4f,24,true);k.Bench(cx+3.9f,cz+2.4f,-24,false);k.Bench(cx-4.0f,cz-2.2f,-26,false);k.Bench(cx+4.0f,cz-2.2f,26,true);
        // The far side, from left to right.
        k.Pavilion(cx-7.4f,cz+8.2f);k.Woodpile(cx-12.0f,cz+5.4f,14);k.Barrel(cx-3.0f,cz+10.6f,1.15f);k.Crate(cx-2.2f,cz+9.8f,1,14);k.Lamp(cx-2.2f,cz+9.8f,.70f);
        k.Rack(cx,cz+10.4f);k.Tent(cx+4.8f,cz+9.4f,-10);k.Crate(cx+2.7f,cz+8.4f,.8f,30);k.Kitchen(cx+11.4f,cz+8.6f);
        k.Barrel(cx+14.8f,cz+8.4f,1.2f);k.Crate(cx+8.0f,cz+10.4f,1,-12);k.Crate(cx+8.0f,cz+9.4f,.75f,20);
        Vector2 P(float x,float z)=>Hearth+new Vector2(x,z);
        k.Garland(P(-2.6f,12.4f),P(2.4f,12.6f),5);k.Garland(P(2.4f,12.6f),P(7.8f,12.6f),5);k.Garland(P(7.8f,12.6f),P(15.4f,10.4f),6);
        // The sides: a hammock on the left, the warm pool on the right.
        k.Hammock(cx-16.6f,cz-2.2f,8);k.Post(cx-18.4f,cz-6.0f);
        k.Spring(Pools[0].at,Pools[0].x,Pools[0].z);k.Post(cx+13.0f,cz+5.8f);k.Bucket(cx+13.1f,cz+2.8f);
        // The near side stays low.
        k.Cart(cx+11.6f,cz-11.6f,14);k.Crate(cx+8.6f,cz-11.9f,.9f,14);k.Barrel(cx+7.6f,cz-12.2f,.9f);k.Post(cx-5.6f,cz-12.2f);
        foreach(var (x,z,s) in new[]{(-3.2f,6.6f,1f),(-11.5f,7.0f,.9f),(7.0f,7.4f,1f),(15.2f,6.8f,.9f),(13.8f,1.4f,1f),(-17.6f,0f,1f),(-19.2f,-3.6f,.9f),(3.8f,-12.4f,1f)})k.Flowerpot(cx+x,cz+z,s);
        Stand(k,"Camp");
    }

    // Flames, steam, sparks and potted flowers.
    void CampAir()
    {
        R.InitState(811);
        var fire=new Cards();foreach(var (at,wide,high) in blazes)fire.Add(at,wide,high,new Rect(0,0,1,1),new Color(R.value,Max(wide,high)/4,0,1));
        if(fire.Count>0)Draw("Camp fire",fire.Mesh(),Save(new Material(Shader.Find("FIELDNAME/Flame")),"Living flames"));
        var pots=new Cards();
        foreach(var (at,size) in potted)for(int i=0;i<4;i++)
        {
            int kind=i==0?1:R.Range(0,3);var r=Lily(kind);float s=size*R.Range(.72f,.95f);
            pots.Add(at+new Vector3((i-1.5f)*.13f,0,i%2*.05f),r.width*4*s,r.height*2*s,r,Color.white,(i-1.5f)*.09f,0,i%2==0);
        }
        if(pots.Count>0)Draw("Camp flowers",pots.Mesh(),Blossom());
        if(!Resting)return;
        var steam=new Cards();var pool=Pools[0];
        for(int i=0;i<4;i++)steam.Add(new Vector3(pool.at.x+(i%2-.5f)*.7f,.20f,pool.at.y-1.2f+i*.8f),3.6f,1.5f+.3f*i,new Rect(0,0,1,1),Color.white);
        Draw("Camp steam",steam.Mesh(),Haze("Steam",0,new Color(.80f,.80f,.92f,.17f))); // thicker steam looks like a white cloth over the water
        Color a=new(1,.62f,.20f),b=new(1,.34f,.10f);
        Motes("Camp sparks",new Vector3(Hearth.x,Height(Hearth.x,Hearth.y)+.6f,Hearth.y),new Vector3(1.0f,.3f,.7f),a,b,12,1.35f,2.6f);
        Motes("Camp fireflies",new Vector3(Hearth.x,Height(Hearth.x,Hearth.y)+1.2f,Hearth.y+1),new Vector3(38,1.6f,24),a,b,14,.10f,8);
    }
}
}
