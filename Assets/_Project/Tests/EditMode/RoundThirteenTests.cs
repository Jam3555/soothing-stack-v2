using NUnit.Framework;
using SoothingStack.Core;
using SoothingStack.Fx;
using SoothingStack.Gameplay;
using UnityEngine;

namespace SoothingStack.Tests
{
    public class RoundThirteenTests
    {
        // ---------- stacks step from the face colour to white ----------

        [Test]
        public void EveryBlock_IsAVisibleStepPalerThanTheOneBelow()
        {
            for (int face = 0; face < CubeFaces.Count; face++)
            {
                for (int layer = 0; layer < BlockPalette.GradientLayers - 1; layer++)
                {
                    Color.RGBToHSV(BlockPalette.Block(face, layer), out _, out float s0, out _);
                    Color.RGBToHSV(BlockPalette.Block(face, layer + 1), out _, out float s1, out _);
                    Assert.Greater(s0 - s1, 0.025f, $"face {face} layer {layer}: a step you can see");
                }
                Color.RGBToHSV(BlockPalette.Block(face, 0), out _, out float bottom, out _);
                Color.RGBToHSV(BlockPalette.Block(face, BlockPalette.GradientLayers), out _, out float top, out float vTop);
                Assert.GreaterOrEqual(bottom, 0.4f, "starts at the face's colour");
                Assert.LessOrEqual(top, 0.05f, "reaches near white");
                Assert.GreaterOrEqual(vTop, 0.99f);
            }
        }

        // ---------- camera glides to a newly opened face ----------

        [Test]
        public void ViewFor_ANewSideFace_LooksStraightAtIt_AndPlayMovesThere()
        {
            for (int face = 0; face < CubeFaces.Count; face++)
            {
                Vector3 n = CubeFaces.Normal(face);
                Vector2 view = CameraRig.ViewFor(n, -40f, 34f);
                Vector3 camPos = CameraRig.Offset(view.x, view.y, 13f);
                Quaternion look = Quaternion.LookRotation(-camPos);
                // Even if play was on the top face, the new face takes over once the camera arrives.
                int shown = CubeFaces.PresentedFace(Quaternion.identity, camPos.normalized, look * Vector3.up, 0, null);
                Assert.AreEqual(face, shown, $"face {face}");
            }
        }

        // ---------- magic glow ----------

        [Test]
        public void Halo_IsASoftBlurOfTheLines()
        {
            const int size = 256;
            var cov = SacredGeometry.Coverage(GlowPattern.SeedOfLife, size, 0.045f);
            var halo = SacredGeometry.Halo(cov, size, 4, 5);
            Assert.AreEqual((size / 4) * (size / 4), halo.Length);
            float max = 0f;
            int lit = 0, litCore = 0;
            foreach (float h in halo) { max = Mathf.Max(max, h); if (h > 0.05f) lit++; }
            foreach (float c in cov) if (c > 0.05f) litCore++;
            Assert.AreEqual(1f, max, 1e-4f, "normalised");
            Assert.Greater(lit / (float)halo.Length, litCore / (float)cov.Length, "the glow spreads wider than the lines");
        }

        [Test]
        public void LineEdges_AreFeathered_NotHardCut()
        {
            const int size = 512;
            var cov = SacredGeometry.Coverage(GlowPattern.SeedOfLife, size, 0.045f);
            int soft = 0, full = 0;
            foreach (float c in cov)
            {
                if (c > 0.05f && c < 0.95f) soft++;
                else if (c >= 0.95f) full++;
            }
            Assert.Greater(soft, full * 0.5f, "a wide soft edge round every line");
        }

        [Test]
        public void Flourish_FlashesAndRingsOut_ThenIsGone()
        {
            Assert.Greater(MagicFlourish.FlashLevel(0.08f), 0.95f);
            Assert.AreEqual(0f, MagicFlourish.FlashLevel(MagicFlourish.FlashSeconds));
            Assert.Greater(MagicFlourish.RingScale(MagicFlourish.RingSeconds * 0.9f), MagicFlourish.RingScale(0.1f));
            Assert.AreEqual(0f, MagicFlourish.RingLevel(MagicFlourish.RingSeconds));
            Assert.Less(MagicFlourish.Lifetime, GlowEnvelope.MaxSettleSeconds, "the flourish is gone before the pattern settles");
        }
    }
}
