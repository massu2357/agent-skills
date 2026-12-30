using System;
using UnityEngine;
using static UnityEngine.Mathf;
using R=UnityEngine.Random;

namespace FIELDNAME.Making
{
// What makes each area a place of its own: one landmark on its far side, and things along its rim. The middle stays free.
// A theme gives a first arrangement. Replace it by hand where the picture asks for more; Things.cs and Rest.cs list what can be set down.
public sealed partial class Maker
{
    Kit Outdoors()=>new(){bake=this,zero=0,floor=(x,z)=>Max(Height(x,z),-.12f),open=Open};

    void Places()
    {
        int seed=0;
        foreach(var area in sheet.areas)
        {
            R.InitState(9241+113*seed++);
            var k=Outdoors();Landmark(k,area);Theme(k,area);Stand(k,"Place"+seed);
        }
        // Boardwalks over the marshes. They end where an open place begins.
        var decks=Outdoors();foreach(var w in Ways)if(w.land.water=="around" && Max(w.ra,w.rb)<9)decks.Deck(w.a,w.b,Min(w.ra,w.rb)-.35f);
        Stand(decks,"Decks");
    }

    void Landmark(Kit k,Plan.Area a)
    {
        switch(a.landmark)
        {
            case "":break;
            case "colossus":Far(a,98,3.2f,8,(x,z)=>k.Colossus(x,z,14,1.5f));break;
            case "rosewall":Far(a,90,2.0f,10,(x,z)=>k.RoseWall(x,z));break;
            case "gate":Far(a,94,2.0f,6,(x,z)=>k.Gate(x,z,1.8f,4.6f,true));break;
            case "crystals":foreach(var (t,s) in new[]{(94f,2.9f),(84f,2.2f),(103f,2.0f)})Rim(a,t,-.3f,(x,z)=>k.Gem(x,z,s));break;
            case "skull":Far(a,92,1.4f,6,(x,z)=>k.BeastSkull(x,z,8,1.7f));break;
            default:throw new InvalidOperationException($"{a.name}: no landmark called {a.landmark}");
        }
    }

    // Small things that block nothing, over the whole of an open place.
    static void Inside(Plan.Area a,int count,Action<float,float> put)
    {
        for(int i=0;i<count;i++){float t=R.value*2*PI,r=Sqrt(R.value)*a.radius*.85f,x=a.at[0]+Cos(t)*r,z=a.at[1]+Sin(t)*r;if(Open(x,z) && PerlinNoise(x*.16f+3,z*.16f+8)>.40f)put(x,z);}
    }

    void Theme(Kit k,Plan.Area a)
    {
        // Turns between 215 and 325 lie in front of the camera: only low things there.
        void Each(float far,Action<float,float,float> put,params float[] turns){foreach(float t in turns)Rim(a,t,far,(x,z)=>put(x,z,t));}
        switch(a.theme)
        {
            case "":break;
            case "ruin":
                Each(1.2f,(x,z,t)=>{bool low=t>195 && t<345;k.Column(x,z,low?R.Range(.7f,1.3f):R.Range(2.8f,4.2f),low || R.value<.3f);},146,170,34,10,206,334,250,290);
                Each(2.4f,(x,z,t)=>k.Rubble(x,z,10,1.6f),130,158,48,22,190,225,310,350);
                Each(1.0f,(x,z,t)=>k.Candles(x,z,5),118,62,180,0);Each(1.8f,(x,z,t)=>k.Brazier(x,z,1,8),112,68);Each(1.2f,(x,z,t)=>k.Knight(x,z,t>90?-24:24),136,44);break;
            case "battle":
                for(int i=0;i<90;i++)Rim(a,R.value*360,R.Range(-3.2f,3.4f),(x,z)=>k.Sword(x,z));
                Inside(a,70,(x,z)=>k.Sword(x,z)); // swords block nothing, so they may stand where the fight goes
                for(int i=0;i<20;i++){float t=i*18+R.Range(-5f,5f);bool near=t>215 && t<325;Rim(a,t,R.Range(.4f,2.8f),(x,z)=>k.Standard(x,z,near?R.Range(1.7f,2.2f):R.Range(2.8f,4.2f)));}
                Each(1.6f,(x,z,t)=>k.Wheel(x,z,R.Range(.85f,1.15f)),28,63,150,205,332,246);Each(2.6f,(x,z,t)=>k.Cart(x,z,t),40,164,318);
                Each(2.4f,(x,z,t)=>k.Rubble(x,z,9,1.6f),12,52,118,140,190,230,300,346);Each(1.8f,(x,z,t)=>k.Brazier(x,z,1,8),182,2);break;
            case "forest":
                Each(.6f,(x,z,t)=>k.Mushrooms(x,z,6,.8f),24,70,112,160,200,248,292,340);Each(1.0f,(x,z,t)=>k.FallenTree(x,z,t,4),130,328);
                Each(.8f,(x,z,t)=>k.Stump(x,z,R.Range(.36f,.5f)),50,145,212,305);Each(1.0f,(x,z,t)=>k.Post(x,z),98,184);break;
            case "crystal":
                Each(-.3f,(x,z,t)=>k.Gem(x,z,t>215 && t<325?1:R.Range(1.2f,1.8f)),62,126,40,150,18,205,222,320,338,252,292);
                Each(.8f,(x,z,t)=>k.Post(x,z),4,28,164,186,238,306);Each(1.4f,(x,z,t)=>k.Rubble(x,z,12,1.8f),34,88,158,212,270,316,350);break;
            case "graves":
                Each(1.2f,(x,z,t)=>k.Coffin(x,z,t*.3f,R.value<.4f),118,62,180,20,212);Each(1.0f,(x,z,t)=>k.Candles(x,z,6),104,76,162,16,228,300);
                Each(1.0f,(x,z,t)=>k.Post(x,z),132,48,196,344);Each(1.4f,(x,z,t)=>{k.Urn(x,z,1);k.Urn(x+.7f,z-.2f,.7f);},150,30,250,320);break;
            default:throw new InvalidOperationException($"{a.name}: no theme called {a.theme}");
        }
    }
}
}
