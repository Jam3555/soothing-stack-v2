using UnityEngine;

namespace SoothingStack.Core
{
    /// <summary>
    /// Soft pastel colours. Each face has its own hue, and its blocks wear that hue (a green face grows green bricks).
    /// Up a face's stack the colour follows v1's height gradient: richest at the bottom, then lighter, paler and
    /// brighter as it rises, with a gentle rainbow drift in hue.
    /// </summary>
    public static class BlockPalette
    {
        /// <summary>Hue per face: Top blue, Front peach, Right green, Back violet, Left butter, Bottom rose.</summary>
        public static readonly float[] FaceHues = { 0.58f, 0.07f, 0.36f, 0.80f, 0.14f, 0.95f };

        /// <summary>Layers over which a stack goes from its face's colour to near white. Like v1 (which moved a
        /// fifth of the way to the next colour per block), every block is a visible step from the one below.</summary>
        public const int GradientLayers = 12;
        /// <summary>Total hue drift over the gradient (just a hint).</summary>
        public const float HueDrift = 0.06f;

        // The face's colour at the base, rising in even steps to almost white (playtest round 13).
        public const float BottomSaturation = 0.45f;
        public const float TopSaturation = 0.03f;
        public const float BottomValue = 0.9f;
        public const float TopValue = 1f;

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
