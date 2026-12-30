// DioramaCamera.cs: a perspective camera that looks into the scene as into a miniature.
// It keeps a fixed angle and distance to the focus point, the chest of what it follows.
// In Play it follows with a small delay, so with a focusVolume the focus distance of the depth of field is set to the real depth of the chest
// every frame. That changes a copy of the profile, never the file.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HD2DKit
{

[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(Camera))]
[DefaultExecutionOrder(100)]   // after the hero has moved
public class DioramaCamera : MonoBehaviour
{
    [Tooltip("What to follow. Empty: looks at fallbackPoint")]
    public Transform target;
    [Tooltip("Point on the ground to look at without a target")]
    public Vector3 fallbackPoint = Vector3.zero;
    [Tooltip("Height of the focus point above the feet, about the chest")]
    public float focusHeight = 1.1f;

    [Header("View")]
    [Range(5f, 90f)] public float fieldOfView = 28f;
    [Tooltip("Degrees below the horizon")]
    [Range(0f, 89f)] public float pitch = 32f;
    [Tooltip("Heading. 0 looks north, +Z")]
    public float yaw = 0f;
    [Tooltip("Metres from the focus point to the camera")]
    [Min(1f)] public float distance = 30f;

    [Header("Follow, in Play")]
    [Tooltip("Larger catches up sooner. 0 is immediate")]
    [Min(0f)] public float followSharpness = 6f;
    [Tooltip("Volume whose focus distance follows the chest in Play. May stay empty")]
    public Volume focusVolume;
    [Tooltip("Focus distance now, read only")]
    public float currentFocus;

    DepthOfField runtimeDof;

    Vector3 smoothed;
    bool hasSmoothed;

    public Vector3 FocusPoint => (target != null ? target.position : fallbackPoint) + Vector3.up * focusHeight;
    public float FocusDistance => distance;

    void OnEnable() { hasSmoothed = false; Place(); }
    void OnValidate() { Place(); }
    void LateUpdate() { Place(); }

    // Catch up at once, for example after a jump to another place.
    public void Snap() { hasSmoothed = false; Place(); }

    void Place()
    {
        var goal = FocusPoint;
        if (!Application.isPlaying || !hasSmoothed || followSharpness <= 0f) smoothed = goal;
        else smoothed = Vector3.Lerp(smoothed, goal, 1f - Mathf.Exp(-followSharpness * Time.deltaTime));
        hasSmoothed = true;

        var cam = GetComponent<Camera>();
        cam.orthographic = false;
        cam.fieldOfView = fieldOfView;
        var rot = Quaternion.Euler(pitch, yaw, 0f);
        float viewDistance = distance;
        transform.SetPositionAndRotation(smoothed - rot * Vector3.forward * viewDistance, rot);

        currentFocus = Vector3.Dot(FocusPoint - transform.position, transform.forward);
        if (Application.isPlaying && focusVolume != null)
        {
            if (runtimeDof == null) focusVolume.profile.TryGet(out runtimeDof);   // .profile is a copy that lives during Play
            if (runtimeDof != null) runtimeDof.focusDistance.value = currentFocus;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.6f, 0.2f);
        Gizmos.DrawWireSphere(FocusPoint, 0.25f);
        Gizmos.DrawLine(transform.position, FocusPoint);
    }
}
}
