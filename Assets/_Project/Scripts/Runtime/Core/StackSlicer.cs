namespace SoothingStack.Core
{
    /// <summary>A 1D extent along the slide axis: centre and size.</summary>
    public readonly struct AxisSpan
    {
        public readonly float Center;
        public readonly float Size;

        public AxisSpan(float center, float size)
        {
            Center = center;
            Size = size;
        }

        public float Min => Center - Size * 0.5f;
        public float Max => Center + Size * 0.5f;

        public static AxisSpan FromMinMax(float min, float max) => new AxisSpan((min + max) * 0.5f, max - min);

        public override string ToString() => $"[{Min:0.###}..{Max:0.###}]";
    }

    public enum DropKind
    {
        /// <summary>No overlap with the layer below.</summary>
        Miss,
        /// <summary>Within the perfect window: snaps to the layer below, nothing is cut.</summary>
        Perfect,
        /// <summary>Partial overlap: the overhang is cut off.</summary>
        Chop
    }

    public readonly struct DropResult
    {
        public readonly DropKind Kind;
        /// <summary>The part that stays on the stack (undefined for Miss).</summary>
        public readonly AxisSpan Placed;
        /// <summary>The cut-off part (only meaningful when HasOverhang).</summary>
        public readonly AxisSpan Overhang;
        public readonly bool HasOverhang;
        /// <summary>Signed distance of the dropped block's centre from the base centre.</summary>
        public readonly float Offset;

        public DropResult(DropKind kind, AxisSpan placed, AxisSpan overhang, bool hasOverhang, float offset)
        {
            Kind = kind;
            Placed = placed;
            Overhang = overhang;
            HasOverhang = hasOverhang;
            Offset = offset;
        }
    }

    /// <summary>
    /// Pure stacking maths for one slide axis. No Unity objects, so it is unit-testable and reusable
    /// on every face of the future faceted core.
    /// </summary>
    public static class StackSlicer
    {
        /// <summary>Pieces thinner than this are treated as dust, not debris.</summary>
        public const float MinPieceSize = 0.02f;

        public static DropResult Resolve(AxisSpan baseSpan, AxisSpan moving, float perfectWindow)
        {
            float offset = moving.Center - baseSpan.Center;
            float absOffset = offset < 0 ? -offset : offset;
            float touchLimit = (baseSpan.Size + moving.Size) * 0.5f;

            float overlapMin = moving.Min > baseSpan.Min ? moving.Min : baseSpan.Min;
            float overlapMax = moving.Max < baseSpan.Max ? moving.Max : baseSpan.Max;

            if (absOffset >= touchLimit || overlapMax - overlapMin < MinPieceSize)
            {
                return new DropResult(DropKind.Miss, default, default, false, offset);
            }

            if (absOffset <= perfectWindow)
            {
                var snapped = new AxisSpan(baseSpan.Center, moving.Size);
                return new DropResult(DropKind.Perfect, snapped, default, false, offset);
            }

            AxisSpan placed = AxisSpan.FromMinMax(overlapMin, overlapMax);
            AxisSpan overhang = offset > 0
                ? AxisSpan.FromMinMax(overlapMax, moving.Max)
                : AxisSpan.FromMinMax(moving.Min, overlapMin);
            bool hasOverhang = overhang.Size >= MinPieceSize;

            return new DropResult(DropKind.Chop, placed, overhang, hasOverhang, offset);
        }

        /// <summary>
        /// Perfect window that narrows slightly with height (ruling B7). Never below <paramref name="minWindow"/>.
        /// </summary>
        public static float PerfectWindowFor(int blockCount, float startWindow, float minWindow, int blocksToMinimum)
        {
            if (blocksToMinimum <= 0) return minWindow;
            float t = blockCount <= 0 ? 0f : (blockCount >= blocksToMinimum ? 1f : (float)blockCount / blocksToMinimum);
            return startWindow + (minWindow - startWindow) * t;
        }
    }
}
