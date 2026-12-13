using System.Collections.Generic;
using UnityEngine;

namespace BeltainsTools.Outlines
{
    /// <summary>
    /// Lets an object and its children be outlined. Anything that wants an outline pushes a <see cref="Modifier"/> and removes it when done, the object stays outlined until they're all gone.<br/>
    /// The highest priority modifier that has a colour decides the outline's colour. Without one it's this object's own colour, or failing that the <see cref="PostProcessOutline"/> volume's
    /// </summary>
    /// <remarks>NB: only mesh and skinned mesh renderers can have their own colour, others always use the volume's</remarks>
    [DisallowMultipleComponent]
    [AddComponentMenu(BTInternal.PackageData.Paths.CreateAssetMenu.k_Base + "Outlineable")]
    public sealed class Outlineable : MonoBehaviour
    {
        [SerializeField, Tooltip("Always outline this while it's enabled, without anything having to ask for it")]
        private bool m_OutlineByDefault = false;
        [SerializeField, Tooltip("Use this object's own colour when nothing asks for a specific one. Otherwise the volume's colour is used")]
        private bool m_UseOwnColour = false;
        [SerializeField, Tooltip("Only used when Use Own Colour is ticked")]
        private Color m_OwnColour = Color.white;


        private readonly List<Modifier> m_Modifiers = new List<Modifier>();
        private readonly List<RendererEntry> m_Renderers = new List<RendererEntry>();
        private bool m_HasCollectedRenderers = false;
        private bool m_IsEnabled = false; // NB: our own, isActiveAndEnabled isn't reliable part way through enabling and disabling


        public bool IsOutlined => m_IsEnabled && (m_OutlineByDefault || m_Modifiers.Count > 0);
        public IReadOnlyList<Modifier> Modifiers => m_Modifiers;


        /// <summary>Handle to a request for an outline. Change <see cref="Colour"/> freely while active, <see cref="Remove"/> when done.</summary>
        public sealed class Modifier : System.IDisposable
        {
            public readonly int Priority;
            public readonly string Reason;

            private Outlineable m_Owner;
            private Color? m_Colour;

            public bool IsActive => m_Owner != null;

            /// <summary>Null to leave the colour up to lower priority modifiers, then the object, then the volume</summary>
            public Color? Colour
            {
                get => m_Colour;
                set
                {
                    if (m_Colour == value)
                        return;
                    m_Colour = value;

                    if (m_Owner != null)
                        m_Owner.Refresh();
                }
            }

            internal Modifier(Outlineable owner, Color? colour, int priority, string reason)
            {
                m_Owner = owner;
                m_Colour = colour;
                Priority = priority;
                Reason = reason;
            }

            public override string ToString() => $"{(m_Colour.HasValue ? m_Colour.Value.ToString() : "Default colour")} (priority {Priority}{(string.IsNullOrEmpty(Reason) ? "" : $", {Reason}")})";

            public void Remove() => Dispose();
            public void Dispose()
            {
                // NB: also covers the owner having been destroyed
                if (m_Owner == null)
                    return;

                Outlineable owner = m_Owner;
                m_Owner = null;
                owner.RemoveModifier(this);
            }
        }

        private struct RendererEntry
        {
            public Renderer Renderer;
            /// <summary>Layers that we put it on, so that we don't take it off any it was already on</summary>
            public uint AddedLayers;
        }


        /// <summary>Outline this object until the returned handle is removed</summary>
        /// <param name="colour">Null to leave the colour up to lower priority modifiers, then the object, then the volume</param>
        /// <param name="priority">The highest with a colour wins, then the newest</param>
        /// <param name="reason">For debugging</param>
        /// <returns>A handle for changing the colour or removing the outline</returns>
        public Modifier Push(Color? colour = null, int priority = 0, string reason = null)
        {
            Modifier modifier = new Modifier(this, colour, priority, reason);

            // keep sorted by priority, newest last amongst equals
            int insertIndex = m_Modifiers.Count;
            while (insertIndex > 0 && m_Modifiers[insertIndex - 1].Priority > priority)
                insertIndex--;
            m_Modifiers.Insert(insertIndex, modifier);

            Refresh();
            return modifier;
        }

        /// <summary>Call after adding or removing child renderers</summary>
        public void RefreshRenderers()
        {
            ClearRenderers();
            m_Renderers.Clear();

            foreach (Renderer renderer in GetComponentsInChildren<Renderer>(true))
            {
                // Children with their own outlineable look after themselves
                if (renderer.GetComponentInParent<Outlineable>(true) == this)
                    m_Renderers.Add(new RendererEntry { Renderer = renderer });
            }
            m_HasCollectedRenderers = true;

            Refresh();
        }


        private void RemoveModifier(Modifier modifier)
        {
            if (m_Modifiers.Remove(modifier))
                Refresh();
        }

        private void Refresh()
        {
            if (!IsOutlined)
            {
                ClearRenderers();
                return;
            }

            if (!m_HasCollectedRenderers)
            {
                RefreshRenderers(); // comes back here when it's done
                return;
            }

            uint layers = OutlineSettings.RenderingLayer;
            uint packedColour = PackColour(GetColour());
            for (int i = 0; i < m_Renderers.Count; i++)
            {
                RendererEntry entry = m_Renderers[i];
                if (entry.Renderer == null)
                    continue;

                entry.AddedLayers |= layers & ~entry.Renderer.renderingLayerMask;
                entry.Renderer.renderingLayerMask |= layers;
                SetPackedColour(entry.Renderer, packedColour);
                m_Renderers[i] = entry;
            }
        }

        private void ClearRenderers()
        {
            for (int i = 0; i < m_Renderers.Count; i++)
            {
                RendererEntry entry = m_Renderers[i];
                if (entry.Renderer == null)
                    continue;

                entry.Renderer.renderingLayerMask &= ~entry.AddedLayers;
                SetPackedColour(entry.Renderer, 0u);
                entry.AddedLayers = 0u;
                m_Renderers[i] = entry;
            }
        }

        private Color? GetColour()
        {
            for (int i = m_Modifiers.Count - 1; i >= 0; i--)
            {
                if (m_Modifiers[i].Colour.HasValue)
                    return m_Modifiers[i].Colour;
            }
            return m_UseOwnColour ? m_OwnColour : (Color?)null;
        }

        /// <summary>One byte per channel, red lowest. 0 means the volume's colour. NB: must match UnpackColour in PostProcessOutline.shader</summary>
        private static uint PackColour(Color? colour)
        {
            if (!colour.HasValue)
                return 0u;

            Color32 colour32 = colour.Value;
            uint alpha = (uint)Mathf.Max(colour32.a, 1); // 0 alpha is how the shader knows there's no colour
            return colour32.r | ((uint)colour32.g << 8) | ((uint)colour32.b << 16) | (alpha << 24);
        }

        private static void SetPackedColour(Renderer renderer, uint packedColour)
        {
            if (renderer is MeshRenderer meshRenderer)
                meshRenderer.SetShaderUserValue(packedColour);
            else if (renderer is SkinnedMeshRenderer skinnedMeshRenderer)
                skinnedMeshRenderer.SetShaderUserValue(packedColour);
        }


        private void OnEnable()
        {
            m_IsEnabled = true;
            Refresh();
        }

        private void OnDisable()
        {
            m_IsEnabled = false;
            Refresh();
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            if (Application.isPlaying && m_IsEnabled)
                Refresh();
        }
#endif
    }
}
