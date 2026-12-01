using System;
using UnityEngine;

namespace SoothingStack.Atmosphere
{
    /// <summary>The shape of the monolith's core. Each has its own environment (only the cube is playable so far).</summary>
    public enum CoreShape
    {
        Cube,
        HexagonalPrism,
        TriangularPrism,
        Octahedron
    }

    /// <summary>A three-colour vertical sky gradient: overhead, at the horizon, and below.</summary>
    [Serializable]
    public struct SkyPalette
    {
        public Color top;
        public Color horizon;
        public Color bottom;

        public SkyPalette(Color top, Color horizon, Color bottom)
        {
            this.top = top;
            this.horizon = horizon;
            this.bottom = bottom;
        }

        public static SkyPalette Lerp(SkyPalette a, SkyPalette b, float t) => new SkyPalette(
            Color.Lerp(a.top, b.top, t), Color.Lerp(a.horizon, b.horizon, t), Color.Lerp(a.bottom, b.bottom, t));
    }

    /// <summary>
    /// Everything that sets the mood around one core shape: a soft gradient sky that drifts from <see cref="start"/>
    /// to <see cref="grown"/> as the monolith grows, a sun glow, gentle haze bands, matching fog and ambient light,
    /// and the tone of the core itself.
    /// </summary>
    [Serializable]
    public class EnvironmentStyle
    {
        public string name = "Untitled";
        public SkyPalette start;
        public SkyPalette grown;
        [Tooltip("Direction the soft sun glow sits in (world space, pointing toward the glow).")]
        public Vector3 sunDirection = new Vector3(-0.4f, 0.25f, 0.85f);
        public Color sunColour = Color.white;
        [Range(0f, 2f)] public float sunStrength = 0.6f;
        [Range(0f, 1f)] public float hazeBands = 0.25f;
        [Range(0f, 0.05f)] public float fogDensity = 0.012f;
        public Color coreColour = new Color(0.5f, 0.5f, 0.55f);
        public Color keyLight = new Color(1f, 0.96f, 0.9f);
        [Tooltip("Block colours: the arc of the colour wheel the six faces are spread along, chosen from this sky.")]
        [Range(0f, 1f)] public float blockHueStart = 0.62f;
        [Range(0f, 1f)] public float blockHueSpan = 0.48f;

        /// <summary>The sky at a growth of 0 (fresh run) to 1 (a tall monolith).</summary>
        public SkyPalette SkyAt(float growth) => SkyPalette.Lerp(start, grown, Mathf.Clamp01(growth));

        /// <summary>Fog follows the horizon so distant pieces melt into the sky.</summary>
        public Color FogAt(float growth) => SkyAt(growth).horizon;
    }

    static class BlockPaletteDefaults
    {
        public const float HueStart = SoothingStack.Core.BlockPalette.DefaultHueStart;
        public const float HueSpan = SoothingStack.Core.BlockPalette.DefaultHueSpan;
    }

    /// <summary>Built-in presets, one per core shape. Scene building copies them into editable assets.</summary>
    public static class EnvironmentPresets
    {
        static Color C(float r, float g, float b) => new Color(r, g, b);

