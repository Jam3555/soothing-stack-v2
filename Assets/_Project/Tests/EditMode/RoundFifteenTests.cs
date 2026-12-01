using NUnit.Framework;
using SoothingStack.Gameplay;
using UnityEngine;

namespace SoothingStack.Tests
{
    public class RoundFifteenTests
    {
        [Test]
        public void Gel_CastsShadows_AndFeedsScreenSpaceAO()
        {
            var m = new Material(Shader.Find(GelMaterial.ShaderName));
            Assert.GreaterOrEqual(m.FindPass("ShadowCaster"), 0, "bricks cast soft shadows");
            Assert.GreaterOrEqual(m.FindPass("DepthNormals"), 0, "SSAO can see the bricks");
            Object.DestroyImmediate(m);
        }

        [Test]
        public void Shadows_AreSoftAndTinted_NeverBlack()
        {
            var m = new Material(Shader.Find(GelMaterial.ShaderName));
            Assert.LessOrEqual(m.GetFloat("_ShadowStrength"), 0.6f, "partial, not a hard cut");
            Color tint = m.GetColor("_ShadowTint");
            Assert.Greater(tint.maxColorComponent, 0.6f, "a lavender hush, not black");
            Object.DestroyImmediate(m);
        }

        [Test]
        public void SceneBricks_HaveSubtleReliefAndContactShade_CoreHasSubtleConcrete()
        {
            var bricks = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/GreyboxStone.mat");
            Assert.IsNotNull(bricks.GetTexture("_BumpMap"));
            Assert.That(bricks.GetFloat("_BumpScale"), Is.InRange(0.05f, 0.4f), "a whisper of relief");
            Assert.That(bricks.GetFloat("_ContactAO"), Is.InRange(0.05f, 0.25f), "a light touch");

            var core = new Material(bricks);
            GelMaterial.SetTranslucent(core, MonolithGame.CoreOpacity);
            GelMaterial.SetCoreConcrete(core);
            Assert.That(core.GetFloat("_Cloud"), Is.InRange(0.3f, 0.6f), "concrete you can see, gently");
            Assert.That(core.GetFloat("_BumpScale"), Is.InRange(0.1f, 0.4f), "faint relief");
            Assert.AreEqual(0f, core.GetFloat("_ContactAO"), "no brick seams on the core");
            Assert.IsFalse(GelMaterial.IsOpaque(core), "still clear");
            Object.DestroyImmediate(core);
        }
    }
}
