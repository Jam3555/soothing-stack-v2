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
        [SerializeField] float intensity = 6f;
        [SerializeField] float lineWidth = 0.045f;

        // Seconds from the chime until the pattern has settled into its faint ghost. The bloom is gone long before
        // that (GlowEnvelope.BloomEndSeconds); every burst has settled within 5 s.
        public const float PerfectSeconds = 3.5f;
        public const float ComboSeconds = 4f;
        public const float MilestoneSeconds = 4.5f;
        public const float SuperSeconds = 5f;

        // Fixed sizes in cube units (a face is 3 wide): the glow never shrinks with a narrowed block.
        public const float PerfectRadius = 3f;
        public const float ComboRadius = 3.8f;
        public const float MilestoneRadius = 4.6f;
        public const float SuperRadius = 6f;

        [Tooltip("Ghost patterns kept on the monolith at once. Past this the oldest fade away gently.")]
        [SerializeField] int maxGhosts = 60;

        [Tooltip("Pixels across each pattern's texture.")]
        [SerializeField] int textureSize = 1024;

        [Header("v1 rune lights (FX_UI)")]
        [Tooltip("James's v1 effects, in order: perfect, combo, milestone A, B, C, super milestone. When all six are set " +
                 "they play instead of the procedural patterns.")]
        [SerializeField] GameObject[] runeEffects = new GameObject[6];

        /// <summary>
        /// The rune's lingering after-image. It rises unseen under the bright rune (from RuneGhostDelay, over
        /// RuneGhostRise) to RuneLingerAlpha, so when v1's particles vanish (by RuneHoldSeconds) the rune circle is
        /// still there, then eases down over RuneGhostFade to the resting ghost (playtest round 20: the fade-out
        /// was too fast, so it is 3 s longer than before). Settled within GlowEnvelope.MaxSettleSeconds.
        /// </summary>
        public const float RuneGhostDelay = 0.75f;
        public const float RuneGhostRise = 0.75f;
        public const float RuneLingerAlpha = 0.6f;
        public const float RuneHoldSeconds = 2.5f;
        public const float RuneGhostFade = 5f;
        public const float RuneGhostSettle = RuneHoldSeconds + RuneGhostFade;

        readonly Dictionary<int, Material> runeGhostMaterials = new Dictionary<int, Material>();
        int milestoneCount;

        /// <summary>Scale of the v1 rune effects (set from the slab width so v1's proportions hold).</summary>
        public float RuneScale { get; set; } = 1.2f;

        /// <summary>True when the v1 rune effects are wired in and play instead of the procedural patterns.</summary>
        public bool UsesRunes
        {
            get
            {
                if (runeEffects == null || runeEffects.Length < 6) return false;
                foreach (var r in runeEffects) if (r == null) return false;
                return true;
            }
        }

        readonly Dictionary<GlowPattern, Mesh> meshes = new Dictionary<GlowPattern, Mesh>();
        readonly Dictionary<GlowPattern, Material> materials = new Dictionary<GlowPattern, Material>();
        readonly Queue<GlowBurst> ghosts = new Queue<GlowBurst>();

        public int MaxGhosts => maxGhosts;
        /// <summary>The additive glow material (also used for the face halos).</summary>
        public Material GlowMaterial => glowMaterial;

        void Awake()
        {
            if (glowMaterial == null)
            {
                var shader = Shader.Find("SoothingStack/GlowAdditive");
                if (shader != null) glowMaterial = new Material(shader);
                else Debug.LogWarning("[SacredGeometryFx] Glow shader not found: success visuals are off.");
            }
            // Draw the patterns up front so the first perfect never hitches.
            if (glowMaterial != null)
                foreach (GlowPattern p in System.Enum.GetValues(typeof(GlowPattern))) Prepare(p);
            // Load each v1 rune light once up front (inactive), so the first perfect never stutters.
            if (UsesRunes)
            {
                foreach (var prefab in runeEffects)
                {
                    var warm = Instantiate(prefab, transform, false);
                    warm.SetActive(false);
                    RuneEffect.LayFlat(warm);
                    RuneEffect.Recolour(warm, Color.white);
                    RuneEffect.Brighten(warm);
                    Destroy(warm);
                }
            }
        }

        void Prepare(GlowPattern pattern)
        {
            if (meshes.ContainsKey(pattern)) return;
            meshes[pattern] = SacredGeometry.Build(pattern, lineWidth);
            var mat = new Material(glowMaterial) { name = "Glow_" + pattern };
            mat.SetTexture("_MainTex", SacredGeometry.Texture(pattern, textureSize, lineWidth));
            mat.SetTexture("_HaloTex", SacredGeometry.HaloTexture(pattern, textureSize, lineWidth));
            materials[pattern] = mat;
        }

        /// <summary>Plays the visuals for every success cue in the list, on the plane of <paramref name="parent"/>.
        /// Sizes are fixed, whatever the size of the block that earned them.</summary>
        public void Play(IReadOnlyList<SuccessCue> cues, Transform parent, Vector3 localPos, Color tint)
        {
            if (UsesRunes)
            {
                PlayRunes(cues, parent, localPos, tint);
                return;
            }

            bool combo = false;
            float biggest = 0f;
            foreach (var c in cues)
            {
                combo |= c == SuccessCue.ComboChime;
                biggest = Mathf.Max(biggest, c switch
                {
                    SuccessCue.PerfectChime => PerfectRadius,
                    SuccessCue.ComboChime => ComboRadius,
                    SuccessCue.MilestoneChime => MilestoneRadius,
                    SuccessCue.SuperMilestoneChime => SuperRadius,
                    _ => 0f
                });
            }
            // A flash, a soft shock ring and rising sparkles round the pattern: the magic, not just the drawing.
            if (biggest > 0f && glowMaterial != null && parent != null)
                MagicFlourish.Spawn(parent, localPos, tint, biggest, glowMaterial, intensity);

            foreach (var cue in cues)
            {
                switch (cue)
                {
                    // Each pattern blooms in, holds bright with the chime, then settles into a faint ghost
                    // that stays on the monolith where it was earned (ruling R2).
                    case SuccessCue.PerfectChime:
                        if (!combo) Burst(GlowPattern.SeedOfLife, parent, localPos, tint, PerfectRadius, PerfectSeconds, 30f, 1f);
                        break;
                    case SuccessCue.ComboChime:
                        Burst(GlowPattern.StarSeed, parent, localPos, tint, ComboRadius, ComboSeconds, -45f, 1.2f);
                        Burst(GlowPattern.SeedOfLife, parent, localPos + Vector3.up * 0.02f, Inner(tint), PerfectRadius * 0.6f, ComboSeconds * 0.8f, 60f, 0.8f);
                        break;
                    case SuccessCue.MilestoneChime:
                        Burst(GlowPattern.Metatron, parent, localPos, tint, MilestoneRadius, MilestoneSeconds, 40f, 1.3f);
                        Burst(GlowPattern.SeedOfLife, parent, localPos + Vector3.up * 0.03f, Inner(tint), PerfectRadius * 0.8f, MilestoneSeconds * 0.8f, -30f, 0.8f);
                        break;
                    case SuccessCue.SuperMilestoneChime:
                        Burst(GlowPattern.Metatron, parent, localPos, tint, SuperRadius, SuperSeconds, 60f, 1.5f);
                        Burst(GlowPattern.Metatron, parent, localPos + Vector3.up * 0.03f, Inner(tint), SuperRadius * 0.65f, SuperSeconds * 0.9f, -60f, 1f);
                        Burst(GlowPattern.StarSeed, parent, localPos + Vector3.up * 0.06f, tint, SuperRadius * 0.45f, SuperSeconds * 0.75f, 90f, 1.1f);
                        break;
                }
            }
        }

        /// <summary>v1's rune lights, as v1 used them, each leaving a faint ghost of its rune circle (ruling R2).</summary>
        void PlayRunes(IReadOnlyList<SuccessCue> cues, Transform parent, Vector3 localPos, Color tint)
        {
            if (parent == null) return;
            bool combo = false;
            foreach (var c in cues) combo |= c == SuccessCue.ComboChime;
            foreach (var cue in cues)
            {
                if (cue == SuccessCue.PerfectChime && combo) continue; // the combo rune replaces the perfect one, as in v1
                int index = RuneEffect.IndexFor(cue, milestoneCount);
                if (index < 0) continue;
                if (cue == SuccessCue.MilestoneChime) milestoneCount++;
                RuneEffect.Spawn(runeEffects[index], parent, localPos, tint, RuneScale);
                RuneGhost(index, parent, localPos, tint);
            }
        }

        void RuneGhost(int index, Transform parent, Vector3 localPos, Color tint)
        {
            if (glowMaterial == null) return;
            if (!runeGhostMaterials.TryGetValue(index, out var mat))
            {
                var tex = RuneEffect.RuneTexture(runeEffects[index]);
                if (tex == null) return;
                mat = new Material(glowMaterial) { name = "RuneGhost_" + index };
                mat.SetTexture("_MainTex", tex);
                mat.SetFloat("_Halo", 0f);
                mat.SetFloat("_WhiteHot", 0f);
                runeGhostMaterials[index] = mat;
            }
            Prepare(GlowPattern.SeedOfLife);
            var go = new GameObject("RuneGhost_" + index);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos + Vector3.up * 0.01f;
            go.AddComponent<MeshFilter>().sharedMesh = meshes[GlowPattern.SeedOfLife]; // a plain quad over +/- Extent
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            var burst = go.AddComponent<GlowBurst>();
            burst.BeginGhost(tint, RuneEffect.RuneSize * RuneScale / (2f * SacredGeometry.Extent));
            KeepGhost(burst);
        }

        /// <summary>The inner pattern of a layered burst: a paler shade of the same colour.</summary>
        static Color Inner(Color tint) => Color.Lerp(tint, Color.white, 0.5f);

        /// <summary>Starting turn of a burst, chosen so every pattern comes to rest at the same angle as the
        /// face (zero), and the ghosts stack up the monolith neatly aligned instead of scattered.</summary>
        public static float StartYaw(float spinDegrees) => -spinDegrees;

        /// <summary>How many of the oldest ghosts to retire so at most <paramref name="cap"/> remain.</summary>
        public static int GhostsToRetire(int count, int cap) => Mathf.Max(0, count - Mathf.Max(0, cap));

        void KeepGhost(GlowBurst burst)
        {
            ghosts.Enqueue(burst);
            // Ghosts on a cube from an earlier run are already destroyed; drop them from the front.
            while (ghosts.Count > 0 && ghosts.Peek() == null) ghosts.Dequeue();
            int retire = GhostsToRetire(ghosts.Count, maxGhosts);
            for (int i = 0; i < retire; i++)
            {
                var old = ghosts.Dequeue();
                if (old != null) old.Retire();
            }
        }

        void Burst(GlowPattern pattern, Transform parent, Vector3 localPos, Color tint, float radius,
                   float seconds, float spinDegrees, float brightness)
        {
            if (glowMaterial == null || parent == null) return;
            Prepare(pattern);
            var mesh = meshes[pattern];

            var go = new GameObject("Glow_" + pattern);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.Euler(0f, StartYaw(spinDegrees), 0f);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = materials[pattern];
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;

            var burst = go.AddComponent<GlowBurst>();
            burst.Begin(tint, intensity * brightness, radius * 0.75f, radius, seconds, spinDegrees);
            KeepGhost(burst);
        }
    }

    /// <summary>One expanding, turning pattern that settles into a faint ghost and stays until it is retired.</summary>
    public class GlowBurst : MonoBehaviour
    {
        static readonly int ColorId = Shader.PropertyToID("_Color");

        MeshRenderer mr;
        MaterialPropertyBlock block;
        Color colour;
        float peak;
        float from, to, seconds, spin, t;
        float retireT = -1f;
        const float RetireSeconds = 2.5f;
        Quaternion startRotation;

        bool ghostOnly;
        float elapsed, settle;

        /// <summary>A rune's after-image (no bloom, no growth or spin): follows <see cref="RuneGhostAlpha"/> and stays.</summary>
        public void BeginGhost(Color tint, float radius)
        {
            ghostOnly = true;
            Begin(tint, GlowEnvelope.NoBloomLevel, radius, radius, SacredGeometryFx.RuneGhostSettle, 0f);
        }

        /// <summary>Opacity of a rune's after-image at <paramref name="time"/> seconds: rises under the rune, lingers
        /// as the rune vanishes, then eases down to the resting ghost.</summary>
        public static float RuneGhostAlpha(float time)
        {
            float rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((time - SacredGeometryFx.RuneGhostDelay) / SacredGeometryFx.RuneGhostRise));
            if (time <= SacredGeometryFx.RuneHoldSeconds) return SacredGeometryFx.RuneLingerAlpha * rise;
            float down = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((time - SacredGeometryFx.RuneHoldSeconds) / SacredGeometryFx.RuneGhostFade));
            return Mathf.Lerp(SacredGeometryFx.RuneLingerAlpha, GlowEnvelope.GhostAlpha, down);
        }

        public float CurrentAlpha { get; private set; }

        public void Begin(Color tint, float peakBoost, float fromRadius, float toRadius, float duration, float spinDegrees)
        {
            mr = GetComponent<MeshRenderer>();
            block = new MaterialPropertyBlock();
            colour = tint;
            peak = peakBoost;
            from = fromRadius;
            to = toRadius;
            seconds = Mathf.Max(0.1f, duration);
            settle = ghostOnly ? seconds : GlowEnvelope.SettleTime(seconds);
            elapsed = 0f;
            spin = spinDegrees;
            startRotation = transform.localRotation;
            Apply();
        }

        /// <summary>Fades the ghost out gently, then removes it (only used past the ghost cap).</summary>
        public void Retire()
        {
            if (retireT >= 0f) return;
            retireT = 0f;
            enabled = true;
        }

        void Update()
        {
            if (retireT >= 0f)
            {
                retireT += Time.deltaTime / RetireSeconds;
                if (retireT >= 1f)
                {
                    Destroy(gameObject);
                    return;
                }
                var c = colour * GlowEnvelope.NoBloomLevel;
                c.a = GlowEnvelope.GhostAlpha * (1f - Mathf.SmoothStep(0f, 1f, retireT));
                block.SetColor(ColorId, c);
                mr.SetPropertyBlock(block);
                return;
            }

            elapsed += Time.deltaTime;
            if (elapsed >= settle)
            {
                // Settled: a still, faint ghost. Nothing changes from here, so stop updating.
                elapsed = settle;
                Apply();
                enabled = false;
                return;
            }
            Apply();
        }

        void Apply()
        {
            t = Mathf.Clamp01(elapsed / seconds);
            if (ghostOnly)
            {
                transform.localScale = Vector3.one * to;
                transform.localRotation = startRotation;
                var g = colour * GlowEnvelope.NoBloomLevel;
                g.a = CurrentAlpha = RuneGhostAlpha(elapsed);
                block.SetColor(ColorId, g);
                mr.SetPropertyBlock(block);
                return;
            }
            transform.localScale = Vector3.one * Mathf.Lerp(from, to, GlowEnvelope.Growth(t));
            // Turns gently while it shines, then rests.
            transform.localRotation = startRotation * Quaternion.Euler(0f, spin * t, 0f);
            // Brightness (HDR, what bloom feeds on) and opacity follow separate curves: the bloom is gone in about
            // a second and a half, while the lines themselves ease down to a faint ghost.
            var c = colour * GlowEnvelope.Boost(elapsed, peak);
            c.a = CurrentAlpha = GlowEnvelope.Alpha(elapsed, seconds);
            block.SetColor(ColorId, c);
            mr.SetPropertyBlock(block);
        }
    }

    /// <summary>Timing curves for a glow burst. Two separate curves: the HDR boost (bloom) flashes and is gone
    /// within about 1.5 s, and the opacity eases the lines down to a 15% ghost over the burst plus FadeExtension
    /// (8 s at most), which then stays. Pure maths so it can be tested.</summary>
    public static class GlowEnvelope
    {
        public const float BloomInSeconds = 0.25f;
        /// <summary>Full bloom holds this long after it has bloomed in.</summary>
        public const float BloomHoldSeconds = 0.25f;
        /// <summary>By this time the bloom is completely gone.</summary>
        public const float BloomEndSeconds = 1.5f;
        /// <summary>Colour multiplier once the bloom has gone: low enough that URP bloom (threshold 1, soft knee
        /// from 0.5) picks up nothing from the lines.</summary>
        public const float NoBloomLevel = 0.5f;
        /// <summary>Extra seconds on every fade-out (playtest round 20: the fade was too fast).</summary>
        public const float FadeExtension = 3f;
        /// <summary>Longest a burst takes to settle into its ghost.</summary>
        public const float MaxSettleSeconds = 8f;
        /// <summary>Opacity of the ghost the burst leaves behind (5% until round 20, then 10 points more).</summary>
        public const float GhostAlpha = 0.15f;

        /// <summary>When a burst of <paramref name="burst"/> seconds has settled into its ghost.</summary>
        public static float SettleTime(float burst) => Mathf.Clamp(burst + FadeExtension, BloomEndSeconds + 0.5f, MaxSettleSeconds);

        /// <summary>HDR colour multiplier: <paramref name="peak"/> while it blooms, falling to NoBloomLevel by BloomEndSeconds.</summary>
        public static float Boost(float elapsed, float peak)
        {
            float fadeStart = BloomInSeconds + BloomHoldSeconds;
            if (elapsed <= fadeStart) return peak;
            if (elapsed >= BloomEndSeconds) return NoBloomLevel;
            return Mathf.Lerp(peak, NoBloomLevel, Mathf.SmoothStep(0f, 1f, (elapsed - fadeStart) / (BloomEndSeconds - fadeStart)));
        }

        /// <summary>Opacity: fades in with the bloom, holds until the bloom has gone, then eases down to GhostAlpha
        /// by <see cref="SettleTime"/>.</summary>
        public static float Alpha(float elapsed, float burst)
        {
            if (burst <= 0f || elapsed <= 0f) return 0f;
            if (elapsed < BloomInSeconds) return elapsed / BloomInSeconds;
            float end = SettleTime(burst);
            if (elapsed <= BloomEndSeconds) return 1f;
            if (elapsed < end)
                return Mathf.Lerp(1f, GhostAlpha, Mathf.SmoothStep(0f, 1f, (elapsed - BloomEndSeconds) / (end - BloomEndSeconds)));
            // The ghost stays on the monolith (ruling R2).
            return GhostAlpha;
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