        public static EnvironmentStyle For(CoreShape shape)
        {
            switch (shape)
            {
                case CoreShape.HexagonalPrism:
                    // Desert dusk: apricot horizon under a dusty teal sky, warm sandstone core.
                    return new EnvironmentStyle
                    {
                        name = "Desert Dusk",
                        start = new SkyPalette(C(0.55f, 0.74f, 0.78f), C(0.99f, 0.84f, 0.66f), C(0.76f, 0.56f, 0.5f)),
                        grown = new SkyPalette(C(0.3f, 0.42f, 0.55f), C(0.98f, 0.66f, 0.5f), C(0.46f, 0.32f, 0.38f)),
                        sunDirection = new Vector3(0.6f, 0.12f, 0.8f),
                        sunColour = C(1f, 0.82f, 0.6f),
                        sunStrength = 0.9f,
                        hazeBands = 0.35f,
                        fogDensity = 0.014f,
                        coreColour = C(0.62f, 0.52f, 0.46f),
                        keyLight = C(1f, 0.9f, 0.78f),
                        // Teal sky round through blue and violet to rose, coral and apricot.
                        blockHueStart = 0.5f,
                        blockHueSpan = 0.58f
                    };
                case CoreShape.TriangularPrism:
                    // Sea mist: pale mint and sea-glass, cool grey-green core.
                    return new EnvironmentStyle
                    {
                        name = "Sea Mist",
                        start = new SkyPalette(C(0.66f, 0.84f, 0.86f), C(0.9f, 0.95f, 0.9f), C(0.56f, 0.7f, 0.72f)),
                        grown = new SkyPalette(C(0.36f, 0.56f, 0.64f), C(0.8f, 0.9f, 0.86f), C(0.3f, 0.42f, 0.48f)),
                        sunDirection = new Vector3(-0.7f, 0.35f, 0.6f),
                        sunColour = C(0.95f, 1f, 0.96f),
                        sunStrength = 0.45f,
                        hazeBands = 0.5f,
                        fogDensity = 0.02f,
                        coreColour = C(0.46f, 0.54f, 0.54f),
                        keyLight = C(0.94f, 0.98f, 1f),
                        // Mint, sea-glass and aqua into soft blue.
                        blockHueStart = 0.28f,
                        blockHueSpan = 0.36f
                    };
                case CoreShape.Octahedron:
                    // Night bloom: deep indigo to violet with a moon-white glow, dark slate core.
                    return new EnvironmentStyle
                    {
                        name = "Night Bloom",
                        start = new SkyPalette(C(0.2f, 0.2f, 0.4f), C(0.56f, 0.46f, 0.7f), C(0.14f, 0.12f, 0.24f)),
                        grown = new SkyPalette(C(0.08f, 0.1f, 0.24f), C(0.42f, 0.34f, 0.62f), C(0.06f, 0.05f, 0.14f)),
                        sunDirection = new Vector3(0.2f, 0.55f, 0.8f),
                        sunColour = C(0.9f, 0.92f, 1f),
                        sunStrength = 0.7f,
                        hazeBands = 0.2f,
                        fogDensity = 0.01f,
                        coreColour = C(0.3f, 0.3f, 0.4f),
                        keyLight = C(0.82f, 0.84f, 1f),
                        // Moonlit cyan through indigo and violet to orchid.
                        blockHueStart = 0.52f,
                        blockHueSpan = 0.42f
                    };
                default:
                    // Cube, "Dawn Terrace": lavender sky, peach horizon, dusty rose below, soft dove-grey core.
                    // As the monolith grows the sky deepens toward twilight.
                    return new EnvironmentStyle
                    {
                        name = "Dawn Terrace",
                        start = new SkyPalette(C(0.6f, 0.64f, 0.86f), C(0.98f, 0.83f, 0.76f), C(0.62f, 0.5f, 0.62f)),
                        grown = new SkyPalette(C(0.3f, 0.32f, 0.58f), C(0.94f, 0.68f, 0.68f), C(0.3f, 0.24f, 0.4f)),
                        sunDirection = new Vector3(-0.45f, 0.2f, 0.87f),
                        sunColour = C(1f, 0.9f, 0.8f),
                        sunStrength = 0.65f,
                        hazeBands = 0.3f,
                        fogDensity = 0.012f,
                        coreColour = C(0.52f, 0.5f, 0.58f),
                        keyLight = C(1f, 0.95f, 0.9f),
                        // The dawn sky's own colours: periwinkle, lavender, orchid, rose, coral, apricot.
                        blockHueStart = BlockPaletteDefaults.HueStart,
                        blockHueSpan = BlockPaletteDefaults.HueSpan
                    };
            }
        }
    }
}
