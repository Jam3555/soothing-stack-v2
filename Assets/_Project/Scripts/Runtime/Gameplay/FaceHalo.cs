using System.Collections.Generic;
using UnityEngine;

namespace SoothingStack.Gameplay
{
    /// <summary>
    /// A glowing square frame around one face of the cube, just outside its edges. The face the incoming block
    /// belongs on glows brightest and breathes slowly; other open faces glow faintly; locked faces stay dark.
    /// The player orbits or turns the cube to bring a glowing face toward them and stacks there.
    /// </summary>
    public class FaceHalo : MonoBehaviour
    {
        /// <summary>Frame edges as multiples of the face's half-width: it sits just outside the face.</summary>
        public const float InnerEdge = 1.01f;
        public const float OuterEdge = 1.1f;

        /// <summary>Peak brightness of the target face (HDR: above 1, so it blooms).</summary>
        public const float TargetLevel = 1.8f;
        /// <summary>How far the target's glow dips on each slow breath (fraction of TargetLevel).</summary>
        public const float BreathDepth = 0.35f;
        public const float BreathSeconds = 2.4f;
        /// <summary>A face that can be stacked on but is not this block's: a faint glow with no bloom.</summary>
        public const float OpenLevel = 0.25f;

        static readonly int ColorId = Shader.PropertyToID("_Color");

        MeshRenderer mr;
        MaterialPropertyBlock block;
        Color hue;
        float level, shown;

        /// <summary>Brightness for a face: the target breathes brightly, other open faces glow softly, locked faces are dark.</summary>
        public static float Level(bool isTarget, bool unlocked, float time)
        {
            if (!unlocked) return 0f;
            if (!isTarget) return OpenLevel;
            float breath = 0.5f * (1f - Mathf.Cos(time * 2f * Mathf.PI / BreathSeconds));
            return TargetLevel * (1f - BreathDepth * breath);
        }

        public static FaceHalo Create(Transform faceRoot, float halfWidth, Material material, Color colour)
        {
            var go = new GameObject("Halo");
            go.transform.SetParent(faceRoot, false);
            go.transform.localPosition = new Vector3(0f, 0.012f, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = Ring(halfWidth * InnerEdge, halfWidth * OuterEdge);
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var halo = go.AddComponent<FaceHalo>();
            halo.mr = mr;
            halo.block = new MaterialPropertyBlock();
            halo.hue = Color.Lerp(colour, Color.white, 0.35f);
            halo.Apply();
            return halo;
        }

        public void SetLevel(float target) => level = target;

        void Update()
        {
            shown = Mathf.Lerp(shown, level, 1f - Mathf.Exp(-6f * Time.deltaTime));
            Apply();
        }

        void Apply()
        {
            var c = hue * shown;
            c.a = 1f;
            block.SetColor(ColorId, c);
            mr.SetPropertyBlock(block);
            mr.enabled = shown > 0.01f;
        }

        /// <summary>A flat square frame in the XZ plane: four mitred strips that meet without overlapping,
        /// so the additive glow has no bright corners.</summary>
        public static Mesh Ring(float inner, float outer)
        {
            var v = new List<Vector3>();
            var t = new List<int>();
            Vector2[] o = { new Vector2(-outer, -outer), new Vector2(outer, -outer), new Vector2(outer, outer), new Vector2(-outer, outer) };
            Vector2[] i = { new Vector2(-inner, -inner), new Vector2(inner, -inner), new Vector2(inner, inner), new Vector2(-inner, inner) };
            for (int k = 0; k < 4; k++)
            {
                int n = (k + 1) % 4, s = v.Count;
                v.Add(new Vector3(o[k].x, 0f, o[k].y));
                v.Add(new Vector3(o[n].x, 0f, o[n].y));
                v.Add(new Vector3(i[n].x, 0f, i[n].y));
                v.Add(new Vector3(i[k].x, 0f, i[k].y));
                t.Add(s); t.Add(s + 1); t.Add(s + 2);
                t.Add(s); t.Add(s + 2); t.Add(s + 3);
            }
            var mesh = new Mesh { name = "FaceHalo" };
            mesh.SetVertices(v);
            var uv = new List<Vector2>();
            var col = new List<Color>();
            for (int k = 0; k < v.Count; k++) { uv.Add(new Vector2(0.5f, 0.5f)); col.Add(Color.white); }
            mesh.SetUVs(0, uv);
            mesh.SetColors(col);
            mesh.SetTriangles(t, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
