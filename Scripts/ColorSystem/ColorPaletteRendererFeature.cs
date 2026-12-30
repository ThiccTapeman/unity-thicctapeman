using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.RenderGraphModule.Util;
using UnityEngine.Rendering.Universal;

namespace ThiccTapeman.ColorSystem
{
    /// <summary>Applies the palette with an optional sprite mask for per-object color overrides.</summary>
    public sealed class ColorPaletteRendererFeature : ScriptableRendererFeature
    {
        [SerializeField] private Material paletteMaterial;
        [SerializeField] private Material overrideMaskMaterial;
        public Material PaletteMaterial => paletteMaterial;
        public Material OverrideMaskMaterial => overrideMaskMaterial;
        private PalettePass pass;

        public override void Create()
        {
            pass?.Dispose();
            pass = new PalettePass();
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            if (paletteMaterial == null || renderingData.cameraData.cameraType == CameraType.Preview
                || renderingData.cameraData.cameraType == CameraType.Reflection) return;
            pass.Setup(paletteMaterial, overrideMaskMaterial);
            renderer.EnqueuePass(pass);
        }

        protected override void Dispose(bool disposing) => pass?.Dispose();

        private sealed class PalettePass : ScriptableRenderPass
        {
            private static readonly int MaskId = Shader.PropertyToID("_JamColorOverrideMask");
            private static readonly int ActiveId = Shader.PropertyToID("_JamColorOverridesActive");
            private static readonly List<ShaderTagId> Tags = new List<ShaderTagId>
            {
                new ShaderTagId("Universal2D"), new ShaderTagId("SRPDefaultUnlit"),
                new ShaderTagId("UniversalForward"), new ShaderTagId("UniversalForwardOnly")
            };
            private Material palette;
            private Material maskMaterial;
            private bool useMask;
            private RTHandle legacyCopy;
            private RTHandle legacyMask;

            private sealed class MaskData { public RendererListHandle renderers; }

            public PalettePass()
            {
                renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
                requiresIntermediateTexture = true;
                // The 2D renderer derives its intermediate color target from pass inputs,
                // including cameras rendering to menu/preview textures without HDR.
                ConfigureInput(ScriptableRenderPassInput.Color);
            }

            public void Setup(Material paletteMaterial, Material overrideMaterial)
            {
                palette = paletteMaterial;
                maskMaterial = overrideMaterial;
                useMask = maskMaterial != null && ColorOverride.HasActiveOverrides;
                Shader.SetGlobalFloat(ActiveId, useMask ? 1f : 0f);
            }

