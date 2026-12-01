using UnityEngine;

namespace SoothingStack.Core
{
    /// <summary>
    /// Block colours. Each game ("level") takes one of James's six gradients (playtest round 21), and every face
    /// shares it: no per-face colours. A stack climbs the gradient from its deep end at the base to its light end
    /// at <see cref="GradientLayers"/>, and the bricks glow more and more as they rise until the top of a tall
    /// stack blooms (v1: emission 0 to 3x). New games rotate through the gradients (see <see cref="ForRun"/>).
    /// </summary>
    public static class BlockPalette
    {
        /// <summary>One of James's gradients, as he drew it (left to right), with a short name.</summary>
        public readonly struct Level
        {
            public readonly string name;
            /// <summary>Stops, evenly spaced, left (light end) to right (deep end) as drawn.</summary>
            public readonly Color[] stops;
            /// <summary>The gradient's dominant hue (0-1); the sky is set across the colour wheel from it.</summary>
            public readonly float keyHue;

            public Level(string name, float keyHue, params Color[] stops)
            {
                this.name = name;
                this.keyHue = keyHue;
                this.stops = stops;
            }

            /// <summary>Colour at <paramref name="t"/>: 0 is the left of the drawing, 1 the right.</summary>
            public Color Sample(float t)
            {
                t = Mathf.Clamp01(t) * (stops.Length - 1);
                int i = Mathf.Min(Mathf.FloorToInt(t), stops.Length - 2);
                return Color.Lerp(stops[i], stops[i + 1], t - i);
            }
        }

        static Color C(float r, float g, float b) => new Color(r, g, b);

        /// <summary>James's six gradients, sampled from his reference at nine even stops. Level 1 is the cube.</summary>
        public static readonly Level[] Levels =
        {
            new Level("Orchid Dawn", 0.9f,
                C(0.996f, 0.867f, 0.706f), C(0.976f, 0.722f, 0.698f), C(0.953f, 0.569f, 0.722f), C(0.906f, 0.443f, 0.671f),
                C(0.847f, 0.353f, 0.631f), C(0.741f, 0.282f, 0.592f), C(0.639f, 0.224f, 0.584f), C(0.510f, 0.157f, 0.533f),
                C(0.361f, 0.161f, 0.463f)),
            new Level("Ember Gold", 0.1f,
                C(0.953f, 0.408f, 0.247f), C(0.945f, 0.522f, 0.278f), C(0.973f, 0.627f, 0.286f), C(0.980f, 0.722f, 0.282f),
                C(0.996f, 0.824f, 0.294f), C(0.949f, 0.631f, 0.271f), C(0.910f, 0.435f, 0.251f), C(0.871f, 0.231f, 0.243f),
                C(0.847f, 0.125f, 0.227f)),
            new Level("Meadow", 0.21f,
                C(0.800f, 0.894f, 0.690f), C(0.816f, 0.894f, 0.612f), C(0.851f, 0.906f, 0.533f), C(0.871f, 0.906f, 0.439f),
                C(0.906f, 0.914f, 0.353f), C(0.737f, 0.851f, 0.349f), C(0.549f, 0.757f, 0.310f), C(0.353f, 0.639f, 0.318f),
                C(0.176f, 0.490f, 0.282f)),
            new Level("Lagoon Sunset", 0.15f,
                C(0.416f, 0.796f, 0.871f), C(0.443f, 0.796f, 0.749f), C(0.561f, 0.812f, 0.667f), C(0.733f, 0.863f, 0.584f),
                C(0.949f, 0.914f, 0.455f), C(0.886f, 0.722f, 0.431f), C(0.757f, 0.482f, 0.451f), C(0.631f, 0.251f, 0.463f),
                C(0.482f, 0.157f, 0.471f)),
            new Level("Lilac Haze", 0.8f,
                C(0.322f, 0.349f, 0.655f), C(0.404f, 0.384f, 0.647f), C(0.549f, 0.471f, 0.718f), C(0.710f, 0.565f, 0.765f),
                C(0.855f, 0.671f, 0.812f), C(0.804f, 0.553f, 0.749f), C(0.675f, 0.376f, 0.631f), C(0.576f, 0.224f, 0.569f),
                C(0.455f, 0.169f, 0.486f)),
            new Level("Glacier", 0.6f,
                C(0.792f, 0.925f, 0.973f), C(0.675f, 0.831f, 0.933f), C(0.569f, 0.741f, 0.894f), C(0.471f, 0.651f, 0.843f),
                C(0.369f, 0.569f, 0.792f), C(0.302f, 0.431f, 0.710f), C(0.278f, 0.329f, 0.635f), C(0.267f, 0.212f, 0.557f),
                C(0.263f, 0.169f, 0.459f)),
        };

