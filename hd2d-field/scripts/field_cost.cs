// For script eval of the Unity CLI, in Play. Median time in ms to draw one 1280x720 picture of each area (waits for the GPU).
// Compare only numbers measured one after the other. They are those of the Editor and say nothing about a phone.
using System.Linq;
var h=UnityEngine.Object.FindAnyObjectByType<HD2DKit.HD2DHero>();var map=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MonoBehaviour>()).FirstOrDefault(m=>m.GetType().Name=="FieldMap");var doors=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MonoBehaviour>()).FirstOrDefault(m=>m.GetType().Name=="Passages");
if(!Application.isPlaying || !h || !map)throw new System.Exception("Needs Play mode in a scene with FieldMap");
var home=h.transform.position;var cam=Camera.main;var follow=cam.GetComponent<HD2DKit.DioramaCamera>();var rt=new RenderTexture(1280,720,24,RenderTextureFormat.ARGB32);var tiny=new Texture2D(1,1,TextureFormat.RGBA32,false);
var request=new UnityEngine.Rendering.Universal.UniversalRenderPipeline.SingleCameraRequest{destination=rt};var s="";
float Median(int n){var t=new System.Collections.Generic.List<double>();for(int i=0;i<n;i++){var w=System.Diagnostics.Stopwatch.StartNew();UnityEngine.Rendering.RenderPipeline.SubmitRenderRequest(cam,request);RenderTexture.active=rt;tiny.ReadPixels(new Rect(0,0,1,1),0,0);RenderTexture.active=null;t.Add(w.Elapsed.TotalMilliseconds);}t.Sort();return (float)t[n/2];}
void Go(Vector3 p){h.transform.position=p;follow.Snap();doors?.GetType().GetMethod("Light").Invoke(doors,null);}
try{foreach(var a in (System.Array)map.GetType().GetField("areas").GetValue(map)){var T=a.GetType();var p=(Vector2)T.GetField("at").GetValue(a);Go(new Vector3(p.x,h.terrain.Ground(p.x,p.y),p.y));Median(10);s+=$"{T.GetField("name").GetValue(a)} {Median(30):F2}  ";}}
finally{Go(home);rt.Release();UnityEngine.Object.DestroyImmediate(rt);UnityEngine.Object.DestroyImmediate(tiny);}
return s;
