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
        public void DawnTerrace_FaceColours_ComeFromItsSky()
        {
            var style = EnvironmentPresets.For(CoreShape.Cube);
            BlockPalette.UseSkyArc(style.blockHueStart, style.blockHueSpan);
            for (int f = 0; f < CubeFaces.Count; f++)
            {
                float h = BlockPalette.FaceHues[f];
                // Periwinkle (0.62) round through violet and rose to apricot (0.1): never green, teal or yellow.
                bool inArc = h >= 0.6f || h <= 0.11f;
                Assert.IsTrue(inArc, $"face {f} hue {h:0.00} sits in the dawn sky's colours");
            }
        }

        [Test]
        public void FaceColours_StayDistinct()
        {
            for (int a = 0; a < CubeFaces.Count; a++)
            for (int b = a + 1; b < CubeFaces.Count; b++)
            {
                float d = Mathf.Abs(Mathf.DeltaAngle(BlockPalette.FaceHues[a] * 360f, BlockPalette.FaceHues[b] * 360f));
                Assert.Greater(d, 30f, $"faces {a} and {b}");
            }
        }

        [Test]
        public void EveryEnvironment_HasItsOwnBlockArc()
        {
            foreach (CoreShape shape in System.Enum.GetValues(typeof(CoreShape)))
                Assert.Greater(EnvironmentPresets.For(shape).blockHueSpan, 0.2f, shape.ToString());
        }
    }
}
