using UnityEngine;

namespace SoothingStack.Gameplay
{
    /// <summary>
    /// The "breathing beacon": a calm call-and-response. The face that wants the next block (and the brick on top of
    /// its stack) glows on a slow breath, and the player orbits round and answers it with a block. No timers, no
    /// flashing: the breath is a soft sine over several seconds. When that face is turned away from the player, a
    /// soft glow breathes at the edge of the screen on the side to orbit toward. Pure maths so it can be tested.
    /// </summary>
    public static class Beacon
    {
        /// <summary>One slow breath, in and out (seconds). Slower than a resting heartbeat: meditative, not urgent.</summary>
        public const float BreathSeconds = 3.6f;
        /// <summary>Extra inner glow on the top brick of the beacon face at the top of each breath.</summary>
        public const float TopPulse = 0.9f;
        /// <summary>The beacon face counts as hidden (and the edge cue shows) when it faces the camera less than this.</summary>
        public const float CueThreshold = 0.2f;
        /// <summary>Edge cue opacity at the bottom and top of a breath: always faint.</summary>
        public const float CueMinAlpha = 0.12f;
        public const float CueMaxAlpha = 0.38f;

        /// <summary>0 (out-breath) to 1 (in-breath), a smooth sine with period <see cref="BreathSeconds"/>.</summary>
        public static float Breath(float time) => 0.5f * (1f - Mathf.Cos(time * 2f * Mathf.PI / BreathSeconds));

        public static float CueAlpha(float breath) => Mathf.Lerp(CueMinAlpha, CueMaxAlpha, Mathf.Clamp01(breath));

        /// <summary>True when the beacon face (world normal) is turned away from the camera, so the player needs a hint to orbit.</summary>
        public static bool NeedsCue(Vector3 faceNormal, Vector3 toCamera) => Vector3.Dot(faceNormal.normalized, toCamera.normalized) < CueThreshold;

        /// <summary>
        /// Screen direction (y up) from the cube's centre toward the beacon face. <paramref name="facePointZ"/> is the
        /// view depth of a point out along the face's normal: behind the camera, the direction flips. Falls back to
        /// straight down when the face points directly away (any way round is as short).
        /// </summary>
        public static Vector2 ScreenDirection(Vector2 centre, Vector2 facePoint, float facePointZ)
        {
            Vector2 d = facePoint - centre;
            if (facePointZ < 0f) d = -d;
            return d.sqrMagnitude < 1e-4f ? Vector2.down : d.normalized;
        }

        /// <summary>Where the edge glow sits: from the screen centre along <paramref name="dir"/> (y up) to the screen edge, inset by <paramref name="margin"/>.</summary>
        public static Vector2 EdgePoint(Vector2 screenSize, Vector2 dir, float margin)
        {
            Vector2 half = screenSize * 0.5f;
            float tx = Mathf.Abs(dir.x) > 1e-5f ? (half.x - margin) / Mathf.Abs(dir.x) : float.MaxValue;
            float ty = Mathf.Abs(dir.y) > 1e-5f ? (half.y - margin) / Mathf.Abs(dir.y) : float.MaxValue;
            return half + dir * Mathf.Max(0f, Mathf.Min(tx, ty));
        }
    }
}
