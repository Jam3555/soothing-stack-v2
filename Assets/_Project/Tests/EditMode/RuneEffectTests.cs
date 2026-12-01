using NUnit.Framework;
using SoothingStack.Audio;
using SoothingStack.Fx;
using UnityEditor;
using UnityEngine;

namespace SoothingStack.Tests
{
    public class RuneEffectTests
    {
        /// <summary>The FX_UI files are licensed to James and kept out of the public repo: skip asset checks where they are absent.</summary>
        static void RequireRunes()
        {
            Assume.That(AssetDatabase.LoadAssetAtPath<GameObject>(Paths[0]) != null, "FX_UI rune lights not present in this checkout");
        }

        static readonly string[] Paths =
        {
            "Assets/ThirdParty/FX_UI/RuneLights/FX_UI_RuneLight.prefab",
            "Assets/ThirdParty/FX_UI/RuneLights/FX_UI_RuneLight 1.prefab",
            "Assets/ThirdParty/FX_UI/RuneLights/FX_UI_RuneLight 2.prefab",
            "Assets/ThirdParty/FX_UI/RuneLights/FX_UI_RuneLight 3.prefab",
            "Assets/ThirdParty/FX_UI/RuneLights/FX_UI_RuneLight 4.prefab",
            "Assets/ThirdParty/FX_UI/RuneLights/FX_UI_RuneLight 5.prefab"
        };

        [Test]
        public void V1RuneLights_AreAllHere_WithWorkingMaterials()
        {
            RequireRunes();
            foreach (var path in Paths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                Assert.IsNotNull(prefab, path);
                Assert.IsNotNull(RuneEffect.RuneTexture(prefab), path + ": rune circle texture");
                foreach (var r in prefab.GetComponentsInChildren<ParticleSystemRenderer>(true))
                {
                    Assert.IsNotNull(r.sharedMaterial, path + "/" + r.name);
                    Assert.IsNotNull(r.sharedMaterial.shader, path + "/" + r.name);
                    Assert.AreNotEqual("Hidden/InternalErrorShader", r.sharedMaterial.shader.name, path + "/" + r.name);
                }
            }
        }

        [Test]
        public void Cues_PlayTheSameRunesAsV1()
        {
            Assert.AreEqual(0, RuneEffect.IndexFor(SuccessCue.PerfectChime, 0));
            Assert.AreEqual(1, RuneEffect.IndexFor(SuccessCue.ComboChime, 0));
            Assert.AreEqual(2, RuneEffect.IndexFor(SuccessCue.MilestoneChime, 0));
            Assert.AreEqual(3, RuneEffect.IndexFor(SuccessCue.MilestoneChime, 1));
            Assert.AreEqual(4, RuneEffect.IndexFor(SuccessCue.MilestoneChime, 2));
            Assert.AreEqual(2, RuneEffect.IndexFor(SuccessCue.MilestoneChime, 3), "milestones cycle");
            Assert.AreEqual(5, RuneEffect.IndexFor(SuccessCue.SuperMilestoneChime, 0));
        }

        [Test]
        public void FlatLayers_LieOnTheFace_NotFlatToTheWorld()
        {
            RequireRunes();
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(Paths[3]);
            var face = new GameObject("Face");
            face.transform.rotation = Quaternion.Euler(-90f, 0f, 0f); // a side face: its up points along -Z... any non-up face
            var go = Object.Instantiate(prefab, face.transform, false);
            var flat = new System.Collections.Generic.HashSet<string>();
            foreach (var r in prefab.GetComponentsInChildren<ParticleSystemRenderer>(true))
                if (r.renderMode == ParticleSystemRenderMode.HorizontalBillboard) flat.Add(r.name);
            Assert.Greater(flat.Count, 0, "v1 draws its rune layers flat to the world");
            Assert.IsTrue(flat.Contains("Rune"));

            RuneEffect.LayFlat(go);
            foreach (var r in go.GetComponentsInChildren<ParticleSystemRenderer>(true))
            {
                Assert.AreNotEqual(ParticleSystemRenderMode.HorizontalBillboard, r.renderMode, r.name);
                if (flat.Contains(r.name))
                {
                    Assert.AreEqual(ParticleSystemRenderSpace.Local, r.alignment, r.name);
                    // The quad's normal (the renderer's forward) lines up with the face's normal.
                    float d = Mathf.Abs(Vector3.Dot(r.transform.forward, face.transform.up));
                    Assert.Greater(d, 0.99f, r.name + " lies on the face");
                }
            }
            Object.DestroyImmediate(face);
        }

