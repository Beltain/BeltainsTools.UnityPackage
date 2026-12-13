using UnityEngine;
using UnityEngine.Categorization;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BeltainsTools.Outlines
{
    /// <summary>
    /// Project-wide outline settings, found in Project Settings > Graphics.<br/>
    /// The one place the outline's rendering layer is defined, <see cref="Outlineable"/> puts renderers on it and <see cref="PostProcessOutlineRendererFeature"/> draws whatever is there
    /// </summary>
    /// <remarks>NB: read-only at runtime in builds</remarks>
    [System.Serializable]
    [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    [CategoryInfo(Name = "Outlines", Order = 2000)]
    public sealed class OutlineSettings : IRenderPipelineGraphicsSettings
    {
        [SerializeField, Tooltip("Rendering layer that outlined objects are put on. Use one that nothing else needs, such as lights or decals")]
        private RenderingLayerMask m_RenderingLayer = k_DefaultRenderingLayer;


        private const uint k_DefaultRenderingLayer = 1u << 7;


        /// <summary>Bits for <see cref="Renderer.renderingLayerMask"/></summary>
        public static uint RenderingLayer => GraphicsSettings.TryGetRenderPipelineSettings(out OutlineSettings settings) ? settings.m_RenderingLayer.value : k_DefaultRenderingLayer;


        int IRenderPipelineGraphicsSettings.version => 0;
        bool IRenderPipelineGraphicsSettings.isAvailableInPlayerBuild => true;
    }
}
