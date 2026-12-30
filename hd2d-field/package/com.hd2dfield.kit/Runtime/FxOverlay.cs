// FxOverlay.cs: adds an overlay camera for effects to the camera of the game.
// It has two jobs. Things on `layer` (default 29; choose a free one) are drawn after the depth of field and stay sharp.
// And its own post-processing (tonemapping Neutral, vignette 0.2, bloom 1.1 / 0.9 / 0.65) runs over the finished picture once more.
// The look of the sample harbour is graded with it: without it the paving there shifts by about dE 10. A field graded without it, like the
// field template, should not add it afterwards.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HD2DKit
{
    [RequireComponent(typeof(Camera))]
    public class FxOverlay : MonoBehaviour
    {
        public int layer = 29;
        public float bloomThreshold = 1.1f, bloomIntensity = 0.9f, bloomScatter = 0.65f;
        public Color bloomTint = Color.white;
        Camera main, fx;

        void Awake()
        {
            main = GetComponent<Camera>();
            var t = transform.Find("FxCamera");
            fx = t != null ? t.GetComponent<Camera>() : null;
            if (fx == null)
            {
                var go = new GameObject("FxCamera"); go.transform.SetParent(transform, false);
                fx = go.AddComponent<Camera>();
                var od = go.AddComponent<UniversalAdditionalCameraData>(); od.renderType = CameraRenderType.Overlay; od.renderShadows = false;
            }
            var d = fx.GetUniversalAdditionalCameraData();
            d.renderPostProcessing = true; d.volumeLayerMask = 1 << layer; d.antialiasing = AntialiasingMode.None; d.stopNaN = false; d.dithering = false;
            fx.cullingMask = 1 << layer; fx.clearFlags = CameraClearFlags.Nothing; fx.allowHDR = true; fx.allowMSAA = false;
            var bd = main.GetUniversalAdditionalCameraData();
            if (!bd.cameraStack.Contains(fx)) bd.cameraStack.Add(fx);
            main.cullingMask &= ~(1 << layer);
            bd.volumeLayerMask &= ~(1 << layer);   // the camera of the game ignores the bloom of this layer

            var vg = new GameObject("FxBloom") { layer = layer }; vg.transform.SetParent(transform, false);
            var vol = vg.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 100f;
            var prof = ScriptableObject.CreateInstance<VolumeProfile>(); prof.name = "FxBloom";
            var b = prof.Add<Bloom>(true);
            b.threshold.Override(bloomThreshold); b.intensity.Override(bloomIntensity); b.scatter.Override(bloomScatter); b.tint.Override(bloomTint);
            b.highQualityFiltering.Override(true);
            // Written out here so that it does not depend on the default volume of the project.
            var tm = prof.Add<Tonemapping>(true); tm.mode.Override(TonemappingMode.Neutral);
            var vgn = prof.Add<Vignette>(true); vgn.intensity.Override(0.2f); vgn.smoothness.Override(0.2f);
            vol.sharedProfile = prof;
            LateUpdate();
        }

        void LateUpdate()
        {
            if (fx == null || main == null) return;
            fx.fieldOfView = main.fieldOfView; fx.nearClipPlane = main.nearClipPlane; fx.farClipPlane = main.farClipPlane;   // keep the field of view of the game camera
        }
    }
}
