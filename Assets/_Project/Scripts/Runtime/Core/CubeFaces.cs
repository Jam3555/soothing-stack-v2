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

        /// <summary>One face to start, one more every <paramref name="every"/> solid stacks, plus debug unlocks.</summary>
        public static int UnlockedFaces(int placedBlocks, int every, int extraUnlocks)
        {
            int earned = every > 0 ? placedBlocks / every : 0;
            return Mathf.Clamp(1 + earned + extraUnlocks, 1, Count);
        }
    }
}
