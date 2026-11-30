using System.Collections.Generic;
using SoothingStack.Core;

namespace SoothingStack.Audio
{
    /// <summary>
    /// Chimes and harmonic layers. ONLY for positive/success events (audio separation rule).
    /// </summary>
    public enum SuccessCue
    {
        PerfectChime,
        ComboChime,
        MilestoneChime,
        SuperMilestoneChime,
        ZoneMatchChime,
        UnlockChime
    }

    /// <summary>
    /// Brick/stone sounds for chops and collisions. Never harmonic.
    /// </summary>
    public enum MaterialCue
    {
        ChopBreak,
        DebrisImpact
    }

    public sealed class CuePlan
    {
        public readonly List<SuccessCue> Success = new List<SuccessCue>();
        public readonly List<MaterialCue> Material = new List<MaterialCue>();
    }

    /// <summary>
    /// Decides which sounds an event makes. This is the single place that enforces the
    /// audio separation rule: chop and miss outcomes never get a SuccessCue.
    /// A missed block makes no sound at the tap; it falls under gravity and its collisions
    /// make the stone impact sounds (DebrisPiece), like v1.
    /// </summary>
    public static class CuePlanner
    {
        /// <param name="perfectStreak">Streak count AFTER this drop.</param>
        /// <param name="milestoneBlock">This block completes a 15/60 milestone. As in v1, the milestone
        /// celebration takes precedence, so the combo chime is skipped on that block.</param>
        public static CuePlan ForDrop(DropKind kind, int perfectStreak, int comboEvery, bool milestoneBlock = false)
        {
            var plan = new CuePlan();
            switch (kind)
            {
                case DropKind.Perfect:
                    plan.Success.Add(SuccessCue.PerfectChime);
                    if (!milestoneBlock && comboEvery > 0 && perfectStreak > 0 && perfectStreak % comboEvery == 0)
                        plan.Success.Add(SuccessCue.ComboChime);
                    break;

                case DropKind.Chop:
                    plan.Material.Add(MaterialCue.ChopBreak);
                    break;

                case DropKind.Miss:
                    break;
            }
            return plan;
        }

        /// <summary>
        /// Stack milestone. A separate success event, played after the landing,
        /// so it is never layered on top of a chop.
        /// </summary>
        public static CuePlan ForMilestone(int blockCount, int superEvery)
        {
            var plan = new CuePlan();
            bool super = superEvery > 0 && blockCount > 0 && blockCount % superEvery == 0;
            plan.Success.Add(super ? SuccessCue.SuperMilestoneChime : SuccessCue.MilestoneChime);
            return plan;
        }
    }
}
