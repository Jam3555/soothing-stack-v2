using SoothingStack.Audio;
using UnityEngine;

namespace SoothingStack.Fx
{
    /// <summary>
    /// One of James's v1 rune-light effects (FX_UI pack, Assets/ThirdParty/FX_UI), played on a face of the monolith.
    /// v1 drew its flat layers (rune circle, glow, ring, shock, flare) as horizontal billboards, which always lie flat
    /// to the world. Here they are turned to lie flat on whichever face earned them, and recoloured to the glow palette
    /// (white low on a stack, toward purple higher up). The instance removes itself once its particles are done.
    /// </summary>
    public class RuneEffect : MonoBehaviour
    {
        /// <summary>Longest v1 rune effect (4 s systems plus particle life), with a little margin.</summary>
        public const float Lifetime = 6f;
        /// <summary>v1 proportions: a 3-wide block under a rune prefab scaled 1.1.</summary>
        public const float V1BlockWidth = 3f;
        public const float V1PrefabScale = 1.1f;
        /// <summary>The v1 rune circle's start size (world units at scale 1).</summary>
        public const float RuneSize = 10f;
        /// <summary>
        /// How much brighter than v1's materials the rune lights burn. The legacy additive particle shader outputs
        /// 2 x tint x texture, and v1's tints of 0.5 top out right at the bloom threshold, so they barely bloomed.
        /// Lifting the tint into HDR makes the runes, glow, ring and flare bloom strongly (playtest round 19).
        /// </summary>
        public const float Bloom = 4f;

        static readonly int TintId = Shader.PropertyToID("_TintColor");
        static readonly System.Collections.Generic.Dictionary<Material, Material> bright =
            new System.Collections.Generic.Dictionary<Material, Material>();

        /// <summary>A copy of <paramref name="m"/> with its tint lifted by <see cref="Bloom"/> (alpha unchanged), made once per material.</summary>
        public static Material Brightened(Material m)
        {
            if (m == null || !m.HasProperty(TintId)) return m;
            if (bright.TryGetValue(m, out var copy) && copy != null) return copy;
            copy = new Material(m) { name = m.name + " (bloom)" };
            Color c = m.GetColor(TintId);
            copy.SetColor(TintId, new Color(c.r * Bloom, c.g * Bloom, c.b * Bloom, c.a));
            bright[m] = copy;
            return copy;
        }

        /// <summary>Puts every layer on its brightened material.</summary>
        public static void Brighten(GameObject go)
        {
            foreach (var r in go.GetComponentsInChildren<ParticleSystemRenderer>(true))
                r.sharedMaterial = Brightened(r.sharedMaterial);
        }

        /// <summary>Effect for a success cue, as v1 used them: base rune for a perfect, rune 1 for a combo,
        /// runes 2-4 in turn for milestones, rune 5 for a super milestone. -1 for none.</summary>
        public static int IndexFor(SuccessCue cue, int milestoneCount)
        {
            switch (cue)
            {
                case SuccessCue.PerfectChime: return 0;
                case SuccessCue.ComboChime: return 1;
                case SuccessCue.MilestoneChime: return 2 + ((milestoneCount % 3) + 3) % 3;
                case SuccessCue.SuperMilestoneChime: return 5;
                default: return -1;
            }
        }

        /// <summary>Scale for a slab of <paramref name="slabWidth"/>, keeping v1's rune-to-block proportions.</summary>
        public static float ScaleFor(float slabWidth) => slabWidth / V1BlockWidth * V1PrefabScale;

        /// <summary>The glow palette's hue at v1's brightness: keeps each particle's intensity and alpha, takes the tint's colour.</summary>
        public static Color Retint(Color original, Color tint)
        {
            float v = original.maxColorComponent;
            return new Color(tint.r * v, tint.g * v, tint.b * v, original.a);
        }

