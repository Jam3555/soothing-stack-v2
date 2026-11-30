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
        [SerializeField] float intensity = 1.6f;
        [SerializeField] float lineWidth = 0.022f;

        public const float PerfectSeconds = 3.2f;
        public const float ComboSeconds = 6f;
        public const float MilestoneSeconds = 8f;
        public const float SuperSeconds = 11f;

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

        /// <summary>Plays the visuals for every success cue in the list, on the plane of <paramref name="parent"/>.</summary>
        /// <param name="radius">Footprint radius of the block or stack top the burst grows from.</param>
        public void Play(IReadOnlyList<SuccessCue> cues, Transform parent, Vector3 localPos, Color tint, float radius)
        {
            bool combo = false;
            foreach (var c in cues) combo |= c == SuccessCue.ComboChime;

            foreach (var cue in cues)
            {
                switch (cue)
                {
                    // Lifetimes follow the chimes: the perfect chime rings about 3 s, CeleChime 11-15 s,
                    // SuperCeleChime about 13 s. Each pattern blooms quickly, holds, then fades slowly with the tail.
                    case SuccessCue.PerfectChime:
                        if (!combo) Burst(GlowPattern.SeedOfLife, parent, localPos, tint, radius * 0.9f, radius * 1.6f, PerfectSeconds, 30f, 1f);
                        break;
                    case SuccessCue.ComboChime:
                        Burst(GlowPattern.StarSeed, parent, localPos, tint, radius * 1.0f, radius * 2.4f, ComboSeconds, -45f, 1.2f);
                        Burst(GlowPattern.SeedOfLife, parent, localPos + Vector3.up * 0.02f, Color.white, radius * 0.4f, radius * 1.2f, ComboSeconds * 0.8f, 60f, 0.7f);
                        break;
                    case SuccessCue.MilestoneChime:
                        Burst(GlowPattern.Metatron, parent, localPos, tint, radius * 1.2f, radius * 3.2f, MilestoneSeconds, 40f, 1.2f);
                        Burst(GlowPattern.SeedOfLife, parent, localPos + Vector3.up * 0.03f, Color.white, radius * 0.6f, radius * 2.2f, MilestoneSeconds * 0.8f, -30f, 0.6f);
                        break;
                    case SuccessCue.SuperMilestoneChime:
                        Burst(GlowPattern.Metatron, parent, localPos, tint, radius * 1.5f, radius * 5f, SuperSeconds, 60f, 1.4f);
                        Burst(GlowPattern.Metatron, parent, localPos + Vector3.up * 0.03f, Color.white, radius * 1.0f, radius * 3.5f, SuperSeconds * 0.9f, -60f, 0.8f);
                        Burst(GlowPattern.StarSeed, parent, localPos + Vector3.up * 0.06f, tint, radius * 0.5f, radius * 2.5f, SuperSeconds * 0.75f, 90f, 1f);
                        break;
                }
            }
        }

        void Burst(GlowPattern pattern, Transform parent, Vector3 localPos, Color tint, float fromRadius, float toRadius,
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
            go.AddComponent<GlowBurst>().Begin(glow, fromRadius, toRadius, seconds, spinDegrees);
        }
    }

    /// <summary>One expanding, turning, fading pattern. Removes itself when done.</summary>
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
            if (t >= 1f)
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
            // Keeps turning gently the whole time it is on screen.
            transform.localRotation = startRotation * Quaternion.Euler(0f, spin * t, 0f);
            var c = colour;
            c.a = GlowEnvelope.Alpha(elapsed, seconds);
            block.SetColor(ColorId, c);
            mr.SetPropertyBlock(block);
        }
    }

    /// <summary>Timing curves for a glow burst: bloom in, hold, long soft fade. Pure maths so it can be tested.</summary>
    public static class GlowEnvelope
    {
        public const float BloomInSeconds = 0.25f;
        /// <summary>Share of the lifetime held at full brightness before the fade starts.</summary>
        public const float HoldFraction = 0.4f;

        public static float Alpha(float elapsed, float total)
        {
            if (total <= 0f || elapsed >= total) return 0f;
            if (elapsed < BloomInSeconds) return elapsed / BloomInSeconds;
            float holdEnd = Mathf.Max(BloomInSeconds, total * HoldFraction);
            if (elapsed <= holdEnd) return 1f;
            return 1f - Mathf.SmoothStep(0f, 1f, (elapsed - holdEnd) / (total - holdEnd));
        }

        /// <summary>Opens out over the first third, then drifts the last little way.</summary>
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
