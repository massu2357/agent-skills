using System.Collections.Generic;
using HD2DKit;
using UnityEngine;
using UnityEngine.Rendering;

namespace FIELDNAME
{
    // Draws the few things that show in the water into a small picture, upside down, just before each camera.
    // No second camera: only the listed scenery, and the hero are drawn, unlit and at half size.
    // Also keeps the rings that feet leave on the surface.
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class MirrorWater : MonoBehaviour
    {
        public Shader imageShader;
        public Renderer[] things=System.Array.Empty<Renderer>();
        public Texture2D[] art=System.Array.Empty<Texture2D>();
        public int[] modes=System.Array.Empty<int>(); // 0 cut-out picture, 1 vertex colour, 2 stone
        public Vector4[] lamps=System.Array.Empty<Vector4>(); // place and reach
        public Color[] lampColours=System.Array.Empty<Color>();
        public float dryFrom=9999;
        [Range(.25f,1)] public float scale=.5f;
        public Color heroTint=new(.8f,.82f,1),sceneryTint=new(.42f,.46f,.66f);

        const int Rings=24,Feet=8;
        static readonly int Picture=Shader.PropertyToID("_MereMirror"),ViewId=Shader.PropertyToID("_MereView"),
            ProjectionId=Shader.PropertyToID("_MereProjection"),LevelId=Shader.PropertyToID("_MereLevel"),
            RingsId=Shader.PropertyToID("_MereRings"),FeetId=Shader.PropertyToID("_MereFeet");
        readonly Vector4[] rings=new Vector4[Rings],feet=new Vector4[Feet];
        readonly Dictionary<(Texture,int),Material> inks=new();
        CommandBuffer commands;
        RenderTexture picture;
        Material heroInk;
        HD2DHero hero;
        Vector3 heroStep;
        int nextRing;

        void OnEnable()
        {
            commands=new CommandBuffer{name="Mere mirror"};
            RenderPipelineManager.beginCameraRendering+=Draw;
            for(int i=0;i<Rings;i++)rings[i]=default;
        }

        void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering-=Draw;
            commands?.Release();
            foreach(var ink in inks.Values)Drop(ink);
            inks.Clear();
            Drop(heroInk);Drop(picture);
            heroInk=null;picture=null;
        }
        static void Drop(Object o){if(!o)return;if(Application.isPlaying)Destroy(o);else DestroyImmediate(o);}

        Material Ink(Texture map,Color tint)
        {
            var ink=new Material(imageShader){hideFlags=HideFlags.HideAndDontSave};
            if(map)ink.SetTexture("_BaseMap",map);
            ink.SetColor("_Tint",tint);
            return ink;
        }

        void Draw(ScriptableRenderContext context,Camera cam)
        {
            if(!imageShader || cam.cameraType is CameraType.Preview or CameraType.Reflection)return;
            if(!hero)hero=FindAnyObjectByType<HD2DHero>();
            int width=Mathf.Max(8,Mathf.RoundToInt(cam.pixelWidth*scale)),height=Mathf.Max(8,Mathf.RoundToInt(cam.pixelHeight*scale));
            if(!picture || picture.width!=width || picture.height!=height)
            {
                Drop(picture);
                picture=new RenderTexture(width,height,16,RenderTextureFormat.ARGB32){filterMode=FilterMode.Point,hideFlags=HideFlags.HideAndDontSave};
            }
            Lamps();
            if(cam.transform.position.z>dryFrom)return; // nothing to mirror underground
            float level=transform.position.y;
            var flip=Matrix4x4.TRS(new Vector3(0,2*level,0),Quaternion.identity,new Vector3(1,-1,1));
            commands.Clear();
            commands.SetRenderTarget(picture);
            commands.ClearRenderTarget(true,true,Color.clear);
            commands.SetGlobalMatrix(ViewId,cam.worldToCameraMatrix*flip);
            commands.SetGlobalMatrix(ProjectionId,GL.GetGPUProjectionMatrix(cam.projectionMatrix,true));
            commands.SetGlobalFloat(LevelId,level);
            for(int i=0;i<things.Length;i++)
            {
                if(!things[i] || i>=art.Length || !art[i])continue;
                var key=((Texture)art[i],i<modes.Length?modes[i]:0);
                if(!inks.TryGetValue(key,out var ink) || !ink){inks[key]=ink=Ink(art[i],sceneryTint);ink.SetFloat("_Mode",key.Item2);}
                commands.DrawRenderer(things[i],ink,0,0);
            }
            if(hero)
            {
                if(!heroInk)heroInk=Ink(null,heroTint);
                // The picture that stands in the scene is a child named Sprite. A hero built another way needs its renderer named here.
                var board=hero.transform.Find("Sprite");
                if(board && board.TryGetComponent<MeshRenderer>(out var sprite) && sprite.enabled)commands.DrawRenderer(sprite,heroInk,0,0);
            }
            commands.SetGlobalTexture(Picture,picture);
            Graphics.ExecuteCommandBuffer(commands);
        }

        // The shaders take the lamps nearest to the hero. A lamp about to be left out is already dark, so none of them pops.
        const int Lit=16;
        readonly Vector4[] places=new Vector4[Lit],glows=new Vector4[Lit];
        float[] far=System.Array.Empty<float>();
        int[] order=System.Array.Empty<int>();
        void Lamps()
        {
            int all=Mathf.Min(lamps.Length,lampColours.Length),count=Mathf.Min(Lit,all);
            if(far.Length!=all){far=new float[all];order=new int[all];}
            var from=hero?hero.transform.position:transform.position;
            for(int i=0;i<all;i++){far[i]=new Vector2(lamps[i].x-from.x,lamps[i].z-from.z-4).magnitude;order[i]=i;}
            System.Array.Sort(far,order);
            float edge=all>Lit?far[Lit]:float.MaxValue;
            for(int i=0;i<count;i++)
            {
                int k=order[i];
                places[i]=lamps[k];
                glows[i]=(Vector4)lampColours[k]*(Mathf.Clamp01((edge-far[i])/3)*(1+.10f*Mathf.Sin(Time.time*(1.7f+k%12*.13f)+k*2)+.05f*Mathf.Sin(Time.time*7.3f+k)));
            }
            Shader.SetGlobalVectorArray("_FieldLamps",places);
            Shader.SetGlobalVectorArray("_FieldLampColours",glows);
            Shader.SetGlobalFloat("_FieldLampCount",count);
        }

        void Ring(Vector3 at,float strength)
        {
            rings[nextRing]=new Vector4(at.x,at.z,Time.time,strength);
            nextRing=(nextRing+1)%Rings;
        }
        static float Gap(Vector3 a,Vector3 b)=>new Vector2(a.x-b.x,a.z-b.z).magnitude;

        void LateUpdate()
        {
            System.Array.Clear(feet,0,Feet);
            float level=transform.position.y;
            if(hero)
            {
                var p=hero.transform.position;
                if(p.y<level+.01f)
                {
                    feet[0]=new Vector4(p.x,p.z,.42f,1);
                    if(Application.isPlaying && Gap(p,heroStep)>1.05f){heroStep=p;Ring(p,.8f);}
                }
            }
            Shader.SetGlobalVectorArray(RingsId,rings);
            Shader.SetGlobalVectorArray(FeetId,feet);
        }
    }
}
