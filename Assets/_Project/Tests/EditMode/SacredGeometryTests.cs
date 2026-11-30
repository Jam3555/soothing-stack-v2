using NUnit.Framework;
using SoothingStack.Fx;
using UnityEngine;

namespace SoothingStack.Tests
{
    public class SacredGeometryTests
    {
        [Test]
        public void SeedOfLife_HasSevenCentres_SixOnTheRing()
        {
            var c = SacredGeometry.SeedCentres(0.5f);
            Assert.AreEqual(7, c.Length);
            for (int i = 1; i < 7; i++) Assert.AreEqual(0.5f, c[i].magnitude, 1e-4f);
        }

        [Test]
        public void Metatron_HasThirteenNodes_AndSeventyEightLines()
        {
            Assert.AreEqual(13, SacredGeometry.MetatronNodes(1f).Length);
            Assert.AreEqual(78, SacredGeometry.AllPairs(13).Count);
        }

        [TestCase(GlowPattern.SeedOfLife)]
        [TestCase(GlowPattern.StarSeed)]
        [TestCase(GlowPattern.Metatron)]
        public void EveryPattern_BuildsAFlatMesh_AboutOneUnitAcross(GlowPattern p)
        {
            var mesh = SacredGeometry.Build(p, 0.02f);
            Assert.Greater(mesh.vertexCount, 0);
            Assert.Less(mesh.bounds.size.y, 1e-4f, "flat on the face");
            Assert.That(mesh.bounds.extents.x, Is.InRange(0.8f, 1.1f));
            Object.DestroyImmediate(mesh);
        }
    }
}
