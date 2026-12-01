using UnityEngine;

namespace SoothingStack.Core
{
    /// <summary>
    /// Block colours, following v1's height behaviour: each face starts in its own hue (taken from the environment's
    /// sky, so the monolith belongs to its world), then as a stack climbs the hue flows on, the colour pales toward
    /// white, and the bricks glow more and more until the top of a tall stack blooms (v1: emission 0 to 3x).
    /// </summary>
    public static class BlockPalette
    {
        /// <summary>The default arc (Dawn Terrace): one warm family, peach through apricot, amber and honey to soft gold,
        /// the complement of the lavender sky, so blocks and sky work together instead of competing (playtest round 19).</summary>
        public const float DefaultHueStart = 0.025f;
        public const float DefaultHueSpan = 0.12f;
        /// <summary>Which step along the arc each face takes, interleaved so neighbouring faces differ clearly.</summary>
        static readonly int[] FaceOrder = { 0, 3, 1, 4, 2, 5 };

        /// <summary>Hue per face (Top, Front, Right, Back, Left, Bottom), set from the environment by <see cref="UseSkyArc"/>.</summary>
        public static readonly float[] FaceHues = new float[6];

        static BlockPalette() => UseSkyArc(DefaultHueStart, DefaultHueSpan);

        /// <summary>Spreads the six face hues along an arc of the colour wheel that sits in the environment's sky.</summary>
        public static void UseSkyArc(float hueStart, float hueSpan)
        {
            if (hueSpan <= 0.01f)
            {
                hueStart = DefaultHueStart;
                hueSpan = DefaultHueSpan;
            }
            for (int i = 0; i < FaceHues.Length; i++)
                FaceHues[i] = Mathf.Repeat(hueStart + hueSpan * FaceOrder[i] / (FaceHues.Length - 1f), 1f);
        }

        /// <summary>Layers over which a stack goes from its face's colour to glowing white. Every block is a
        /// visible step from the one below (v1 moved a fifth of the way to its next colour per block).</summary>
        public const int GradientLayers = 24;
        /// <summary>How far the hue flows on as a stack climbs (v1 cycled the whole wheel; here it stays in the sky's palette).</summary>
        public const float HueDrift = 0.03f;

        // The face's colour at the base, rising to white (v1: saturation 1 to 0, value 0.5 to 1). Subtle: a warm wash.
        public const float BottomSaturation = 0.42f;
        public const float TopSaturation = 0.02f;
        public const float BottomValue = 0.92f;
        public const float TopValue = 1f;

        /// <summary>Inner glow of a brick at the base and at the top of the gradient (v1: emission 0.01 to 3).</summary>
        public const float BottomGlow = 0f;
        public const float TopGlow = 2.2f;

        /// <summary>How much a brick glows at <paramref name="layer"/>: none at the base, building to a bloom at the top.</summary>
        public static float BrickGlow(int layer) => Mathf.Lerp(BottomGlow, TopGlow, Height(layer));

        /// <summary>0 at a face's first layer, 1 at GradientLayers and beyond.</summary>
        public static float Height(int layer) => Mathf.Clamp01(layer / (float)(GradientLayers - 1));

        public static float Hue(int face, int layer) => Mathf.Repeat(FaceHues[face] + HueDrift * Height(layer), 1f);

        /// <summary>The colour of the brick at <paramref name="layer"/> on <paramref name="face"/>.</summary>
        public static Color Block(int face, int layer)
        {
            float t = Height(layer);
            // Even steps, so every block reads as one clear step paler than the one below.
            float e = t;
            return Color.HSVToRGB(Hue(face, layer), Mathf.Lerp(BottomSaturation, TopSaturation, e), Mathf.Lerp(BottomValue, TopValue, e));
        }

        /// <summary>An unlocked face's plate: its hue at full richness, a touch deeper than its first brick.</summary>
        public static Color Plate(int face) => Color.HSVToRGB(FaceHues[face], 0.55f, 0.7f);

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

        /// <summary>A face that is not unlocked yet: pale, barely tinted gel (never dark or industrial).</summary>
        public static Color Locked(int face) => Color.HSVToRGB(FaceHues[face], 0.1f, 0.78f);
    }
}
