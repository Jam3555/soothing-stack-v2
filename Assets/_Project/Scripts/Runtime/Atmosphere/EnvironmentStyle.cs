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

        public EnvironmentStyle Clone() => (EnvironmentStyle)MemberwiseClone();

        /// <summary>The sky at a growth of 0 (fresh run) to 1 (a tall monolith).</summary>
        public SkyPalette SkyAt(float growth) => SkyPalette.Lerp(start, grown, Mathf.Clamp01(growth));

        /// <summary>Fog follows the horizon so distant pieces melt into the sky.</summary>
        public Color FogAt(float growth) => SkyAt(growth).horizon;
    }

    /// <summary>
    /// The sky for each of the block gradients (playtest round 21): a soft pastel sky set across the colour wheel
    /// from the gradient's key hue, so blocks and background complement each other instead of competing. As the
    /// monolith grows the sky deepens toward twilight in the same hue.
    /// </summary>
    public static class LevelSkies
    {
        static Color C(float r, float g, float b) => new Color(r, g, b);

        /// <summary>Overhead, horizon and below at the start of a game, one per BlockPalette level.</summary>
        static readonly SkyPalette[] Starts =
        {
            // Orchid Dawn (pink, magenta, plum): a mint and sea-green sky.
            new SkyPalette(C(0.52f, 0.78f, 0.74f), C(0.88f, 0.97f, 0.92f), C(0.46f, 0.64f, 0.62f)),
            // Ember Gold (red, orange, gold): a clear azure sky.
            new SkyPalette(C(0.50f, 0.66f, 0.92f), C(0.86f, 0.92f, 0.99f), C(0.42f, 0.50f, 0.74f)),
            // Meadow (lime, gold-green, forest): a lavender and mauve sky.
            new SkyPalette(C(0.62f, 0.52f, 0.82f), C(0.93f, 0.86f, 0.97f), C(0.50f, 0.42f, 0.64f)),
            // Lagoon Sunset (cyan, butter yellow, magenta): a periwinkle dusk.
            new SkyPalette(C(0.44f, 0.46f, 0.82f), C(0.84f, 0.84f, 0.98f), C(0.34f, 0.32f, 0.60f)),
            // Lilac Haze (indigo, lilac, plum): a pale champagne sky, leaning lime-gold.
            new SkyPalette(C(0.86f, 0.84f, 0.52f), C(0.98f, 0.97f, 0.82f), C(0.70f, 0.68f, 0.44f)),
            // Glacier (ice, sky blue, indigo): an apricot and peach dawn.
            new SkyPalette(C(0.96f, 0.70f, 0.50f), C(1.00f, 0.90f, 0.80f), C(0.82f, 0.56f, 0.50f)),
        };

        public static int Count => Starts.Length;

        public static SkyPalette Start(int level) => Starts[SoothingStack.Core.BlockPalette.ForRun(level)];

        /// <summary>The same sky deepened toward twilight, for a tall monolith.</summary>
        public static SkyPalette Grown(int level)
        {
            var s = Start(level);
            return new SkyPalette(Deepen(s.top, 0.6f), Deepen(s.horizon, 0.9f), Deepen(s.bottom, 0.55f));
        }

        static Color Deepen(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 1f);

        /// <summary><paramref name="baseStyle"/> (fog, haze, sun position) under this level's sky, sun and core tint.</summary>
        public static EnvironmentStyle Apply(EnvironmentStyle baseStyle, int level)
        {
            var s = baseStyle.Clone();
            s.start = Start(level);
            s.grown = Grown(level);
            s.sunColour = Color.Lerp(s.start.horizon, Color.white, 0.5f);
            // A quiet core, tinted by the sky so it sits in the same air without taking colour from the blocks.
            s.coreColour = Color.Lerp(s.start.horizon, new Color(0.5f, 0.5f, 0.54f), 0.6f);
            s.keyLight = Color.Lerp(Color.white, s.start.horizon, 0.2f);
            s.name = baseStyle.name + " / " + SoothingStack.Core.BlockPalette.Levels[SoothingStack.Core.BlockPalette.ForRun(level)].name;
            return s;
        }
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
                        keyLight = C(1f, 0.9f, 0.78f)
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
                        keyLight = C(0.94f, 0.98f, 1f)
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
                        keyLight = C(0.82f, 0.84f, 1f)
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
                        keyLight = C(1f, 0.95f, 0.9f)
                    };
            }
        }
    }
}
