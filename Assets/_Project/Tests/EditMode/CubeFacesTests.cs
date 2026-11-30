using NUnit.Framework;
using SoothingStack.Core;
using UnityEngine;

namespace SoothingStack.Tests
{
    public class CubeFacesTests
    {
        [Test]
        public void EachFrame_MapsLocalUpToItsNormal()
        {
            for (int f = 0; f < CubeFaces.Count; f++)
            {
                Vector3 n = CubeFaces.Frame(f) * Vector3.up;
                Assert.Less(Vector3.Distance(n, CubeFaces.Normal(f)), 1e-4f, CubeFaces.Names[f]);
            }
        }

        [Test]
        public void SnapRotations_AreTwentyFourDistinct_AndEachPutsAFaceUp()
        {
            var all = CubeFaces.SnapRotations;
            Assert.AreEqual(24, all.Length);
            for (int i = 0; i < all.Length; i++)
            {
                for (int j = i + 1; j < all.Length; j++)
                    Assert.Greater(Quaternion.Angle(all[i], all[j]), 1f, $"{i} vs {j}");

                int up = CubeFaces.FaceUp(all[i]);
                Assert.Greater(Vector3.Dot(all[i] * CubeFaces.Normal(up), Vector3.up), 0.999f);
            }
        }

        [Test]
        public void NewRun_StartsWithTopFaceUp()
        {
            Assert.AreEqual(0, CubeFaces.FaceUp(Quaternion.identity));
        }

        [Test]
        public void Snap_PullsASmallTiltBackFlat()
        {
            var tilted = Quaternion.Euler(12f, 20f, -8f);
            Assert.Less(Quaternion.Angle(CubeFaces.Snap(tilted), Quaternion.identity), 0.01f);
        }

        [Test]
        public void TippingTowardTheCamera_BringsTheFrontFaceUp()
        {
            // Tip about +X by most of a quarter turn: the -Z (front) face rises to the top.
            var tipped = Quaternion.AngleAxis(80f, Vector3.right);
            Assert.AreEqual(1, CubeFaces.FaceUp(CubeFaces.Snap(tipped)));
        }

        [Test]
        public void Snap_KeepsFaceEdgesOnTheWorldAxes()
        {
            var q = CubeFaces.Snap(Quaternion.Euler(30f, 47f, 61f));
            foreach (var axis in new[] { Vector3.right, Vector3.up, Vector3.forward })
            {
                Vector3 v = q * axis;
                float maxComponent = Mathf.Max(Mathf.Abs(v.x), Mathf.Abs(v.y), Mathf.Abs(v.z));
                Assert.Greater(maxComponent, 0.999f);
            }
        }

        [TestCase(0, 0, 1)]
        [TestCase(14, 0, 1)]
        [TestCase(15, 0, 2)]
        [TestCase(74, 0, 5)]
        [TestCase(75, 0, 6)]
        [TestCase(500, 0, 6)]
        [TestCase(0, 2, 3)]
        [TestCase(0, 9, 6)]
        public void Unlocks_OneFacePerFifteen_PlusDebug(int placed, int extra, int expected)
        {
            Assert.AreEqual(expected, CubeFaces.UnlockedFaces(placed, 15, extra));
        }
    }
}
