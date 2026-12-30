// Builds Assets/Scenes/FIELDNAME.unity out of plan.json. The game uses the baked scene only.
using System;
using System.Collections.Generic;
using System.IO;
using HD2DKit;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using static UnityEngine.Mathf;
using Object=UnityEngine.Object;
using R=UnityEngine.Random;

namespace FIELDNAME.Making
{
public sealed partial class Maker
{
    const string Dir="Assets/FIELDNAME/",Output=Dir+"Baked/",ScenePath="Assets/Scenes/FIELDNAME.unity";
    const string Source="SOURCESCENE"; // a scene of the game to copy the hero, the camera and the light from. Empty: Stage.cs makes them
    const string RootName="FIELDNAME";
    static Plan sheet;
    Transform root;
    HD2DHero hero;

    // The first build copies the source scene, which is only read, or makes a plain stage. Later builds keep the hero, the camera and the light of the baked scene.
    [MenuItem("Fields/Bake FIELDNAME")]
    public static void Bake()
    {
        var open=UnityEngine.SceneManagement.SceneManager.GetActiveScene();
        if(Application.isPlaying || open.isDirty)throw new InvalidOperationException("Stop Play and save the open scene first.");
        sheet=Plan.Read(Dir+"plan.json");Survey();
        if(!File.Exists(ScenePath))
        {
            if(Source=="")Stage();
            else if(!AssetDatabase.CopyAsset("Assets/Scenes/"+Source+".unity",ScenePath))throw new IOException(ScenePath);
        }
        var scene=EditorSceneManager.OpenScene(ScenePath);
        var state=R.state;
        try{R.InitState(4127);new Maker().Build();}finally{R.state=state;}
        // Only what belongs to this field. SaveAssets would also write whatever Unity touched in other fields.
        foreach(var id in AssetDatabase.FindAssets("",new[]{Dir.TrimEnd('/')}))AssetDatabase.SaveAssetIfDirty(new GUID(id));
        if(!EditorSceneManager.SaveScene(scene))throw new IOException(ScenePath);
    }

    void Build()
    {
        if(!AssetDatabase.IsValidFolder(Dir+"Baked"))AssetDatabase.CreateFolder(Dir.TrimEnd('/'),"Baked");
        Art();stores.Clear();pressed.Clear();
        hero=Object.FindAnyObjectByType<HD2DHero>();
        if(!hero || !Object.FindAnyObjectByType<TimeOfDay>() || !Object.FindAnyObjectByType<DioramaCamera>())throw new InvalidOperationException("The source scene needs HD2DHero, TimeOfDay and DioramaCamera of the kit.");
        // Of the source only the hero, the camera, the light and the picture settings stay.
        foreach(var item in UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects())
            if(!item.GetComponentInChildren<HD2DHero>(true) && !item.GetComponentInChildren<Camera>(true) && !item.GetComponentInChildren<Light>(true) && !item.GetComponentInChildren<TimeOfDay>(true) && !item.GetComponentInChildren<Volume>(true) || item.name==RootName)
                Object.DestroyImmediate(item);
        root=new GameObject(RootName).transform;
        hero.boxes.Clear();hero.circles.Clear();if(!hero.GetComponent<WallGlide>())hero.gameObject.AddComponent<WallGlide>();
        hero.terrain=root.gameObject.AddComponent<FieldHeightTerrain>();
        Walk();
        hero.transform.position=new Vector3(sheet.start[0],hero.terrain.Ground(sheet.start[0],sheet.start[1]),sheet.start[1]);
        Light();
        // What stands on the ground comes first, because the ground carries its shade.
        if(Resting)Camp();
        Places();Trees();Rocks();
        Ground();
        var water=Water();
        Plants();Air();Lens();
        Edge();Map();
        water.things=shown.ConvertAll(x=>x.r).ToArray();water.art=shown.ConvertAll(x=>Tex(x.art)).ToArray();water.modes=shown.ConvertAll(x=>x.mode).ToArray();
        water.lamps=lamps.ToArray();water.lampColours=lampColours.ToArray();
        Blocks();
        Camera.main.GetComponent<DioramaCamera>().Snap();
    }

    // The scenery is drawn once for every dot (OneDotScenery of the kit). Haze, dust and discs of light are effects and stay as fine as the screen.
    void Blocks()
    {
        if(!HD2DKit.Editor.HD2DKitSetup.DrawsInBlocks()){Debug.LogWarning("FIELDNAME: the scenery is drawn pixel by pixel, so it will not pass dot_check.py. Run HD2D Kit > 2 Apply settings and bake again.");return;}
        var effects=new List<Transform>();
        foreach(var r in root.GetComponentsInChildren<Renderer>(true))
            if(r is ParticleSystemRenderer || r.sharedMaterial && (r.sharedMaterial.shader.name=="FIELDNAME/Haze" || r.sharedMaterial.shader.name=="HD2DKit/BeamCone"))effects.Add(r.transform);
        OneDotScenery.Mark(root,effects.ToArray());
        var view=Camera.main.GetComponent<DioramaCamera>();if(!view.GetComponent<WholeDots>())view.gameObject.AddComponent<WholeDots>(); // also for a camera copied with --source
    }

    static Color Paint(float[] c,float a=1)=>c==null || c.Length<3?new Color(1,1,1,a):new Color(c[0],c[1],c[2],c.Length>3?c[3]:a);

