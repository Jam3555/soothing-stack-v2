using NUnit.Framework;
using SoothingStack.Core;

namespace SoothingStack.Tests
{
    public class StackSlicerTests
    {
        const float Window = 0.1f;
        static readonly AxisSpan Base = new AxisSpan(0f, 3f);

        [Test]
        public void WithinWindow_IsPerfect_AndSnapsToBaseCentre()
        {
            var r = StackSlicer.Resolve(Base, new AxisSpan(0.06f, 3f), Window);
            Assert.AreEqual(DropKind.Perfect, r.Kind);
            Assert.AreEqual(0f, r.Placed.Center, 1e-5f);
            Assert.AreEqual(3f, r.Placed.Size, 1e-5f);
            Assert.IsFalse(r.HasOverhang);
        }

        [Test]
        public void PartialOverlapRight_ChopsOverhangOnTheRight()
        {
            var r = StackSlicer.Resolve(Base, new AxisSpan(1f, 3f), Window);
            Assert.AreEqual(DropKind.Chop, r.Kind);
            Assert.AreEqual(2f, r.Placed.Size, 1e-5f);
            Assert.AreEqual(0.5f, r.Placed.Center, 1e-5f);
            Assert.IsTrue(r.HasOverhang);
            Assert.AreEqual(1f, r.Overhang.Size, 1e-5f);
            Assert.AreEqual(2f, r.Overhang.Center, 1e-5f);
        }

        [Test]
        public void PartialOverlapLeft_ChopsOverhangOnTheLeft()
        {
            var r = StackSlicer.Resolve(Base, new AxisSpan(-0.5f, 3f), Window);
            Assert.AreEqual(DropKind.Chop, r.Kind);
            Assert.AreEqual(2.5f, r.Placed.Size, 1e-5f);
            Assert.AreEqual(-0.25f, r.Placed.Center, 1e-5f);
            Assert.AreEqual(-1.75f, r.Overhang.Center, 1e-5f);
            Assert.AreEqual(0.5f, r.Overhang.Size, 1e-5f);
        }

        [Test]
        public void PlacedPlusOverhang_ConservesTheDroppedBlock()
        {
            var moving = new AxisSpan(0.73f, 2.4f);
            var r = StackSlicer.Resolve(Base, moving, Window);
            Assert.AreEqual(moving.Size, r.Placed.Size + r.Overhang.Size, 1e-5f);
        }

        [Test]
        public void NoOverlap_IsMiss()
        {
            Assert.AreEqual(DropKind.Miss, StackSlicer.Resolve(Base, new AxisSpan(3.2f, 3f), Window).Kind);
            Assert.AreEqual(DropKind.Miss, StackSlicer.Resolve(Base, new AxisSpan(-3f, 3f), Window).Kind);
        }

        [Test]
        public void SliverOverlap_ThinnerThanMinPiece_IsMiss()
        {
            var r = StackSlicer.Resolve(Base, new AxisSpan(2.99f, 3f), Window);
            Assert.AreEqual(DropKind.Miss, r.Kind);
        }

        [Test]
        public void PerfectWindow_NarrowsWithHeight_AndClampsAtMinimum()
        {
            Assert.AreEqual(0.14f, StackSlicer.PerfectWindowFor(0, 0.14f, 0.08f, 60), 1e-5f);
            Assert.AreEqual(0.11f, StackSlicer.PerfectWindowFor(30, 0.14f, 0.08f, 60), 1e-5f);
            Assert.AreEqual(0.08f, StackSlicer.PerfectWindowFor(60, 0.14f, 0.08f, 60), 1e-5f);
            Assert.AreEqual(0.08f, StackSlicer.PerfectWindowFor(500, 0.14f, 0.08f, 60), 1e-5f);
        }

        [Test]
        public void Structure_RoundTripsThroughJson()
        {
            var s = new MonolithStructure { layerHeight = 0.5f };
            s.layers.Add(new MonolithLayer { center = new UnityEngine.Vector2(0.2f, 0f), size = new UnityEngine.Vector2(2.5f, 3f), height = 0f, perfect = false });
            s.layers.Add(new MonolithLayer { center = new UnityEngine.Vector2(0.2f, 0f), size = new UnityEngine.Vector2(2.5f, 3f), height = 0.5f, perfect = true });
            var back = MonolithStructure.FromJson(s.ToJson());
            Assert.AreEqual(MonolithStructure.CurrentVersion, back.version);
            Assert.AreEqual(2, back.Count);
            Assert.IsTrue(back.Top.perfect);
            Assert.AreEqual(2.5f, back.Top.size.x, 1e-5f);
        }
    }
}
