using UnityEngine;

namespace SoothingStack.Fx
{
    /// <summary>
    /// The burst of light that goes with a sacred geometry pattern: a soft flash at the centre, a blurred shock
    /// ring that swells outward and fades, and sparkles that drift up off the face. All of it is gone within
    /// about 2.5 seconds (only the pattern leaves a ghost). Original, procedural, no third-party assets.
    /// </summary>
    public class MagicFlourish : MonoBehaviour
    {
        public const float FlashSeconds = 0.7f;
        public const float RingSeconds = 1.1f;
        public const float Lifetime = 2.6f;
        public const int Sparkles = 36;

        static readonly int ColorId = Shader.PropertyToID("_Color");
        static Material flashMat, ringMat, sparkMat;
        static Mesh quad;

        MeshRenderer flash, ring;
        MaterialPropertyBlock block;
        Color tint;
        float radius, peak, t;

        /// <summary>Flash brightness over time: a quick swell, then gone (HDR, so it blooms).</summary>
        public static float FlashLevel(float time)
        {
            if (time < 0f || time >= FlashSeconds) return 0f;
            const float rise = 0.08f;
            return time < rise ? time / rise : 1f - Mathf.SmoothStep(0f, 1f, (time - rise) / (FlashSeconds - rise));
        }

        /// <summary>Shock ring: radius fraction and brightness over time.</summary>
        public static float RingScale(float time) => Mathf.Lerp(0.25f, 1.35f, 1f - Mathf.Pow(1f - Mathf.Clamp01(time / RingSeconds), 3f));
        public static float RingLevel(float time) => time >= RingSeconds ? 0f : Mathf.Pow(1f - Mathf.Clamp01(time / RingSeconds), 1.5f);

        public static void Spawn(Transform parent, Vector3 localPos, Color tint, float radius, Material glow, float intensity)
        {
            Prepare(glow);
            var go = new GameObject("MagicFlourish");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos + Vector3.up * 0.04f;
            var f = go.AddComponent<MagicFlourish>();
            f.tint = Color.Lerp(tint, Color.white, 0.3f);
            f.radius = radius;
            f.peak = intensity * 0.6f;
            f.block = new MaterialPropertyBlock();
            f.flash = f.Layer("Flash", flashMat);
            f.ring = f.Layer("Ring", ringMat);
            f.Sparkle(tint);
            f.Apply();
        }

        static void Prepare(Material glow)
        {
            if (flashMat != null) return;
            quad = SacredGeometry.Build(GlowPattern.SeedOfLife, 0f);
            flashMat = new Material(glow) { name = "MagicFlash" };
            flashMat.SetTexture("_MainTex", SacredGeometry.Radial(128, r => Mathf.Exp(-r * r * 9f), "FlashSprite"));
            ringMat = new Material(glow) { name = "MagicRing" };
            ringMat.SetTexture("_MainTex", SacredGeometry.Radial(256, r => Mathf.Exp(-Mathf.Pow((r - 0.82f) / 0.07f, 2f)), "RingSprite"));
            sparkMat = new Material(glow) { name = "MagicSparkle" };
            sparkMat.SetTexture("_MainTex", SacredGeometry.Radial(64, r => Mathf.Pow(1f - r, 2.5f), "SparkSprite"));
            sparkMat.SetColor(ColorId, new Color(4f, 4f, 4f, 1f));
        }

        MeshRenderer Layer(string name, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.AddComponent<MeshFilter>().sharedMesh = quad;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = mat;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return mr;
        }

        void Sparkle(Color colour)
        {
            var go = new GameObject("Sparkles");
            go.transform.SetParent(transform, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.duration = 0.5f;
            main.loop = false;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.1f, 2.1f);
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.07f, 0.16f);
            main.startColor = new ParticleSystem.MinMaxGradient(colour, Color.white);
            main.maxParticles = Sparkles;
            var emission = ps.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Sparkles) });
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = radius * 0.85f;
            shape.radiusThickness = 1f;
            shape.rotation = new Vector3(90f, 0f, 0f); // lie flat on the face
            // Drift up off the face (local +Y), gently.
            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.space = ParticleSystemSimulationSpace.Local;
            vel.x = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
            vel.y = new ParticleSystem.MinMaxCurve(0.35f, 1.1f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.15f, 0.15f);
            var col = ps.colorOverLifetime;
            col.enabled = true;
            var g = new Gradient();
            g.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.12f), new GradientAlphaKey(0.6f, 0.6f), new GradientAlphaKey(0f, 1f) });
            col.color = g;
            var size = ps.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0f, 1f, 1f, 0.3f));
            var pr = go.GetComponent<ParticleSystemRenderer>();
            pr.sharedMaterial = sparkMat;
            pr.renderMode = ParticleSystemRenderMode.Billboard;
            pr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            pr.receiveShadows = false;
            ps.Play();
        }

        void Update()
        {
            t += Time.deltaTime;
            if (t >= Lifetime)
            {
                Destroy(gameObject);
                return;
            }
            Apply();
        }

        void Apply()
        {
            float fl = FlashLevel(t);
            flash.enabled = fl > 0f;
            if (flash.enabled)
            {
                flash.transform.localScale = Vector3.one * radius * Mathf.Lerp(0.35f, 0.6f, Mathf.Clamp01(t / FlashSeconds));
                Set(flash, tint * (peak * fl));
            }
            float rl = RingLevel(t);
            ring.enabled = rl > 0f;
            if (ring.enabled)
            {
                ring.transform.localScale = Vector3.one * radius * RingScale(t);
                Set(ring, tint * (peak * 0.7f * rl));
            }
        }

        void Set(MeshRenderer mr, Color c)
        {
            c.a = 1f;
            block.SetColor(ColorId, c);
            mr.SetPropertyBlock(block);
        }
    }
}
