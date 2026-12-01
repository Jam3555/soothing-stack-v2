using NUnit.Framework;
using SoothingStack.Atmosphere;
using SoothingStack.Core;
using SoothingStack.Gameplay;
using UnityEngine;

namespace SoothingStack.Tests
{
    /// <summary>Playtest round 21: James's six gradients, one per level, every face sharing it, each under a complementary sky.</summary>
    public class RoundTwentyOneTests
    {
        [TearDown]
        public void Restore() => BlockPalette.UseLevel(0);

        [Test]
        public void SixLevels_EachWithAComplementarySky()
        {
            Assert.AreEqual(6, BlockPalette.Levels.Length);
            Assert.AreEqual(BlockPalette.Levels.Length, LevelSkies.Count);
            for (int level = 0; level < BlockPalette.Levels.Length; level++)
            {
                var sky = LevelSkies.Start(level);
                Color.RGBToHSV(sky.top, out float skyHue, out _, out _);
                float apart = Mathf.Abs(Mathf.DeltaAngle(BlockPalette.Levels[level].keyHue * 360f, skyHue * 360f));
                Assert.GreaterOrEqual(apart, 120f, $"level {level + 1}: the sky sits across the wheel from the blocks");
                Color.RGBToHSV(sky.horizon, out _, out float s, out float v);
                Assert.GreaterOrEqual(v, 0.8f, "a soft, light horizon: dreamy, not heavy");
                Assert.LessOrEqual(s, 0.3f);
            }
        }

        [Test]
        public void KeyHue_IsReallyInTheGradient()
        {
            foreach (var level in BlockPalette.Levels)
            {
                float best = 360f;
                foreach (var c in level.stops)
                {
                    Color.RGBToHSV(c, out float h, out _, out _);
                    best = Mathf.Min(best, Mathf.Abs(Mathf.DeltaAngle(h * 360f, level.keyHue * 360f)));
                }
                Assert.Less(best, 25f, level.name);
            }
        }

        [Test]
        public void EveryFace_SharesTheLevelsGradient()
        {
            for (int level = 0; level < BlockPalette.Levels.Length; level++)
            {
                BlockPalette.UseLevel(level);
                for (int layer = 0; layer < 30; layer += 3)
                for (int face = 1; face < CubeFaces.Count; face++)
                    Assert.AreEqual(BlockPalette.Block(0, layer), BlockPalette.Block(face, layer), $"level {level + 1} face {face}");
            }
        }

        [Test]
        public void Stacks_ClimbTheWholeGradient_FromTheDeepEndToTheLight_OneVisibleStepAtATime()
        {
            for (int level = 0; level < BlockPalette.Levels.Length; level++)
            {
                BlockPalette.UseLevel(level);
                var stops = BlockPalette.Levels[level].stops;
                Assert.AreEqual(stops[stops.Length - 1], BlockPalette.Block(0, 0), "the deep end at the base");
                Assert.AreEqual(stops[0], BlockPalette.Block(0, BlockPalette.GradientLayers - 1), "the light end at the top");
                Assert.AreEqual(stops[0], BlockPalette.Block(0, 200), "and it holds there");
                for (int layer = 0; layer < BlockPalette.GradientLayers - 1; layer++)
                {
                    Color a = BlockPalette.Block(0, layer), b = BlockPalette.Block(0, layer + 1);
                    float step = new Vector3(a.r - b.r, a.g - b.g, a.b - b.b).magnitude;
                    Assert.Greater(step, 0.015f, $"level {level + 1} layer {layer}: a step you can see");
                }
                Assert.Greater(BlockPalette.Block(0, BlockPalette.GradientLayers).grayscale, BlockPalette.Block(0, 0).grayscale,
                    "brighter at the top, where the bricks glow most");
            }
        }

        [Test]
        public void NewGames_RotateThroughTheLevels_StartingAtLevelOne()
        {
            Assert.AreEqual(0, BlockPalette.ForRun(0), "the first game is level 1");
            for (int run = 0; run < 20; run++)
                Assert.AreEqual(run % 6, BlockPalette.ForRun(run));
        }

        [Test]
        public void EachLevel_KeepsTheShapesWorld_ButTakesItsOwnSky()
        {
            var cube = EnvironmentPresets.For(CoreShape.Cube);
            var a = LevelSkies.Apply(cube, 0);
            var b = LevelSkies.Apply(cube, 1);
            Assert.AreNotSame(cube, a, "the preset itself is left alone");
            Assert.AreEqual(cube.fogDensity, a.fogDensity);
            Assert.AreEqual(cube.sunDirection, a.sunDirection);
            Assert.AreNotEqual(a.start.top, b.start.top);
            Assert.Less(b.grown.top.maxColorComponent, b.start.top.maxColorComponent, "deepens toward twilight as it grows");
        }

        [Test]
        public void FaceGlow_AndLockedFaces_FollowTheLevel()
        {
            BlockPalette.UseLevel(2);
            Assert.AreEqual(BlockPalette.Block(0, 0), BlockPalette.Plate(3));
            Color.RGBToHSV(BlockPalette.Locked(4), out _, out _, out float v);
            Assert.GreaterOrEqual(v, 0.7f, "locked faces stay pale gel");
        }
    }
}
