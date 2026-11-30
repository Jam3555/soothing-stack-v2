using NUnit.Framework;
using SoothingStack.Core;
using SoothingStack.Fx;
using SoothingStack.Gameplay;
using UnityEngine;

namespace SoothingStack.Tests
{
    public class RoundSevenTests
    {
        // ---------- Glow placement ----------

        [Test]
        public void Glow_AlwaysPlaysAtTheCentreOfTheFacePlane()
        {
            Vector3 a = MonolithGame.GlowAnchor(0.5f);
            Vector3 b = MonolithGame.GlowAnchor(7.5f);
            Assert.AreEqual(0f, a.x);
            Assert.AreEqual(0f, a.z);
            Assert.AreEqual(0f, b.x);
            Assert.AreEqual(0f, b.z);
            Assert.Greater(b.y, a.y, "higher stacks glow higher up the same column");
        }

        [TestCase(30f)]
        [TestCase(-45f)]
        [TestCase(60f)]
        [TestCase(90f)]
        public void Glow_EveryPatternComesToRestAligned(float spin)
        {
            // GlowBurst turns by the full spin as it shines; it must end at the same angle as the face.
            float settled = SacredGeometryFx.StartYaw(spin) + spin;
            Assert.AreEqual(0f, settled, 1e-4f);
        }

        // ---------- Glow colour ----------

        [Test]
        public void Glow_IsWhiteAtTheBottom()
        {
            Color c = BlockPalette.Glow(0);
            Assert.AreEqual(1f, c.r, 1e-3f);
            Assert.AreEqual(1f, c.g, 1e-3f);
            Assert.AreEqual(1f, c.b, 1e-3f);
        }

        [Test]
        public void Glow_MovesTowardPurpleAsTheStackRises()
        {
            float lastS = -1f;
            for (int layer = 0; layer <= BlockPalette.GlowLayers + 10; layer += 5)
            {
                Color.RGBToHSV(BlockPalette.Glow(layer), out float h, out float s, out float v);
                Assert.GreaterOrEqual(s, lastS, $"layer {layer} should be at least as purple as the one below");
                Assert.AreEqual(1f, v, 1e-3f, "stays bright for the bloom");
                if (s > 0.05f) Assert.That(h, Is.InRange(0.72f, 0.82f), "purple, not another hue");
                lastS = s;
            }
            Color.RGBToHSV(BlockPalette.Glow(BlockPalette.GlowLayers), out _, out float top, out _);
            Assert.AreEqual(BlockPalette.GlowTopSaturation, top, 1e-3f);
        }

        // ---------- Zen miss prompt ----------

        [Test]
        public void Zen_OffersAFreshStart_AfterFiveMissesInARow()
        {
            Assert.IsFalse(MonolithGame.ShouldOfferRestart(4, 5));
            Assert.IsTrue(MonolithGame.ShouldOfferRestart(5, 5));
            Assert.IsFalse(MonolithGame.ShouldOfferRestart(50, 0), "0 turns the prompt off");
        }
    }
}
