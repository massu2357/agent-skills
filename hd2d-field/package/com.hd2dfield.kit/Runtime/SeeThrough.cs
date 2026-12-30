// SeeThrough.cs: opens a window around the hero in trees and houses that stand in front. Put it on the camera. Play only.
// - Finds boards at least minHeight tall whose foot is 1 m or more nearer than the hero and which cover the circle around the hero.
// - Such a board gets a copy of its material that blends, writes no depth and draws after everything opaque. The window opens over fadeTime:
//   clear in the middle, a dot pattern at its edge. The rest of the tree stays at `opacity`. Later the old material returns.
// - Shadow boards stay, so the shadow on the ground does not change. Solid things marked with PeekOccluder get the same window.
// - Fading a whole tree is not enough: a dark tree melts into dark ground. Cutting the opaque board per pixel disagrees with the depth that
//   SSAO reads, and the ground behind the hole vanishes. The blended copy avoids both.
// - It stays open until the hero is 1.25 radii away, so that it does not flicker at the edge.
using System.Collections.Generic;
using UnityEngine;

namespace HD2DKit
{

[RequireComponent(typeof(Camera))]
[DefaultExecutionOrder(200)]   // after the camera has moved (DioramaCamera is 100)
public class SeeThrough : MonoBehaviour
{
    [Tooltip("Radius of the circle around the hero, as a share of the screen height")] [Range(0.02f, 0.5f)] public float radius = 0.10f;
    [Tooltip("Centre of the circle above the feet, in metres")] public float centerHeight = 0.8f;
    [Tooltip("Lowest height that is opened, in metres")] public float minHeight = 1.5f;
    [Tooltip("Opacity outside the window")] [Range(0f, 1f)] public float opacity = 0.9f;
    [Tooltip("Radius of the window, as a share of the screen height")] [Range(0.02f, 0.5f)] public float windowRadius = 0.11f;
    [Tooltip("Seconds to open and to close")] public float fadeTime = 0.25f;
    [Header("Now, read only")] public int faded;

    static readonly int OpacityId = Shader.PropertyToID("_Opacity"), AmountId = Shader.PropertyToID("_SeeThrough"), GlobalId = Shader.PropertyToID("_HD2DSeeThrough");
    Camera cam; DioramaCamera dc;
    readonly List<Renderer> boards = new List<Renderer>();
    class State { public Material original; public float amount; public bool want; }
    readonly Dictionary<Renderer, State> states = new Dictionary<Renderer, State>();
    readonly Dictionary<Material, Material> ghostOf = new Dictionary<Material, Material>();
    // house: renderer, its materials, and the boards on its walls
    class House { public Renderer box; public Material[] original; public Material[] ghost; public List<Renderer> flats = new List<Renderer>(); public Material[] flatOriginal; public float amount; public bool want; public bool swapped; }
    readonly List<House> houses = new List<House>();
    MaterialPropertyBlock block;

