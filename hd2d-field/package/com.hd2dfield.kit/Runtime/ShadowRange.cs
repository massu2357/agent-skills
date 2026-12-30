// ShadowRange.cs: draws shadows further away during Play. Put it on the main camera.
// With the camera 30 m away, a shadow distance of 50 m ends inside the picture. This sets distance and cascades of the URP asset in memory
// and restores them in OnDisable. It does not mark the asset as changed. Replacing the asset with a copy would rebuild the pipeline on every stop.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HD2DKit
{

public class ShadowRange : MonoBehaviour
{
    public float shadowDistance = 120f;
    public Vector3 cascadeSplits = new Vector3(0.15f, 0.32f, 0.6f);   // 18, 38, 72 and 120 m. The hero, 30 m away, is in the second
    UniversalRenderPipelineAsset urp; float prevDistance; int prevCount; Vector3 prevSplits; bool changed;

    void OnEnable()
    {
        urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
        if (urp == null) return;
        prevDistance = urp.shadowDistance; prevCount = urp.shadowCascadeCount; prevSplits = urp.cascade4Split;
        urp.shadowDistance = shadowDistance; urp.shadowCascadeCount = 4; urp.cascade4Split = cascadeSplits;
        changed = true;
    }

    void OnDisable()
    {
        if (!changed || urp == null) return;
        urp.shadowDistance = prevDistance; urp.shadowCascadeCount = prevCount; urp.cascade4Split = prevSplits;
        changed = false;
    }
}
}
