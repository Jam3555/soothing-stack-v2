using NUnit.Framework;
using SoothingStack.Audio;
using SoothingStack.Core;

namespace SoothingStack.Tests
{
    /// <summary>
    /// Enforces the audio separation rule: chimes only for success, never for break/chop/miss.
    /// </summary>
    public class AudioSeparationTests
    {
        [TestCase(0)]
        [TestCase(3)]
        [TestCase(6)]
        public void Chop_PlaysBreak_NeverAChime(int streak)
        {
            var plan = CuePlanner.ForDrop(DropKind.Chop, streak, 3);
            Assert.IsEmpty(plan.Success);
            CollectionAssert.AreEqual(new[] { MaterialCue.ChopBreak }, plan.Material);
        }

        [Test]
        public void Miss_IsSilentAtTheTap_AndNeverAChime()
        {
            // The falling block's collisions make the stone sounds (DebrisPiece), like v1.
            var plan = CuePlanner.ForDrop(DropKind.Miss, 0, 3);
            Assert.IsEmpty(plan.Success);
            Assert.IsEmpty(plan.Material);
        }

        [Test]
        public void Perfect_PlaysChime_AndNoBreak()
        {
            var plan = CuePlanner.ForDrop(DropKind.Perfect, 1, 3);
            CollectionAssert.AreEqual(new[] { SuccessCue.PerfectChime }, plan.Success);
            Assert.IsEmpty(plan.Material);
        }

        [Test]
        public void ThirdPerfectInARow_AddsComboChime()
        {
            CollectionAssert.Contains(CuePlanner.ForDrop(DropKind.Perfect, 3, 3).Success, SuccessCue.ComboChime);
            CollectionAssert.DoesNotContain(CuePlanner.ForDrop(DropKind.Perfect, 2, 3).Success, SuccessCue.ComboChime);
        }

        [Test]
        public void ComboChime_EveryThirdPerfect_LikeV1()
        {
            for (int streak = 1; streak <= 12; streak++)
            {
                bool combo = CuePlanner.ForDrop(DropKind.Perfect, streak, 3).Success.Contains(SuccessCue.ComboChime);
                Assert.AreEqual(streak % 3 == 0, combo, $"streak {streak}");
            }
        }

        [Test]
        public void ComboChime_GivesWayToAMilestoneOnTheSameBlock()
        {
            var plan = CuePlanner.ForDrop(DropKind.Perfect, 3, 3, milestoneBlock: true);
            CollectionAssert.AreEqual(new[] { SuccessCue.PerfectChime }, plan.Success);
        }

        [Test]
        public void Milestones_AreSuccessOnly_WithSuperEverySixty()
        {
            var normal = CuePlanner.ForMilestone(15, 60);
            Assert.IsEmpty(normal.Material);
            CollectionAssert.AreEqual(new[] { SuccessCue.MilestoneChime }, normal.Success);

            var super = CuePlanner.ForMilestone(60, 60);
            Assert.IsEmpty(super.Material);
            CollectionAssert.AreEqual(new[] { SuccessCue.SuperMilestoneChime }, super.Success);
        }

        [Test]
        public void EveryDropKind_ProducesNoSuccessCueUnlessPerfect()
        {
            foreach (DropKind kind in System.Enum.GetValues(typeof(DropKind)))
            {
                if (kind == DropKind.Perfect) continue;
                for (int streak = 0; streak < 10; streak++)
                    Assert.IsEmpty(CuePlanner.ForDrop(kind, streak, 3).Success, $"{kind} streak {streak}");
            }
        }
    }
}
