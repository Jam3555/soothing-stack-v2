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
                    Assert.Greater(s0 - s1, 0.015f, $"face {face} layer {layer}: a step you can see");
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
        public void EachFace_HasARestingView_ThatIsTheDefaultViewCarriedOntoIt()
        {
            Vector3 home = CameraRig.RestDirectionFor(Quaternion.identity, -40f, 34f);
            for (int face = 0; face < CubeFaces.Count; face++)
            {
                Quaternion frame = CubeFaces.Frame(face);
                Vector3 dir = CameraRig.RestDirectionFor(frame, -40f, 34f);
                Vector3 up = CameraRig.RestUpFor(frame);
                Assert.AreEqual(Vector3.Angle(Vector3.up, home), Vector3.Angle(up, dir), 0.01f, "same elevation over its face as the default view");
                Assert.Less(Vector3.Distance(CubeFaces.Normal(face), up), 1e-4f, $"face {face} is 'up' on screen");
                // Even if play was on the top face, the new face takes over once the camera arrives.
                Quaternion look = Quaternion.LookRotation(-dir, up);
                int shown = CubeFaces.PresentedFace(Quaternion.identity, dir, look * Vector3.up, 0, null);
                Assert.AreEqual(face, shown, $"face {face}");
            }
        }

        [Test]
        public void Faster_EarlierFaces_MilestonesUnchanged()
        {
            Assert.AreEqual(1.2f, MonolithGame.SpeedBoost, 1e-4f);
            Assert.AreEqual(3, MonolithGame.DefaultFaceUnlockEvery);
            Assert.AreEqual(15, MonolithGame.DefaultMilestoneEvery);
            Assert.AreEqual(CubeFaces.Count, CubeFaces.UnlockedFaces(15, MonolithGame.DefaultFaceUnlockEvery, 0), "all six open by 15 blocks");
            Assert.AreEqual(2, CubeFaces.UnlockedFaces(3, MonolithGame.DefaultFaceUnlockEvery, 0), "the second face opens after 3");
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
