using System.Collections.Generic;
using UnityEngine;

namespace SoothingStack.Gameplay
{
    /// <summary>
    /// The glow on one face of the cube: the face's own surface lights up. A full slab is a little narrower than
    /// the face, so once bricks stand on it a glowing rim still shows round the base of the stack. The face
    /// the incoming block belongs on glows brightest with bloom and breathes slowly; other open faces glow
    /// faintly; locked faces stay dark.
    /// </summary>
    public class FaceHalo : MonoBehaviour
    {
        /// <summary>A full slab's width as a fraction of the face: a slim glowing rim of the face shows round the stack.</summary>
        public const float SlabFraction = 0.94f;

        /// <summary>Peak brightness of the target face (HDR: above 1, so it blooms).</summary>
        public const float TargetLevel = 1.8f;
        /// <summary>How far the target's glow dips on each slow breath (fraction of TargetLevel).</summary>
        public const float BreathDepth = 0.35f;
        public const float BreathSeconds = Beacon.BreathSeconds;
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
            // Brightest on the in-breath, in step with the top brick and the edge cue.
            return TargetLevel * (1f - BreathDepth * (1f - Beacon.Breath(time)));
        }

        /// <param name="halfWidth">Half the width of the face.</param>
        public static FaceHalo Create(Transform faceRoot, float halfWidth, Material material, Color colour)
        {
            var go = new GameObject("FaceGlow");
            go.transform.SetParent(faceRoot, false);
            go.transform.localPosition = new Vector3(0f, 0.004f, 0f);
            go.AddComponent<MeshFilter>().sharedMesh = Panel(halfWidth);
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

        /// <summary>One flat square covering the whole face (XZ plane, facing up): a single surface,
        /// so the additive glow is even with no seams or bright corners.</summary>
        public static Mesh Panel(float half)
        {
            var mesh = new Mesh { name = "FaceGlow" };
            mesh.SetVertices(new List<Vector3>
            {
                new Vector3(-half, 0f, -half), new Vector3(-half, 0f, half),
                new Vector3(half, 0f, half), new Vector3(half, 0f, -half)
            });
            // The glow texture's centre is solid, so every pixel samples full strength.
            mesh.SetUVs(0, new List<Vector2> { new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f) });
            mesh.SetColors(new List<Color> { Color.white, Color.white, Color.white, Color.white });
            mesh.SetTriangles(new List<int> { 0, 1, 2, 0, 2, 3 }, 0);
            mesh.RecalculateBounds();
            return mesh;
        }
    }
}
