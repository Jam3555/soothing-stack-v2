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
        /// <summary>A whisper of surface relief from the rock normal map.</summary>
        public const float BrickRelief = 0.25f;
        /// <summary>Soft shade where a brick sits on the one below (cheap ambient occlusion, phones included).</summary>
        public const float BrickContactAO = 0.14f;

        public static void SetOpaque(Material m, float rock = BrickRock)
        {
            m.SetOverrideTag("RenderType", "Opaque");
            m.SetFloat("_SrcBlend", (float)BlendMode.One);
            m.SetFloat("_DstBlend", (float)BlendMode.Zero);
            m.SetFloat("_Opacity", 1f);
            m.SetFloat("_EdgeOpacity", 1f);
            m.SetFloat("_Cloud", rock);
            if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", m.GetTexture("_BumpMap") != null ? BrickRelief : 0f);
            if (m.HasProperty("_ContactAO")) m.SetFloat("_ContactAO", BrickContactAO);
            m.renderQueue = (int)RenderQueue.Geometry;
        }

        public static void SetTranslucent(Material m, float opacity, float edgeOpacity = 0.92f)
        {
            m.SetOverrideTag("RenderType", "Transparent");
            m.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_Opacity", opacity);
            m.SetFloat("_EdgeOpacity", edgeOpacity);
            // The clear core stays smooth: no relief or contact shade.
            if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", 0f);
            if (m.HasProperty("_ContactAO")) m.SetFloat("_ContactAO", 0f);
            m.renderQueue = (int)RenderQueue.Transparent;
        }

        /// <summary>The core's concrete: a little more visible than in the bricks, with faint relief, still clear and glowing.</summary>
        public const float CoreConcrete = 0.45f;
        public const float CoreRelief = 0.3f;

        /// <summary>A subtle concrete texture on the clear core (call after <see cref="SetTranslucent"/>).</summary>
        public static void SetCoreConcrete(Material m)
        {
            if (m.HasProperty("_Cloud")) m.SetFloat("_Cloud", CoreConcrete);
            if (m.HasProperty("_BumpScale")) m.SetFloat("_BumpScale", m.GetTexture("_BumpMap") != null ? CoreRelief : 0f);
        }

        public static bool IsOpaque(Material m) => m.renderQueue < (int)RenderQueue.AlphaTest + 50 && m.GetFloat("_DstBlend") == (float)BlendMode.Zero;
    }
}
