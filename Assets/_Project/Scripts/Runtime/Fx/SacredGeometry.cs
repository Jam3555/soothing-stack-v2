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
    /// Builds original sacred geometry patterns, about one unit in radius, drawn into a texture shown on one flat quad in the XZ plane.
    /// Everything is generated from maths, so there are no texture or third-party assets.
    /// </summary>
    public static class SacredGeometry
    {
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

        /// <summary>Half-width of the square the pattern is drawn in, in pattern units (every pattern fits inside 1.05).</summary>
        public const float Extent = 1.1f;

        /// <summary>The strokes (circles and straight lines) that make up a pattern, about one unit in radius.</summary>
        public static StrokeSet Strokes(GlowPattern pattern)
        {
            var b = new StrokeSet();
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
            return b;
        }

        /// <summary>One flat quad in the XZ plane, Extent units from the centre each way, UV 0..1 across it.
        /// The pattern itself lives in a texture (see <see cref="Texture"/>): drawn as one surface, crossing and
        /// joining lines never add up into bright seams.</summary>
        public static Mesh Build(GlowPattern pattern, float lineWidth)
        {
            float e = Extent;
            var mesh = new Mesh { name = pattern.ToString() };
            mesh.SetVertices(new List<Vector3> { new Vector3(-e, 0f, -e), new Vector3(-e, 0f, e), new Vector3(e, 0f, e), new Vector3(e, 0f, -e) });
            mesh.SetUVs(0, new List<Vector2> { new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(1f, 0f) });
            mesh.SetColors(new List<Color> { Color.white, Color.white, Color.white, Color.white });
            mesh.SetTriangles(new[] { 0, 1, 2, 0, 2, 3 }, 0);
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>Line coverage (0..1) for every pixel of a size x size image of the pattern. Where strokes
        /// cross or join, the brightest one wins (never the sum), so the lines read as one clean drawing.</summary>
        public static float[] Coverage(GlowPattern pattern, int size, float lineWidth)
        {
            var cov = new float[size * size];
            float pxPerUnit = size / (2f * Extent);
            float half = Mathf.Max(0.75f, lineWidth * 0.5f * pxPerUnit);
            // Edges fade over the line's own half-width: a soft, luminous stroke rather than a cut.
            float feather = Mathf.Max(1f, half);
            foreach (var s in Strokes(pattern).Items)
            {
                if (s.isCircle) RasterCircle(cov, size, ToPx(s.a, pxPerUnit), s.radius * pxPerUnit, half, feather);
                else RasterLine(cov, size, ToPx(s.a, pxPerUnit), ToPx(s.b, pxPerUnit), half, feather);
            }
            return cov;
        }


        /// <summary>The pattern as a soft-edged single-channel texture with mipmaps.</summary>
        public static Texture2D Texture(GlowPattern pattern, int size, float lineWidth)
            => ToTexture(Coverage(pattern, size, lineWidth), size, pattern + "Glow");

        /// <summary>
        /// A blurred copy of the lines at a quarter of the size: the soft light that spills round them.
        /// Normalised so its brightest point is 1.
        /// </summary>
        public static float[] Halo(float[] coverage, int size, int down, int radius)
        {
            int n = size / down;
            var h = new float[n * n];
            float inv = 1f / (down * down);
            for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float sum = 0f;
                for (int yy = 0; yy < down; yy++)
                for (int xx = 0; xx < down; xx++)
                    sum += coverage[(y * down + yy) * size + x * down + xx];
                h[y * n + x] = sum * inv;
            }
            // Three box blurs each way make a near-Gaussian glow.
            var tmp = new float[n * n];
            for (int pass = 0; pass < 3; pass++)
            {
                BoxBlur(h, tmp, n, radius, horizontal: true);
                BoxBlur(tmp, h, n, radius, horizontal: false);
            }
            float max = 0f;
            foreach (float v in h) max = Mathf.Max(max, v);
            if (max > 0f) for (int i = 0; i < h.Length; i++) h[i] /= max;
            return h;
        }

        public static Texture2D HaloTexture(GlowPattern pattern, int size, float lineWidth, int down = 4, int radius = 5)
            => ToTexture(Halo(Coverage(pattern, size, lineWidth), size, down, radius), size / down, pattern + "Halo");

        /// <summary>A round sprite from a radial profile (0 at the centre, 1 at the edge): used for the flash,
        /// the shock ring and the sparkles.</summary>
        public static Texture2D Radial(int size, System.Func<float, float> profile, string name)
        {
            var v = new float[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f, dy = (y + 0.5f) / size * 2f - 1f;
                float r = Mathf.Sqrt(dx * dx + dy * dy);
                v[y * size + x] = r >= 1f ? 0f : Mathf.Clamp01(profile(r));
            }
            return ToTexture(v, size, name);
        }

        static void BoxBlur(float[] src, float[] dst, int n, int r, bool horizontal)
        {
            float inv = 1f / (2 * r + 1);
            for (int line = 0; line < n; line++)
            {
                float acc = 0f;
                for (int k = -r; k <= r; k++) acc += Sample(src, n, line, k, horizontal);
                for (int i = 0; i < n; i++)
                {
                    dst[horizontal ? line * n + i : i * n + line] = acc * inv;
                    acc += Sample(src, n, line, i + r + 1, horizontal) - Sample(src, n, line, i - r, horizontal);
                }
            }
        }

        static float Sample(float[] src, int n, int line, int i, bool horizontal)
        {
            if (i < 0 || i >= n) return 0f;
            return horizontal ? src[line * n + i] : src[i * n + line];
        }

        static Texture2D ToTexture(float[] cov, int size, string name)
        {
            var bytes = new byte[cov.Length];
            for (int i = 0; i < cov.Length; i++) bytes[i] = (byte)Mathf.RoundToInt(Mathf.Clamp01(cov[i]) * 255f);
            var tex = new Texture2D(size, size, TextureFormat.R8, true, true)
            {
                name = name,
                wrapMode = TextureWrapMode.Clamp,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 4
            };
            tex.SetPixelData(bytes, 0);
            tex.Apply(true, true);
            return tex;
        }

        static Vector2 ToPx(Vector2 p, float pxPerUnit) => new Vector2((p.x + Extent) * pxPerUnit, (p.y + Extent) * pxPerUnit);

        static void Put(float[] cov, int size, int x, int y, float d, float half, float feather)
        {
            if ((uint)x >= (uint)size || (uint)y >= (uint)size) return;
            // Full strength along the middle, easing to nothing over a few pixels at each edge.
            float c = Mathf.Clamp01((half - d) / feather + 0.5f);
            c = c * c * (3f - 2f * c);
            int i = y * size + x;
            if (c > cov[i]) cov[i] = c;
        }

        // Only the pixels in a thin band around each stroke are visited, so even Metatron's 78 lines build quickly.
        static void RasterCircle(float[] cov, int size, Vector2 c, float r, float half, float feather)
        {
            float outer = r + half + feather + 1f, inner = r - half - feather - 1f;
            int y0 = Mathf.FloorToInt(c.y - outer), y1 = Mathf.CeilToInt(c.y + outer);
            for (int y = y0; y <= y1; y++)
            {
                float dy = y + 0.5f - c.y;
                float xo = outer * outer - dy * dy;
                if (xo < 0f) continue;
                xo = Mathf.Sqrt(xo);
                float xi = inner > 0f && inner * inner > dy * dy ? Mathf.Sqrt(inner * inner - dy * dy) : 0f;
                for (int side = -1; side <= 1; side += 2)
                {
                    int a = Mathf.FloorToInt(c.x + side * xi);
                    int b = Mathf.CeilToInt(c.x + side * xo);
                    if (a > b) { int t = a; a = b; b = t; }
                    for (int x = a; x <= b; x++)
                    {
                        float dx = x + 0.5f - c.x;
                        float d = Mathf.Abs(Mathf.Sqrt(dx * dx + dy * dy) - r);
                        Put(cov, size, x, y, d, half, feather);
                    }
                }
            }
        }

        static void RasterLine(float[] cov, int size, Vector2 a, Vector2 b, float half, float feather)
        {
            Vector2 ab = b - a;
            float len2 = ab.sqrMagnitude;
            if (len2 < 1e-6f) return;
            float pad = half + feather + 1f;
            int y0 = Mathf.FloorToInt(Mathf.Min(a.y, b.y) - pad), y1 = Mathf.CeilToInt(Mathf.Max(a.y, b.y) + pad);
            float minX = Mathf.Min(a.x, b.x) - pad, maxX = Mathf.Max(a.x, b.x) + pad;
            for (int y = y0; y <= y1; y++)
            {
                float py = y + 0.5f;
                float x0 = minX, x1 = maxX;
                if (Mathf.Abs(ab.y) > 1e-4f)
                {
                    // Where the centreline crosses this row, widened by the stroke's horizontal reach.
                    float cx = a.x + (py - a.y) * ab.x / ab.y;
                    float reach = pad * Mathf.Sqrt(len2) / Mathf.Abs(ab.y);
                    x0 = Mathf.Max(x0, cx - reach);
                    x1 = Mathf.Min(x1, cx + reach);
                }
                for (int x = Mathf.FloorToInt(x0); x <= Mathf.CeilToInt(x1); x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, py);
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / len2);
                    float d = Vector2.Distance(p, a + ab * t);
                    Put(cov, size, x, y, d, half, feather);
                }
            }
        }

        static Vector2 Polar(float r, float degrees)
        {
            float a = degrees * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(a) * r, Mathf.Sin(a) * r);
        }

        /// <summary>A pattern as a list of strokes: circles and straight lines.</summary>
        public sealed class StrokeSet
        {
            public struct Stroke
            {
                public bool isCircle;
                public Vector2 a, b;
                public float radius;
            }

            public readonly List<Stroke> Items = new List<Stroke>();

            public void Circle(Vector2 centre, float radius) => Items.Add(new Stroke { isCircle = true, a = centre, radius = radius });

            public void Line(Vector2 a, Vector2 b) => Items.Add(new Stroke { a = a, b = b });
        }
    }
}
