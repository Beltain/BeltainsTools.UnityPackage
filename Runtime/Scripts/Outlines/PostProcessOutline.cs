using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BeltainsTools.Outlines
{
    /// <summary>
    /// Volume override for the look of the silhouette outline around any <see cref="Outlineable"/>s.<br/>
    /// Drawn by <see cref="PostProcessOutlineRendererFeature"/>, which must be on the active renderer
    /// </summary>
    [System.Serializable]
    [VolumeComponentMenu(BTInternal.PackageData.Paths.CreateAssetMenu.k_Base + "Outline")]
    [VolumeRequiresRendererFeatures(typeof(PostProcessOutlineRendererFeature))]
    [SupportedOnRenderPipeline(typeof(UniversalRenderPipelineAsset))]
    [DisplayInfo(name = "Outline")]
    public sealed class PostProcessOutline : VolumeComponent, IPostProcessComponent
    {
        [Tooltip("Opacity of all outlines. The effect is skipped entirely at 0")]
        public ClampedFloatParameter m_Intensity = new ClampedFloatParameter(0f, 0f, 1f);
        [Tooltip("Colour of outlines that haven't been given their own")]
        public ColorParameter m_Colour = new ColorParameter(new Color(0.98f, 1f, 0.33f, 1f));
        [Tooltip("How the edges are found. More samples cost more, but give cleaner corners and thin parts on thick outlines")]
        public EnumParameter<EdgeMethodTypes> m_EdgeMethod = new EnumParameter<EdgeMethodTypes>(EdgeMethodTypes.Cross);
        [Tooltip("Outline width as a fraction of the viewport's height (0-1), so it looks the same at any resolution. Never drawn thinner than a pixel or two")]
        public ClampedFloatParameter m_ViewportThickness = new ClampedFloatParameter(0.002f, 0f, 0.02f);
        [Tooltip("Depth step at which the outline starts to appear, as a fraction of the camera's far plane")]
        public ClampedFloatParameter m_MinDepth = new ClampedFloatParameter(0f, 0f, 1f);
        [Tooltip("Depth step at which the outline is fully opaque, as a fraction of the camera's far plane. Lower this if outlines fade on far away objects")]
        public ClampedFloatParameter m_MaxDepth = new ClampedFloatParameter(1f, 0f, 1f);


        // NB: values are the shader's pass indices
        public enum EdgeMethodTypes
        {
            /// <summary>4 samples. Cheapest, best for thin outlines. Thick ones get notched corners and gaps around thin parts</summary>
            Cross = 0,
            /// <summary>9 samples. Rounded corners, may still miss parts much thinner than the outline</summary>
            Ring = 1,
            /// <summary>25 samples. Cleanest, for thick outlines</summary>
            Disc = 2,
        }


        // NB: regardless of the colour, outlineables can have their own even when this one's transparent
        public bool IsActive() => m_Intensity.value > 0f;
    }
}
