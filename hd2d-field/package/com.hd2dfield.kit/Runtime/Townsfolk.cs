// Townsfolk.cs: people who fill a street. They walk or stand, and cannot be talked to.
// - One point in `path`: stands, breathes by one dot, and turns now and then. `shout` bounces a little more.
// - Two or more: walks from point to point and rests 1 to 4 s at each. Waits when the hero is within 1.2 m ahead.
// - Optional frames: walkR / walkL, walkUp / walkDown, and idleR / idleL. With idle frames the body does not bob.
// - Inside noStop, for example on stairs, they never stop.
// - Each keeps a circle in HD2DHero.circles. Put it on the root of a board; the ground height comes from FieldHeightTerrain.
using UnityEngine;

namespace HD2DKit
{

public class Townsfolk : MonoBehaviour
{
    public Vector2[] path;   // x, z. One point: stands
    public Sprite standR, standL;   // standing, facing right and left
    public Sprite[] walkR, walkL;   // optional
    public Sprite[] walkUp, walkDown;   // optional: away from and towards the camera
    public Sprite[] idleR, idleL;   // optional
    public float idleFps = 3f;
    public Vector4[] noStop;   // x0, z0, x1, z1: never stop here
    public bool faceLeft, shout;
    public float speed = 1.0f, walkFps = 8f, bodyRadius = 0.35f;
    public FieldHeightTerrain ground;
    public int seed;

    PixelBillboard[] boards; HD2DHero hero; int circleIndex = -1, next = 1, dir = 1;
    float waitT, frameT, idleT, t, turnT; int vdir; System.Random rnd; Vector3 basePos;   // 1 away, -1 towards the camera, 0 sideways

    void Start()
    {
        boards = GetComponentsInChildren<PixelBillboard>();
        rnd = new System.Random(seed * 4993 + 7);
        hero = FindAnyObjectByType<HD2DHero>();
        basePos = transform.position;
        if (hero != null) { circleIndex = hero.circles.Count; hero.circles.Add(new Vector3(basePos.x, basePos.z, bodyRadius)); }
        t = (float)rnd.NextDouble() * 10f; idleT = (float)rnd.NextDouble() * 4f; waitT = (float)rnd.NextDouble() * 2f; turnT = R(3f, 8f);
    }

    bool InNoStop(Vector3 q)
    {
        if (noStop == null) return false;
        foreach (var r in noStop) if (q.x > r.x && q.x < r.z && q.z > r.y && q.z < r.w) return true;
        return false;
    }

    float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

    void Update()
    {
        float dt = Time.deltaTime; t += dt; var p = basePos; bool moving = false;
        if (path != null && path.Length > 1)
        {
            if (waitT > 0f) waitT -= dt;
            else
            {
                var to = new Vector3(path[next].x - p.x, 0f, path[next].y - p.z);
                bool blocked = false;
                if (hero != null)
                {
                    var hd = hero.transform.position - p; hd.y = 0f;
                    blocked = hd.magnitude < 1.2f && Vector3.Dot(hd, to) > 0f;   // wait for the hero
                }
                bool onStair = InNoStop(p);
                if (onStair) blocked = false;
                if (to.magnitude < 0.08f)
                {
                    waitT = onStair || InNoStop(new Vector3(path[next].x, 0f, path[next].y)) ? 0f : R(1f, 4f);
                    if (next + dir < 0 || next + dir >= path.Length) dir = -dir;   // turn back at the end
                    next += dir;
                }
                else if (!blocked)
                {
                    var step = to.normalized * Mathf.Min(speed * dt, to.magnitude);
                    p += step; moving = true;
                    if (Mathf.Abs(step.x) > 1e-4f) faceLeft = step.x < 0f;
                    vdir = Mathf.Abs(step.z) > Mathf.Abs(step.x) * 1.2f ? (step.z > 0f ? 1 : -1) : 0;
                }
            }
        }
        else
        {
            turnT -= dt; if (turnT < 0f) { turnT = R(3f, 8f); if (!shout || rnd.NextDouble() < 0.3) faceLeft = !faceLeft; }   // look the other way now and then
        }
        if (ground != null) { float g = ground.Ground(p.x, p.z); if (!float.IsNaN(g)) p.y = g; }
        basePos = p;
        // up and down: two bounces a step, or one dot of breathing
        float bob;
        bool hasWalk = walkR != null && walkR.Length > 0;
        bool hasIdle = idleR != null && idleR.Length > 0;
        if (moving) bob = hasWalk ? 0f : Mathf.Abs(Mathf.Sin(t * 9f)) * 0.06f;
        else if (hasIdle && !shout) bob = 0f;
        else bob = (Mathf.Sin(t * 6.2832f / (shout ? 0.9f : 2.4f)) > 0f ? 1f : 0f) * (shout ? 2f : 1f) / 32f;
        transform.position = p + new Vector3(0f, bob, 0f);
        if (hero != null && circleIndex >= 0 && circleIndex < hero.circles.Count) hero.circles[circleIndex] = new Vector3(p.x, p.z, bodyRadius);

        Sprite s;
        if (moving && hasWalk)
        {
            frameT += dt * walkFps; var seq = faceLeft ? walkL : walkR;
            if (vdir > 0 && walkUp != null && walkUp.Length > 0) seq = walkUp; else if (vdir < 0 && walkDown != null && walkDown.Length > 0) seq = walkDown;
            s = seq[(int)frameT % seq.Length];
        }
        else if (hasIdle) { frameT = 0f; idleT += dt * idleFps; var seq = faceLeft ? idleL : idleR; s = seq[(int)idleT % seq.Length]; }
        else { frameT = 0f; s = faceLeft ? standL : standR; }
        if (boards != null && s != null) foreach (var b in boards) if (b.sprite != s) b.sprite = s;
    }
}
}
