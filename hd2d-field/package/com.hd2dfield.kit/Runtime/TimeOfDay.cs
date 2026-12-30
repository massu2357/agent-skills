// TimeOfDay.cs: switches between presets of light, for example morning, day, dusk and night. F6 goes to the next one in Play.
// A preset sets the sun (or moon), the three ambient colours, the background, the fog, the colour grade, the colours of the sea,
// the lamps and windows of the night, a lighthouse, and things that belong to the day such as shafts of light.
// Lamps: brightness is the value in the scene times glow. Lighthouse spots: times (lighthouse - 1) / 2.2.
// It works on copies made in Play; shared volumes and materials stay as they are.
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HD2DKit
{

public class TimeOfDay : MonoBehaviour
{
    [System.Serializable]
    public class Preset
    {
        public string name = "Day";
        public Vector2 sunAngles = new Vector2(42f, 60f);   // pitch, yaw
        public Color sunColor = Color.white; public float sunIntensity = 2f;
        public Color ambSky = Color.gray, ambEquator = Color.gray, ambGround = Color.gray;
        public Color background = Color.cyan, fogColor = Color.cyan; public float fogStart = 140f, fogEnd = 620f;
        public float exposure = 0.1f, contrast = 42f, saturation = 28f, temperature = -14f; public Color colorFilter = Color.white;
        public Color seaShallow = new Color(0.2f, 0.72f, 0.7f), seaDeep = new Color(0.03f, 0.3f, 0.46f), seaSky = new Color(0.72f, 0.87f, 0.96f); public float seaSparkle = 2.2f;
        public float glow = 0f;   // lamps and windows, 0 off to 1 brightest
        public float lighthouse = 1f;   // factor of the lighthouse lamp
        public float beam = 1f;   // strength of its turning beam
        public bool dayOnly = true;   // show the things of the day
    }
    public Preset[] presets;
    public int index = 1;
    public Light sun;
    public Volume volume;
    public Renderer[] seas;
    public Renderer[] nightGlows;   // additive boards, brightness in _BaseColor
    public Color glowColor = new Color(2.2f, 1.5f, 0.7f, 1f);
    System.Collections.Generic.Dictionary<(Material, float), Material> glowMats;   // copies by material and factor, Play only
    public float[] glowScale;   // factor of each lamp. 0 stays dark at night
    public Light lighthouseLamp; public Spin lighthouseBeam;
    public GameObject[] dayOnly;
    public Light[] nightLights; public bool[] flicker;   // point lights of the night. flicker: burns like a candle
    public Renderer[] nightCones;   // cones of light under the lamps
    public Color coneColor = new Color(1f, 0.66f, 0.36f, 0.16f);
    public UnityEngine.Rendering.LensFlareComponentSRP[] nightFlares;   // lens flares of the lamps
    public UnityEngine.Rendering.LensFlareComponentSRP lighthouseFlare;
    public Light[] lighthouseSpots;   // spots that turn with the beam
    float[] lightBase, flareBase, spotBase; float lhFlareBase, glowNow;
    public Renderer[] lanternGlass;   // glass of the lighthouse
    Material[] glassMats; Color glassBase;

    Material[] seaMats; MaterialPropertyBlock mpb; float lampBase = 3f; Color beamBase; float labelT; GUIStyle style;
    ColorAdjustments ca; WhiteBalance wb;

    void Start()
    {
        if (seas != null) { seaMats = new Material[seas.Length]; for (int k = 0; k < seas.Length; k++) if (seas[k] != null) seaMats[k] = seas[k].material; }   // copies
        if (volume != null) { var p = volume.profile; p.TryGet(out ca); p.TryGet(out wb); }   // .profile is a copy during Play
        if (lighthouseLamp != null) lampBase = lighthouseLamp.intensity;
        if (lighthouseBeam != null) beamBase = lighthouseBeam.beamColor;
        if (nightLights != null) { lightBase = new float[nightLights.Length]; for (int k = 0; k < nightLights.Length; k++) if (nightLights[k] != null) lightBase[k] = nightLights[k].intensity; }
        if (nightFlares != null) { flareBase = new float[nightFlares.Length]; for (int k = 0; k < nightFlares.Length; k++) if (nightFlares[k] != null) flareBase[k] = nightFlares[k].intensity; }
        if (lighthouseSpots != null) { spotBase = new float[lighthouseSpots.Length]; for (int k = 0; k < lighthouseSpots.Length; k++) if (lighthouseSpots[k] != null) spotBase[k] = lighthouseSpots[k].intensity; }
        if (lighthouseFlare != null) lhFlareBase = lighthouseFlare.intensity;
        if (lanternGlass != null && lanternGlass.Length > 0) { glassMats = new Material[lanternGlass.Length]; for (int k = 0; k < lanternGlass.Length; k++) if (lanternGlass[k] != null) glassMats[k] = lanternGlass[k].material; if (glassMats[0] != null) glassBase = glassMats[0].GetColor("_EmissionColor"); }
        Apply();
    }

    void Update()
    {
        var kb = UnityEngine.InputSystem.Keyboard.current;
        if (kb != null && kb.f6Key.wasPressedThisFrame && presets != null && presets.Length > 0) { index = (index + 1) % presets.Length; Apply(); labelT = 1.5f; }
        if (labelT > 0f) labelT -= Time.unscaledDeltaTime;
        // Flicker of about 6%: two waves and a little noise.
        if (glowNow > 0.01f && nightLights != null && flicker != null)
        {
            float tt = Time.time;
            for (int k = 0; k < nightLights.Length; k++)
                if (nightLights[k] != null && k < flicker.Length && flicker[k])
                    nightLights[k].intensity = lightBase[k] * glowNow * (1f + 0.04f * Mathf.Sin(tt * 2.3f + k * 1.7f) + 0.03f * (Mathf.PerlinNoise(tt * 3.1f, k * 0.37f) - 0.5f) * 2f);
        }
    }

    public void Set(int i) { index = Mathf.Clamp(i, 0, presets.Length - 1); Apply(); }

    public void Apply()
    {
        if (presets == null || presets.Length == 0) return;
        var p = presets[Mathf.Clamp(index, 0, presets.Length - 1)];
        if (sun != null) { sun.transform.rotation = Quaternion.Euler(p.sunAngles.x, p.sunAngles.y, 0f); sun.color = p.sunColor; sun.intensity = p.sunIntensity; }
        RenderSettings.ambientMode = AmbientMode.Trilight; RenderSettings.ambientSkyColor = p.ambSky; RenderSettings.ambientEquatorColor = p.ambEquator; RenderSettings.ambientGroundColor = p.ambGround;
        DynamicGI.UpdateEnvironment();
        var cam = Camera.main; if (cam != null) cam.backgroundColor = p.background;
        RenderSettings.fogColor = p.fogColor; RenderSettings.fogStartDistance = p.fogStart; RenderSettings.fogEndDistance = p.fogEnd;
        if (ca != null) { ca.postExposure.Override(p.exposure); ca.contrast.Override(p.contrast); ca.saturation.Override(p.saturation); ca.colorFilter.Override(p.colorFilter); }
        if (wb != null) wb.temperature.Override(p.temperature);
        if (seaMats != null) foreach (var m in seaMats) if (m != null) { m.SetColor("_Shallow", p.seaShallow); m.SetColor("_Deep", p.seaDeep); m.SetColor("_Sky", p.seaSky); m.SetFloat("_Sparkle", p.seaSparkle); }
        if (nightGlows != null)
        {
            // One copy for each material and factor instead of a property block for each board, which breaks batching.
            if (glowMats == null)
            {
                glowMats = new System.Collections.Generic.Dictionary<(Material, float), Material>();
                for (int k = 0; k < nightGlows.Length; k++)
                {
                    var r = nightGlows[k]; if (r == null || r.sharedMaterial == null) continue;
                    float sc = glowScale != null && k < glowScale.Length ? glowScale[k] : 1f; var key = (r.sharedMaterial, sc);
                    if (!glowMats.TryGetValue(key, out var m)) { m = new Material(r.sharedMaterial) { name = r.sharedMaterial.name + "_x" + sc }; glowMats[key] = m; }
                    r.sharedMaterial = m;
                }
            }
            foreach (var kv in glowMats) { var c = glowColor * (p.glow * kv.Key.Item2); c.a = glowColor.a; kv.Value.SetColor("_BaseColor", c); }
            for (int k = 0; k < nightGlows.Length; k++)
            {
                var r = nightGlows[k]; if (r == null) continue;
                float sc = glowScale != null && k < glowScale.Length ? glowScale[k] : 1f;
                r.enabled = p.glow * sc > 0.01f;
            }
        }
        glowNow = p.glow;
        if (nightLights != null) for (int k = 0; k < nightLights.Length; k++) if (nightLights[k] != null) { nightLights[k].enabled = p.glow > 0.01f; nightLights[k].intensity = lightBase[k] * p.glow; }
        if (nightFlares != null) for (int k = 0; k < nightFlares.Length; k++) if (nightFlares[k] != null) { nightFlares[k].enabled = p.glow > 0.01f; nightFlares[k].intensity = flareBase[k] * p.glow; }
        float spotK = Mathf.Clamp01((p.lighthouse - 1f) / 2.2f);
        if (lighthouseSpots != null) for (int k = 0; k < lighthouseSpots.Length; k++) if (lighthouseSpots[k] != null) { lighthouseSpots[k].enabled = spotK > 0.01f; lighthouseSpots[k].intensity = spotBase[k] * spotK; }
        if (lighthouseFlare != null) { lighthouseFlare.enabled = spotK > 0.01f; lighthouseFlare.intensity = lhFlareBase * spotK; }
        if (nightCones != null)
        {
            if (mpb == null) mpb = new MaterialPropertyBlock();
            foreach (var r in nightCones) { if (r == null) continue; r.enabled = p.glow > 0.01f; if (!r.enabled) continue; r.GetPropertyBlock(mpb); var c = coneColor; c.a *= p.glow; mpb.SetColor("_BaseColor", c); r.SetPropertyBlock(mpb); }
        }
        if (lighthouseLamp != null) lighthouseLamp.intensity = lampBase * p.lighthouse;
        if (lighthouseBeam != null) { var b = beamBase * p.beam; b.a = Mathf.Clamp01(beamBase.a * p.beam); lighthouseBeam.beamColor = b; }
        if (glassMats != null) foreach (var m in glassMats) if (m != null) { m.EnableKeyword("_EMISSION"); var e = glassBase * Mathf.Max(0.3f, p.lighthouse); e.a = 1f; m.SetColor("_EmissionColor", e); }   // Play can drop _EMISSION from the asset
        if (dayOnly != null) foreach (var g in dayOnly) if (g != null) g.SetActive(p.dayOnly);
    }

    void OnGUI()
    {
        if (labelT <= 0f || presets == null || presets.Length == 0) return;
        if (style == null) style = new GUIStyle(GUI.skin.label) { fontSize = 22, alignment = TextAnchor.UpperRight, normal = { textColor = new Color(1f, 0.95f, 0.8f) } };
        GUI.Label(new Rect(Screen.width - 330, 10, 320, 34), presets[index].name + "  (F6: next)", style);
    }
}
}
