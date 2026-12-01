using UnityEngine;

namespace SoothingStack.Core
{
    /// <summary>
    /// The six faces of the central cube, in core-local space, in unlock order.
    /// Each face has a frame whose local +Y is the face normal, so stacking maths on any face is the same
    /// as on the top face. Pure maths so it can be unit-tested.
    /// </summary>
    public static class CubeFaces
    {
        public const int Count = 6;

        public static readonly string[] Names = { "Top", "Front", "Right", "Back", "Left", "Bottom" };

        static readonly Vector3[] normals =
        {
            Vector3.up, Vector3.back, Vector3.right, Vector3.forward, Vector3.left, Vector3.down
        };

        static readonly Quaternion[] frames =
        {
            Quaternion.identity,
            Quaternion.Euler(-90f, 0f, 0f),
            Quaternion.Euler(0f, 0f, -90f),
            Quaternion.Euler(90f, 0f, 0f),
            Quaternion.Euler(0f, 0f, 90f),
            Quaternion.Euler(180f, 0f, 0f)
        };

        static Quaternion[] snaps;

        /// <summary>Outward normal of a face in core-local space.</summary>
        public static Vector3 Normal(int face) => normals[face];

        /// <summary>Local rotation of a face's frame: maps local +Y to the face normal.</summary>
        public static Quaternion Frame(int face) => frames[face];

        /// <summary>The 24 core rotations that put one face flat on top with its edges on the world axes.</summary>
        public static Quaternion[] SnapRotations
        {
            get
            {
                if (snaps == null)
                {
                    snaps = new Quaternion[24];
                    int i = 0;
                    for (int f = 0; f < Count; f++)
                        for (int k = 0; k < 4; k++)
                            snaps[i++] = Quaternion.AngleAxis(90f * k, Vector3.up) * Quaternion.Inverse(frames[f]);
                }
                return snaps;
            }
        }

        /// <summary>Nearest face-up, axis-aligned rotation (the magnetic snap on release).</summary>
        public static Quaternion Snap(Quaternion rotation)
        {
            Quaternion best = Quaternion.identity;
            float bestAngle = float.MaxValue;
            foreach (var q in SnapRotations)
            {
                float a = Quaternion.Angle(rotation, q);
                if (a < bestAngle)
                {
                    bestAngle = a;
                    best = q;
                }
            }
            return best;
        }

        /// <summary>The face pointing most nearly straight up for a given core rotation.</summary>
        public static int FaceUp(Quaternion coreRotation)
        {
            int best = 0;
            float bestDot = float.MinValue;
            for (int i = 0; i < Count; i++)
            {
                float d = Vector3.Dot(coreRotation * normals[i], Vector3.up);
                if (d > bestDot)
                {
                    bestDot = d;
                    best = i;
                }
            }
            return best;
        }

        /// <summary>How much the top of the screen counts, next to facing the viewer, when choosing the face in play.</summary>
        public const float TopLean = 0.35f;
        /// <summary>How clearly another face must win before play moves to it (stops flicker mid-orbit).</summary>
        public const float Stickiness = 0.12f;

        /// <summary>
        /// The face in play: the one most turned toward the viewer, leaning toward the top of the screen. From the
        /// usual view above the cube that is the face on top; orbit down to the side (or turn the cube) and a side
        /// face takes over. <paramref name="current"/> keeps play until another face is clearly better.
        /// </summary>
        public static int PresentedFace(Quaternion coreRotation, Vector3 toCamera, Vector3 cameraUp, int current = -1)
            => PresentedFace(coreRotation, toCamera, cameraUp, current, null);

        /// <summary>
        /// As above, choosing only among faces where <paramref name="open"/> is true (null = all). A locked face
        /// never takes play: orbit past it and you keep stacking on the best open face, with gravity toward it.
        /// </summary>
        public static int PresentedFace(Quaternion coreRotation, Vector3 toCamera, Vector3 cameraUp, int current, System.Func<int, bool> open)
        {
            int best = -1;
            float bestScore = float.MinValue, currentScore = float.MinValue;
            if (current >= 0 && current < Count && open != null && !open(current)) current = -1;
            for (int i = 0; i < Count; i++)
            {
                if (open != null && !open(i)) continue;
                Vector3 n = coreRotation * normals[i];
                float score = Vector3.Dot(n, toCamera) + TopLean * Vector3.Dot(n, cameraUp);
                if (score > bestScore)
                {
                    bestScore = score;
                    best = i;
                }
                if (i == current) currentScore = score;
            }
            if (best < 0) return current >= 0 ? current : 0;
            return current >= 0 && current < Count && currentScore >= bestScore - Stickiness ? current : best;
        }

        /// <summary>One face to start, one more every <paramref name="every"/> solid stacks, plus debug unlocks.</summary>
        public static int UnlockedFaces(int placedBlocks, int every, int extraUnlocks)
        {
            int earned = every > 0 ? placedBlocks / every : 0;
            return Mathf.Clamp(1 + earned + extraUnlocks, 1, Count);
        }
    }
}