    void Walk()
    {
        int n=Cells;var heights=new float[n*n];var flags=new byte[n*n];
        for(int j=0;j<n;j++)for(int i=0;i<n;i++)
        {
            float x=West+i,z=South+j;
            heights[j*n+i]=Max(Height(x,z),0); // on the water, so that marks drawn just above the ground stay visible
            flags[j*n+i]=(byte)(Open(x,z)?1:0);
        }
        var raw=new byte[heights.Length*4];Buffer.BlockCopy(heights,0,raw,0,raw.Length);
        TextAsset Bytes(string key,byte[] data)
        {
            File.WriteAllBytes(Output+key+".bytes",data);AssetDatabase.ImportAsset(Output+key+".bytes");
            return AssetDatabase.LoadAssetAtPath<TextAsset>(Output+key+".bytes");
        }
        var t=hero.terrain;t.size=n;t.x0=West;t.z0=South;t.heightData=Bytes("Height",raw);t.flagData=Bytes("Walk",flags);
    }

    static Texture2D Tex(string name)=>AssetDatabase.LoadAssetAtPath<Texture2D>(Dir+"Art/"+name+".png")??throw new FileNotFoundException(name);
    static void Art()
    {
        foreach(var file in Directory.GetFiles(Dir+"Art","*.png"))
        {
            AssetDatabase.ImportAsset(file);
            var imp=(TextureImporter)AssetImporter.GetAtPath(file);
            if(imp.userData=="Field")continue;
            imp.textureType=TextureImporterType.Default;imp.npotScale=TextureImporterNPOTScale.None;imp.filterMode=FilterMode.Point;imp.mipmapEnabled=false;
            imp.textureCompression=TextureImporterCompression.Uncompressed;imp.wrapMode=TextureWrapMode.Repeat;imp.alphaIsTransparency=true;
            imp.userData="Field";imp.SaveAndReimport();
        }
    }
    // Meshes live together in one binary file for each first word of their name, with their vertices packed to little more than half the size.
    static readonly Dictionary<string,FieldMeshes> stores=new();
    static Mesh Keep(Mesh source,string key)
    {
        string area=key.Split(' ')[0];
        if(!stores.TryGetValue(area,out var store))
        {
            string path=Output+area+" meshes.asset";AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(store=ScriptableObject.CreateInstance<FieldMeshes>(),path);stores[area]=store;
        }
        var mesh=Packed(source);mesh.name=key;AssetDatabase.AddObjectToAsset(mesh,store);Object.DestroyImmediate(source);
        return mesh;
    }

    static void Light()
    {
        var time=Object.FindAnyObjectByType<TimeOfDay>();
        string path=Dir+"Volume.asset";var old=time.volume.sharedProfile;
        if(!File.Exists(path))AssetDatabase.CopyAsset(AssetDatabase.GetAssetPath(old),path);
        var profile=AssetDatabase.LoadAssetAtPath<VolumeProfile>(path);
        foreach(var item in time.gameObject.scene.GetRootGameObjects())foreach(var v in item.GetComponentsInChildren<Volume>())if(v.sharedProfile==old)v.sharedProfile=profile;
        // TryGet alone would skip a missing item in silence.
        T Item<T>() where T:VolumeComponent
        {
            if(profile.TryGet(out T c))return c;
            c=profile.Add<T>(false);c.name=typeof(T).Name;AssetDatabase.AddObjectToAsset(c,profile);return c;
        }
        var color=Item<ColorAdjustments>();color.postExposure.Override(.1f);color.contrast.Override(20);color.saturation.Override(10);EditorUtility.SetDirty(color);
        // Miniature look: only the band around the hero is sharp, and bright edges bleed a little.
        var lens=Item<DepthOfField>();
        lens.mode.Override(DepthOfFieldMode.Bokeh);lens.focusDistance.Override(30);lens.focalLength.Override(270);lens.aperture.Override(3);lens.highQualitySampling.Override(false);EditorUtility.SetDirty(lens);EditorUtility.SetDirty(profile);
        var bloom=Item<Bloom>();bloom.threshold.Override(.82f);bloom.intensity.Override(.75f);bloom.scatter.Override(.66f);bloom.clamp.Override(20);EditorUtility.SetDirty(bloom);
        var white=Item<WhiteBalance>();white.temperature.Override(0);EditorUtility.SetDirty(white);
        if(profile.TryGet(out SplitToning split)){split.shadows.Override(new Color(.44f,.46f,.62f));split.highlights.Override(new Color(.56f,.51f,.56f));EditorUtility.SetDirty(split);}
        int hour=Min(2,time.presets.Length-1);var d=sheet.light;var p=time.presets[hour];
        p.name=d.name;p.sunAngles=new(d.angles[0],d.angles[1]);p.sunColor=Paint(d.sun);p.sunIntensity=d.strength;
        p.ambSky=Paint(d.sky);p.ambEquator=Paint(d.side);p.ambGround=Paint(d.ground);p.fogColor=Paint(d.fog);p.background=p.fogColor;p.fogStart=d.fogStart;p.fogEnd=d.fogEnd;p.glow=0;
        // The time of day writes its own grade over the volume in Play, so both have to say the same.
        p.exposure=color.postExposure.value;p.contrast=color.contrast.value;p.saturation=color.saturation.value;p.colorFilter=color.colorFilter.value;p.temperature=white.temperature.value;
        time.Set(hour);EditorUtility.SetDirty(time);
        RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;
    }
}
}
