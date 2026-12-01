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
            Assert.AreEqual(1f, GlowEnvelope.Alpha(1f, burst));
            Assert.That(GlowEnvelope.Alpha(burst, burst), Is.InRange(0.16f, 0.95f), "still fading at the old settle time");
            Assert.AreEqual(GlowEnvelope.GhostAlpha, GlowEnvelope.Alpha(burst + 3f, burst), 1e-4f, "fade-out 3 s longer (round 20)");
            Assert.AreEqual(0.15f, GlowEnvelope.GhostAlpha, 1e-4f, "the ghost rests at 15% opacity (round 20)");
            // Ruling R2: the ghost does not fade away.
            Assert.AreEqual(GlowEnvelope.GhostAlpha, GlowEnvelope.Alpha(burst + 600f, burst), 1e-4f);
        }

        [Test]
        public void Bloom_FadesMuchFasterThanTheLines()
        {
            const float peak = 4f;
            Assert.AreEqual(peak, GlowEnvelope.Boost(0.3f, peak), 1e-4f, "full bloom with the chime");
            Assert.Less(GlowEnvelope.Boost(1f, peak), peak);
            Assert.AreEqual(GlowEnvelope.NoBloomLevel, GlowEnvelope.Boost(GlowEnvelope.BloomEndSeconds, peak), 1e-4f);
            Assert.LessOrEqual(GlowEnvelope.NoBloomLevel, 0.5f, "below the bloom soft knee: zero bloom");
            Assert.LessOrEqual(GlowEnvelope.BloomEndSeconds, 2f);
            // When the bloom is gone the lines are still fully visible; they fade after.
            Assert.AreEqual(1f, GlowEnvelope.Alpha(GlowEnvelope.BloomEndSeconds, SacredGeometryFx.PerfectSeconds), 1e-4f);
            // The ghost never blooms.
            Assert.AreEqual(GlowEnvelope.NoBloomLevel, GlowEnvelope.Boost(600f, peak), 1e-4f);
        }

        [TestCase(10, 60, 0)]
        [TestCase(61, 60, 1)]
        [TestCase(75, 60, 15)]
        public void Ghosts_OnlyTheOldestPastTheCapRetire(int count, int cap, int expected)
        {
            Assert.AreEqual(expected, SacredGeometryFx.GhostsToRetire(count, cap));
        }

        [Test]
        public void Glow_GrowsWithTheEvent_ButSettlesWithinEightSeconds()
        {
            Assert.LessOrEqual(SacredGeometryFx.SuperSeconds + GlowEnvelope.FadeExtension, GlowEnvelope.MaxSettleSeconds);
            Assert.AreEqual(8f, GlowEnvelope.MaxSettleSeconds);
            foreach (float s in new[] { SacredGeometryFx.PerfectSeconds, SacredGeometryFx.SuperSeconds, 14f })
                Assert.AreEqual(GlowEnvelope.GhostAlpha, GlowEnvelope.Alpha(8f, s), 1e-4f, $"burst {s}s is a ghost by 8 s");
            Assert.GreaterOrEqual(SacredGeometryFx.PerfectSeconds, 3f);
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
