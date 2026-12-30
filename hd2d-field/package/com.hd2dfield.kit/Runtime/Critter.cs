// Critter.cs: an animal that wanders, grazes and rests inside a rectangle, and steps away from the hero.
// - Speed eases in and out. Left and right have their own frames. The frame rate follows the walking speed, so that the feet do not slide.
// - It adds one circle to HD2DHero.circles and moves it every frame, so the hero slides along it.
// - Put it on the root of a board. The ground height comes from FieldHeightTerrain.
using UnityEngine;

namespace HD2DKit
{

#if UNITY_6000_7_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
public class Critter : MonoBehaviour
{
    public Vector4 area;   // x0, z0, x1, z1
    public float walkSpeed = 1.2f, fleeSpeed = 1.6f, bodyRadius = 0.45f, fleeDist = 2.6f;
    public float walkFps = 8f, grazeFps = 5f;
    public Sprite[] walkR, walkL, grazeR, grazeL;
    public FieldHeightTerrain ground;
    public int seed;

    static readonly System.Collections.Generic.List<Critter> all = new System.Collections.Generic.List<Critter>();
    void OnEnable() { all.Add(this); }
    void OnDisable() { all.Remove(this); }
    PixelBillboard[] boards; HD2DHero hero; int circleIndex = -1;
    enum Mode { Idle, Walk, Graze, Flee }
    Mode mode; float modeT, modeLen, frameT; Vector3 vel, target; bool faceLeft; System.Random rnd;

    void Start()
    {
        boards = GetComponentsInChildren<PixelBillboard>();
        rnd = new System.Random(seed * 7919 + 13);
        hero = FindAnyObjectByType<HD2DHero>();
        if (hero != null) { circleIndex = hero.circles.Count; hero.circles.Add(new Vector3(transform.position.x, transform.position.z, bodyRadius)); }
        faceLeft = rnd.NextDouble() < 0.5; Pick(Mode.Graze);
        modeT = (float)rnd.NextDouble() * modeLen;   // not all at once
    }

    float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);

    void Pick(Mode m)
    {
        mode = m; modeT = 0f;
        switch (m)
        {
            case Mode.Idle: modeLen = R(0.8f, 2f); if (rnd.NextDouble() < 0.5) faceLeft = !faceLeft; break;   // look around when it stops
            case Mode.Graze: modeLen = R(1.5f, 3f); break;
            case Mode.Walk:
                modeLen = R(4f, 7f);
                var p = transform.position; float dx = R(3f, 7f) * (rnd.NextDouble() < 0.5 ? -1f : 1f);   // 3 to 7 m on, or back from the edge
                if (p.x + dx < area.x || p.x + dx > area.z) dx = -dx;
                target = new Vector3(Mathf.Clamp(p.x + dx, area.x, area.z), 0f, Mathf.Clamp(p.z + R(-3f, 3f), area.y, area.w)); break;
            case Mode.Flee: modeLen = R(1.2f, 1.8f); break;
        }
    }

    void Update()
    {
        float dt = Time.deltaTime; modeT += dt; var p = transform.position;
        // keep away from the hero
        Vector3 away = Vector3.zero;
        if (hero != null)
        {
            var d = p - hero.transform.position; d.y = 0f;
            if (d.magnitude < fleeDist) { away = d.normalized; if (mode != Mode.Flee) Pick(Mode.Flee); }
        }
        if (modeT > modeLen)
        {
            if (mode == Mode.Flee) Pick(Mode.Idle);
            else { double r = rnd.NextDouble(); Pick(r < 0.25 ? Mode.Graze : r < 0.92 ? Mode.Walk : Mode.Idle); }
        }
        // ease towards the wanted speed in about 0.35 s
        Vector3 want = Vector3.zero;
        if (mode == Mode.Walk)
        {
            var to = target - new Vector3(p.x, 0f, p.z);
            if (to.magnitude < 0.2f) Pick(Mode.Idle); else want = to.normalized * walkSpeed * Mathf.SmoothStep(0f, 1f, Mathf.Min(1f, to.magnitude / 0.8f));
        }
        else if (mode == Mode.Graze) want = new Vector3(faceLeft ? -1f : 1f, 0f, 0f) * 0.14f;   // creep forward while grazing
        else if (mode == Mode.Flee) want = (away.sqrMagnitude > 0f ? away : vel.normalized) * fleeSpeed * (1f - Mathf.SmoothStep(0.6f, 1f, modeT / modeLen));
        vel = Vector3.Lerp(vel, want, 1f - Mathf.Exp(-dt / 0.3f));
        // keep the herd apart
        Vector3 push = Vector3.zero;
        foreach (var o in all)
        {
            if (o == this) continue; var d2 = p - o.transform.position; d2.y = 0f; float m = d2.magnitude;
            if (m < 2.0f && m > 1e-3f) push += d2 / m * (2.0f - m) * 1.2f * dt;   // pushes the place, not the speed. Closer than 2 m one stands in the shadow of the other
        }
        var np = p + vel * dt + push;
        np.x = Mathf.Clamp(np.x, area.x, area.z); np.z = Mathf.Clamp(np.z, area.y, area.w);
        // Blocked ground: try x and z one at a time. An animal that already stands on blocked ground may walk out of it.
        if (ground != null && !ground.Walkable(np.x, np.z) && ground.Walkable(p.x, p.z))
        {
            if (ground.Walkable(np.x, p.z)) { np.z = p.z; vel.z = 0f; }
            else if (ground.Walkable(p.x, np.z)) { np.x = p.x; vel.x = 0f; }
            else { np = p; vel = Vector3.zero; }
            if (mode == Mode.Walk) Pick(Mode.Idle);
        }
        if (ground != null) { float g = ground.Ground(np.x, np.z); if (!float.IsNaN(g)) np.y = g; }
        // bob twice a step, 12 cm
        float stepBob = Mathf.Abs(Mathf.Sin(frameT * Mathf.PI * 0.5f)) * 0.12f * Mathf.Clamp01(new Vector2(vel.x, vel.z).magnitude / walkSpeed);
        transform.position = np + new Vector3(0f, stepBob, 0f);
        if (hero != null && circleIndex >= 0 && circleIndex < hero.circles.Count) hero.circles[circleIndex] = new Vector3(np.x, np.z, bodyRadius);

        // turn only after a clear move
        if (Mathf.Abs(vel.x) > 0.12f) faceLeft = vel.x < 0f;
        // frames
        Sprite[] seq; float fps;
        float sp = new Vector2(vel.x, vel.z).magnitude;
        if (mode == Mode.Graze && sp < 0.25f) { seq = faceLeft ? grazeL : grazeR; fps = grazeFps; }
        else { seq = faceLeft ? walkL : walkR; fps = walkFps * Mathf.Clamp(sp / walkSpeed, 0f, 2.2f); }
        if (seq == null || seq.Length == 0) return;
        frameT += dt * fps;
        int f = sp < 0.05f && mode != Mode.Graze ? 0 : Mathf.FloorToInt(frameT) % seq.Length;
        var s = seq[f];
        if (boards != null && s != null) foreach (var b in boards) if (b.sprite != s) b.sprite = s;   // BillboardDriver rebuilds the shape in the next frame
    }
}
}
