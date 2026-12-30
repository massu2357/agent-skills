using HD2DKit;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace FIELDNAME
{
    // The miniature look: the hero is sharp, what lies nearer or farther melts away.
    // Near the foe the focus moves between the two and the blur eases, so that both can be read in a fight.
    // Also carries the soft discs of light that float close to the lens.
    [DefaultExecutionOrder(200)] // after DioramaCamera has placed the camera
    public sealed class FieldLens : MonoBehaviour
    {
        public Volume volume;
        public ParticleSystem discs;
        [Tooltip("The foe the hero fights here. The focus moves between the two. May stay empty")] public Transform rival;
        [Tooltip("Blur far behind the hero, 0..1 of the largest the renderer can draw")] public float blur=.6f;
        [Tooltip("Blur allowed on the hero and on the foe in a fight")] public float allowed=.05f;
        public float near=17,far=27; // distance to the foe where the fight begins and ends for the lens
        const float Focal=270;

        HD2DHero hero;
        DioramaCamera view;
        DepthOfField lens;
        ParticleSystem.EmissionModule flow;
        float rate,fight,focus,strength,look;
        Camera glass;
        const int Gauges=5; // the UI layer
        [Tooltip("Health bars and other marks that hang in the scene as sprites: the end of the name of their shader. They stay sharp. May stay empty")] public string gauges="";

        void Start()
        {
            hero=FindAnyObjectByType<HD2DHero>();view=FindAnyObjectByType<DioramaCamera>();
            volume.profile.TryGet(out lens); // a copy for this run
            if(discs){flow=discs.emission;rate=flow.rateOverTime.constant;}
            focus=view.currentFocus;strength=blur;
            // The health bars hang in front of the lens as sprites and would blur with the rest.
            // A second camera lays them over the finished picture.
            var main=view.GetComponent<Camera>();
            main.GetUniversalAdditionalCameraData().stopNaN=true; // a broken dot stays a dot instead of filling the picture
            var go=new GameObject("Gauges");go.transform.SetParent(main.transform,false);
            glass=go.AddComponent<Camera>();glass.CopyFrom(main);glass.cullingMask=1<<Gauges;
            var data=glass.GetUniversalAdditionalCameraData();data.renderType=CameraRenderType.Overlay;data.renderPostProcessing=false;data.renderShadows=false;
            main.cullingMask&=~(1<<Gauges);main.GetUniversalAdditionalCameraData().cameraStack.Add(glass);
        }

        void FindGauges()
        {
            if(gauges=="")return;
            look-=Time.unscaledDeltaTime;if(look>0)return;look=1;
            foreach(var item in gameObject.scene.GetRootGameObjects())foreach(var s in item.GetComponentsInChildren<SpriteRenderer>(true))
                if(s.sharedMaterial && s.sharedMaterial.shader.name.EndsWith(gauges))s.gameObject.layer=Gauges;
        }

        void LateUpdate()
        {
            if(!lens || !view)return;
            FindGauges();glass.fieldOfView=view.fieldOfView;
            var eye=view.transform;float own=view.currentFocus,want=own,most=blur,close=0;
            if(rival && rival.gameObject.activeInHierarchy)
            {
                var body=rival.position;float gap=Vector2.Distance(new(body.x,body.z),new(hero.transform.position.x,hero.transform.position.z));
                close=Mathf.SmoothStep(1,0,Mathf.InverseLerp(near,far,gap));
                float other=Mathf.Max(8,Vector3.Dot(body+Vector3.up*1.5f-eye.position,eye.forward));
                // Equal blur on both sides of the focus: 1-f/a = f/b-1 for the nearer b and the farther a.
                float both=2*own*other/(own+other),spread=Mathf.Abs(1-both/other);
                want=Mathf.Lerp(own,both,close);
                most=Mathf.Lerp(blur,Mathf.Min(blur,allowed/Mathf.Max(spread,.001f)),close);
            }
            float k=1-Mathf.Exp(-5*Time.deltaTime);
            fight=Mathf.Lerp(fight,close,k);
            focus=Mathf.Abs(want-focus)>20?want:Mathf.Lerp(focus,want,k);strength=Mathf.Lerp(strength,most,k);
            // URP: largest blur = focal * focal / aperture / (focus - focal), in thousandths.
            float a=Focal*Focal/1000/Mathf.Max(.05f,strength)/Mathf.Max(1,focus-Focal/1000);
            lens.focusDistance.Override(focus);lens.focalLength.Override(Focal);lens.aperture.Override(Mathf.Clamp(a,1,32));
            if(!discs)return;
            discs.transform.SetPositionAndRotation(eye.position+eye.forward*11,eye.rotation);
            flow.rateOverTime=rate*(1-fight); // nothing drifts over a fight, nor underground
            var c=RenderSettings.fogColor+view.GetComponent<Camera>().backgroundColor*.5f;float top=Mathf.Max(c.r,c.g,c.b,.01f);
            var main=discs.main;main.startColor=Color.Lerp(c/top,Color.white,.35f)*new Color(1,1,1,1);
        }
    }
}