        /// <summary>The level a game plays in: game 0 is level 1, each new game moves to the next, round and round.</summary>
        public static int ForRun(int run) => ((run % Levels.Length) + Levels.Length) % Levels.Length;

        /// <summary>The level whose gradient the blocks use now.</summary>
        public static int Current { get; private set; }

        public static void UseLevel(int level) => Current = ForRun(level);

        /// <summary>
        /// Which end of the drawn gradient sits at the base of a stack. True: the deep (right-hand) end is at the
        /// base and stacks climb toward the light end, so the brightest, most glowing bricks are also the palest,
        /// as in v1. Flip to false to climb left to right as drawn.
        /// </summary>
        public const bool DeepEndAtBase = true;

        /// <summary>Layers over which a stack climbs the whole gradient: a full tower (playtest round 23), so its
        /// top block is the gradient's light end and every block is a clear step from the one below.</summary>
        public const int GradientLayers = 12;

        /// <summary>Inner glow of a brick at the base and at the top of the gradient (v1: emission 0.01 to 3).</summary>
        public const float BottomGlow = 0f;
        public const float TopGlow = 2.2f;

        /// <summary>How much a brick glows at <paramref name="layer"/>: none at the base, building to a bloom at the top.</summary>
        public static float BrickGlow(int layer) => Mathf.Lerp(BottomGlow, TopGlow, Height(layer));

        /// <summary>0 at a face's first layer, 1 at GradientLayers and beyond.</summary>
        public static float Height(int layer) => Mathf.Clamp01(layer / (float)(GradientLayers - 1));

        /// <summary>Colour <paramref name="height"/> (0 base, 1 top) of the way up a stack in <paramref name="level"/>.</summary>
        public static Color Along(int level, float height)
        {
            float h = Mathf.Clamp01(height);
            return Levels[ForRun(level)].Sample(DeepEndAtBase ? 1f - h : h);
        }

        /// <summary>The colour of the brick at <paramref name="layer"/>. Every face shares the level's gradient.</summary>
        public static Color Block(int face, int layer) => Along(Current, Height(layer));

        /// <summary>An unlocked face's glow: the gradient's base colour.</summary>
        public static Color Plate(int face) => Along(Current, 0f);

        /// <summary>A face that is not unlocked yet: pale, barely tinted gel (never dark or industrial).</summary>
        public static Color Locked(int face) => Color.Lerp(Along(Current, 0.5f), Color.white, 0.75f);

        /// <summary>Layers over which the sacred geometry glow goes from white to purple.</summary>
        public const int GlowLayers = 30;
        /// <summary>The purple the glow reaches high up a stack.</summary>
        public const float GlowHue = 0.77f;
        public const float GlowTopSaturation = 0.7f;

        /// <summary>Glow colour for a success at <paramref name="layer"/>: white at the bottom of a stack,
        /// moving through lavender toward purple as it rises (the same on every face).</summary>
        public static Color Glow(int layer)
        {
            float t = Mathf.Clamp01(layer / (float)GlowLayers);
            float e = t * t * (3f - 2f * t);
            return Color.HSVToRGB(GlowHue, GlowTopSaturation * e, 1f);
        }
    }
}
