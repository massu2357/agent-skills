// Spin.cs: turns a light beam or the sails of a mill at a constant speed about `axis`.
// Boards of a beam fade as they turn edge-on, where they would look like a white post. `glow` faces the camera and brightens as the beam sweeps past it.
using UnityEngine;

namespace HD2DKit
{

public class Spin : MonoBehaviour
{
    public float degPerSec = 36f;
    public Vector3 axis = Vector3.up;   // in its own space. Sails turn about forward
    public Transform glow; public float glowMin = 1.6f, glowMax = 3.4f;
    public Renderer[] beams; public Color beamColor = Color.white;
    public bool facingFade = true;   // for flat boards. Switch it off for a cone (HD2DKit/BeamCone)
    MaterialPropertyBlock mpb;
    void LateUpdate()
    {
        if (beams == null || Camera.main == null) return;
        if (mpb == null) mpb = new MaterialPropertyBlock();
        var cam = Camera.main.transform.position;
        foreach (var b in beams)
        {
            if (b == null) continue;
            var to = (cam - b.bounds.center).normalized;
            float f = facingFade ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.12f, 0.55f, Mathf.Abs(Vector3.Dot(b.transform.forward, to)))) : 1f;
            var c = beamColor; c.r *= f; c.g *= f; c.b *= f; c.a *= f;
            b.GetPropertyBlock(mpb); mpb.SetColor("_BaseColor", c); b.SetPropertyBlock(mpb);
        }
    }
    void Update()
    {
        transform.Rotate(axis, degPerSec * Time.deltaTime, Space.Self);
        if (glow != null && Camera.main != null)
        {
            var toCam = Camera.main.transform.position - transform.position; toCam.y = 0f;
            float face = Mathf.Abs(Vector3.Dot(transform.forward, toCam.normalized));   // two beams, front and back
            float s = Mathf.Lerp(glowMin, glowMax, Mathf.Pow(face, 6f)); glow.localScale = new Vector3(s, s, s);
            glow.rotation = Camera.main.transform.rotation;   // the glow always faces the camera
        }
    }
}
}
