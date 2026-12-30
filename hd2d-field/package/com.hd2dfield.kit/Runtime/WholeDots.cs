// WholeDots.cs: put it on the camera beside DioramaCamera. It opens or narrows the view a little, so that at the focus one dot of the pictures is a whole number of pixels.
// Without it a dot can be 2.3 pixels: the blocks of OneDotScenery are even, but every few dots of a picture is doubled or left out.
// - The number of pixels follows the height of the picture that is drawn: 1080 gives 2 with the camera of the kit, a small window or a phone 1, 2160 gives 4.
// - It never changes the view by more than `most`. On heights that would need more, the view stays as designed and pictures are uneven; `Whole` says so.
// - It works from the values DioramaCamera has at the start. A zoom afterwards (CameraZone) stays a zoom, and dots are uneven while it lasts.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HD2DKit
{

[ExecuteAlways]
[DisallowMultipleComponent]
[RequireComponent(typeof(DioramaCamera))]
public class WholeDots : MonoBehaviour
{
    [Tooltip("Dots a metre in the pictures of the scenery")]
    [Min(1f)] public float dotsPerMetre = 32f;
    [Tooltip("How much wider or closer the view may become. 0.3 is 30%")]
    [Range(0f, 0.5f)] public float most = 0.3f;

    public int PixelsPerDot { get; private set; }
    public bool Whole { get; private set; }

    Camera cam; DioramaCamera view; float tan, distance;

    void OnEnable()
    {
        cam = GetComponent<Camera>(); view = GetComponent<DioramaCamera>(); Remember();
        RenderPipelineManager.beginCameraRendering += Before;
    }
    void OnDisable() { RenderPipelineManager.beginCameraRendering -= Before; }

    /// <summary>Takes the view DioramaCamera has now as the designed one.</summary>
    public void Remember() { tan = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad); distance = view.distance; }

    // Pixels a dot for a picture of this height, and the factor for the width of the view that makes them whole.
    public static (int pixels, float factor) Fit(float height, float tan, float distance, float dotsPerMetre)
    {
        float exact = height * 0.5f / (tan * distance) / dotsPerMetre;
        int low = Mathf.Max(1, Mathf.FloorToInt(exact)), pixels = exact / low <= 1.05f * (low + 1) / exact ? low : low + 1;   // the smaller change of the two. When they are close the wider view, so that 1080 and 2160 show the same
        return (pixels, exact / pixels);
    }

    // Just before drawing, because only then the height is certain: stills go to targets of another size than the window.
    void Before(ScriptableRenderContext _, Camera drawn)
    {
        if (drawn != cam || view == null) return;
        if (!Application.isPlaying) Remember();   // values are being edited
        var (pixels, factor) = Fit(cam.pixelHeight, tan, distance, dotsPerMetre);
        PixelsPerDot = pixels; Whole = Mathf.Abs(factor - 1f) <= most;
        float now = Mathf.Tan(view.fieldOfView * 0.5f * Mathf.Deg2Rad) * (Whole ? factor : 1f);
        cam.fieldOfView = 2f * Mathf.Atan(now) * Mathf.Rad2Deg;
        if (cam.TryGetComponent(out UniversalAdditionalCameraData data) && data.renderType == CameraRenderType.Base)
            foreach (var over in data.cameraStack) if (over != null && !over.orthographic) over.fieldOfView = cam.fieldOfView;
    }
}
}
