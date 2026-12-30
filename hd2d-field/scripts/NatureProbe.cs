// Temporary Unity 6.7 URP project only. Copy to Assets/Editor for a batch render.
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using HD2DKit;
using static UnityEngine.Mathf;
using static HD2DKit.StreamBed;

public static class NatureProbe
{
    const string Art="Packages/com.hd2dfield.kit/Art/Nature/";
    const float Level=8; // Deliberately above the former upper-river threshold.
    static float Course(float x)=>.62f*Sin(x*.69f)+.14f*x;
    static float Width(float x)=>1.48f+.21f*Cos(x*1.1f);
    static float Height(float x,float z)
    {
        float d=Abs(z-Course(x))-Width(x);
        return Level+Clamp(d*.88f,-.76f,.49f)+.08f*Sin(3*x+z)*Sin(z*3)+Max(0,z-2)*.18f;
    }
    static Material Mat(string name)
    {
        var shader=Shader.Find("HD2D/Nature/"+name);
        if(!shader || !shader.isSupported || ShaderUtil.ShaderHasError(shader))throw new Exception(name);
        return new Material(shader);
    }
    static Texture2D Tex(string name)=>AssetDatabase.LoadAssetAtPath<Texture2D>(Art+name+".png") ?? throw new Exception(name);
    static GameObject Draw(Mesh mesh,Material material)
    {
        var go=new GameObject(mesh.name);
        go.AddComponent<MeshFilter>().sharedMesh=mesh;
        go.AddComponent<MeshRenderer>().sharedMaterial=material;
        return go;
    }
    static void Check(bool pass,string label)
    {
        if(!pass)throw new Exception(label);
    }
    public static void Run()
    {
        Check(Application.isBatchMode,"Use a disposable batch project");
        ShaderUtil.allowAsyncCompilation=false;
        var rp=GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        Check(rp && rp.supportsCameraOpaqueTexture && rp.supportsCameraDepthTexture,"Need URP with Opaque and Depth Texture");

        UnityEditor.SceneManagement.EditorSceneManager.NewScene(UnityEditor.SceneManagement.NewSceneSetup.EmptyScene);
        var sun=new GameObject("Sun").AddComponent<Light>();
        sun.type=LightType.Directional;sun.transform.rotation=Quaternion.Euler(43,-32,0);
        sun.shadows=LightShadows.Soft;sun.intensity=1.65f;sun.color=new Color(1,.94f,.78f);
        RenderSettings.sun=sun;
        var rim=new[]{Vector2.zero,Vector2.right,Vector2.one,Vector2.up};
        Check(FieldContact.Overlap(new Vector2(.5f,.5f),0,rim),"inside");
        Check(FieldContact.Overlap(new Vector2(1.1f,.5f),.11f,rim),"wind margin");
        Check(!FieldContact.Overlap(new Vector2(1.1f,1.1f),.11f,rim),"corner clearance");
        Check(FieldContact.Support(new Vector2(.2f,.4f),Vector3.zero,new Vector3(0,.25f,1),Vector3.right,.8f,out float yStep)
            && Abs(yStep-.1f)<.001f,"step");
        Check(!FieldContact.Support(Vector2.one,Vector3.zero,Vector3.forward,Vector3.right,.8f,out _),"no support");
        var stones=new[]{new Stone(-2,.35f,.46f,.36f),new Stone(.38f,-.58f,.34f,.28f),new Stone(2.4f,.62f,.61f,.44f)};
        var still=Current(0,0,.5f,Array.Empty<Stone>(),out _);
        Check(still.g==0 && still.b==0 && Abs(still.r*255-128)<.001f,"phantom foam");
        var one=new[]{new Stone(0,0,.4f,.4f)};
        Check(Current(-.7f,0,.5f,one,out _).g==0 && Current(.7f,0,.5f,one,out var offset).g>.6f && offset.magnitude<.02f,"wake");
        Check(Current(0,.4f,0,one,out _).r>.51f && Current(0,-.4f,0,one,out _).r<.5f,"split");
        var bed=Build(-12,12,Level,240,160,Course,x=>12,Height);
        var pos=bed.vertices;var color=bed.colors;
        for(int i=0;i<pos.Length;i++){
            pos[i].y=Height(pos[i].x,pos[i].z);
            color[i]=new Color(1-Clamp01(Abs(pos[i].z+3-.2f*pos[i].x)),0,0,1);
        }
        bed.vertices=pos;bed.colors=color;bed.RecalculateBounds();bed.RecalculateNormals();
        var earth=Mat("Meadow");
        earth.SetFloat("_WaterLevel",Level);
        earth.SetTexture("_Moss",Tex("Moss"));earth.SetTexture("_Path",Tex("Trail"));
        earth.SetTexture("_Rock",Tex("Basalt"));earth.SetTexture("_TrailDetail",Tex("DetailTrail"));
        earth.SetTexture("_GrassDetail",Tex("DetailMoss"));Draw(bed,earth);
        var water=Mat("Cascade");water.renderQueue=3008;
        var mesh=Build(-12,12,Level,240,44,Course,Width,Height,stones);
        Check(mesh.uv3.Length==mesh.vertexCount && mesh.colors32.Any(c=>c.g>100),"water channels");
        Draw(mesh,water);
        var library=JsonUtility.FromJson<QuarryLibrary>(AssetDatabase.LoadAssetAtPath<TextAsset>(Art+"Quarry.json").text);
        Check(library.models.Length==12,"rock families");
        var rock=Mat("Basalt");rock.SetTexture("_Map",Tex("QuarryLichen"));rock.SetFloat("_WaterLevel",Level);
        int index=0;
        foreach(var stone in stones){
            var model=library.models[index++*3];
            Draw(model.Build(new Vector3(stone.width,.63f,stone.depth)),rock).transform.position=
                new Vector3(stone.x,Level-.15f,Course(stone.x)+stone.offset);
        }
        var leaves=Mat("Foliage");leaves.SetTexture("_Map",Tex("Beech"));leaves.SetFloat("_Crown",1);leaves.SetFloat("_Rows",160);
        foreach(float x in new[]{-5f,-2.75f,1.9f,5.4f}){
            float z=Course(x)+Width(x)+1.95f+.5f*Cos(x);
            var tree=GameObject.CreatePrimitive(PrimitiveType.Quad);
            tree.transform.localScale=new Vector3(4,5,1);
            tree.transform.position=new Vector3(x,Height(x,z)+2.35f,z);
            tree.GetComponent<Renderer>().sharedMaterial=leaves;
        }
        var banks=new[]{(-5f,.35f,.8f),(-4.3f,.72f,.39f),(-3.88f,.24f,.27f),
            (-1.6f,.81f,.35f),(-.83f,.52f,.81f),(-.18f,.28f,.30f),(-1.32f,.16f,.24f),
            (2.4f,.42f,.52f),(2.9f,.22f,.25f),(4.46f,.8f,1.06f),(4.17f,.04f,.39f),(5.31f,.4f,.55f)};
        var footprints=new System.Collections.Generic.List<Vector2[]>();
        for(int i=0;i<banks.Length;i++){
            var (x,d,r)=banks[i];
            float z=Course(x)+Width(x)+d;
            var model=library.models[(i*7)%12];
            var scale=new Vector3(r,r*(.71f+.25f*Sin(i)),r*.76f);
            var stone=Draw(model.Build(scale),rock).transform;
            stone.position=new Vector3(x,Height(x,z)-.19f*r,z);
            stone.rotation=Quaternion.Euler(0,67*i,0);
            var polygon=new Vector2[model.outline.Length/2];
            for(int j=0;j<polygon.Length;j++){
                var v=stone.TransformPoint(model.outline[2*j]*scale.x,0,model.outline[2*j+1]*scale.z);
                polygon[j]=new Vector2(v.x,v.z);
            }
            footprints.Add(polygon);
        }
        var grass=Mat("Grass");
        var rng=new System.Random(71);
        float Rand()=> (float)rng.NextDouble();
        var blades=new System.Collections.Generic.List<Vector3>();
        var uv=new System.Collections.Generic.List<Vector2>();
        var indices=new System.Collections.Generic.List<int>();
        var shades=new System.Collections.Generic.List<Color>();
        for(int i=0;i<12500;i++){
            float x=Rand()*16-8,z=Course(x)+(i%2==0?1:-1)*(Width(x)+.21f+Rand()*2.3f);
            float patch=PerlinNoise(21+x*1.3f,z*1.7f+8);
            if(patch<.34f || Rand()>patch*1.28f)continue;
            if(Abs(z+3-.2f*x)<.58f)continue;
            float y=Height(x,z)-.04f,h=(.04f+Rand()*.33f)*patch*1.46f;
            if(footprints.Any(rim=>FieldContact.Overlap(new Vector2(x,z),.036f+1.35f*h*h,rim)))continue;
            var shade=Color.Lerp(new Color(.18f,.33f,.08f),new Color(.79f,.69f,.28f),Rand()*.65f+.34f*patch);
            shades.Add(shade*.63f);shades.Add(shade*.63f);shades.Add(shade);
            int j=blades.Count;
            blades.Add(new Vector3(x-.025f,y,z));blades.Add(new Vector3(x+.025f,y,z));blades.Add(new Vector3(x,y+h,z));
            uv.Add(new Vector2(x,0));uv.Add(new Vector2(x,0));uv.Add(new Vector2(x,h));
            indices.Add(j);indices.Add(j+1);indices.Add(j+2);
        }
        var grassMesh=new Mesh{vertices=blades.ToArray(),triangles=indices.ToArray(),uv=uv.ToArray(),
            colors=shades.ToArray()};
        var bounds=grassMesh.bounds;
        bounds.Expand(new Vector3(.44f,.12f,0));
        grassMesh.bounds=bounds;
        Draw(grassMesh,grass);
        var cam=new GameObject("Game").AddComponent<Camera>();
        cam.transform.rotation=Quaternion.Euler(28,0,0);
        cam.transform.position=new Vector3(0,Level,0)-cam.transform.forward*12;
        cam.fieldOfView=26;
        var rt=new RenderTexture(960,540,24);
        var previous=RenderTexture.active;
        try
        {
            cam.targetTexture=rt;
            cam.Render();cam.Render();
            Debug.Log("Probe pipeline "+RenderPipelineManager.currentPipeline+" / "+SystemInfo.graphicsDeviceType);
            RenderTexture.active=rt;
            var tex=new Texture2D(rt.width,rt.height,TextureFormat.RGB24,false);
            tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();
            File.WriteAllBytes(Path.Combine(Application.dataPath,"../NatureProbe.png"),tex.EncodeToPNG());
            var pixels=tex.GetPixels32();
            Check(pixels.Any(c=>c.g>90 && c.b>90 && c.r<c.g*.7f) && pixels.Any(c=>c.r>80 && c.g>80 && c.b<c.g*.6f),"water or bank missing");
            Check(!pixels.Any(c=>c.r>245 && c.b>245 && c.g<8),"shader error");
            foreach(var m in new[]{grass,leaves,rock,earth,water}) Check(!ShaderUtil.ShaderHasError(m.shader),m.name);
            cam.transform.position=new Vector3(0,Level+2.3f,3)-cam.transform.forward*15;
            cam.Render();
            RenderTexture.active=rt;
            tex.ReadPixels(new Rect(0,0,rt.width,rt.height),0,0);tex.Apply();
            File.WriteAllBytes(Path.Combine(Application.dataPath,"../CanopyProbe.png"),tex.EncodeToPNG());
            Check(!tex.GetPixels32().Any(c=>c.r>245 && c.b>245 && c.g<8),"foliage shader error");
        }
        finally
        {
            cam.targetTexture=null;
            RenderTexture.active=previous;
            rt.Release();
        }
        Debug.Log("NatureProbe PASS / "+mesh.vertexCount+" water vertices / 12 rocks");
    }
}