            public override void RecordRenderGraph(RenderGraph graph, ContextContainer frameData)
            {
                var resources = frameData.Get<UniversalResourceData>();
                var cameraData = frameData.Get<UniversalCameraData>();
                var renderingData = frameData.Get<UniversalRenderingData>();
                var lightData = frameData.Get<UniversalLightData>();
                TextureHandle source = resources.activeColorTexture;
                TextureHandle mask = TextureHandle.nullHandle;

                if (useMask)
                {
                    var maskDesc = graph.GetTextureDesc(source);
                    maskDesc.name = "Color Override Mask";
                    maskDesc.colorFormat = GraphicsFormat.R8G8B8A8_UNorm;
                    maskDesc.depthBufferBits = DepthBits.None;
                    maskDesc.msaaSamples = MSAASamples.None;
                    maskDesc.filterMode = FilterMode.Point;
                    maskDesc.clearBuffer = true;
                    maskDesc.clearColor = Color.clear;
                    mask = graph.CreateTexture(maskDesc);

                    var drawing = RenderingUtils.CreateDrawingSettings(Tags, renderingData, cameraData, lightData, SortingCriteria.CommonTransparent);
                    drawing.overrideMaterial = maskMaterial;
                    var filtering = new FilteringSettings(RenderQueueRange.transparent, cameraData.camera.cullingMask);
                    var list = graph.CreateRendererList(new RendererListParams(renderingData.cullResults, drawing, filtering));
                    using (var builder = graph.AddRasterRenderPass<MaskData>("Color Override Sprite Mask", out var data))
                    {
                        data.renderers = list;
                        builder.UseRendererList(list);
                        builder.SetRenderAttachment(mask, 0, AccessFlags.Write);
                        builder.SetGlobalTextureAfterPass(mask, MaskId);
                        builder.SetRenderFunc((MaskData passData, RasterGraphContext context) => context.cmd.DrawRendererList(passData.renderers));
                    }
                }

                var copyDesc = graph.GetTextureDesc(source);
                copyDesc.name = "Palette Camera Copy";
                copyDesc.clearBuffer = false;
                TextureHandle copy = graph.CreateTexture(copyDesc);
                var parameters = new RenderGraphUtils.BlitMaterialParameters(source, copy, palette, 0);
                using (var builder = graph.AddBlitPass(parameters, passName: "Three Color Palette", returnBuilder: true))
                {
                    // Explicitly track the mask read; it must live until the palette pass.
                    if (useMask) builder.UseTexture(mask, AccessFlags.Read);
                }
                if (ColorManager.Instance != null && ColorManager.Instance.IsScreenTransitioning)
                {
                    var transition = new RenderGraphUtils.BlitMaterialParameters(copy, source, palette, 1);
                    graph.AddBlitPass(transition, passName: "Screen Pixel Transition");
                    return;
                }

                graph.AddBlitPass(copy, source, Vector2.one, Vector2.zero, passName: "Copy Palette to Camera");
            }

            // Compatibility mode keeps the same mask and palette order without Render Graph.
    #pragma warning disable CS0672, CS0618
            public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
            {
                var descriptor = renderingData.cameraData.cameraTargetDescriptor;
                descriptor.depthBufferBits = 0;
                descriptor.msaaSamples = 1;
                RenderingUtils.ReAllocateHandleIfNeeded(ref legacyCopy, descriptor, FilterMode.Point, name: "Palette Camera Copy");
                if (useMask)
                {
                    descriptor.graphicsFormat = GraphicsFormat.R8G8B8A8_UNorm;
                    RenderingUtils.ReAllocateHandleIfNeeded(ref legacyMask, descriptor, FilterMode.Point, name: "Color Override Mask");
                }
            }

            public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
            {
                var commands = CommandBufferPool.Get("Three Color Palette");
                if (useMask)
                {
                    CoreUtils.SetRenderTarget(commands, legacyMask, ClearFlag.Color, Color.clear);
                    context.ExecuteCommandBuffer(commands);
                    commands.Clear();
                    var drawing = RenderingUtils.CreateDrawingSettings(Tags, ref renderingData, SortingCriteria.CommonTransparent);
                    drawing.overrideMaterial = maskMaterial;
                    var filtering = new FilteringSettings(RenderQueueRange.transparent, renderingData.cameraData.camera.cullingMask);
                    context.DrawRenderers(renderingData.cullResults, ref drawing, ref filtering);
                    commands.SetGlobalTexture(MaskId, legacyMask.nameID);
                }
                var cameraColor = renderingData.cameraData.renderer.cameraColorTargetHandle;
                Blitter.BlitCameraTexture(commands, cameraColor, legacyCopy);
                Blitter.BlitCameraTexture(commands, legacyCopy, cameraColor, palette, 0);

                if (ColorManager.Instance != null && ColorManager.Instance.IsScreenTransitioning)
                {
                    Blitter.BlitCameraTexture(commands, cameraColor, legacyCopy);
                    Blitter.BlitCameraTexture(commands, legacyCopy, cameraColor, palette, 1);
                }
                context.ExecuteCommandBuffer(commands);
                CommandBufferPool.Release(commands);
            }
    #pragma warning restore CS0672, CS0618

            public void Dispose()
            {
                legacyCopy?.Release();
                legacyMask?.Release();
            }
        }
    }
}