    void OnEnable()
    {
        cam = GetComponent<Camera>(); dc = GetComponent<DioramaCamera>();
        block ??= new MaterialPropertyBlock();
        boards.Clear();
        foreach (var b in Find.All<PixelBillboard>())
        {
            if (!b.faceCamera) continue;
            var r = b.GetComponent<Renderer>();
            if (r == null || !r.enabled || r.sharedMaterial == null || r.bounds.size.y < minHeight) continue;
            if (r.sharedMaterial.shader.name != "HD2DKit/PixelSpriteLit") continue;
            if (dc != null && dc.target != null && b.transform.IsChildOf(dc.target)) continue;   // not the hero
            boards.Add(r);
        }
        houses.Clear();
        var peek = Shader.Find("HD2DKit/LitPeek");
        foreach (var po in Find.All<PeekOccluder>())
        {
            var box = po.GetComponent<Renderer>();
            if (box == null || peek == null) continue;
            var h = new House { box = box, original = box.sharedMaterials };
            h.ghost = new Material[h.original.Length];
            for (int k = 0; k < h.original.Length; k++)
            {
                var m = h.original[k];
                var g = new Material(peek) { name = m.name + " (window)" };
                if (m.HasProperty("_BaseMap")) { g.SetTexture("_BaseMap", m.GetTexture("_BaseMap")); g.SetTextureScale("_BaseMap", m.GetTextureScale("_BaseMap")); g.SetTextureOffset("_BaseMap", m.GetTextureOffset("_BaseMap")); }
                if (m.HasProperty("_BaseColor")) g.SetColor("_BaseColor", m.GetColor("_BaseColor"));
                if (m.HasProperty("_EmissionColor") && m.IsKeywordEnabled("_EMISSION")) { g.SetTexture("_EmissionMap", m.GetTexture("_EmissionMap")); g.SetColor("_EmissionColor", m.GetColor("_EmissionColor")); }
                if (m.HasProperty("_Cull")) g.SetFloat("_Cull", m.GetFloat("_Cull"));
                h.ghost[k] = g;
            }
            foreach (var pb in po.GetComponentsInChildren<PixelBillboard>())
            {
                var fr = pb.GetComponent<Renderer>();
                if (fr != null && fr != box && fr.sharedMaterial != null && fr.sharedMaterial.shader.name == "HD2DKit/PixelSpriteLit") h.flats.Add(fr);
            }
            h.flatOriginal = new Material[h.flats.Count];
            for (int k = 0; k < h.flats.Count; k++) h.flatOriginal[k] = h.flats[k].sharedMaterial;
            houses.Add(h);
        }
    }

    void OnDisable()
    {
        foreach (var kv in states) if (kv.Key != null) { SetOpacity(kv.Key, 0f); kv.Key.sharedMaterial = kv.Value.original; }
        states.Clear(); faded = 0;
        foreach (var g in ghostOf.Values) if (g != null) Destroy(g);
        ghostOf.Clear();
        foreach (var h in houses)
        {
            if (h.swapped) SwapHouse(h, false);
            foreach (var g in h.ghost) if (g != null) Destroy(g);
        }
        houses.Clear();
        Shader.SetGlobalVector(GlobalId, Vector4.zero);
    }

    // The copy: blends, writes no depth, draws after the opaque queue.
    Material Ghost(Material m)
    {
        if (ghostOf.TryGetValue(m, out var g)) return g;
        g = new Material(m) { name = m.name + " (see-through)" };
        g.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
        g.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        g.SetFloat("_ZWrite", 0f);
        g.renderQueue = 3000;
        g.SetColor("_BaseColor", g.GetColor("_BaseColor") * new Color(0.88f, 0.88f, 0.88f, 1f));   // a little darker, because it gets no SSAO
        g.SetShaderPassEnabled("DepthOnly", false);
        g.SetShaderPassEnabled("DepthNormals", false);
        ghostOf[m] = g;
        return g;
    }

    // a: 0 as before, 1 fully open
    void SetOpacity(Renderer r, float a)
    {
        r.GetPropertyBlock(block);   // keep the picture set by PixelBillboard
        block.SetFloat(OpacityId, Mathf.Lerp(1f, opacity, a));
        block.SetFloat(AmountId, a);
        r.SetPropertyBlock(block);
    }

    void SwapHouse(House h, bool on)
    {
        if (h.box == null) return;
        h.box.sharedMaterials = on ? h.ghost : h.original;
        for (int k = 0; k < h.flats.Count; k++) if (h.flats[k] != null) h.flats[k].sharedMaterial = on ? Ghost(h.flatOriginal[k]) : h.flatOriginal[k];
        h.swapped = on;
    }
    void SetHouseAmount(House h, float a)
    {
        h.box.GetPropertyBlock(block); block.SetFloat(AmountId, a); h.box.SetPropertyBlock(block);
        foreach (var fr in h.flats)
        {
            if (fr == null) continue;
            fr.GetPropertyBlock(block); block.SetFloat(OpacityId, 1f); block.SetFloat(AmountId, a > 0f ? a + 2f : 0f); fr.SetPropertyBlock(block);   // plus 2: a board on a wall, without the height rule
        }
    }
    // Does the house hide the hero? The hero is north of its centre and its box on screen meets the circle.
    bool HouseCovers(House h, Vector3 heroVp, Transform target, float rr)
    {
        var b = h.box.bounds;
        if (target.position.z < b.center.z) return false;
        float x0 = 9, x1 = -9, y0 = 9, y1 = -9;
        for (int k = 0; k < 8; k++)
        {
            var c = new Vector3((k & 1) == 0 ? b.min.x : b.max.x, (k & 2) == 0 ? b.min.y : b.max.y, (k & 4) == 0 ? b.min.z : b.max.z);
            var vp = cam.WorldToViewportPoint(c);
            x0 = Mathf.Min(x0, vp.x); x1 = Mathf.Max(x1, vp.x); y0 = Mathf.Min(y0, vp.y); y1 = Mathf.Max(y1, vp.y);
        }
        float cx = Mathf.Clamp(heroVp.x, x0, x1), cy = Mathf.Clamp(heroVp.y, y0, y1);
        float dx = (cx - heroVp.x) * cam.aspect, dy = cy - heroVp.y;
        return dx * dx + dy * dy < rr * rr;
    }

