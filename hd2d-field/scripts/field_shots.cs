// For script eval of the Unity CLI, in Play. One picture of each area and of the start with the normal camera, and one of the full map.
// DIR: a folder that exists, outside the Unity project. ONLY: numbers (0 is the start) to shoot just those. EXTRA: more places.
using System.Linq;
string DIR="/change/this";int[] ONLY={};(string,float,float)[] EXTRA={};
var h=UnityEngine.Object.FindAnyObjectByType<HD2DKit.HD2DHero>();var map=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MonoBehaviour>()).FirstOrDefault(m=>m.GetType().Name=="FieldMap");var doors=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MonoBehaviour>()).FirstOrDefault(m=>m.GetType().Name=="Passages");
if(!Application.isPlaying || !h || !map || !System.IO.Directory.Exists(DIR))throw new System.Exception("Needs Play mode, FieldMap and an existing DIR");
if(UnityEditor.EditorApplication.isPaused)throw new System.Exception("Paused. Restart Play after field_walk or field_push");
var bg=Application.runInBackground;Application.runInBackground=true;var home=h.transform.position;var log="";
async System.Threading.Tasks.Task Frames(int n){int f=Time.frameCount+n;var until=UnityEditor.EditorApplication.timeSinceStartup+6;while(Time.frameCount<f && UnityEditor.EditorApplication.timeSinceStartup<until){UnityEditor.EditorApplication.QueuePlayerLoopUpdate();await System.Threading.Tasks.Task.Delay(15);}}
async System.Threading.Tasks.Task Shot(string name){string p=DIR+"/"+name+".png";System.IO.File.Delete(p);await Frames(4);ScreenCapture.CaptureScreenshot(p);await Frames(3);log+=name+(System.IO.File.Exists(p)?" ":"(FAILED) ");}
var at=new System.Collections.Generic.List<(string,float,float)>{("00_start",home.x,home.z)};int k=0;
foreach(var a in (System.Array)map.GetType().GetField("areas").GetValue(map)){var p=(Vector2)a.GetType().GetField("at").GetValue(a);k++;at.Add(($"{k:00}",p.x,p.y));}
if(ONLY.Length>0)at=ONLY.Select(i=>at[i]).ToList();at.AddRange(EXTRA);
try
{
    await Frames(8);
    foreach(var (n,x0,z0) in at)
    {
        float x=x0,z=z0;for(int i=1;i<200 && (!h.terrain.GroundWalkable(x,z) || h.terrain.HitsObstacle(x,z,h.radius+.1f));i++){float r=i*.06f;x=x0+Mathf.Cos(i*2.4f)*r;z=z0+Mathf.Sin(i*2.4f)*r;}
        h.transform.position=new Vector3(x,h.terrain.Ground(x,z),z);Camera.main.GetComponent<HD2DKit.DioramaCamera>().Snap();doors?.GetType().GetMethod("Light").Invoke(doors,null);await Frames(8);await Shot(n);
    }
    var show=map.GetType().GetMethod("Show");show.Invoke(map,new object[]{true});await Frames(8);await Shot("map");show.Invoke(map,new object[]{false});
}
finally{h.transform.position=home;Camera.main.GetComponent<HD2DKit.DioramaCamera>().Snap();doors?.GetType().GetMethod("Light").Invoke(doors,null);Application.runInBackground=bg;}
return log;
