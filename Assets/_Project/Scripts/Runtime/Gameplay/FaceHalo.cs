using System.Collections.Generic;
using UnityEngine;

namespace SoothingStack.Gameplay
{
    /// <summary>
    /// The glow on one face of the cube: the face plate itself lights up. The plate is a little wider than a
    /// full slab, so once bricks stand on it its glowing rim still shows round the base of the stack. The face
    /// the incoming block belongs on glows brightest with bloom and breathes slowly; other open faces glow
    /// faintly; locked faces stay dark.
    /// </summary>
    public class FaceHalo : MonoBehaviour
    {
        /// <summary>Face plate width as a multiple of the cube face (and of a full slab): a slim glowing rim shows past the stack.</summary>
        public const float PlateWidth = 1.06f;
        /// <summary>Face plate thickness; the glow sits on its top surface.</summary>
        public const float PlateThickness = 0.06f;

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

        /// <param name="halfWidth">Half the width of the face plate.</param>
        public static FaceHalo Create(Transform faceRoot, float halfWidth, Material material, Color colour)
        {
            var go = new GameObject("FaceGlow");
            go.transform.SetParent(faceRoot, false);
            go.transform.localPosition = new Vector3(0f, PlateThickness * 0.5f + 0.002f, 0f);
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

        /// <summary>One flat square covering the whole face plate (XZ plane, facing up): a single surface,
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
