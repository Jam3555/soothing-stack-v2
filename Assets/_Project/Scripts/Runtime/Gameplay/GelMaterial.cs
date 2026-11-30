using UnityEngine;
using UnityEngine.Rendering;

namespace SoothingStack.Gameplay
{
    /// <summary>
    /// Switches a SoothingStack/Gel material between its two looks: solid bricks (opaque, with a faint rock
    /// texture and the soft glowing rim) and the clear, glowing core.
    /// </summary>
    public static class GelMaterial
    {
        public const string ShaderName = "SoothingStack/Gel";
        /// <summary>How much of the rock texture shows on a brick: present but very dim.</summary>
        public const float BrickRock = 0.3f;

        public static void SetOpaque(Material m, float rock = BrickRock)
        {
            m.SetOverrideTag("RenderType", "Opaque");
            m.SetFloat("_SrcBlend", (float)BlendMode.One);
            m.SetFloat("_DstBlend", (float)BlendMode.Zero);
            m.SetFloat("_Opacity", 1f);
            m.SetFloat("_EdgeOpacity", 1f);
            m.SetFloat("_Cloud", rock);
            m.renderQueue = (int)RenderQueue.Geometry;
        }

        public static void SetTranslucent(Material m, float opacity, float edgeOpacity = 0.92f)
        {
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_Opacity", opacity);
            m.SetFloat("_EdgeOpacity", edgeOpacity);
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        public static bool IsOpaque(Material m) => m.renderQueue < (int)RenderQueue.AlphaTest + 50 && m.GetFloat("_DstBlend") == (float)BlendMode.Zero;
    }
}
