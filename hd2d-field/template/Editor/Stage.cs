using System;
using System.IO;
using HD2DKit;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Object=UnityEngine.Object;

namespace FIELDNAME.Making
{
// The scene the first build starts from: a hero to walk with, the camera, the sun and the picture settings.
// Used when new_field.py was not told to copy them from a scene of the game (--source).
public sealed partial class Maker
{
    const string Kit_="Packages/KITPACKAGE/Art/Sprites/";

    static void Stage()
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var (low,high)=HD2DKit.Editor.HD2DKitSetup.EnsureVolumes();
        var hero=Hero();
        var sun=new GameObject("Sun").AddComponent<Light>();sun.type=LightType.Directional;
        sun.shadows=LightShadows.Soft;sun.shadowStrength=1;sun.shadowBias=.05f;sun.shadowNormalBias=.4f;
        RenderSettings.sun=sun;RenderSettings.skybox=null;RenderSettings.ambientMode=AmbientMode.Trilight;
        Volume Settings(string name,VolumeProfile profile,float priority)
        {
            var v=new GameObject(name).AddComponent<Volume>();v.isGlobal=true;v.priority=priority;v.sharedProfile=profile;return v;
        }
        var ground=Settings("PostFx",low,0);var field=Settings("FieldVolume",high,10);
        var time=new GameObject("TimeOfDay").AddComponent<TimeOfDay>();time.sun=sun;time.volume=field;
        time.presets=new[]{new TimeOfDay.Preset()};time.index=0; // Light() fills it from plan.json

        var eye=new GameObject("Main Camera"){tag="MainCamera"};var cam=eye.AddComponent<Camera>();eye.AddComponent<AudioListener>();
        cam.clearFlags=CameraClearFlags.SolidColor;cam.nearClipPlane=1;cam.farClipPlane=700;cam.allowHDR=true;
        var data=cam.GetUniversalAdditionalCameraData();data.renderPostProcessing=true;data.antialiasing=AntialiasingMode.None;data.renderShadows=true;data.requiresDepthOption=CameraOverrideOption.On;
        var view=eye.AddComponent<DioramaCamera>();view.target=hero.transform;view.fieldOfView=28;view.pitch=25;view.yaw=0;view.distance=30;view.focusHeight=1.1f;view.followSharpness=6;view.focusVolume=ground;
        eye.AddComponent<WholeDots>(); // the pictures of the template have 32 dots a metre
        eye.AddComponent<SeeThrough>().minHeight=99;eye.AddComponent<ShadowRange>(); // no FxOverlay: this template was graded without it, and it would grade the picture a second time
        if(!AssetDatabase.IsValidFolder("Assets/Scenes"))AssetDatabase.CreateFolder("Assets","Scenes");
        if(!EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene(),ScenePath))throw new IOException(ScenePath);
    }

    // The sample hero of the kit: one standing picture. Put the pictures of the game into HD2DHero, or use --source.
    static HD2DHero Hero()
    {
        T Load<T>(string file) where T:Object
        {
            var o=AssetDatabase.LoadAssetAtPath<T>(Kit_+file);
            if(o)return o;
            AssetDatabase.ImportAsset(Kit_+file,ImportAssetOptions.ForceUpdate); // the first import can come before the import rules of the kit
            o=AssetDatabase.LoadAssetAtPath<T>(Kit_+file);
            return o ? o : throw new FileNotFoundException(Kit_+file);
        }
        Material Ink(string name,string shader)
        {
            var s=Shader.Find(shader);if(!s)throw new InvalidOperationException("Missing shader "+shader);
            var m=new Material(s){name=name};return m;
        }
        var art=Load<Sprite>("HD2D_Hero.png");
        var ink=Ink("Hero","HD2DKit/PixelSpriteLit");ink.SetFloat("_Cutoff",.5f);ink.SetFloat("_Wrap",.5f);ink.SetFloat("_ShadowSampleToLight",.3f);
        AssetDatabase.CreateAsset(ink,Dir+"Hero.mat");
        var go=new GameObject("Hero");
        void Board(string name,bool seen)
        {
            var g=new GameObject(name);g.transform.SetParent(go.transform,false);g.AddComponent<MeshFilter>();
            var r=g.AddComponent<MeshRenderer>();r.sharedMaterial=ink;r.shadowCastingMode=seen?ShadowCastingMode.Off:ShadowCastingMode.ShadowsOnly;
            var b=g.AddComponent<PixelBillboard>();b.sprite=art;b.faceCamera=seen;b.wind=0;b.Apply();
            if(!seen)g.AddComponent<FaceSun>();
        }
        Board("Sprite",true);Board("ShadowBoard",false); // MirrorWater looks for the name Sprite
        var shade=Ink("Hero shade","HD2DKit/FxUnlit");shade.SetTexture("_BaseMap",Load<Texture2D>("HD2D_ShadowBlob.png"));shade.SetColor("_BaseColor",new Color(0,0,0,.45f));
        shade.SetFloat("_Blend",0);shade.SetFloat("_SrcBlend",(float)BlendMode.SrcAlpha);shade.SetFloat("_DstBlend",(float)BlendMode.OneMinusSrcAlpha);
        AssetDatabase.CreateAsset(shade,Dir+"Hero shade.mat");
        var blob=GameObject.CreatePrimitive(PrimitiveType.Quad);blob.name="GroundShadow";Object.DestroyImmediate(blob.GetComponent<Collider>());
        blob.transform.SetParent(go.transform,false);blob.transform.localPosition=Vector3.up*.02f;blob.transform.localScale=new Vector3(.5f,.25f,1);blob.transform.localRotation=Quaternion.Euler(90,0,0);
        var skin=blob.GetComponent<MeshRenderer>();skin.sharedMaterial=shade;skin.shadowCastingMode=ShadowCastingMode.Off;
        var hero=go.AddComponent<HD2DHero>();hero.down=art;return hero;
    }
}
}
