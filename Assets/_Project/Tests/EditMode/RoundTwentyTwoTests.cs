using NUnit.Framework;
using SoothingStack.Gameplay;

namespace SoothingStack.Tests
{
    /// <summary>Playtest round 22: once every face is open, every 6 landed blocks the camera glides to the lowest stack.</summary>
    public class RoundTwentyTwoTests
    {
        [Test]
        public void EverySixLandings_TheCameraMovesOn()
        {
            Assert.AreEqual(6, MonolithGame.GlideToLowestEvery);
            Assert.IsFalse(MonolithGame.ShouldGlideToLowest(0, 6));
            for (int n = 1; n < 6; n++) Assert.IsFalse(MonolithGame.ShouldGlideToLowest(n, 6), n.ToString());
            Assert.IsTrue(MonolithGame.ShouldGlideToLowest(6, 6));
            Assert.IsFalse(MonolithGame.ShouldGlideToLowest(7, 6));
            Assert.IsTrue(MonolithGame.ShouldGlideToLowest(12, 6));
            Assert.IsFalse(MonolithGame.ShouldGlideToLowest(6, 0), "0 turns it off");
        }

        [Test]
        public void ItGoesToTheShortestStack()
        {
            Assert.AreEqual(4, MonolithGame.LowestStack(new[] { 5, 4, 6, 3, 2, 7 }, n => 0));
            Assert.AreEqual(0, MonolithGame.LowestStack(new[] { 1, 4, 6, 3, 2, 7 }, n => 0));
        }

        [Test]
        public void EqualStacks_AreChosenAtRandom()
        {
            int[] level = { 3, 3, 3, 3, 3, 3 };
            for (int pick = 0; pick < 6; pick++)
                Assert.AreEqual(pick, MonolithGame.LowestStack(level, n => { Assert.AreEqual(6, n, "all six tie"); return pick; }));
            // Only the tied-lowest stacks are candidates.
            int[] some = { 4, 2, 5, 2, 9, 2 };
            Assert.AreEqual(1, MonolithGame.LowestStack(some, n => 0));
            Assert.AreEqual(3, MonolithGame.LowestStack(some, n => 1));
            Assert.AreEqual(5, MonolithGame.LowestStack(some, n => { Assert.AreEqual(3, n); return 2; }));
        }
    }
}
