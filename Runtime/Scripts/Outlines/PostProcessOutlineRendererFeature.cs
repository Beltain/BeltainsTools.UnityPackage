using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.RenderGraphModule;
using UnityEngine.Rendering.Universal;

namespace BeltainsTools.Outlines
{
    /// <summary>
    /// Draws the outline configured by the <see cref="PostProcessOutline"/> volume override.<br/>
    /// Renderers on the <see cref="OutlineSettings.RenderingLayer"/> are drawn alone into their own depth mask, so only their silhouettes get outlined. Then the mask's edges are drawn over the final image, in the colour of the object they belong to
    /// </summary>
    /// <remarks>NB: the mask ignores the rest of the scene, so outlines show through whatever is in front of them. Transparent materials don't write depth, so they aren't outlined</remarks>
    [DisallowMultipleRendererFeature("Outline")]
    public sealed class PostProcessOutlineRendererFeature : ScriptableRendererFeature
    {
        // NB: Serialized so that the shader gets included in builds
        [SerializeField, HideInInspector] private Shader m_Shader;

        private const string k_ShaderName = "Hidden/BeltainsTools/Outline";
        private const int k_ColoursPassIndex = 3; // NB: after the shader's composite passes

        private Material m_Material;
        private MaskPass m_MaskPass;
        private CompositePass m_CompositePass;


        /// <summary>Passes the textures from <see cref="MaskPass"/> to <see cref="CompositePass"/></summary>
        private class OutlineData : ContextItem
        {
            public TextureHandle Mask;
            public TextureHandle Colours;

            public override void Reset()
            {
                Mask = TextureHandle.nullHandle;
                Colours = TextureHandle.nullHandle;
            }
        }

        /// <summary>Draws the depth of just the outlined renderers, then the colours of any that have their own</summary>
        private class MaskPass : ScriptableRenderPass
        {
            private static readonly ShaderTagId s_DepthOnlyTag = new ShaderTagId("DepthOnly");
            private static readonly int s_OutlineMask = Shader.PropertyToID("_OutlineMask");

            private readonly ProfilingSampler m_ColoursProfilingSampler = new ProfilingSampler("Outline Colours");
            private Material m_Material;


            private class PassData
            {
                public RendererListHandle RendererList;
            }


            public MaskPass()
            {
                profilingSampler = new ProfilingSampler("Outline Mask");
                // NB: before post, while the camera's matrices are still set
                renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
            }

            public void Setup(Material material)
            {
                m_Material = material;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                UniversalRenderingData renderingData = frameData.Get<UniversalRenderingData>();
                UniversalCameraData cameraData = frameData.Get<UniversalCameraData>();
                UniversalLightData lightData = frameData.Get<UniversalLightData>();

                RenderTextureDescriptor maskDescriptor = cameraData.cameraTargetDescriptor;
                maskDescriptor.graphicsFormat = GraphicsFormat.None;
                maskDescriptor.depthStencilFormat = CoreUtils.GetDefaultDepthStencilFormat();
                maskDescriptor.msaaSamples = 1;
                maskDescriptor.bindMS = false;
                TextureHandle mask = UniversalRenderer.CreateRenderGraphTexture(renderGraph, maskDescriptor, "_OutlineMask", clear: true);

                // NB: not an sRGB format, the colours go through as they are and get converted by the composite
                RenderTextureDescriptor coloursDescriptor = maskDescriptor;
                coloursDescriptor.graphicsFormat = GraphicsFormat.R8G8B8A8_UNorm;
                coloursDescriptor.depthStencilFormat = GraphicsFormat.None;
                TextureDesc coloursDesc = new TextureDesc(coloursDescriptor)
                {
                    name = "_OutlineColours",
                    clearBuffer = true,
                    clearColor = Color.clear, // no alpha means no colour of its own. NB: the default is opaque black
                    filterMode = FilterMode.Point,
                    wrapMode = TextureWrapMode.Clamp,
                };
                TextureHandle colours = renderGraph.CreateTexture(coloursDesc);

                DrawingSettings drawingSettings = RenderingUtils.CreateDrawingSettings(s_DepthOnlyTag, renderingData, cameraData, lightData, cameraData.defaultOpaqueSortFlags);
                drawingSettings.perObjectData = PerObjectData.None;
                FilteringSettings filteringSettings = new FilteringSettings(RenderQueueRange.opaque, renderingLayerMask: OutlineSettings.RenderingLayer);

                using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass(passName, out PassData passData, profilingSampler))
                {
                    passData.RendererList = renderGraph.CreateRendererList(new RendererListParams(renderingData.cullResults, drawingSettings, filteringSettings));

                    builder.UseRendererList(passData.RendererList);
                    builder.SetRenderAttachmentDepth(mask, AccessFlags.Write);
                    builder.AllowPassCulling(false); // the mask still needs clearing when there's nothing to outline
                    builder.SetGlobalTextureAfterPass(mask, s_OutlineMask); // renderer lists can't be given a property block to pass it on with
                    builder.SetRenderFunc(static (PassData data, RasterGraphContext context) => context.cmd.DrawRendererList(data.RendererList));
                }

