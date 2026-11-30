using System.Collections.Generic;
using UnityEngine;

namespace SoothingStack.Gameplay
{
    /// <summary>
    /// Unit-cube meshes whose UVs are scaled to the brick's real size, so the concrete texture keeps the same grain
    /// on a 3 x 0.5 x 3 slab, a thin sliver and a small fragment instead of stretching. Meshes are shared per size.
    /// </summary>
    public static class BrickMesh
    {
        /// <summary>World units covered by one repeat of the concrete texture.</summary>
        public const float UnitsPerTile = 1.5f;

        static Mesh source;
        static readonly Dictionary<Vector3Int, Mesh> cache = new Dictionary<Vector3Int, Mesh>();

        /// <summary>Gives a primitive cube the mesh for <paramref name="size"/> (its localScale stays the size).</summary>
        public static void Fit(GameObject go, Vector3 size)
        {
            var mf = go.GetComponent<MeshFilter>();
            if (mf == null) return;
            if (source == null && mf.sharedMesh != null && mf.sharedMesh.name.StartsWith("Cube")) source = mf.sharedMesh;
            mf.sharedMesh = For(size);
        }

        /// <summary>Smallest edge used for UVs. A zero-width edge gives zero tangents, and a normal-mapped
        /// surface with a zero tangent lights to NaN, which bloom then spreads across the whole screen.</summary>
        public const float MinUvEdge = 0.02f;

        public static Mesh For(Vector3 size)
        {
            size = new Vector3(Mathf.Max(MinUvEdge, Mathf.Abs(size.x)), Mathf.Max(MinUvEdge, Mathf.Abs(size.y)), Mathf.Max(MinUvEdge, Mathf.Abs(size.z)));
            var key = new Vector3Int(Mathf.RoundToInt(size.x * 100f), Mathf.RoundToInt(size.y * 100f), Mathf.RoundToInt(size.z * 100f));
            if (cache.TryGetValue(key, out var mesh) && mesh != null) return mesh;
            if (source == null)
            {
                var tmp = GameObject.CreatePrimitive(PrimitiveType.Cube);
                source = tmp.GetComponent<MeshFilter>().sharedMesh;
                if (Application.isPlaying) Object.Destroy(tmp);
                else Object.DestroyImmediate(tmp);
            }

            mesh = Object.Instantiate(source);
            mesh.name = $"Brick_{key.x}x{key.y}x{key.z}";
            var verts = mesh.vertices;
            var normals = mesh.normals;
            var uvs = new Vector2[verts.Length];
            for (int i = 0; i < verts.Length; i++) uvs[i] = BoxUV(verts[i], normals[i], size);
            mesh.uv = uvs;
            mesh.RecalculateTangents();
            cache[key] = mesh;
            return mesh;
        }

        /// <summary>Planar UV for a unit-cube vertex, in tiles, using the two axes of the face it lies on.</summary>
        public static Vector2 BoxUV(Vector3 unitPos, Vector3 normal, Vector3 size)
        {
            Vector3 p = Vector3.Scale(unitPos, size) / UnitsPerTile;
            Vector3 n = new Vector3(Mathf.Abs(normal.x), Mathf.Abs(normal.y), Mathf.Abs(normal.z));
            if (n.x >= n.y && n.x >= n.z) return new Vector2(p.z, p.y);
            if (n.y >= n.z) return new Vector2(p.x, p.z);
            return new Vector2(p.x, p.y);
        }
    }
}
