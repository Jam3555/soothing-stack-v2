using NUnit.Framework;
using SoothingStack.Atmosphere;
using SoothingStack.Core;
using UnityEngine;

namespace SoothingStack.Tests
{
    public class RoundFourteenTests
    {
        [TearDown]
        public void Restore() => BlockPalette.UseLevel(0);

        [Test]
        public void Bricks_GlowMoreAsTheStackRises_LikeV1()
        {
            Assert.AreEqual(0f, BlockPalette.BrickGlow(0), 1e-4f, "no glow at the base");
            for (int layer = 1; layer <= BlockPalette.GradientLayers; layer++)
                Assert.Greater(BlockPalette.BrickGlow(layer), BlockPalette.BrickGlow(layer - 1) - 1e-5f);
            Assert.Greater(BlockPalette.BrickGlow(BlockPalette.GradientLayers), 1.5f, "the top of a tall stack blooms");
        }
    }
}
