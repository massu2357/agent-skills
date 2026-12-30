// For script eval of the Unity CLI, right after Play starts, in a field with FieldMap. Records and saves nothing.
// Runs to every area on the map with the real movement, nearest first, and back to the start. Returns where it got stuck, steps outside the floor and the highest step.
// Long fields: run it in parts by changing SKIP (sections to skip). When it ends with "next SKIP 0" the round is complete.
using System.Linq;using System.Collections.Generic;
int SKIP=0;double SECONDS=45;string ENEMY=""; // ENEMY: name of a GameObject to switch off meanwhile (empty: none)
var h=UnityEngine.Object.FindAnyObjectByType<HD2DKit.HD2DHero>();
var map=UnityEngine.SceneManagement.SceneManager.GetActiveScene().GetRootGameObjects().SelectMany(g=>g.GetComponentsInChildren<MonoBehaviour>()).FirstOrDefault(m=>m.GetType().Name=="FieldMap");
if(!Application.isPlaying || !h || !map)throw new System.Exception("Needs Play mode in a scene with HD2DHero and FieldMap");
var areas=new List<(string name,Vector2 at)>();
foreach(var a in (System.Array)map.GetType().GetField("areas").GetValue(map)){var T=a.GetType();if((int)T.GetField("page").GetValue(a)==0)areas.Add(((string)T.GetField("name").GetValue(a),(Vector2)T.GetField("at").GetValue(a)));}
var enemy=ENEMY==""?null:GameObject.Find(ENEMY);if(enemy)enemy.SetActive(false);
var circles=h.circles.ToArray();if(enemy)h.circles.Clear();
var t=h.terrain;var home=h.transform.position;var clock=System.Diagnostics.Stopwatch.StartNew();
int fps=Application.targetFrameRate;float old=Time.captureDeltaTime;bool scripted=h.useScripted,run=h.scriptedRun;Application.targetFrameRate=-1;Time.captureDeltaTime=1f/60;
bool Free(float x,float z){if(!t.GroundWalkable(x,z))return false;if(t.HitsObstacle(x,z,.34f))return false;foreach(var b in h.boxes)if(x>b.x-.5f&&x<b.z+.5f&&z>b.y-.5f&&z<b.w+.5f)return false;return true;}
var memo=new Dictionary<Vector2Int,bool>();bool Clear(Vector2Int c){if(!memo.TryGetValue(c,out var v))memo[c]=v=Free(c.x*.5f,c.y*.5f);return v;}
Vector2Int Near(Vector2 p){var c=Vector2Int.RoundToInt(p*2);for(int r=0;r<24;r++)for(int b=-r;b<=r;b++)for(int a=-r;a<=r;a++)if(Mathf.Max(Mathf.Abs(a),Mathf.Abs(b))==r && Clear(c+new Vector2Int(a,b)))return c+new Vector2Int(a,b);return c;}
// The middle of a place can lie between things: walk to the nearest reachable point within 6 m
string why="";
List<Vector2> Plan(Vector2 a,Vector2 b)
{
    var from=Near(a);var back=new Dictionary<Vector2Int,Vector2Int>{[from]=from};var queue=new Queue<Vector2Int>();queue.Enqueue(from);var to=from;float best=((Vector2)from*.5f-b).magnitude;
    while(queue.Count>0 && best>.8f){var c=queue.Dequeue();for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++){var n=c+new Vector2Int(x,y);if(back.ContainsKey(n) || !Clear(n) || !Clear(new(c.x+x,c.y)) || !Clear(new(c.x,c.y+y)))continue;back[n]=c;queue.Enqueue(n);float d=((Vector2)n*.5f-b).magnitude;if(d<best){best=d;to=n;}}}
    why=$"from {(Vector2)from*.5f}, reachable {back.Count/4}m2, nearest {(Vector2)to*.5f}, {best:F1}m short";
    if(best>6)return null;var path=new List<Vector2>();for(var c=to;c!=from;c=back[c])path.Add((Vector2)c*.5f);path.Reverse();return path;
}
// nearest first
var route=new List<(string name,Vector2 at)>();var here=new Vector2(home.x,home.z);var left=areas.ToList();
while(left.Count>0){var n=left.OrderBy(a=>(a.at-here).sqrMagnitude).First();left.Remove(n);route.Add(n);here=n.at;}route.Add(("start",new Vector2(home.x,home.z)));
if(SKIP>0 && SKIP<=route.Count){var p=(Vector2)Near(route[SKIP-1].at)*.5f;h.transform.position=new Vector3(p.x,t.Ground(p.x,p.y),p.y);}
int frames=0,outside=0,next=SKIP;float step=0,walked=0;string bad="",log="";h.useScripted=true;h.scriptedRun=true;
try
{
    for(;next<route.Count && bad=="";next++)
    {
        var p=h.transform.position;var way=Plan(new(p.x,p.z),route[next].at);if(way==null){bad=$"no way to {route[next].name} ({why})";break;}
        bool late=false;float from=walked;
        for(int i=0;i<way.Count && bad=="" && !late;i++)
        {
            if(i%2==0 && i<way.Count-1)continue;int stuck=0;
            while(true)
            {
                p=h.transform.position;var gap=way[i]-new Vector2(p.x,p.z);if(gap.magnitude<.35f)break;
                if(clock.Elapsed.TotalSeconds>SECONDS){late=true;break;}
                h.scriptedInput=gap.normalized;Application.targetFrameRate=-1;UnityEditor.EditorApplication.Step();frames++;var q=h.transform.position;
                step=Mathf.Max(step,Mathf.Abs(q.y-p.y));walked+=new Vector2(q.x-p.x,q.z-p.z).magnitude;if(!t.GroundWalkable(q.x,q.z))outside++;
                stuck=(q-p).magnitude<.004f?stuck+1:0;if(stuck>40){bad=$"stuck on the way to {route[next].name} at ({q.x:F1}, {q.z:F1})";break;}
            }
        }
        if(late)break;if(bad=="")log+=$"{route[next].name} {walked-from:F0}m; ";
    }
}
finally{h.scriptedInput=Vector2.zero;h.useScripted=scripted;h.scriptedRun=run;Time.captureDeltaTime=old;Application.targetFrameRate=fps;if(enemy){enemy.SetActive(true);h.circles.AddRange(circles);}}
bool all=next>=route.Count;return $"{(bad=="" && outside==0?all?"OK":"OK so far":"BAD "+bad)} | {log}| off the floor {outside}, highest step {step:F3}m, {frames} frames, {clock.Elapsed.TotalSeconds:F0}s, next SKIP {(all?0:next)}";
