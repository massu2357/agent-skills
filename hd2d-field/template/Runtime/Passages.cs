using HD2DKit;
using UnityEngine;
using UnityEngine.UI;

namespace FIELDNAME
{
    // Doors between areas that are not joined on the ground. The screen goes dark, the hero moves, and the light changes with the place.
    [DisallowMultipleComponent]
    public sealed class Passages : MonoBehaviour
    {
        [System.Serializable] public struct Door { public Vector2 at,to; public float radius; }
        public Door[] doors=System.Array.Empty<Door>();
        public float vaultFrom=9999; // everything north of this z is underground
        public Color vaultSun=new(.80f,.80f,1),vaultSky=new(.34f,.33f,.43f),vaultSide=new(.29f,.27f,.36f),vaultGround=new(.20f,.17f,.22f),vaultDark=new(.012f,.011f,.022f);
        public float vaultSunlight=.62f;
        // Fog and light of an area in the open. They fade in over the last metres before its edge.
        [System.Serializable] public struct Mood { public string name; public Rect area; public float edge,start,end,sunlight; public Color fog,sun,ambient; }
        public Mood[] moods=System.Array.Empty<Mood>();
        const float Out=.28f,Dark=.12f,In=.4f;

        HD2DHero hero;
        TimeOfDay time;
        Image curtain;
        Door door;
        float clock=-1;
        bool moved,armed=true,below;
        public bool Moving=>clock>=0;

        void Start()
        {
            hero=FindAnyObjectByType<HD2DHero>();
            var sheet=new GameObject("Door curtain",typeof(Canvas));
            sheet.transform.SetParent(transform,false);
            var canvas=sheet.GetComponent<Canvas>();
            canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=900;
            var panel=new GameObject("Dark",typeof(Image));
            panel.transform.SetParent(sheet.transform,false);
            curtain=panel.GetComponent<Image>();
            curtain.raycastTarget=false;curtain.enabled=false;
            var r=curtain.rectTransform;
            r.anchorMin=Vector2.zero;r.anchorMax=Vector2.one;r.offsetMin=r.offsetMax=Vector2.zero;
            below=hero.transform.position.z>vaultFrom;
            Light();
        }

        // Also used by the editor to look at either place.
        public void Light()
        {
            if(!hero)hero=FindAnyObjectByType<HD2DHero>();
            if(!time)time=FindAnyObjectByType<TimeOfDay>();
            time.Apply();hour=time.index;
            day=new Mood{fog=RenderSettings.fogColor,start=RenderSettings.fogStartDistance,end=RenderSettings.fogEndDistance,sun=time.sun.color,sunlight=time.sun.intensity};
            sky=RenderSettings.ambientSkyColor;side=RenderSettings.ambientEquatorColor;ground=RenderSettings.ambientGroundColor;
            seen=new Vector2(float.NaN,0);
            if(hero.transform.position.z<=vaultFrom){Blend();return;}
            time.sun.color=vaultSun;time.sun.intensity=vaultSunlight;
            RenderSettings.ambientSkyColor=vaultSky;RenderSettings.ambientEquatorColor=vaultSide;RenderSettings.ambientGroundColor=vaultGround;
            RenderSettings.fogColor=vaultDark;RenderSettings.fogStartDistance=36;RenderSettings.fogEndDistance=62;
            Camera.main.backgroundColor=vaultDark;
        }

        Mood day;Color sky,side,ground;Vector2 seen;int hour;
        void Blend()
        {
            var p=new Vector2(hero.transform.position.x,hero.transform.position.z);
            if((p-seen).sqrMagnitude<.01f)return;
            seen=p;
            Color fog=day.fog,sun=day.sun,ambient=Color.white;float start=day.start,end=day.end,light=day.sunlight;
            foreach(var m in moods)
            {
                float gap=new Vector2(Mathf.Max(m.area.xMin-p.x,p.x-m.area.xMax,0),Mathf.Max(m.area.yMin-p.y,p.y-m.area.yMax,0)).magnitude;
                float k=Mathf.SmoothStep(1,0,gap/m.edge);
                if(k<=0)continue;
                fog=Color.Lerp(fog,m.fog,k);sun=Color.Lerp(sun,m.sun,k);ambient=Color.Lerp(ambient,m.ambient,k);
                start=Mathf.Lerp(start,m.start,k);end=Mathf.Lerp(end,m.end,k);light=Mathf.Lerp(light,day.sunlight*m.sunlight,k);
            }
            time.sun.color=sun;time.sun.intensity=light;
            RenderSettings.ambientSkyColor=sky*ambient;RenderSettings.ambientEquatorColor=side*ambient;RenderSettings.ambientGroundColor=ground*ambient;
            RenderSettings.fogColor=fog;RenderSettings.fogStartDistance=start;RenderSettings.fogEndDistance=end;
            Camera.main.backgroundColor=fog;
        }

        void Update()
        {
            if(!hero || Time.deltaTime<=0)return;
            var p=hero.transform.position;
            if(time && time.index!=hour)Light(); // the time of day was changed elsewhere
            if(time && p.z<=vaultFrom)Blend();
            if(clock<0)
            {
                bool near=false;
                foreach(var d in doors)
                {
                    float gap=new Vector2(p.x-d.at.x,p.z-d.at.y).magnitude;
                    if(gap<d.radius+.7f)near=true;
                    if(!armed || gap>d.radius)continue;
                    door=d;clock=0;moved=false;hero.enabled=false;curtain.enabled=true;
                    break;
                }
                if(!near)armed=true;
            }
            if(clock<0)return;
            clock+=Time.deltaTime;
            float shade=clock<Out?clock/Out:1-Mathf.Clamp01((clock-Out-Dark)/In);
            curtain.color=new Color(0,0,0,Mathf.SmoothStep(0,1,shade));
            if(!moved && clock>=Out)
            {
                moved=true;armed=false;
                hero.transform.position=new Vector3(door.to.x,hero.terrain.Ground(door.to.x,door.to.y),door.to.y);
                hero.lastVelocity=Vector3.zero;
                hero.enabled=true;
                Camera.main.GetComponent<DioramaCamera>().Snap();
                below=door.to.y>vaultFrom;
                Light();
            }
            if(clock>=Out+Dark+In){clock=-1;curtain.enabled=false;}
        }

        void OnDisable(){if(hero && clock>=0)hero.enabled=true;}
    }
}
