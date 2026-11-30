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
        public void Glow_HoldsFullBright_ThenFadesToNothing()
        {
            float total = SacredGeometryFx.PerfectSeconds;
            Assert.AreEqual(0f, GlowEnvelope.Alpha(0f, total));
            Assert.AreEqual(1f, GlowEnvelope.Alpha(total * 0.3f, total));
            float mid = GlowEnvelope.Alpha(total * 0.7f, total);
            Assert.That(mid, Is.InRange(0.05f, 0.95f));
            Assert.AreEqual(0f, GlowEnvelope.Alpha(total, total));
        }

        [Test]
        public void Glow_LingersWithTheChimes()
        {
            // Perfect chime ~3 s; CeleChime and SuperCeleChime ring 11-15 s.
            Assert.GreaterOrEqual(SacredGeometryFx.PerfectSeconds, 3f);
            Assert.Greater(SacredGeometryFx.ComboSeconds, SacredGeometryFx.PerfectSeconds);
            Assert.Greater(SacredGeometryFx.MilestoneSeconds, SacredGeometryFx.ComboSeconds);
            Assert.Greater(SacredGeometryFx.SuperSeconds, SacredGeometryFx.MilestoneSeconds);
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
