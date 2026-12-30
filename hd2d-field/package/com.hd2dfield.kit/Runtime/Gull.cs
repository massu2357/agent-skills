// Gull.cs: flies a gull in a slow circle. It beats its wings and rises, then glides with open wings and sinks.
// Put it on the root of a board. Left and right have their own pictures, because a mirrored board would be culled.
using UnityEngine;

namespace HD2DKit
{

public class Gull : MonoBehaviour
{
    public Vector3 center;
    public float radius = 8f, speed = 0.25f, phase, bob = 0.4f;
    public Sprite right, left;
    public Sprite[] flapR, flapL;
    public int glideFrame = 0;   // the frame with open wings
    public float flapFps = 10f;
    public Transform shadow;   // its shadow on the water, moved along sunDir to y = 0.05
    public Vector3 sunDir = new Vector3(0.3f, -0.7f, 0.5f);
    PixelBillboard[] boards; float a, lift, modeT, modeLen = 1.5f, frameT; bool flapping = true; System.Random rnd;

    void Start() { boards = GetComponentsInChildren<PixelBillboard>(); a = phase; rnd = new System.Random(Mathf.RoundToInt(phase * 1000f)); }

    void Update()
    {
        float dt = Time.deltaTime; modeT += dt;
        if (modeT > modeLen) { flapping = !flapping; modeT = 0f; modeLen = flapping ? 1.5f + (float)rnd.NextDouble() * 1.5f : 1f + (float)rnd.NextDouble() * 1.5f; }
        // height: up when beating, down when gliding
        lift = Mathf.Lerp(lift, flapping ? 1.0f : -1.0f, 1f - Mathf.Exp(-dt / 0.8f));
        a += dt * speed * (flapping ? 1.08f : 0.95f);
        transform.position = center + new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a * 2.3f) * bob + lift, Mathf.Sin(a) * radius * 0.6f);
        if (shadow != null) { var gp = transform.position; float tt = (gp.y - 0.05f) / Mathf.Max(0.1f, -sunDir.y); shadow.position = gp + sunDir * tt; float sc = Mathf.Lerp(0.9f, 0.6f, Mathf.Clamp01((gp.y - 3f) / 4f)); shadow.localScale = new Vector3(sc * 1.3f, sc * 0.7f, 1f); }
        bool goLeft = -Mathf.Sin(a) * speed < 0f;   // direction in x
        Sprite s;
        var seq = goLeft ? flapL : flapR;
        if (seq != null && seq.Length > 0)
        {
            if (flapping) frameT += dt * flapFps;
            else { float tg = Mathf.Floor(frameT / seq.Length) * seq.Length + glideFrame; if (tg < Mathf.Floor(frameT)) tg += seq.Length; frameT = Mathf.MoveTowards(frameT, tg, dt * flapFps); }   // run on to the frame with open wings, then hold
            s = seq[((int)frameT % seq.Length + seq.Length) % seq.Length];
        }
        else s = goLeft ? left : right;
        if (boards != null && s != null) foreach (var b in boards) if (b.sprite != s) b.sprite = s;
    }
}
}
