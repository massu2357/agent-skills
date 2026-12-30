// Unity CLI script eval, Play only. Run in a disposable play session without auto-save.
// Start at the actual entrance. Supply world-space (x, floor y, z) waypoints in order.
using UnityEngine;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
if (!Application.isPlaying || UnityEditor.EditorApplication.isPaused || Time.timeScale <= 0)
    throw new System.Exception("Start unpaused Play first");
var cam = Camera.main;
var follow = cam ? cam.GetComponent<HD2DKit.DioramaCamera>() : null;
if (!follow || !follow.target) throw new System.Exception("Expected a following DioramaCamera");

// Controller adapter. For custom movers keep the production collision and speed code.
var h = follow.target.GetComponentInParent<HD2DKit.HD2DHero>();
if (!h || !h.isActiveAndEnabled || h.useScripted || !h.terrain)
    throw new System.Exception("Expected an idle Kit hero with terrain");
void Drive(Vector2 input, bool run) {
    h.useScripted = true; h.scriptedInput = input; h.scriptedRun = run;
}
bool Supported(Vector3 p) => h.terrain.Walkable(p.x,p.z)
    && Mathf.Abs(h.terrain.Ground(p.x,p.z) - p.y) < .05f;
var savedInput = h.scriptedInput;
bool savedRun = h.scriptedRun;
void Release() { h.scriptedInput = savedInput; h.scriptedRun = savedRun; h.useScripted = false; }
// End adapter.

var start = h.transform.position;
var route = new Vector3[] { start, start + Vector3.right };
// Horizontal arrival radius should exceed a frame of travel, but not skip a narrow turn.
float radius = .10f, floorTolerance = .08f;
if (route.Length < 2 || Vector3.Distance(start,route[0]) > radius)
    throw new System.Exception("Begin at the first waypoint");
var visits = new List<string>();
int frames = 0, offscreen = 0, invalid = 0, wrongFloor = 0;
string failure = "";
var timer = System.Diagnostics.Stopwatch.StartNew();
Vector2 XZ(Vector3 p) => new Vector2(p.x,p.z);
void Check() {
    var p = h.transform.position;
    if (!Supported(p)) invalid++;
    var v = cam.WorldToViewportPoint(p + Vector3.up * follow.focusHeight);
    if (!(v.z > 0 && v.x >= 0 && v.x <= 1 && v.y >= 0 && v.y <= 1)) offscreen++;
}
try {
    Check();
    foreach (bool run in new[]{false,true}) {
        if (failure.Length > 0) break;
        foreach (var goal in route.Skip(1)) {
            float best = float.PositiveInfinity;
            float lastProgress = Time.realtimeSinceStartup;
            while (true) {
                Vector2 gap = XZ(goal) - XZ(h.transform.position);
                if (gap.magnitude <= radius) break;
                if (gap.magnitude + .01f < best) { best = gap.magnitude; lastProgress = Time.realtimeSinceStartup; }
                if (Time.realtimeSinceStartup-lastProgress > 2 || timer.Elapsed.TotalSeconds > 75) {
                    failure = $"stalled or timed out at {h.transform.position}, goal={goal}"; break;
                }
                Drive(gap.normalized,run);
                int before = Time.frameCount;
                do {
                    await Task.Yield();
                    if (!Application.isPlaying || !h || !cam || UnityEditor.EditorApplication.isPaused || timer.Elapsed.TotalSeconds > 75)
                        throw new System.Exception("Play interrupted or route too long");
                } while (before == Time.frameCount);
                frames++;
                Check();
            }
            if (failure.Length > 0) break;
            var actual = h.transform.position;
            if (Mathf.Abs(actual.y-goal.y) > floorTolerance) wrongFloor++;
            visits.Add($"{(run ? "run" : "walk")} {goal} -> {actual}");
        }
        System.Array.Reverse(route);
    }
} finally {
    if (h) { Release(); h.transform.position = start; }
    if (follow && follow.target) follow.Snap();
}
return new { frames, visits, invalid, offscreen, wrongFloor, failure,
    ok = frames > 0 && failure.Length == 0 && invalid == 0 && offscreen == 0 && wrongFloor == 0
        && visits.Count == 2*(route.Length-1) };