        [Test]
        public void Recolour_TakesTheGlowPalette_KeepsV1sBrightnessAndFade()
        {
            var orange = new Color(1f, 0.48f, 0f, 0.47f);
            var lavender = new Color(0.8f, 0.6f, 1f);
            var c = RuneEffect.Retint(orange, lavender);
            Assert.AreEqual(orange.a, c.a, 1e-5f, "fade kept");
            Assert.AreEqual(lavender.r, c.r, 1e-5f);
            Assert.AreEqual(lavender.b, c.b, 1e-5f);
            Assert.AreEqual(0.5f * lavender.g, RuneEffect.Retint(new Color(0.5f, 0.2f, 0f, 1f), lavender).g, 1e-5f, "intensity kept");
        }

        [Test]
        public void RuneLights_BurnIntoHdr_SoTheyBloomStrongly()
        {
            RequireRunes();
            foreach (var path in Paths)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                var go = Object.Instantiate(prefab);
                RuneEffect.Brighten(go);
                foreach (var r in go.GetComponentsInChildren<ParticleSystemRenderer>(true))
                {
                    if (!r.sharedMaterial.HasProperty("_TintColor")) continue;
                    Color c = r.sharedMaterial.GetColor("_TintColor");
                    // The legacy additive shader doubles the tint: anything over 0.5 tint can pass the bloom threshold of 1.
                    Assert.GreaterOrEqual(c.maxColorComponent * 2f, 2f * RuneEffect.Bloom * 0.5f - 1e-4f, path + "/" + r.name);
                }
                Object.DestroyImmediate(go);
            }
            Assert.GreaterOrEqual(RuneEffect.Bloom, 3f, "much brighter than v1's materials");
        }

        [Test]
        public void RuneSize_KeepsV1Proportions()
        {
            Assert.AreEqual(1.1f, RuneEffect.ScaleFor(3f), 1e-5f, "a v1-sized block gets v1's scale");
            Assert.Greater(RuneEffect.ScaleFor(3.24f), RuneEffect.ScaleFor(3f));
        }

        [Test]
        public void RuneGhost_LingersAsTheRuneVanishes_ThenFadesSlowlyToA15PercentGhost()
        {
            Assert.AreEqual(0f, GlowBurst.RuneGhostAlpha(0.2f), 1e-5f, "nothing under the rune as it lights");
            Assert.AreEqual(SacredGeometryFx.RuneLingerAlpha, GlowBurst.RuneGhostAlpha(SacredGeometryFx.RuneHoldSeconds), 1e-5f,
                "the rune circle is still there when the particles vanish");
            Assert.AreEqual(5f, SacredGeometryFx.RuneGhostFade, 1e-5f, "3 s longer than the old 2 s fade (round 20)");
            float mid = GlowBurst.RuneGhostAlpha(SacredGeometryFx.RuneHoldSeconds + 2.5f);
            Assert.That(mid, Is.InRange(GlowEnvelope.GhostAlpha + 0.05f, SacredGeometryFx.RuneLingerAlpha - 0.05f), "still easing down");
            Assert.AreEqual(GlowEnvelope.GhostAlpha, GlowBurst.RuneGhostAlpha(SacredGeometryFx.RuneGhostSettle), 1e-5f);
            Assert.AreEqual(GlowEnvelope.GhostAlpha, GlowBurst.RuneGhostAlpha(600f), 1e-5f, "and stays (ruling R2)");
            Assert.LessOrEqual(SacredGeometryFx.RuneGhostSettle, GlowEnvelope.MaxSettleSeconds);
        }
    }
}
