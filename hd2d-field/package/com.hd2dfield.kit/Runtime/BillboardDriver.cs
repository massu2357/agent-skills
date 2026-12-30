// BillboardDriver.cs: turns every board and rebuilds changed pictures in one place.
// - One hidden driver serves all PixelBillboard and FaceSun boards. Thousands of boards with a LateUpdate each cost 5 ms a frame in one night town.
// - Each frame it only checks whether a board shows another sprite. It writes a rotation when the camera (or the sun, for shadow boards)
//   has turned, or when the board or its parent has moved (transform.hasChanged).
// - It is created with the first board, is never saved in the scene, and also runs in the editor outside Play.
// - Runs after every other LateUpdate (execution order 10000).
using System.Collections.Generic;
using UnityEngine;

namespace HD2DKit
{

[ExecuteAlways]
[DefaultExecutionOrder(10000)]
#if UNITY_6000_7_OR_NEWER
[Unity.Scripting.LifecycleManagement.NoAutoStaticsCleanup]
#endif
public sealed class BillboardDriver : MonoBehaviour
{
    static BillboardDriver instance;
    internal static readonly List<PixelBillboard> boards = new List<PixelBillboard>();
    internal static readonly List<FaceSun> sunBoards = new List<FaceSun>();
    Quaternion camRot, sunRot; bool hasCam, hasSun;

    internal static void Ensure()
    {
        if (instance != null) return;
        instance = FindAnyObjectByType<BillboardDriver>(FindObjectsInactive.Include);
        if (instance != null) return;
        var g = new GameObject("BillboardDriver") { hideFlags = HideFlags.HideAndDontSave };
        instance = g.AddComponent<BillboardDriver>();
    }

    /// <summary>Rotation parallel to the camera plane, about the vertical axis only. False without a camera or when it looks straight down.</summary>
    internal static bool CameraYaw(out Quaternion q)
    {
        q = Quaternion.identity; var cam = Camera.main; if (cam == null) return false;
        var f = cam.transform.forward; f.y = 0f; if (f.sqrMagnitude < 1e-6f) return false;
        q = Quaternion.LookRotation(f.normalized, Vector3.up); return true;
    }
    /// <summary>Rotation that turns the front (-Z) of a board to the sun, about the vertical axis only.</summary>
    internal static bool SunYaw(out Quaternion q)
    {
        q = Quaternion.identity; var sun = RenderSettings.sun; if (sun == null) return false;
        var f = sun.transform.forward; f.y = 0f; if (f.sqrMagnitude < 1e-6f) return false;
        q = Quaternion.LookRotation(f.normalized, Vector3.up); return true;
    }

    void LateUpdate()
    {
        bool cOk = CameraYaw(out var cq); bool camChanged = cOk && (!hasCam || Quaternion.Dot(cq, camRot) < 0.9999999f);
        if (cOk) { camRot = cq; hasCam = true; }
        for (int i = boards.Count - 1; i >= 0; i--)
        {
            var b = boards[i];
            if (b == null) { boards.RemoveAt(i); continue; }
            b.Tick();
            if (!b.faceCamera || !cOk) continue;
            var t = b.transform;
            if (camChanged || t.hasChanged) { t.rotation = cq; t.hasChanged = false; }
        }
        bool sOk = SunYaw(out var sq); bool sunChanged = sOk && (!hasSun || Quaternion.Dot(sq, sunRot) < 0.9999999f);
        if (sOk) { sunRot = sq; hasSun = true; }
        if (!sOk) return;
        for (int i = sunBoards.Count - 1; i >= 0; i--)
        {
            var s = sunBoards[i];
            if (s == null) { sunBoards.RemoveAt(i); continue; }
            var t = s.transform;
            if (sunChanged || t.hasChanged) { t.rotation = sq; t.hasChanged = false; }
        }
    }
}
}
