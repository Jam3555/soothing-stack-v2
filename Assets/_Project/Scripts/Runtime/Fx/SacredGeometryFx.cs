using System.Collections.Generic;
using SoothingStack.Audio;
using UnityEngine;

namespace SoothingStack.Fx
{
    /// <summary>
    /// Plays the glowing sacred geometry that goes with each success chime. It is driven by the same
    /// SuccessCue list as the audio, so a chop or miss can never show a celebration.
    /// </summary>
    public class SacredGeometryFx : MonoBehaviour
    {
        [SerializeField] Material glowMaterial;
        [Tooltip("HDR brightness of the lines (bloom picks up anything above 1).")]
        [SerializeField] float intensity = 4f;
        [SerializeField] float lineWidth = 0.035f;

        // How long each burst blooms and holds before settling into its faint ghost (the ghost then lasts GhostSeconds).
        public const float PerfectSeconds = 5f;
        public const float ComboSeconds = 8f;
        public const float MilestoneSeconds = 11f;
        public const float SuperSeconds = 14f;

        // Fixed sizes in cube units (a face is 3 wide): the glow never shrinks with a narrowed block.
        public const float PerfectRadius = 3f;
        public const float ComboRadius = 3.8f;
        public const float MilestoneRadius = 4.6f;
        public const float SuperRadius = 6f;

        readonly Dictionary<GlowPattern, Mesh> meshes = new Dictionary<GlowPattern, Mesh>();

        void Awake()
        {
            if (glowMaterial == null)
            {
                var shader = Shader.Find("SoothingStack/GlowAdditive");
                if (shader != null) glowMaterial = new Material(shader);
                else Debug.LogWarning("[SacredGeometryFx] Glow shader not found: success visuals are off.");
            }
        }

        /// <summary>Plays the visuals for every success cue in the list, on the plane of <paramref name="parent"/>.
        /// Sizes are fixed, whatever the size of the block that earned them.</summary>
        public void Play(IReadOnlyList<SuccessCue> cues, Transform parent, Vector3 localPos, Color tint)
        {
            bool combo = false;
            foreach (var c in cues) combo |= c == SuccessCue.ComboChime;

            foreach (var cue in cues)
            {
                switch (cue)
                {
                    // Each pattern blooms in, holds bright with the chime, then settles into a faint ghost
                    // that stays where it was earned and fades away over GlowEnvelope.GhostSeconds.
                    case SuccessCue.PerfectChime:
                        if (!combo) Burst(GlowPattern.SeedOfLife, parent, localPos, tint, PerfectRadius, PerfectSeconds, 30f, 1f);
                        break;
                    case SuccessCue.ComboChime:
                        Burst(GlowPattern.StarSeed, parent, localPos, tint, ComboRadius, ComboSeconds, -45f, 1.2f);
                        Burst(GlowPattern.SeedOfLife, parent, localPos + Vector3.up * 0.02f, Color.white, PerfectRadius * 0.6f, ComboSeconds * 0.8f, 60f, 0.8f);
                        break;
                    case SuccessCue.MilestoneChime:
                        Burst(GlowPattern.Metatron, parent, localPos, tint, MilestoneRadius, MilestoneSeconds, 40f, 1.3f);
                        Burst(GlowPattern.SeedOfLife, parent, localPos + Vector3.up * 0.03f, Color.white, PerfectRadius * 0.8f, MilestoneSeconds * 0.8f, -30f, 0.8f);
                        break;
                    case SuccessCue.SuperMilestoneChime:
                        Burst(GlowPattern.Metatron, parent, localPos, tint, SuperRadius, SuperSeconds, 60f, 1.5f);
                        Burst(GlowPattern.Metatron, parent, localPos + Vector3.up * 0.03f, Color.white, SuperRadius * 0.65f, SuperSeconds * 0.9f, -60f, 1f);
                        Burst(GlowPattern.StarSeed, parent, localPos + Vector3.up * 0.06f, tint, SuperRadius * 0.45f, SuperSeconds * 0.75f, 90f, 1.1f);
                        break;
                }
            }
        }