    bool Covers(Renderer r, Vector3 heroVp, Transform target, float rr)
    {
        if (r.transform.position.z > target.position.z - 1.0f) return false;   // only what stands nearer than the hero
        var b = r.bounds;
        var vpc = cam.WorldToViewportPoint(b.center);
        if (vpc.z > heroVp.z - 1.5f) return false;
        var lo = cam.WorldToViewportPoint(new Vector3(b.center.x, b.min.y, b.center.z));
        var hi = cam.WorldToViewportPoint(new Vector3(b.center.x, b.max.y, b.center.z));
        float halfW = Mathf.Abs(cam.WorldToViewportPoint(b.center + cam.transform.right * b.extents.x).x - vpc.x) * 0.8f;   // a little narrower, for the clear margins of the picture
        float cx = Mathf.Clamp(heroVp.x, vpc.x - halfW, vpc.x + halfW), cy = Mathf.Clamp(heroVp.y, Mathf.Min(lo.y, hi.y), Mathf.Max(lo.y, hi.y));
        float dx = (cx - heroVp.x) * cam.aspect, dy = cy - heroVp.y;
        return dx * dx + dy * dy < rr * rr;
    }

    void LateUpdate()
    {
        var target = dc != null ? dc.target : null;
        if (!Application.isPlaying || target == null) return;
        var chest = target.position + Vector3.up * centerHeight;
        var heroVp = cam.WorldToViewportPoint(chest);
        float tanR = windowRadius * 2f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);   // share of the screen height to the tangent of an angle
        Shader.SetGlobalVector(GlobalId, new Vector4(chest.x, chest.y, chest.z, tanR));
        float step = Time.deltaTime / Mathf.Max(fadeTime, 0.01f);
        foreach (var r in boards)
        {
            if (r == null) continue;
            states.TryGetValue(r, out var st);
            bool hit = Covers(r, heroVp, target, radius * (st != null && st.want ? 1.25f : 1f));
            if (hit && st == null) { st = new State { original = r.sharedMaterial }; states[r] = st; r.sharedMaterial = Ghost(st.original); }
            if (st == null) continue;
            st.want = hit;
            st.amount = Mathf.MoveTowards(st.amount, hit ? 1f : 0f, step);
            SetOpacity(r, st.amount);
        }
        foreach (var h in houses)
        {
            if (h.box == null) continue;
            h.want = HouseCovers(h, heroVp, target, radius * (h.want ? 1.25f : 1f));
            if (h.want && !h.swapped) SwapHouse(h, true);
            h.amount = Mathf.MoveTowards(h.amount, h.want ? 1f : 0f, step);
            SetHouseAmount(h, h.amount);
            if (!h.want && h.amount <= 0f && h.swapped) SwapHouse(h, false);
        }
        // closed again: back to the old material
        faded = 0;
        foreach (var h in houses) if (h.swapped) faded++;
        var done = new List<Renderer>();
        foreach (var kv in states) { if (!kv.Value.want && kv.Value.amount <= 0f) done.Add(kv.Key); else faded++; }
        foreach (var r in done) { if (r != null) { SetOpacity(r, 0f); r.sharedMaterial = states[r].original; } states.Remove(r); }
    }
}
}