                // Same renderers again, but with our own shader
                drawingSettings.overrideMaterial = m_Material;
                drawingSettings.overrideMaterialPassIndex = k_ColoursPassIndex;

                using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass(m_ColoursProfilingSampler.name, out PassData passData, m_ColoursProfilingSampler))
                {
                    passData.RendererList = renderGraph.CreateRendererList(new RendererListParams(renderingData.cullResults, drawingSettings, filteringSettings));

                    builder.UseRendererList(passData.RendererList);
                    builder.UseTexture(mask);
                    builder.SetRenderAttachment(colours, 0, AccessFlags.Write);
                    builder.AllowPassCulling(false); // as above
                    builder.SetRenderFunc(static (PassData data, RasterGraphContext context) => context.cmd.DrawRendererList(data.RendererList));
                }

                OutlineData outlineData = frameData.GetOrCreate<OutlineData>();
                outlineData.Mask = mask;
                outlineData.Colours = colours;
            }
        }

        /// <summary>Finds the edges of the mask and draws them over the camera's image</summary>
        private class CompositePass : ScriptableRenderPass
        {
            private static readonly int s_BlitScaleBias = Shader.PropertyToID("_BlitScaleBias");
            private static readonly int s_OutlineMask = Shader.PropertyToID("_OutlineMask");
            private static readonly int s_OutlineColours = Shader.PropertyToID("_OutlineColours");
            private static readonly int s_Colour = Shader.PropertyToID("_Colour");
            private static readonly int s_Intensity = Shader.PropertyToID("_Intensity");
            private static readonly int s_Thickness = Shader.PropertyToID("_Thickness");
            private static readonly int s_MinDepth = Shader.PropertyToID("_MinDepth");
            private static readonly int s_MaxDepth = Shader.PropertyToID("_MaxDepth");

            private readonly MaterialPropertyBlock m_PropertyBlock = new MaterialPropertyBlock();
            private Material m_Material;


            private class PassData
            {
                public Material Material;
                public int PassIndex;
                public MaterialPropertyBlock PropertyBlock;
                public TextureHandle Mask;
                public TextureHandle Colours;
                public TextureHandle Destination;
                public Color Colour;
                public float Intensity;
                public float Thickness;
                public float MinDepth;
                public float MaxDepth;
            }


            public CompositePass()
            {
                profilingSampler = new ProfilingSampler("Outline Composite");
                // After post so that tonemapping etc. don't change the outline. NB: FXAA still runs after this, so it smooths the outline too
                renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing;
                requiresIntermediateTexture = true;
            }

            public void Setup(Material material)
            {
                m_Material = material;
            }

            public override void RecordRenderGraph(RenderGraph renderGraph, ContextContainer frameData)
            {
                if (!frameData.Contains<OutlineData>())
                    return;
                OutlineData outlineData = frameData.Get<OutlineData>();
                if (!outlineData.Mask.IsValid() || !outlineData.Colours.IsValid())
                    return;

                UniversalResourceData resourceData = frameData.Get<UniversalResourceData>();
                PostProcessOutline outline = VolumeManager.instance.stack.GetComponent<PostProcessOutline>();

                using (IRasterRenderGraphBuilder builder = renderGraph.AddRasterRenderPass(passName, out PassData passData, profilingSampler))
                {
                    passData.Material = m_Material;
                    passData.PassIndex = (int)outline.m_EdgeMethod.value;
                    passData.PropertyBlock = m_PropertyBlock;
                    passData.Mask = outlineData.Mask;
                    passData.Colours = outlineData.Colours;
                    passData.Destination = resourceData.activeColorTexture;
                    passData.Colour = outline.m_Colour.value;
                    passData.Intensity = outline.m_Intensity.value;
                    passData.Thickness = outline.m_ViewportThickness.value;
                    passData.MinDepth = outline.m_MinDepth.value;
                    passData.MaxDepth = outline.m_MaxDepth.value;

                    builder.UseTexture(passData.Mask);
                    builder.UseTexture(passData.Colours);
                    // NB: ReadWrite as the shader alpha blends over the existing camera colour
                    builder.SetRenderAttachment(passData.Destination, 0, AccessFlags.ReadWrite);
                    builder.SetRenderFunc(static (PassData data, RasterGraphContext context) => ExecutePass(data, context));
                }
            }

            private static void ExecutePass(PassData data, RasterGraphContext context)
            {
                bool isFlipped = context.GetTextureUVOrigin(in data.Mask) != context.GetTextureUVOrigin(in data.Destination);

                MaterialPropertyBlock properties = data.PropertyBlock;
                properties.Clear();
                properties.SetVector(s_BlitScaleBias, isFlipped ? new Vector4(1f, -1f, 0f, 1f) : new Vector4(1f, 1f, 0f, 0f));
                properties.SetTexture(s_OutlineMask, data.Mask);
                properties.SetTexture(s_OutlineColours, data.Colours);
                properties.SetColor(s_Colour, data.Colour);
                properties.SetFloat(s_Intensity, data.Intensity);
                properties.SetFloat(s_Thickness, data.Thickness);
                properties.SetFloat(s_MinDepth, data.MinDepth);
                properties.SetFloat(s_MaxDepth, data.MaxDepth);

                context.cmd.DrawProcedural(Matrix4x4.identity, data.Material, data.PassIndex, MeshTopology.Triangles, 3, 1, properties);
            }
        }


        public override void Create()
        {
#if UNITY_EDITOR
            if (m_Shader == null)
                m_Shader = Shader.Find(k_ShaderName);
#endif
            m_MaskPass = new MaskPass();
            m_CompositePass = new CompositePass();
        }

        public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
        {
            CameraType cameraType = renderingData.cameraData.cameraType;
            if (cameraType == CameraType.Preview || cameraType == CameraType.Reflection)
                return;
            if (!renderingData.cameraData.postProcessEnabled)
                return;

            PostProcessOutline outline = VolumeManager.instance.stack?.GetComponent<PostProcessOutline>();
            if (outline == null || !outline.IsActive())
                return;

            if (m_Material == null)
            {
                if (m_Shader == null)
                    return;
                m_Material = CoreUtils.CreateEngineMaterial(m_Shader);
            }

            m_MaskPass.Setup(m_Material);
            m_CompositePass.Setup(m_Material);
            renderer.EnqueuePass(m_MaskPass);
            renderer.EnqueuePass(m_CompositePass);
        }


        protected override void Dispose(bool disposing)
        {
            CoreUtils.Destroy(m_Material);
            m_Material = null;
        }
    }
}
