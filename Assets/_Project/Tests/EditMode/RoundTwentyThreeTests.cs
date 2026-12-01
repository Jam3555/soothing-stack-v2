using NUnit.Framework;
using SoothingStack.Core;
using SoothingStack.Gameplay;
using UnityEngine;

namespace SoothingStack.Tests
{
    /// <summary>Playtest round 23: towers complete at 12 blocks, six complete towers finish the level.</summary>
    public class RoundTwentyThreeTests
    {
        [TearDown]
        public void Restore() => BlockPalette.UseLevel(0);

        [Test]
        public void ATower_IsTwelveBlocks_AndClimbsTheWholeGradient()
        {
            Assert.AreEqual(12, MonolithGame.TowerHeight);
            Assert.AreEqual(BlockPalette.GradientLayers, MonolithGame.TowerHeight);
            Assert.IsFalse(MonolithGame.IsTowerComplete(11));
            Assert.IsTrue(MonolithGame.IsTowerComplete(12));
            var stops = BlockPalette.Levels[0].stops;
            Assert.AreEqual(stops[stops.Length - 1], BlockPalette.Block(0, 0), "first block: the deep end");
            Assert.AreEqual(stops[0], BlockPalette.Block(0, MonolithGame.TowerHeight - 1), "twelfth block: the light end");
            Assert.AreEqual(BlockPalette.TopGlow, BlockPalette.BrickGlow(MonolithGame.TowerHeight - 1), 1e-4f, "and it glows most");
        }

        [Test]
        public void EveryBlock_IsABoldStep()
        {
            for (int level = 0; level < BlockPalette.Levels.Length; level++)
            {
                BlockPalette.UseLevel(level);
                for (int layer = 0; layer < MonolithGame.TowerHeight - 1; layer++)
                {
                    Color a = BlockPalette.Block(0, layer), b = BlockPalette.Block(0, layer + 1);
                    // 0.03: Ember Gold rises to yellow and falls back, so the two steps either side of its peak are the closest.
                    Assert.Greater(new Vector3(a.r - b.r, a.g - b.g, a.b - b.b).magnitude, 0.03f, $"level {level + 1} layer {layer}");
                }
            }
        }

        [Test]
        public void TheLevel_IsComplete_OnlyWhenAllSixTowersAre()
        {
            Assert.IsFalse(MonolithGame.IsLevelComplete(new[] { 12, 12, 12, 12, 12, 11 }));
            Assert.IsFalse(MonolithGame.IsLevelComplete(new[] { 12, 12, 12, 12, 12, 0 }));
            Assert.IsTrue(MonolithGame.IsLevelComplete(new[] { 12, 12, 12, 12, 12, 12 }));
            Assert.IsFalse(MonolithGame.IsLevelComplete(new int[0]));
        }

        [Test]
        public void TheGlideToTheLowest_SkipsFinishedTowers()
        {
            // Finished towers are passed in as unavailable (int.MaxValue).
            int[] counts = { int.MaxValue, 7, int.MaxValue, 5, 9, 5 };
            Assert.AreEqual(3, MonolithGame.LowestStack(counts, n => 0));
            Assert.AreEqual(5, MonolithGame.LowestStack(counts, n => 1));
        }
    }
}
