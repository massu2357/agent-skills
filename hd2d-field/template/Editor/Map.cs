using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using HD2DKit;
using UnityEditor;
using UnityEngine;
using static UnityEngine.Mathf;

namespace FIELDNAME.Making
{
// The page of the map: the painting, with the ground the hero can really reach laid into its alpha.
// Without Art/MapLand.png a plain page in the colours of the kinds is drawn, so that the field can be walked and measured first.
public sealed partial class Maker
{
    // Every place the hero can walk to from the start.
    bool[] Reach(int per,out int n)
    {
        var F=BindingFlags.Instance|BindingFlags.NonPublic;var level=typeof(HD2DHero).GetField("level",F);
        typeof(FieldHeightTerrain).GetField("h",F).SetValue(hero.terrain,null); // it keeps an index of the things from before the fence
        n=(Cells-1)*per;var been=new bool[n*n];var next=new Queue<int>();int N=n;
        Vector2 At(int k)=>new(West+k%N/(float)per,South+k/N/(float)per);
        {int k=RoundToInt((sheet.start[1]-South)*per)*n+RoundToInt((sheet.start[0]-West)*per);been[k]=true;next.Enqueue(k);}
        while(next.Count>0)
        {
            int k=next.Dequeue();var p=At(k);level.SetValue(hero,hero.terrain.Ground(p.x,p.y));
            foreach(int d in new[]{1,-1,n,-n}){int m=k+d;if(m<0 || m>=been.Length || been[m])continue;var q=At(m);if(hero.Blocked(new Vector3(q.x,0,q.y)))continue;been[m]=true;next.Enqueue(m);}
        }
        return been;
    }

    void Map()
    {
        const int per=5;var reach=Reach(per,out int n);
        // Soft edges, so that the shader can draw a smooth outline at any size.
        var soft=new float[n*n];
        for(int j=2;j<n-2;j++)for(int i=2;i<n-2;i++){int s=0;for(int b=-2;b<=2;b++)for(int a=-2;a<=2;a++)if(reach[(j+b)*n+i+a])s++;soft[j*n+i]=s/25f;}
        var world=Rect.MinMaxRect(sheet.bounds[0],sheet.bounds[1],sheet.bounds[2],sheet.bounds[3]);
        string art=Dir+"Art/MapLand.png";bool painted=File.Exists(art);
        var source=new Texture2D(2,2);if(painted)source.LoadImage(File.ReadAllBytes(art));
        int w=painted?source.width:RoundToInt(world.width*per),h=painted?source.height:RoundToInt(world.height*per);var c=painted?source.GetPixels32():new Color32[w*h];
        for(int j=0;j<h;j++)for(int i=0;i<w;i++)
        {
            float wx=Lerp(world.xMin,world.xMax,(i+.5f)/w),wz=Lerp(world.yMin,world.yMax,(j+.5f)/h),x=(wx-West)*per,y=(wz-South)*per;
            if(!painted){Wild(wx,wz,out _,out var land);c[j*w+i]=(land.Rock?Paint(sheet.light.rock):land.ground=="grass"?Paint(land.grassColour)*1.6f:land.ground=="camp"?new Color(.80f,.55f,.36f):Paint(sheet.light.soil))*(Pool(wx,wz)<0?.4f:.85f);}
            int u=Clamp((int)x,0,n-2),v=Clamp((int)y,0,n-2);x-=u;y-=v;
            c[j*w+i].a=(byte)(255*Clamp01(Lerp(Lerp(soft[v*n+u],soft[v*n+u+1],x),Lerp(soft[(v+1)*n+u],soft[(v+1)*n+u+1],x),y)));
        }
        source=new Texture2D(w,h,TextureFormat.RGBA32,false);source.SetPixels32(c);
        string path=Output+"MapLand.png";File.WriteAllBytes(path,source.EncodeToPNG());AssetDatabase.ImportAsset(path);
        var imp=(TextureImporter)AssetImporter.GetAtPath(path);
        if(imp.userData!="Map")
        {
            imp.npotScale=TextureImporterNPOTScale.None;imp.mipmapEnabled=true;imp.wrapMode=TextureWrapMode.Clamp;imp.filterMode=FilterMode.Trilinear;
            imp.alphaIsTransparency=false;imp.maxTextureSize=2048;imp.textureCompression=TextureImporterCompression.CompressedHQ;imp.userData="Map";imp.SaveAndReimport();
        }
        var map=root.gameObject.AddComponent<FieldMap>();
        map.pages=new[]{new FieldMap.Page{name="Surface",art=AssetDatabase.LoadAssetAtPath<Texture2D>(path),world=world}};map.titles=new[]{sheet.title};
        map.shader=Shader.Find("FIELDNAME/FieldMap");
        Sprite Sign(string name)
        {
            string file=Dir+"Art/Map/"+name+".png";var s=(TextureImporter)AssetImporter.GetAtPath(file);
            if(s.userData!="Map")
            {
                s.textureType=TextureImporterType.Sprite;s.spriteImportMode=SpriteImportMode.Single;s.mipmapEnabled=true;s.wrapMode=TextureWrapMode.Clamp;
                s.filterMode=FilterMode.Trilinear;s.textureCompression=TextureImporterCompression.CompressedHQ;s.userData="Map";s.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(file);
        }
        map.frame=Sign("Frame");map.icons=Array.ConvertAll(new[]{"Camp","Tomb","Arch","Nest","Dragon","Crystal","Hero","Tree"},Sign);
        map.areas=Array.ConvertAll(sheet.areas,a=>new FieldMap.Area{name=a.name,at=new(a.at[0],a.at[1]),radius=a.radius,label=a.label!=null && a.label.Length==2?new(a.label[0],a.label[1]):new(a.at[0],a.at[1])});
        if(Resting)map.marks=new[]{new FieldMap.Mark{icon=FieldMap.Camp,at=Hearth,note="",always=true}};
        int cells=0;foreach(var b in reach)if(b)cells++;
        Debug.Log($"Map: {cells/(per*per)} m2 can be reached");
        foreach(var a in sheet.areas){int k=RoundToInt((a.at[1]-South)*per)*n+RoundToInt((a.at[0]-West)*per);bool ok=false;for(int j=-15;j<=15 && !ok;j++)for(int i=-15;i<=15 && !ok;i++){int q=k+j*n+i;ok=q>=0 && q<reach.Length && reach[q];}if(!ok)Debug.LogError($"{a.name} cannot be reached from the start");}
    }
}
}
