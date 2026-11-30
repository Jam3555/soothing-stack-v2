using System.Collections.Generic;
using UnityEngine;

namespace SoothingStack.Fx
{
    public enum GlowPattern
    {
        /// <summary>Seven overlapping circles in a ring: the perfect drop.</summary>
        SeedOfLife,
        /// <summary>Seed of Life inside a six-pointed star and a double ring: every third perfect in a row.</summary>
        StarSeed,
        /// <summary>Thirteen circles joined by every line between their centres: stack milestones.</summary>
        Metatron
    }

    /// <summary>
    /// Builds original sacred geometry patterns as flat glowing line meshes, in the XZ plane, about one unit in radius.
    /// Everything is generated from maths, so there are no texture or third-party assets.
    /// </summary>
    public static class SacredGeometry
    {
        const int CircleSegments = 64;

        /// <summary>Centres of the Seed of Life: one in the middle and six around it, at distance r.</summary>
        public static Vector2[] SeedCentres(float r)
        {
            var pts = new Vector2[7];
            pts[0] = Vector2.zero;
            for (int i = 0; i < 6; i++) pts[i + 1] = Polar(r, i * 60f);
            return pts;
        }

        /// <summary>The 13 nodes of Metatron's Cube: centre, an inner hexagon at d, an outer hexagon at 2d.</summary>
        public static Vector2[] MetatronNodes(float d)
        {
            var pts = new Vector2[13];
            pts[0] = Vector2.zero;
            for (int i = 0; i < 6; i++)
            {
                pts[1 + i] = Polar(d, 90f + i * 60f);
                pts[7 + i] = Polar(2f * d, 90f + i * 60f);
            }
            return pts;
        }

        /// <summary>Every pair of nodes, joined once (78 lines for 13 nodes).</summary>
        public static List<(int, int)> AllPairs(int count)
        {
            var pairs = new List<(int, int)>();
            for (int a = 0; a < count; a++)
                for (int b = a + 1; b < count; b++)
                    pairs.Add((a, b));
            return pairs;
        }

        public static Mesh Build(GlowPattern pattern, float lineWidth)
        {
            var b = new StrokeBuilder(lineWidth);
            switch (pattern)
            {
                case GlowPattern.SeedOfLife:
                {
                    const float r = 0.5f;
                    foreach (var c in SeedCentres(r)) b.Circle(c, r);
                    b.Circle(Vector2.zero, 2f * r);
                    break;
                }
                case GlowPattern.StarSeed:
                {
                    const float r = 0.33f;
                    foreach (var c in SeedCentres(r)) b.Circle(c, r);
                    b.Circle(Vector2.zero, 2f * r);
                    // Two interlocking triangles touching the outer rings.
                    for (int t = 0; t < 2; t++)
                        for (int i = 0; i < 3; i++)
                            b.Line(Polar(0.9f, 90f + t * 180f + i * 120f), Polar(0.9f, 90f + t * 180f + (i + 1) * 120f));
                    b.Circle(Vector2.zero, 0.9f);
                    b.Circle(Vector2.zero, 1f);
                    break;
                }
                case GlowPattern.Metatron:
                {
                    const float d = 0.42f;
                    var nodes = MetatronNodes(d);
                    foreach (var n in nodes) b.Circle(n, d * 0.5f);
                    foreach (var (i, j) in AllPairs(nodes.Length)) b.Line(nodes[i], nodes[j]);
                    b.Circle(Vector2.zero, 2f * d + d * 0.5f);
                    break;
                }
            }
            var mesh = b.ToMesh();
            mesh.name = pattern.ToString();
            return mesh;
        }

        static Vector2 Polar(float r, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
        }

        /// <summary>Turns 2D strokes into thin flat quads lying in the XZ plane.</summary>
        sealed class StrokeBuilder
        {
            readonly float halfWidth;
            readonly List<Vector3> verts = new List<Vector3>();
            readonly List<int> tris = new List<int>();

            public StrokeBuilder(float width) => halfWidth = width * 0.5f;

            public void Circle(Vector2 centre, float radius)
            {
                for (int i = 0; i < CircleSegments; i++)
                {
                    // Overlap each segment slightly so the ring has no visible seams.
                    float a0 = (i - 0.1f) / CircleSegments * 360f;
                    float a1 = (i + 1.1f) / CircleSegments * 360f;
                    Line(centre + Polar(radius, a0), centre + Polar(radius, a1));
                }
            }

            public void Line(Vector2 a, Vector2 b)
            {
                Vector2 dir = b - a;
                if (dir.sqrMagnitude < 1e-8f) return;
                Vector2 n = new Vector2(-dir.y, dir.x).normalized * halfWidth;
                int start = verts.Count;
                verts.Add(new Vector3(a.x - n.x, 0f, a.y - n.y));
                verts.Add(new Vector3(a.x + n.x, 0f, a.y + n.y));
                verts.Add(new Vector3(b.x + n.x, 0f, b.y + n.y));
                verts.Add(new Vector3(b.x - n.x, 0f, b.y - n.y));
                tris.Add(start); tris.Add(start + 1); tris.Add(start + 2);
                tris.Add(start); tris.Add(start + 2); tris.Add(start + 3);
            }

            public Mesh ToMesh()
            {
                var mesh = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
                mesh.SetVertices(verts);
                var colors = new Color[verts.Count];
                for (int i = 0; i < colors.Length; i++) colors[i] = Color.white;
                mesh.SetColors(colors);
                mesh.SetTriangles(tris, 0);
                mesh.RecalculateBounds();
                return mesh;
            }
        }
    }
}
