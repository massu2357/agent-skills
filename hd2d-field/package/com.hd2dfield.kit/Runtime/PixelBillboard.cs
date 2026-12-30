// PixelBillboard.cs: stands a picture up in the 3D world.
// - The sprite alone decides the size (pixels per unit; the kit uses 32 px = 1 m), the foot point (pivot) and the texture.
// - Swap the sprite, or overwrite the PNG. A new size or pivot rebuilds the board. Boards with the same sprite share a mesh and the material.
// - The board turns to the camera about the vertical axis only, so it always stands upright.
using System.Collections.Generic;
using UnityEngine;

namespace HD2DKit
{

[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
#if UNITY_6000_7_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
public class PixelBillboard : MonoBehaviour
{
    [Tooltip("The picture. Its pixels per unit give the size, its pivot is the foot")]
    public Sprite sprite;

    [Tooltip("On: turns to the camera. Off: keeps its rotation, for doors and windows on a wall")]
    public bool faceCamera = true;

    [Tooltip("Height in metres where the shadow is read for the whole board. Negative: 45% of the height. HD2DKit/PixelSpriteLit only")]
    public float shadowSampleHeight = -1f;

    [Tooltip("Sway of the top in metres. 0 stands still. HD2DKit/PixelSpriteLit only")]
    public float wind = 0f;

    static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
    static readonly int ShadowSampleHeightId = Shader.PropertyToID("_ShadowSampleHeight");
    static readonly int RoundRadiusId = Shader.PropertyToID("_RoundRadius");
    static readonly int WindStrengthId = Shader.PropertyToID("_WindStrength");
    static readonly int SwayHeightId = Shader.PropertyToID("_SwayHeight");

    // what the shape depends on
    struct Shape
    {
        public Rect rect, texRect;
        public Vector2 pivot;
        public float ppu;
        public int texW, texH;
    }
    class Entry { public Mesh mesh; public Shape shape; }
    static readonly Dictionary<Sprite, Entry> cache = new Dictionary<Sprite, Entry>();

    MaterialPropertyBlock block;
    Sprite builtFor;
    Shape builtShape;

    // BillboardDriver does the work of every frame
    int listIndex = -1;
    void OnEnable()
    {
        Apply(); Face();
        BillboardDriver.Ensure();
        if (listIndex < 0) { listIndex = BillboardDriver.boards.Count; BillboardDriver.boards.Add(this); }
    }
    void OnDisable()
    {
        var l = BillboardDriver.boards;
        if (listIndex >= 0 && listIndex < l.Count && l[listIndex] == this)
        {
            int last = l.Count - 1; var m = l[last]; l[listIndex] = m; m.listIndex = listIndex; l.RemoveAt(last);   // swap with the last one, so that removing many is quick
        }
        else l.Remove(this);
        listIndex = -1;
    }
    /// <summary>Called by BillboardDriver every frame. Outside Play it also notices a changed size or pivot.</summary>
    internal void Tick()
    {
        if (sprite != builtFor) { Apply(); return; }
#if UNITY_EDITOR
        if (!Application.isPlaying && sprite != null && !Same(ShapeOf(sprite), builtShape)) Apply();
#endif
    }
    void OnValidate() { Apply(); }

    // Make the shape and hand the picture to the material.
    public void Apply()
    {
        var mf = GetComponent<MeshFilter>();
        var mr = GetComponent<MeshRenderer>();
        builtFor = sprite;
        if (sprite == null) { mf.sharedMesh = null; return; }
        builtShape = ShapeOf(sprite);
        mf.sharedMesh = MeshFor(sprite);
        if (block == null) block = new MaterialPropertyBlock();
        mr.GetPropertyBlock(block);
        block.SetTexture(BaseMapId, sprite.texture);
        float h = shadowSampleHeight >= 0f ? shadowSampleHeight : 0.45f * sprite.rect.height / sprite.pixelsPerUnit;
        block.SetFloat(ShadowSampleHeightId, h);
        block.SetFloat(RoundRadiusId, 0.3f * sprite.rect.width / sprite.pixelsPerUnit);   // 30% of the width: turned furthest just inside the edges
        block.SetFloat(WindStrengthId, wind);
        block.SetFloat(SwayHeightId, sprite.rect.height / sprite.pixelsPerUnit);   // sways over its whole height
        mr.SetPropertyBlock(block);
    }

    // Rebuild every board in the open scenes, for example after pictures were imported again.
    public static void RebuildAll()
    {
        foreach (var b in Find.All<PixelBillboard>(true)) b.Apply();
    }

    void Face()
    {
        if (!faceCamera) return;
        if (BillboardDriver.CameraYaw(out var q)) transform.rotation = q;
    }

    static Shape ShapeOf(Sprite s)
    {
        Rect tr;
        try { tr = s.textureRect; } catch { tr = s.rect; }   // not readable in a tightly packed atlas
        return new Shape { rect = s.rect, texRect = tr, pivot = s.pivot, ppu = s.pixelsPerUnit, texW = s.texture.width, texH = s.texture.height };
    }

    static bool Same(Shape a, Shape b) =>
        a.rect == b.rect && a.texRect == b.texRect && a.pivot == b.pivot && a.ppu == b.ppu && a.texW == b.texW && a.texH == b.texH;

    public static Mesh MeshFor(Sprite s)
    {
        var shape = ShapeOf(s);
        if (cache.TryGetValue(s, out var e) && e.mesh != null && Same(e.shape, shape)) return e.mesh;
        if (e == null || e.mesh == null) e = new Entry { mesh = new Mesh { hideFlags = HideFlags.DontSave } };
        e.shape = shape;
        cache[s] = e;

        var r = shape.rect;   // in the picture, px
        var tr = shape.texRect;   // in the texture, px
        var p = shape.pivot;   // from the lower left, px
        float ppu = shape.ppu;
        float x0 = -p.x / ppu, x1 = (r.width - p.x) / ppu;
        float y0 = -p.y / ppu, y1 = (r.height - p.y) / ppu;
        float u0 = tr.xMin / shape.texW, u1 = tr.xMax / shape.texW, v0 = tr.yMin / shape.texH, v1 = tr.yMax / shape.texH;

        var m = e.mesh;   // same mesh, so that every board using it changes
        m.Clear();
        m.name = "Board_" + s.name;
        m.SetVertices(new[] { new Vector3(x0, y0, 0), new Vector3(x0, y1, 0), new Vector3(x1, y1, 0), new Vector3(x1, y0, 0) });
        m.SetNormals(new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back });
        m.SetUVs(0, new[] { new Vector2(u0, v0), new Vector2(u0, v1), new Vector2(u1, v1), new Vector2(u1, v0) });
        m.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
        // large enough for any rotation about the vertical axis
        float rx = Mathf.Max(Mathf.Abs(x0), Mathf.Abs(x1));
        m.bounds = new Bounds(new Vector3(0f, (y0 + y1) * 0.5f, 0f), new Vector3(rx * 2f, y1 - y0, rx * 2f));
        return m;
    }
}
}
