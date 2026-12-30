// For script eval of the Unity CLI, right after Play starts. Pushes for a second against walls and things and counts trembling on the spot. Records and saves nothing.
// AT and RANGE limit the place (default: the whole field). shaky: changed direction, or stopped and ran, several times in a short while.
// Correct turns around a thing count too. If the way walked and the distance gained are close, it went around; if only the way is long, it trembled. When in doubt, step frame by frame.
using System.Linq;
Vector2 AT=new(0,0);float RANGE=9999;int TRIES=60;double SECONDS=42;string ENEMY="";
var h=UnityEngine.Object.FindAnyObjectByType<HD2DKit.HD2DHero>();if(!Application.isPlaying || !h)throw new System.Exception("Needs Play mode");
var t=h.terrain;var enemy=ENEMY==""?null:GameObject.Find(ENEMY);if(enemy)enemy.SetActive(false);var circles=h.circles.ToArray();if(enemy)h.circles.Clear();
var home=h.transform.position;var clock=System.Diagnostics.Stopwatch.StartNew();var rnd=new System.Random(11);
int fps=Application.targetFrameRate;float old=Time.captureDeltaTime;bool scripted=h.useScripted;Application.targetFrameRate=-1;Time.captureDeltaTime=1f/60;h.useScripted=true;
int tries=0,shaky=0,inside=0;string where="";
try
{
    while(tries<TRIES && clock.Elapsed.TotalSeconds<SECONDS)
    {
        float x=t.x0+(float)rnd.NextDouble()*(t.size-1),z=t.z0+(float)rnd.NextDouble()*(t.size-1);if((new Vector2(x,z)-AT).magnitude>RANGE || !t.GroundWalkable(x,z) || h.Blocked(new Vector3(x,0,z)) || t.HitsObstacle(x,z,h.radius+.05f))continue;
        float a=tries%8*Mathf.PI/4+.13f;var d=new Vector2(Mathf.Cos(a),Mathf.Sin(a));bool hit=false;for(float r=0;r<2.5f;r+=.1f)if(t.HitsObstacle(x+d.x*r,z+d.y*r,h.radius)){hit=true;break;}if(!hit)continue;
        tries++;h.transform.position=new Vector3(x,t.Ground(x,z),z);h.scriptedInput=d;int turns=0,flips=0;float way=0;Vector3 last=default,mark=default;bool ran=false;
        for(int i=0;i<75;i++)
        {
            var p=h.transform.position;Application.targetFrameRate=-1;UnityEditor.EditorApplication.Step();var v=h.transform.position-p;v.y=0;bool run=v.magnitude>.004f;
            if(i==25)mark=h.transform.position;if(i>25){way+=v.magnitude;if(run!=ran)flips++;if(run && last.magnitude>.004f && Vector3.Angle(v,last)>45)turns++;}ran=run;if(run)last=v;
        }
        var e=h.transform.position;if(t.HitsObstacle(e.x,e.z,h.radius-.03f))inside++;
        if(turns+flips>2){shaky++;where+=$"({x:F1}, {z:F1}) {a*57.3f:F0} deg, turns {turns}, stops {flips}, walked {way:F2}m, gained {(new Vector2(e.x-mark.x,e.z-mark.z)).magnitude:F2}m; ";}
    }
}
finally{h.scriptedInput=Vector2.zero;h.useScripted=scripted;Time.captureDeltaTime=old;Application.targetFrameRate=fps;h.transform.position=home;if(enemy){enemy.SetActive(true);h.circles.AddRange(circles);}}
return $"{(shaky==0 && inside==0?"OK":"LOOK")} | {tries} pushes, shaky {shaky}, inside a wall {inside} | {where}";
