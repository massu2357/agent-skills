using UnityEngine;
using UnityEngine.Rendering;
using System.Threading.Tasks;
using System.Diagnostics;
using Unity.Profiling;
var cam=Camera.main;
int frames=0;
void Count(ScriptableRenderContext ctx,Camera c){if(c==cam)frames++;}
var proc=Process.GetCurrentProcess();
double CPU(){proc.Refresh();return proc.TotalProcessorTime.TotalSeconds;}
var t=Stopwatch.StartNew();
double c0=CPU();
int first=Time.frameCount;
RenderPipelineManager.endCameraRendering+=Count;
var calls=ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
try{
 while(t.Elapsed.TotalSeconds<4)await Task.Yield();
 double seconds=t.Elapsed.TotalSeconds;
 return new {Screen.width,Screen.height,Application.targetFrameRate,QualitySettings.vSyncCount, OnDemandRendering.renderFrameInterval, fps=frames/seconds,updates=(Time.frameCount-first)/seconds,cpuCores=(CPU()-c0)/seconds,draws=calls.LastValue};
}finally{calls.Dispose();RenderPipelineManager.endCameraRendering-=Count;}
