using NUnit.Framework;
using SoothingStack.Atmosphere;
using SoothingStack.Core;
using UnityEngine;

namespace SoothingStack.Tests
{
    public class RoundFourteenTests
    {
        [TearDown]
        public void Restore() => BlockPalette.UseSkyArc(BlockPalette.DefaultHueStart, BlockPalette.DefaultHueSpan);

        [Test]
        public void Bricks_GlowMoreAsTheStackRises_LikeV1()
        {
            Assert.AreEqual(0f, BlockPalette.BrickGlow(0), 1e-4f, "no glow at the base");
            for (int layer = 1; layer <= BlockPalette.GradientLayers; layer++)
                Assert.Greater(BlockPalette.BrickGlow(layer), BlockPalette.BrickGlow(layer - 1) - 1e-5f);
            Assert.Greater(BlockPalette.BrickGlow(BlockPalette.GradientLayers), 1.5f, "the top of a tall stack blooms");
        }

        [Test]
        public void DawnTerrace_FaceColours_AreOneWarmFamily_ComplementingTheSky()
        {
            var style = EnvironmentPresets.For(CoreShape.Cube);
            BlockPalette.UseSkyArc(style.blockHueStart, style.blockHueSpan);
            for (int f = 0; f < CubeFaces.Count; f++)
            {
                float h = BlockPalette.FaceHues[f];
                // Peach through amber to soft gold (about 10 to 52 degrees): no blues, greens or pinks.
                Assert.That(h, Is.InRange(0.02f, 0.16f), $"face {f} hue {h:0.00} is warm orange-gold");
                // ...the complement of the lavender sky overhead (about 230 to 260 degrees).
                Color.RGBToHSV(style.start.top, out float skyHue, out _, out _);
                float apart = Mathf.Abs(Mathf.DeltaAngle(h * 360f, skyHue * 360f));
                Assert.Greater(apart, 120f, $"face {f} sits across the wheel from the sky");
            }
        }

        [Test]
        public void FaceColours_StayDistinct()
        {
            for (int a = 0; a < CubeFaces.Count; a++)
            for (int b = a + 1; b < CubeFaces.Count; b++)
            {
                float d = Mathf.Abs(Mathf.DeltaAngle(BlockPalette.FaceHues[a] * 360f, BlockPalette.FaceHues[b] * 360f));
                Assert.Greater(d, 7f, $"faces {a} and {b}: related, but still told apart");
                Assert.Less(d, 50f, $"faces {a} and {b}: one family, nothing disparate");
            }
        }

        [Test]
        public void EveryEnvironment_HasItsOwnBlockArc()
        {
            foreach (CoreShape shape in System.Enum.GetValues(typeof(CoreShape)))
                Assert.Greater(EnvironmentPresets.For(shape).blockHueSpan, 0.1f, shape.ToString());
        }
    }
}