        public static RuneEffect Spawn(GameObject prefab, Transform parent, Vector3 localPos, Color tint, float scale)
        {
            var go = Instantiate(prefab, parent, false);
            go.name = prefab.name;
            go.transform.localPosition = localPos;
            go.transform.localRotation = Quaternion.identity;
            go.transform.localScale = Vector3.one * scale;
            LayFlat(go);
            Recolour(go, tint);
            Brighten(go);
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>())
            {
                ps.Clear(false);
                ps.Play(false);
            }
            return go.AddComponent<RuneEffect>();
        }

        /// <summary>Turns v1's world-flat (horizontal billboard) layers to lie flat on the parent face instead.</summary>
        public static void LayFlat(GameObject go)
        {
            // Layers are nested, so work in absolute rotations: tipping a parent must not tip its children twice.
            var renderers = go.GetComponentsInChildren<ParticleSystemRenderer>(true);
            var original = new Quaternion[renderers.Length];
            for (int i = 0; i < renderers.Length; i++) original[i] = renderers[i].transform.rotation;
            Quaternion root = go.transform.rotation;
            // A local-aligned billboard lies in its transform's XY plane: tip it into the face's XZ plane.
            Quaternion tip = root * Quaternion.Euler(90f, 0f, 0f) * Quaternion.Inverse(root);
            for (int i = 0; i < renderers.Length; i++)
            {
                var r = renderers[i];
                bool flat = r.renderMode == ParticleSystemRenderMode.HorizontalBillboard;
                if (flat)
                {
                    r.renderMode = ParticleSystemRenderMode.Billboard;
                    r.alignment = ParticleSystemRenderSpace.Local;
                }
                r.transform.rotation = flat ? tip * original[i] : original[i];
            }
        }

        public static void Recolour(GameObject go, Color tint)
        {
            foreach (var ps in go.GetComponentsInChildren<ParticleSystem>(true))
            {
                var main = ps.main;
                main.startColor = Retint(main.startColor, tint);
                var col = ps.colorOverLifetime;
                if (col.enabled) col.color = Retint(col.color, tint);
            }
        }

        static ParticleSystem.MinMaxGradient Retint(ParticleSystem.MinMaxGradient g, Color tint)
        {
            switch (g.mode)
            {
                case ParticleSystemGradientMode.Color:
                    return new ParticleSystem.MinMaxGradient(Retint(g.color, tint));
                case ParticleSystemGradientMode.TwoColors:
                    return new ParticleSystem.MinMaxGradient(Retint(g.colorMin, tint), Retint(g.colorMax, tint));
                case ParticleSystemGradientMode.Gradient:
                    return new ParticleSystem.MinMaxGradient(Retint(g.gradient, tint));
                case ParticleSystemGradientMode.TwoGradients:
                    return new ParticleSystem.MinMaxGradient(Retint(g.gradientMin, tint), Retint(g.gradientMax, tint));
                case ParticleSystemGradientMode.RandomColor:
                    var r = new ParticleSystem.MinMaxGradient(Retint(g.gradient, tint)) { mode = ParticleSystemGradientMode.RandomColor };
                    return r;
                default:
                    return g;
            }
        }

        static Gradient Retint(Gradient g, Color tint)
        {
            if (g == null) return null;
            var keys = g.colorKeys;
            for (int i = 0; i < keys.Length; i++) keys[i].color = Retint(keys[i].color, tint);
            var copy = new Gradient { mode = g.mode };
            copy.SetKeys(keys, g.alphaKeys);
            return copy;
        }

        /// <summary>The rune circle's own texture, for the faint ghost it leaves behind.</summary>
        public static Texture RuneTexture(GameObject prefab)
        {
            foreach (var r in prefab.GetComponentsInChildren<ParticleSystemRenderer>(true))
                if (r.name == "Rune" && r.sharedMaterial != null) return r.sharedMaterial.mainTexture;
            return null;
        }

        float age;

        void Update()
        {
            age += Time.deltaTime;
            if (age >= Lifetime) Destroy(gameObject);
        }
    }
}
