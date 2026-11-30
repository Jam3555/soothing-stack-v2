using UnityEngine;

namespace SoothingStack.Core
{
    /// <summary>
    /// Original procedural concrete: soft tileable value noise for the cast surface, fine grain, and a scatter
    /// of small air pits. Pure maths (no third-party assets), so it is testable and the textures can be rebuilt any time.
    /// </summary>
    public static class ConcreteNoise
    {
        /// <summary>Surface height 0..1 at pixel (x, y) of a tileable <paramref name="size"/> square.</summary>
        public static float Height(int x, int y, int size, int seed)
        {
            float u = (float)x / size, v = (float)y / size;
            float h = 0f, amp = 0.5f, total = 0f;
            int cells = 4;
            for (int octave = 0; octave < 5; octave++)
            {
                h += amp * ValueNoise(u * cells, v * cells, cells, seed + octave * 101);
                total += amp;
                amp *= 0.5f;
                cells *= 2;
            }
            h /= total;

            // Air pits: small dimples on a tileable lattice.
            return Mathf.Clamp01(h - Pits(u, v, seed) * 0.45f);
        }

        /// <summary>Albedo brightness 0..1: mostly light stone, so the block colour shows through.</summary>
        public static float Albedo(int x, int y, int size, int seed)
        {
            float h = Height(x, y, size, seed);
            float grain = Hash(x, y, seed + 7) * 0.06f;
            return Mathf.Clamp01(0.8f + (h - 0.5f) * 0.28f + grain);
        }

        static float Pits(float u, float v, int seed)
        {
            const int grid = 24;
            float gx = u * grid, gy = v * grid;
            int cx = Mathf.FloorToInt(gx), cy = Mathf.FloorToInt(gy);
            float best = 0f;
            for (int oy = -1; oy <= 1; oy++)
            for (int ox = -1; ox <= 1; ox++)
            {
                int ix = cx + ox, iy = cy + oy;
                int wx = ((ix % grid) + grid) % grid, wy = ((iy % grid) + grid) % grid;
                if (Hash(wx, wy, seed + 31) > 0.22f) continue; // only some cells hold a pit
                float px = ix + 0.2f + 0.6f * Hash(wx, wy, seed + 41);
                float py = iy + 0.2f + 0.6f * Hash(wx, wy, seed + 53);
                float r = 0.08f + 0.14f * Hash(wx, wy, seed + 67);
                float d = Mathf.Sqrt((gx - px) * (gx - px) + (gy - py) * (gy - py));
                best = Mathf.Max(best, Mathf.Clamp01(1f - d / r));
            }
            return best * best;
        }

        static float ValueNoise(float x, float y, int period, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float a = Lattice(x0, y0, period, seed), b = Lattice(x0 + 1, y0, period, seed);
            float c = Lattice(x0, y0 + 1, period, seed), d = Lattice(x0 + 1, y0 + 1, period, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        static float Lattice(int x, int y, int period, int seed)
            => Hash(((x % period) + period) % period, ((y % period) + period) % period, seed);

        /// <summary>Deterministic 0..1 hash.</summary>
        public static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0x1000000;
            }
        }

        /// <summary>Greyscale albedo texture (tinted by each block's colour).</summary>
        public static Texture2D BuildAlbedo(int size, int seed)
        {
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "ConcreteAlbedo", wrapMode = TextureWrapMode.Repeat };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                byte g = (byte)Mathf.RoundToInt(Albedo(x, y, size, seed) * 255f);
                px[y * size + x] = new Color32(g, g, g, 255);
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        /// <summary>Tangent-space normal map from the height field. It wraps at the edges, so it tiles.</summary>
        public static Texture2D BuildNormal(int size, int seed, float strength)
        {
            var heights = new float[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
                heights[y * size + x] = Height(x, y, size, seed);

            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true, true) { name = "ConcreteNormal", wrapMode = TextureWrapMode.Repeat };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float l = heights[y * size + (x + size - 1) % size], r = heights[y * size + (x + 1) % size];
                float d = heights[((y + size - 1) % size) * size + x], u = heights[((y + 1) % size) * size + x];
                Vector3 n = new Vector3((l - r) * strength, (d - u) * strength, 1f).normalized;
                px[y * size + x] = new Color32((byte)((n.x * 0.5f + 0.5f) * 255f), (byte)((n.y * 0.5f + 0.5f) * 255f),
                    (byte)((n.z * 0.5f + 0.5f) * 255f), 255);
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }
    }
}
