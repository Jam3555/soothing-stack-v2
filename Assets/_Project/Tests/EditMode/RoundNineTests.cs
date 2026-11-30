using NUnit.Framework;
using SoothingStack.Core;
using SoothingStack.Fx;
using SoothingStack.Gameplay;
using UnityEngine;

namespace SoothingStack.Tests
{
    public class RoundNineTests
    {
        static int Presented(Quaternion cube, float yaw, float pitch, int current = -1)
        {
            Vector3 camPos = CameraRig.Offset(yaw, pitch, 13f);
            Quaternion look = Quaternion.LookRotation(-camPos);
            return CubeFaces.PresentedFace(cube, camPos.normalized, look * Vector3.up, current);
        }

        // ---------- Stacking on any face ----------

        [Test]
        public void DefaultView_PlaysTheTopFace()
        {
            float pitch = Mathf.Atan2(7.5f, 11f) * Mathf.Rad2Deg;
            Assert.AreEqual(0, Presented(Quaternion.identity, -40f, pitch));
        }

        [Test]
        public void OrbitingDownToTheSide_PlaysTheSideFaceYouAreLookingAt()
        {
            // Yaw 0 puts the camera on -Z, in front of the Front face (index 1).
            Assert.AreEqual(1, Presented(Quaternion.identity, 0f, 10f));
            Assert.AreEqual(1, Presented(Quaternion.identity, 0f, -30f), "from below too");
            // Round to the right-hand side (+X): the Right face.
            Assert.AreEqual(2, Presented(Quaternion.identity, -90f, 10f));
        }

        [Test]
        public void TurningTheCube_StillBringsAFaceIntoPlay()
        {
            float pitch = Mathf.Atan2(7.5f, 11f) * Mathf.Rad2Deg;
            for (int f = 0; f < CubeFaces.Count; f++)
            {
                // Turn the cube so face f points straight up.
                Quaternion up = Quaternion.Inverse(CubeFaces.Frame(f));
                Assert.AreEqual(f, Presented(up, -40f, pitch), $"face {f}");
            }
        }

        [Test]
        public void PlayDoesNotFlicker_NearTheBoundary()
        {
            // Around 22 degrees the front face only just beats the top: play stays where it is until it clearly wins.
            Assert.AreEqual(1, Presented(Quaternion.identity, 0f, 22f));
            Assert.AreEqual(0, Presented(Quaternion.identity, 0f, 22f, current: 0));
            Assert.AreEqual(1, Presented(Quaternion.identity, 0f, 5f, current: 0));
        }

        // ---------- Face glow ----------

        [Test]
        public void TargetFace_GlowsBrightest_OpenFacesSoftly_LockedNotAtAll()
        {
            for (float t = 0f; t < FaceHalo.BreathSeconds; t += 0.1f)
            {
                float target = FaceHalo.Level(true, true, t);
                Assert.Greater(target, 1f, "the target blooms");
                Assert.Greater(target, FaceHalo.Level(false, true, t) * 3f);
            }
            Assert.Less(FaceHalo.Level(false, true, 0f), 0.5f, "open faces glow without bloom");
            Assert.AreEqual(0f, FaceHalo.Level(true, false, 0f));
            Assert.AreEqual(0f, FaceHalo.Level(false, false, 0f));
        }

        [Test]
        public void FaceGlow_CoversTheWholePlate_WhichIsSlightlyWiderThanASlab()
        {
            var mesh = FaceHalo.Panel(1.5f * FaceHalo.PlateWidth);
            Assert.AreEqual(4, mesh.vertexCount, "one surface, no frame");
            Assert.AreEqual(2, mesh.triangles.Length / 3);
            Assert.Less(mesh.bounds.size.y, 1e-5f);
            Assert.AreEqual(1.5f * FaceHalo.PlateWidth, mesh.bounds.extents.x, 1e-4f);
            Assert.Greater(FaceHalo.PlateWidth, 1f, "the rim shows past a full slab");
            Assert.Less(FaceHalo.PlateWidth, 1.15f, "only slightly wider");
            Object.DestroyImmediate(mesh);
        }

        // ---------- Seamless geometry ----------

        [TestCase(GlowPattern.SeedOfLife)]
        [TestCase(GlowPattern.StarSeed)]
        [TestCase(GlowPattern.Metatron)]
        public void Pattern_IsOneDrawing_WithNoDoubledSeams(GlowPattern p)
        {
            const int size = 256;
            var cov = SacredGeometry.Coverage(p, size, 0.035f);
            float max = 0f;
            foreach (float c in cov) max = Mathf.Max(max, c);
            Assert.LessOrEqual(max, 1f, "crossings never add up");
            Assert.Greater(max, 0.99f);
            Assert.AreEqual(0f, cov[0], "corners are empty");
        }

        [Test]
        public void OuterRing_IsEvenAllTheWayRound()
        {
            const int size = 256;
            var cov = SacredGeometry.Coverage(GlowPattern.SeedOfLife, size, 0.035f);
            float ppu = size / (2f * SacredGeometry.Extent);
            for (int i = 0; i < 360; i += 3)
            {
                float a = i * Mathf.Deg2Rad;
                int x = Mathf.FloorToInt((Mathf.Cos(a) + SacredGeometry.Extent) * ppu);
                int y = Mathf.FloorToInt((Mathf.Sin(a) + SacredGeometry.Extent) * ppu);
                Assert.Greater(cov[y * size + x], 0.9f, $"gap at {i} degrees");
            }
        }

        // ---------- Lighter bricks ----------

        [Test]
        public void Bricks_AreLightAndSoft()
        {
            for (int face = 0; face < CubeFaces.Count; face++)
            {
                Color.RGBToHSV(BlockPalette.Block(face, 0), out _, out float s, out float v);
                Assert.LessOrEqual(s, 0.32f, "a wash of colour, not a heavy one");
                Assert.GreaterOrEqual(v, 0.9f, "light, not dark");
            }
        }
    }
}
