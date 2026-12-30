// CameraZone.cs: eases pitch, focus height, distance and field of view of DioramaCamera towards other values near a place,
// for example to bring the whole of a tall landmark into the picture while the hero stays in it.
// Outside `outer`: the values at Start. Inside `inner`: the values of the zone. Smoothstep between them, and about 0.6 s in time. Put it on the camera.
using UnityEngine;

namespace HD2DKit
{

[RequireComponent(typeof(DioramaCamera))]
public class CameraZone : MonoBehaviour
{
    public Vector3 center; public float inner = 12f, outer = 22f;
    public float zonePitch = 2f, zoneFocus = 9f, zoneDistance = 42f, zoneFov = 36f;
    DioramaCamera dio; float basePitch, baseFocus, baseDist, baseFov, w;

    void Start() { dio = GetComponent<DioramaCamera>(); basePitch = dio.pitch; baseFocus = dio.focusHeight; baseDist = dio.distance; baseFov = dio.fieldOfView; }

    void LateUpdate()
    {
        if (dio == null || dio.target == null) return;
        var d = dio.target.position - center; d.y = 0f;
        float goal = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(inner, outer, d.magnitude));
        w = Mathf.Lerp(w, goal, 1f - Mathf.Exp(-Time.deltaTime / 0.6f));
        dio.pitch = Mathf.Lerp(basePitch, zonePitch, w); dio.focusHeight = Mathf.Lerp(baseFocus, zoneFocus, w);
        dio.distance = Mathf.Lerp(baseDist, zoneDistance, w); dio.fieldOfView = Mathf.Lerp(baseFov, zoneFov, w);
    }
}
}
