// HD2DKitSetup.cs: compares the project with the settings the kit was made for, and applies them on request.
// - Check changes nothing. It prints a table to the Console, with an x where something differs.
// - Apply rewrites the URP asset of every quality level, and its renderer, after asking. Phones start on another level than the Editor. The assets are shared, so ask the owner of a project that has other work in it.
// - The volume profiles are created once in Assets/HD2DKit/Settings and never overwritten. The values are explained in references/hd2d-base.md.
using System.Collections.Generic;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace HD2DKit.Editor
{
    public static class HD2DKitSetup
    {
        public const string SettingsDir = "Assets/HD2DKit/Settings";

        static UniversalRenderPipelineAsset Urp() => GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;

        // The URP assets of all quality levels, each once, the active one first. The template of Unity gives phones a level of their own.
        static List<(UniversalRenderPipelineAsset urp, string levels)> Levels()
        {
            var list = new List<(UniversalRenderPipelineAsset urp, string levels)>(); var active = Urp(); if (active != null) list.Add((active, ""));
            for (int i = 0; i < QualitySettings.count; i++)
            {
                var own = QualitySettings.GetRenderPipelineAssetAt(i); var u = (own != null ? own : GraphicsSettings.defaultRenderPipeline) as UniversalRenderPipelineAsset; if (u == null) continue;
                int at = list.FindIndex(e => e.urp == u); string n = QualitySettings.names[i];
                if (at < 0) list.Add((u, n)); else list[at] = (u, list[at].levels == "" ? n : list[at].levels + ", " + n);
            }
            return list;
        }

        [MenuItem("HD2D Kit/1 Check project", priority = 1)]
        public static bool Check()
        {
            var sb = new StringBuilder("HD2D Kit: project check\n"); bool ok = true;
            void Row(string name, bool good, string now, string want) { sb.Append(good ? "✓ " : "✗ ").Append(name).Append(": now ").Append(now).Append(" / wanted ").Append(want).Append('\n'); ok &= good; }
            var urp = Urp();
            Row("Render pipeline", urp != null, urp != null ? urp.name : "not URP", "URP");
            Row("Colour space", PlayerSettings.colorSpace == ColorSpace.Linear, PlayerSettings.colorSpace.ToString(), "Linear");
            if (urp != null)
            {
                var so = new SerializedObject(urp);
                bool B(string f) { var p = so.FindProperty(f); return p != null && p.boolValue; }
                float F(string f) { var p = so.FindProperty(f); return p != null ? p.floatValue : -1f; }
                int I(string f) { var p = so.FindProperty(f); return p != null ? p.intValue : -1; }
                Row("Depth texture (water, light cones, depth of field)", B("m_RequireDepthTexture"), B("m_RequireDepthTexture").ToString(), "ON");
                Row("Opaque texture (refraction)", B("m_RequireOpaqueTexture"), B("m_RequireOpaqueTexture").ToString(), "ON");
                Row("HDR (bloom)", B("m_SupportsHDR"), B("m_SupportsHDR").ToString(), "ON");
                Row("Shadow distance", F("m_ShadowDistance") >= 50f, F("m_ShadowDistance").ToString(), "50 or more (ShadowRange makes it 120 in Play)");
                Row("Shadow cascades", I("m_ShadowCascadeCount") == 4, I("m_ShadowCascadeCount").ToString(), "4");
                Row("Soft shadows", B("m_SoftShadowsSupported"), B("m_SoftShadowsSupported").ToString(), "ON");
                Row("Additional lights", I("m_AdditionalLightsRenderingMode") == 1, I("m_AdditionalLightsRenderingMode") == 1 ? "PerPixel" : I("m_AdditionalLightsRenderingMode").ToString(), "PerPixel");
                var rd = Renderer(urp);
                if (rd != null) { var rso = new SerializedObject(rd); var rm = rso.FindProperty("m_RenderingMode"); Row("Rendering path", rm != null && rm.intValue == 2, rm != null ? rm.intValue.ToString() : "?", "2 = Forward+"); }
                DotRows(urp, "", Row);
                var ao = rd != null ? Ssao(rd) : null; float aoI = ao != null ? new SerializedObject(ao).FindProperty("m_Settings.Intensity").floatValue : 0f;
                Row("SSAO", ao != null && ao.isActive && Mathf.Abs(aoI - 1.2f) < 0.01f, ao == null ? "missing" : (ao.isActive ? "intensity " + aoI : "off"), "intensity 1.2, radius 0.5, direct 0.5");
            }
            foreach (var (other, levels) in Levels()) if (other != urp) DotRows(other, "Quality " + levels + ": ", Row);   // what even dots need, also on the levels that are not active
            var ih = new SerializedObject(AssetDatabase.LoadMainAssetAtPath("ProjectSettings/ProjectSettings.asset")).FindProperty("activeInputHandler");
            Row("Input System", ih != null && ih.intValue != 0, ih != null ? ih.intValue.ToString() : "?", "1 or 2");
            Row("Volume profile", AssetDatabase.LoadAssetAtPath<VolumeProfile>(SettingsDir + "/HD2D_BaseVolume.asset") != null, "", SettingsDir + "/HD2D_BaseVolume.asset");
            Debug.Log(sb.ToString()); return ok;
        }

        // What even dots need from one URP asset and its renderer.
        static void DotRows(UniversalRenderPipelineAsset urp, string head, System.Action<string, bool, string, string> row)
        {
            var rd = Renderer(urp);
            var dots = rd != null ? OneDot(rd) : null; int scenery = LayerMask.GetMask(OneDotScenery.LayerName); var ur = rd as UniversalRendererData;
            row(head + "One dot scenery", dots != null && dots.isActive && dots.settings.blocks && scenery != 0 && (dots.settings.layers & scenery) != 0, scenery == 0 ? "no layer " + OneDotScenery.LayerName : dots == null ? "missing" : dots.isActive ? (dots.settings.blocks ? "on" : "blocks off") : "off", "on, for the layer " + OneDotScenery.LayerName);
            if (dots != null && ur != null) row(head + "Scenery is drawn once", ((ur.opaqueLayerMask | ur.transparentLayerMask) & dots.settings.layers) == 0 && ur.depthPrimingMode == DepthPrimingMode.Disabled, "", "its layer in neither the opaque nor the transparent mask, depth priming disabled");
            row(head + "Render scale", Mathf.Approximately(urp.renderScale, 1f), urp.renderScale.ToString(), "1");
            row(head + "Anti-aliasing (MSAA)", urp.msaaSampleCount == 1, urp.msaaSampleCount.ToString(), "1 = off");
        }

        static ScriptableRendererData Renderer(UniversalRenderPipelineAsset urp)
        {
            var so = new SerializedObject(urp); var list = so.FindProperty("m_RendererDataList"); var idx = so.FindProperty("m_DefaultRendererIndex");
            if (list == null || list.arraySize == 0) return null; return list.GetArrayElementAtIndex(Mathf.Clamp(idx != null ? idx.intValue : 0, 0, list.arraySize - 1)).objectReferenceValue as ScriptableRendererData;
        }

        static ScreenSpaceAmbientOcclusion Ssao(ScriptableRendererData rd) { foreach (var f in rd.rendererFeatures) if (f is ScreenSpaceAmbientOcclusion a) return a; return null; }

        static OneDotScenery OneDot(ScriptableRendererData rd) { foreach (var f in rd.rendererFeatures) if (f is OneDotScenery o) return o; return null; }

        static void AddFeature(ScriptableRendererData rd, ScriptableRendererFeature f)
        {
            AssetDatabase.AddObjectToAsset(f, rd);
            var rso = new SerializedObject(rd); var list = rso.FindProperty("m_RendererFeatures"); var map = rso.FindProperty("m_RendererFeatureMap");
            list.arraySize++; list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = f;
            AssetDatabase.TryGetGUIDAndLocalFileIdentifier(f, out _, out long id); map.arraySize++; map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
            rso.ApplyModifiedPropertiesWithoutUndo();
        }

        // The layer of the scenery, in the first free place from 8. 29 is left for FxOverlay.
        static int EnsureLayer()
        {
            int have = LayerMask.NameToLayer(OneDotScenery.LayerName); if (have >= 0) return have;
            var tags = new SerializedObject(AssetDatabase.LoadMainAssetAtPath("ProjectSettings/TagManager.asset")); var layers = tags.FindProperty("layers");
            for (int i = 8; i < 32; i++)
            {
                var p = layers.GetArrayElementAtIndex(i); if (i == 29 || !string.IsNullOrEmpty(p.stringValue)) continue;
                p.stringValue = OneDotScenery.LayerName; tags.ApplyModifiedPropertiesWithoutUndo(); AssetDatabase.SaveAssets(); return i;
            }
            Debug.LogError("HD2D Kit: no free layer for " + OneDotScenery.LayerName); return -1;
        }

        // Scenery with one lattice of dots. Its layer leaves the two masks of the renderer, because the feature draws it.
        static void SetOneDot(ScriptableRendererData rd)
        {
            int layer = EnsureLayer(); if (layer < 0 || !(rd is UniversalRendererData ur)) return;
            var f = OneDot(rd);
            if (f == null) { f = ScriptableObject.CreateInstance<OneDotScenery>(); f.name = "OneDotScenery"; AddFeature(rd, f); }
            f.SetActive(true); f.settings.layers |= 1 << layer; f.settings.blocks = true; f.Create();
            ur.opaqueLayerMask &= ~(1 << layer); ur.transparentLayerMask &= ~(1 << layer); ur.depthPrimingMode = DepthPrimingMode.Disabled;
            EditorUtility.SetDirty(f); EditorUtility.SetDirty(rd);
        }

        /// <summary>Is scenery on the layer drawn in blocks? Builders of fields ask before they use the layer.</summary>
        public static bool DrawsInBlocks()
        {
            var urp = Urp(); var rd = urp != null ? Renderer(urp) : null; var f = rd != null ? OneDot(rd) : null; int layer = LayerMask.GetMask(OneDotScenery.LayerName);
            return f != null && f.isActive && layer != 0 && (f.settings.layers & layer) != 0;
        }

        // SSAO, added when missing. It darkens the foot of things and the corners of steps. The 0.4 of the URP template is too weak.
        static void SetSsao(ScriptableRendererData rd)
        {
            var ao = Ssao(rd);
            if (ao == null)
            {
                ao = ScriptableObject.CreateInstance<ScreenSpaceAmbientOcclusion>(); ao.name = "ScreenSpaceAmbientOcclusion";
                AddFeature(rd, ao);
            }
            ao.SetActive(true);
            var so = new SerializedObject(ao);
            void F(string f, float v) { var p = so.FindProperty("m_Settings." + f); if (p != null) p.floatValue = v; }
            void I(string f, int v) { var p = so.FindProperty("m_Settings." + f); if (p != null) { if (p.propertyType == SerializedPropertyType.Enum) p.enumValueIndex = v; else if (p.propertyType == SerializedPropertyType.Boolean) p.boolValue = v != 0; else p.intValue = v; } }
            I("AOMethod", 0); I("Downsample", 0); I("AfterOpaque", 0); I("Source", 1); I("NormalSamples", 1); F("Intensity", 1.2f); F("DirectLightingStrength", 0.5f); F("Radius", 0.5f); I("Samples", 1); I("BlurQuality", 0); F("Falloff", 100f);
            so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(ao); EditorUtility.SetDirty(rd);
        }

        [MenuItem("HD2D Kit/2 Apply settings", priority = 2)]
        public static void ApplyMenu()
        {
            if (!EditorUtility.DisplayDialog("HD2D Kit", "Rewrite the URP asset of every quality level, and its renderer, with the settings of the kit, and set the colour space to Linear?", "Apply", "Cancel")) return;
            Apply();
        }

        public static void Apply()
        {
            if (Urp() == null) { Debug.LogError("HD2D Kit: URP is not active. Set a URP asset in the Graphics settings first."); return; }
            var paths = new List<string>(); foreach (var (urp, _) in Levels()) { ApplyTo(urp); paths.Add(AssetDatabase.GetAssetPath(urp)); }
            if (PlayerSettings.colorSpace != ColorSpace.Linear) PlayerSettings.colorSpace = ColorSpace.Linear;   // only when it differs: setting it reimports every picture
            EnsureVolumes(); AssetDatabase.SaveAssets();
            Debug.Log("HD2D Kit: settings applied (" + string.Join(", ", paths) + ")"); Check();
        }

        static void ApplyTo(UniversalRenderPipelineAsset urp)
        {
            var so = new SerializedObject(urp);
            void SB(string f, bool v) { var p = so.FindProperty(f); if (p != null) p.boolValue = v; }
            void SF(string f, float v) { var p = so.FindProperty(f); if (p != null) p.floatValue = v; }
            void SI(string f, int v) { var p = so.FindProperty(f); if (p != null) p.intValue = v; }
            SB("m_RequireDepthTexture", true); SB("m_RequireOpaqueTexture", true); SB("m_SupportsHDR", true); SI("m_MSAA", 1); SF("m_RenderScale", 1f);
            SB("m_MainLightShadowsSupported", true); SI("m_MainLightShadowmapResolution", 2048); SF("m_ShadowDistance", 50f); SI("m_ShadowCascadeCount", 4);
            var c4 = so.FindProperty("m_Cascade4Split"); if (c4 != null) c4.vector3Value = new Vector3(0.12f, 0.29f, 0.54f);
            SB("m_SoftShadowsSupported", true); SI("m_AdditionalLightsRenderingMode", 1); SI("m_AdditionalLightsPerObjectLimit", 4); SB("m_AdditionalLightShadowsSupported", true);
            so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(urp);
            var rd = Renderer(urp); if (rd != null) { var rso = new SerializedObject(rd); var rm = rso.FindProperty("m_RenderingMode"); if (rm != null) { rm.intValue = 2; rso.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(rd); } }
            if (rd != null) { SetSsao(rd); SetOneDot(rd); }
        }

        static T Add<T>(VolumeProfile p) where T : VolumeComponent { var c = p.Add<T>(true); c.name = typeof(T).Name; return c; }

        /// <summary>Creates the base volume and the override of the field. Existing ones stay as they are.</summary>
        public static (VolumeProfile baseP, VolumeProfile fieldP) EnsureVolumes()
        {
            if (!AssetDatabase.IsValidFolder("Assets/HD2DKit")) AssetDatabase.CreateFolder("Assets", "HD2DKit");
            if (!AssetDatabase.IsValidFolder(SettingsDir)) AssetDatabase.CreateFolder("Assets/HD2DKit", "Settings");
            string bp = SettingsDir + "/HD2D_BaseVolume.asset", fp = SettingsDir + "/HD2D_FieldOverride.asset";
            var b = AssetDatabase.LoadAssetAtPath<VolumeProfile>(bp);
            if (b == null)
            {
                b = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(b, bp);
                var dof = Add<DepthOfField>(b); dof.mode.Override(DepthOfFieldMode.Bokeh); dof.focusDistance.Override(30f); dof.aperture.Override(4.8f); dof.focalLength.Override(300f);
                var bl = Add<Bloom>(b); bl.threshold.Override(1.05f); bl.intensity.Override(0.5f); bl.highQualityFiltering.Override(true);
                // Written out so that it does not depend on the default volume of the project.
                var tm = Add<Tonemapping>(b); tm.mode.Override(TonemappingMode.Neutral);
                var ca = Add<ColorAdjustments>(b); ca.contrast.Override(-10f); ca.saturation.Override(36f);
                var st = Add<SplitToning>(b); st.shadows.Override(new Color(0.30f, 0.58f, 0.58f)); st.highlights.Override(new Color(0.66f, 0.56f, 0.46f)); st.balance.Override(0f);
                var vg = Add<Vignette>(b); vg.intensity.Override(0.35f); vg.smoothness.Override(0.4f);
                var fg = Add<FilmGrain>(b); fg.type.Override(FilmGrainLookup.Thin1); fg.intensity.Override(0.15f); fg.response.Override(0.8f);
                foreach (var c in b.components) AssetDatabase.AddObjectToAsset(c, b);
                EditorUtility.SetDirty(b);
            }
            var f = AssetDatabase.LoadAssetAtPath<VolumeProfile>(fp);
            if (f == null)
            {
                f = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(f, fp);
                var ca = Add<ColorAdjustments>(f); ca.postExposure.Override(0.1f); ca.contrast.Override(42f); ca.colorFilter.Override(new Color(1f, 0.99f, 0.97f)); ca.saturation.Override(28f);
                var wb = Add<WhiteBalance>(f); wb.temperature.Override(-14f);
                var bl = Add<Bloom>(f); bl.threshold.Override(0.95f); bl.intensity.Override(0.36f); bl.scatter.Override(0.5f); bl.tint.Override(new Color(1f, 0.9f, 0.72f));
                var vg = Add<Vignette>(f); vg.color.Override(new Color(0.18f, 0.14f, 0.22f)); vg.intensity.Override(0.24f);
                foreach (var c in f.components) AssetDatabase.AddObjectToAsset(c, f);
                EditorUtility.SetDirty(f);
            }
            AssetDatabase.SaveAssets(); return (b, f);
        }
    }
}