        void Burst(GlowPattern pattern, Transform parent, Vector3 localPos, Color tint, float radius,
                   float seconds, float spinDegrees, float brightness)
        {
            if (glowMaterial == null || parent == null) return;
            if (!meshes.TryGetValue(pattern, out var mesh))
            {
                mesh = SacredGeometry.Build(pattern, lineWidth);
                meshes[pattern] = mesh;
            }

            var go = new GameObject("Glow_" + pattern);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, Random.Range(0f, 60f), 0f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = glowMaterial;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            Color glow = Color.Lerp(tint, Color.white, 0.35f) * (intensity * brightness);
            go.AddComponent<GlowBurst>().Begin(glow, radius * 0.75f, radius, seconds, spinDegrees);
        }
    }

    /// <summary>One expanding, turning pattern that fades to a faint ghost, then away. Removes itself when done.</summary>
    public class GlowBurst : MonoBehaviour
    {
        static readonly int ColorId = Shader.PropertyToID("_Color");

        MeshRenderer mr;
        MaterialPropertyBlock block;
        Color colour;
        float from, to, seconds, spin, t;
        Quaternion startRotation;

        public void Begin(Color hdrColour, float fromRadius, float toRadius, float duration, float spinDegrees)
        {
            mr = GetComponent<MeshRenderer>();
            block = new MaterialPropertyBlock();
            colour = hdrColour;
            from = fromRadius;
            to = toRadius;
            seconds = Mathf.Max(0.1f, duration);
            spin = spinDegrees;
            startRotation = transform.localRotation;
            Apply();
        }

        void Update()
        {
            t += Time.deltaTime / seconds;
            if (t * seconds >= GlowEnvelope.Lifetime(seconds))
            {
                Destroy(gameObject);
                return;
            }
            Apply();
        }

        void Apply()
        {
            float elapsed = t * seconds;
            transform.localScale = Vector3.one * Mathf.Lerp(from, to, GlowEnvelope.Growth(t));
            // Turns gently while it shines, then drifts very slowly as a ghost.
            float turn = t <= 1f ? t : 1f + (t - 1f) * 0.15f;
            transform.localRotation = startRotation * Quaternion.Euler(0f, spin * turn, 0f);
            var c = colour;
            c.a = GlowEnvelope.Alpha(elapsed, seconds);
            block.SetColor(ColorId, c);
            mr.SetPropertyBlock(block);
        }
    }

    /// <summary>Timing curves for a glow burst: bloom in, hold, ease down to a faint ghost, then a 15 s fade.
    /// Pure maths so it can be tested.</summary>
    public static class GlowEnvelope
    {
        public const float BloomInSeconds = 0.4f;
        /// <summary>Share of the burst held at full brightness before it eases down.</summary>
        public const float HoldFraction = 0.45f;
        /// <summary>Brightness of the ghost the burst leaves behind (below the bloom threshold: faint and see-through).</summary>
        public const float GhostAlpha = 0.14f;
        /// <summary>How long the ghost lingers before it is gone.</summary>
        public const float GhostSeconds = 15f;

        /// <summary>Total time on screen: the burst plus its ghost.</summary>
        public static float Lifetime(float burstSeconds) => burstSeconds + GhostSeconds;

        public static float Alpha(float elapsed, float burst)
        {
            if (burst <= 0f || elapsed <= 0f || elapsed >= Lifetime(burst)) return 0f;
            if (elapsed < BloomInSeconds) return elapsed / BloomInSeconds;
            float holdEnd = Mathf.Max(BloomInSeconds, burst * HoldFraction);
            if (elapsed <= holdEnd) return 1f;
            if (elapsed < burst)
                return Mathf.Lerp(1f, GhostAlpha, Mathf.SmoothStep(0f, 1f, (elapsed - holdEnd) / (burst - holdEnd)));
            return GhostAlpha * (1f - Mathf.SmoothStep(0f, 1f, (elapsed - burst) / GhostSeconds));
        }

        /// <summary>Opens out over the first third of the burst, then drifts the last little way and stays.</summary>
        public static float Growth(float t)
        {
            t = Mathf.Clamp01(t);
            const float open = 0.33f;
            if (t < open)
            {
                float u = t / open;
                return 0.85f * (1f - (1f - u) * (1f - u));
            }
            return 0.85f + 0.15f * (t - open) / (1f - open);
        }
    }
}
