namespace SoothingStack.Core
{
    /// <summary>
    /// The sliding block's pace, taken from v1 (F:\SoothingStack, GameplayController.BringNewBlock + BlockScript).
    /// v1's base block was 3 x 0.5 x 3, the same as one v2 cube face, so the numbers carry over directly.
    /// </summary>
    public static class SlideCadence
    {
        /// <summary>v1 defaultBlockSpeed (Main Scene): constant 1 unit per second, linear back and forth.</summary>
        public const float V1Speed = 1f;

        /// <summary>
        /// v1 travel: the block swings either side of the ORIGINAL base centre by 0.85 x base size plus half of
        /// its own size on that axis, so a shrinking block also travels a little less.
        /// </summary>
        public static float HalfRange(float baseSize, float blockSize) => baseSize * 0.85f + blockSize * 0.5f;
    }
}
