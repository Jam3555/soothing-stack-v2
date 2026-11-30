using NUnit.Framework;
using SoothingStack.Audio;
using SoothingStack.Core;
using SoothingStack.Fx;
using UnityEngine;

namespace SoothingStack.Tests
{
    public class CadenceAndFeelTests
    {
        [Test]
        public void SlideSpeed_MatchesV1()
        {
            Assert.AreEqual(1f, SlideCadence.V1Speed);
        }

        [TestCase(3f, 3f, 4.05f)]  // full-size block on a 3-unit face: v1's 2.55 + 1.5
        [TestCase(3f, 1f, 3.05f)]  // a narrowed block travels a little less
        public void SlideSpan_MatchesV1Formula(float baseSize, float blockSize, float expected)
        {
            Assert.AreEqual(expected, SlideCadence.HalfRange(baseSize, blockSize), 1e-4f);
        }

        [Test]
        public void AudioSources_HaveNoDoppler_SoCameraMovesCannotBendTheMusic()
        {
            var go = new GameObject("audio-test");
            try
            {
                var s = MonolithAudio.Configure(go.AddComponent<AudioSource>(), loop: true);
                Assert.AreEqual(0f, s.dopplerLevel);
                Assert.AreEqual(1f, s.pitch);
                Assert.AreEqual(0f, s.spatialBlend);
                Assert.IsTrue(s.loop);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Glow_HoldsFullBright_ThenLeavesAFaintGhost_ThatStays()
        {
            float burst = SacredGeometryFx.PerfectSeconds;
            Assert.AreEqual(0f, GlowEnvelope.Alpha(0f, burst));
            Assert.AreEqual(1f, GlowEnvelope.Alpha(burst * 0.4f, burst));
            Assert.That(GlowEnvelope.Alpha(burst * 0.75f, burst), Is.InRange(0.15f, 0.95f));
            Assert.AreEqual(GlowEnvelope.GhostAlpha, GlowEnvelope.Alpha(burst, burst), 1e-4f);
            Assert.That(GlowEnvelope.GhostAlpha, Is.InRange(0.05f, 0.25f));
            // Ruling R2: the ghost does not fade away.
            Assert.AreEqual(GlowEnvelope.GhostAlpha, GlowEnvelope.Alpha(burst + 600f, burst), 1e-4f);
        }

        [TestCase(10, 60, 0)]
        [TestCase(61, 60, 1)]
        [TestCase(75, 60, 15)]
        public void Ghosts_OnlyTheOldestPastTheCapRetire(int count, int cap, int expected)
        {
            Assert.AreEqual(expected, SacredGeometryFx.GhostsToRetire(count, cap));
        }

        [Test]
        public void Glow_LingersWithTheChimes()
        {
            // Perfect chime ~3 s; CeleChime and SuperCeleChime ring 11-15 s.
            Assert.GreaterOrEqual(SacredGeometryFx.PerfectSeconds, 4f);
            Assert.Greater(SacredGeometryFx.ComboSeconds, SacredGeometryFx.PerfectSeconds);
            Assert.Greater(SacredGeometryFx.MilestoneSeconds, SacredGeometryFx.ComboSeconds);
            Assert.Greater(SacredGeometryFx.SuperSeconds, SacredGeometryFx.MilestoneSeconds);
        }

        [Test]
        public void Glow_IsAFixedSize_LargerThanAFace()
        {
            // A face is 3 wide (half-width 1.5); the glow never shrinks with the block.
            Assert.GreaterOrEqual(SacredGeometryFx.PerfectRadius, 3f);
            Assert.Greater(SacredGeometryFx.ComboRadius, SacredGeometryFx.PerfectRadius);
            Assert.Greater(SacredGeometryFx.MilestoneRadius, SacredGeometryFx.ComboRadius);
            Assert.Greater(SacredGeometryFx.SuperRadius, SacredGeometryFx.MilestoneRadius);
        }

        [Test]
        public void Slider_SitsFlushOnTheStack_SoItRubs()
        {
            var go = new GameObject("game-test");
            try
            {
                var game = go.AddComponent<SoothingStack.Gameplay.MonolithGame>();
                var f = typeof(SoothingStack.Gameplay.MonolithGame).GetField("hoverHeight",
                    System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                Assert.AreEqual(0f, (float)f.GetValue(game));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void Glow_GrowthOpensThenDrifts()
        {
            Assert.AreEqual(0f, GlowEnvelope.Growth(0f), 1e-4f);
            Assert.AreEqual(0.85f, GlowEnvelope.Growth(0.33f), 1e-3f);
            Assert.AreEqual(1f, GlowEnvelope.Growth(1f), 1e-4f);
        }
    }
}
