// OneDotScenery.cs: a renderer feature. It draws the scenery once for every dot into a small picture and lays that down in blocks of whole pixels.
// Outlines, patterns, light and water then share one lattice. People and effects are drawn over it at the full resolution of the screen, with the depth of the scenery.
//
// HD2D Kit > 2 Apply settings installs it. By hand, in the Universal Renderer:
//   1. Give the scenery a layer of its own. Take it out of Opaque Layer Mask and Transparent Layer Mask: this feature draws it instead, with the shaders it has.
//      Leave it in Prepass Layer Mask (ambient occlusion needs it) and in the culling mask of the camera (or its shadows go).
//   2. Add the feature, choose the layer. Depth Priming: Disabled. Anti-aliasing: off.
//   3. WholeDots on the camera, so that a dot of the pictures is a whole number of pixels.
// What is on the layer and transparent (soft water, foam, panes) is blended inside the small picture, so it is on the lattice too. It lies under people.
// `blocks` off draws the same at full resolution. Nothing disappears. The Scene view, orthographic cameras and reflection probes are always drawn that way.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace HD2DKit
{

public class OneDotScenery : ScriptableRendererFeature
{
    public const string LayerName = "HD2D Scenery";

    [Serializable]
    public class Settings
    {
        [Tooltip("Layers of the scenery. The opaque and the transparent layer mask of the renderer must not have them")]
        public LayerMask layers = 0;
        [Tooltip("Off: the scenery is drawn pixel by pixel")]
        public bool blocks = true;
        [Tooltip("Pixels a dot, each way. 0: worked out from the camera, the nearest whole number at the focus")]
        [Range(0, 8)] public int dotPixels = 0;
        [Tooltip("Dots a metre in the pictures of the scenery")]
        [Min(1f)] public float dotsPerMetre = 32f;
        [Tooltip("Distance of the focus (m) for cameras without DioramaCamera")]
        [Min(1f)] public float focusDistance = 30f;
        [Tooltip("Metres the scenery steps back in depth, so that a dot of sloping ground does not cut feet or marks on the floor")]
        [Min(0f)] public float stepBack = 0.05f;
        [Tooltip("Steps of light between black and white, also at one pixel a dot. 0: leave colours alone, for shaders that take theirs from a palette")]
        [Range(0, 64)] public int lightSteps = 22;
        [Tooltip("Steps of tint, used together with steps of light")]
        [Range(1, 64)] public int tintSteps = 24;
    }

    public Settings settings = new Settings();
    [SerializeField, HideInInspector] Shader lay;
    Material material;
    SceneryPass pass;

    public override void Create()
    {
        if (lay == null) lay = Shader.Find("Hidden/HD2DKit/LayScenery");   // kept in the asset, so a build includes it
        pass = new SceneryPass { renderPassEvent = RenderPassEvent.BeforeRenderingOpaques };
    }

    public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData data)
    {
        var camera = data.cameraData.camera;
        if ((camera.cullingMask & settings.layers) == 0) return;
        if (lay == null) lay = Shader.Find("Hidden/HD2DKit/LayScenery");
        if (lay == null) { Debug.LogError("HD2D Kit: LayScenery.shader is missing, so the scenery cannot be drawn."); return; }
        if (material == null) material = CoreUtils.CreateEngineMaterial(lay);
        pass.settings = settings; pass.material = material;
        pass.ConfigureInput(ScriptableRenderPassInput.Depth);   // water looks at the depth below it before the opaque pass is over
        renderer.EnqueuePass(pass);
    }

    protected override void Dispose(bool disposing) { CoreUtils.Destroy(material); material = null; }

    /// <summary>Puts everything below `root` on the scenery layer, except what stands below one of `effects`. Without the layer nothing changes.</summary>
    public static bool Mark(Transform root, params Transform[] effects)
    {
        int layer = LayerMask.NameToLayer(LayerName); if (layer < 0) return false;
        void Go(Transform t) { if (Array.IndexOf(effects, t) >= 0) return; t.gameObject.layer = layer; foreach (Transform c in t) Go(c); }
        Go(root); return true;
    }

    // Pixels a dot at the focus. Never less than one: in a small window a dot is a pixel, and only the steps of colour are left to do.
    public static int DotSize(Settings s, float pixelsPerMetre) => !s.blocks ? 1 : s.dotPixels > 0 ? s.dotPixels : Mathf.Clamp(Mathf.RoundToInt(pixelsPerMetre / s.dotsPerMetre), 1, 16);

    // First pixel of the block that crosses the edge of the screen, 0 or less. `along` is the place of the middle of the screen on the lattice, in dots.
    // Always a whole pixel: a block that starts between two pixels would be wider than its neighbours, or tremble.
    public static int FirstBlock(int pixels, float along, int size)
    {
        int edge = Mathf.RoundToInt(pixels * 0.5f - (along - Mathf.Floor(along)) * size);
        return edge - Mathf.CeilToInt(edge / (float)size) * size;
    }

    class SceneryPass : ScriptableRenderPass
    {
        static readonly List<ShaderTagId> Tags = new List<ShaderTagId> { new ShaderTagId("UniversalForward"), new ShaderTagId("UniversalForwardOnly"), new ShaderTagId("SRPDefaultUnlit") };
        static readonly int Scaled = Shader.PropertyToID("_ScaledScreenParams"), Screen = Shader.PropertyToID("_ScreenParams"), Below = Shader.PropertyToID("_CameraOpaqueTexture"),
            Turn = Shader.PropertyToID("_ScaleBiasRt"), Projected = Shader.PropertyToID("_ProjectionParams"),
            Colour = Shader.PropertyToID("_SceneryColour"), Depth = Shader.PropertyToID("_SceneryDepth"), Place = Shader.PropertyToID("_SceneryPlace"), Size = Shader.PropertyToID("_ScenerySize"), Steps = Shader.PropertyToID("_ScenerySteps");

        public Settings settings;
        public Material material;

        public SceneryPass() { requiresIntermediateTexture = true; }

        class Data
        {
            public RendererListHandle list; public TextureHandle colour, depth, below, target; public Material material;
            public Matrix4x4 view, small, projection; public Vector4 screen, place, size, steps; public float near, far;
        }

        // Which row of the target is the lowest one seen. Matrix, _ProjectionParams and _ScaleBiasRt must say the same, or what is looked up by its place on the screen is upside down,
        // and the lattice is counted from the wrong end (seen only where a dot is 3 pixels or more). URP sets the last two for its own passes only.
        static void Way(RasterCommandBuffer cmd, Data d, bool flipped)
        {
            cmd.SetGlobalVector(Projected, new Vector4(flipped && SystemInfo.graphicsUVStartsAtTop ? -1f : 1f, d.near, d.far, 1f / d.far));
            cmd.SetGlobalVector(Turn, flipped ? new Vector4(-1f, 1f, -1f, 1f) : new Vector4(1f, 0f, 1f, 1f));
        }

        public override void RecordRenderGraph(RenderGraph graph, ContextContainer frame)
        {
            var camera = frame.Get<UniversalCameraData>(); var draw = frame.Get<UniversalRenderingData>();
            var lights = frame.Get<UniversalLightData>(); var target = frame.Get<UniversalResourceData>();
            var cam = camera.camera; int wide = camera.cameraTargetDescriptor.width, high = camera.cameraTargetDescriptor.height;

            int size = 1, left = 0, below = 0;
            if (cam.cameraType == CameraType.Game && !cam.orthographic)
            {
                var t = cam.transform; float far = settings.focusDistance;
                if (cam.TryGetComponent(out DioramaCamera diorama)) far = Mathf.Max(1f, Vector3.Dot(diorama.FocusPoint - t.position, t.forward));
                size = DotSize(settings, high * 0.5f / (Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * far));
                if (size > 1)
                {
                    // Dots at the focus lie on the borders of blocks, so the ground around the hero does not shimmer while the camera follows.
                    Vector3 middle = t.position + t.forward * far;
                    left = FirstBlock(wide, Vector3.Dot(middle, t.right) * settings.dotsPerMetre, size);
                    below = FirstBlock(high, Vector3.Dot(middle, t.up) * settings.dotsPerMetre, size);
                }
            }
            int across = Mathf.CeilToInt((wide - left) / (float)size), up = Mathf.CeilToInt((high - below) / (float)size);

            // The small picture covers whole blocks, so a little more than the screen: move and scale the projection to match.
            float w = across * size, h = up * size;
            var fit = Matrix4x4.identity;
            fit.m00 = wide / w; fit.m03 = (wide - 2f * left) / w - 1f;
            fit.m11 = high / h; fit.m13 = (high - 2f * below) / h - 1f;
            Matrix4x4 view = camera.GetViewMatrix(), projection = camera.GetProjectionMatrix(), small = GL.GetGPUProjectionMatrix(fit * projection, true);
            var smallScreen = new Vector4(across, up, 1f + 1f / across, 1f + 1f / up);

            // Behind open water there may be nothing but the background. Its alpha is 0, so what nobody drew on stays free for the sky.
            var ground = cam.clearFlags == CameraClearFlags.SolidColor ? CoreUtils.ConvertSRGBToActiveColorSpace(cam.backgroundColor) : Color.clear; ground.a = 0f;
            var colourForm = new TextureDesc(across, up) { format = GraphicsFormat.R16G16B16A16_SFloat, clearBuffer = true, clearColor = ground, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Scenery, one pixel a dot" };
            var depthForm = new TextureDesc(across, up) { format = GraphicsFormat.D32_SFloat, clearBuffer = true, filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp, name = "Scenery depth" };
            TextureHandle colour = graph.CreateTexture(colourForm), depth = graph.CreateTexture(depthForm);
            colourForm.name = "Scenery below the water"; colourForm.clearBuffer = false; TextureHandle bed = graph.CreateTexture(colourForm);

            void Draw(string name, RenderQueueRange range, SortingCriteria order, bool water)
            {
                using (var make = graph.AddRasterRenderPass<Data>(name, out var data))
                {
                    var how = RenderingUtils.CreateDrawingSettings(Tags, draw, camera, lights, order);
                    data.list = graph.CreateRendererList(new RendererListParams(draw.cullResults, how, new FilteringSettings(range, settings.layers)));
                    data.view = view; data.small = small; data.screen = smallScreen; data.near = cam.nearClipPlane; data.far = cam.farClipPlane; data.below = water ? bed : TextureHandle.nullHandle;
                    make.UseRendererList(data.list); if (water) make.UseTexture(bed);
                    make.SetRenderAttachment(colour, 0); make.SetRenderAttachmentDepth(depth);
                    make.UseAllGlobalTextures(true);            // shadow maps, ambient occlusion, depth
                    make.AllowGlobalStateModification(true);
                    make.SetRenderFunc(static (Data d, RasterGraphContext c) =>
                    {
                        RenderingUtils.SetViewAndProjectionMatrices(c.cmd, d.view, d.small, true); Way(c.cmd, d, true);
                        c.cmd.SetGlobalVector(Scaled, d.screen); c.cmd.SetGlobalVector(Screen, d.screen);   // lamps, occlusion and refraction are looked up by the place on the screen
                        if (d.below.IsValid()) c.cmd.SetGlobalTexture(Below, d.below);                      // URP sets its own again after the opaque pass
                        c.cmd.DrawRendererList(d.list);
                    });
                }
            }

            Draw("Scenery: solid, one pixel a dot", RenderQueueRange.opaque, camera.defaultOpaqueSortFlags, false);
            using (var make = graph.AddRasterRenderPass<Data>("Scenery: what lies below the water", out var data))
            {
                data.colour = colour; data.material = material; make.UseTexture(colour); make.SetRenderAttachment(bed, 0); make.AllowGlobalStateModification(true);
                make.SetRenderFunc(static (Data d, RasterGraphContext c) => { c.cmd.SetGlobalTexture(Colour, d.colour); c.cmd.DrawProcedural(Matrix4x4.identity, d.material, 1, MeshTopology.Triangles, 3); });
            }
            Draw("Scenery: transparent, one pixel a dot", RenderQueueRange.transparent, SortingCriteria.CommonTransparent, true);

            using (var make = graph.AddRasterRenderPass<Data>("Scenery: lay in blocks", out var data))
            {
                data.near = cam.nearClipPlane; data.far = cam.farClipPlane; data.colour = colour; data.depth = depth; data.material = material; data.view = view; data.projection = projection; data.target = target.activeColorTexture;
                data.screen = new Vector4(wide, high, 1f + 1f / wide, 1f + 1f / high);
                data.place = new Vector4(left, below, size, settings.stepBack);
                data.size = new Vector4(wide, high, across, up);
                data.steps = new Vector4(settings.lightSteps, settings.tintSteps);
                make.UseTexture(colour); make.UseTexture(depth);
                make.SetRenderAttachment(target.activeColorTexture, 0); make.SetRenderAttachmentDepth(target.activeDepthTexture);
                make.AllowGlobalStateModification(true);
                make.SetRenderFunc(static (Data d, RasterGraphContext c) =>
                {
                    // The camera as it was, for all that follows. A target that is a texture is drawn upside down on most platforms.
                    #if UNITY_6000_7_OR_NEWER
                    bool flipped = c.GetTextureUVOrigin(d.target) == TextureUVOrigin.BottomLeft;
                    #else
                    const bool flipped = true;   // requiresIntermediateTexture: never the back buffer
                    #endif
                    RenderingUtils.SetViewAndProjectionMatrices(c.cmd, d.view, GL.GetGPUProjectionMatrix(d.projection, flipped), true); Way(c.cmd, d, flipped);
                    c.cmd.SetGlobalVector(Scaled, d.screen); c.cmd.SetGlobalVector(Screen, d.screen);
                    c.cmd.SetGlobalTexture(Colour, d.colour); c.cmd.SetGlobalTexture(Depth, d.depth);
                    c.cmd.SetGlobalVector(Place, d.place); c.cmd.SetGlobalVector(Size, d.size); c.cmd.SetGlobalVector(Steps, d.steps);
                    c.cmd.DrawProcedural(Matrix4x4.identity, d.material, 0, MeshTopology.Triangles, 3);
                });
            }
        }
    }
}
}
