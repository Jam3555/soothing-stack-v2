using NUnit.Framework;
using SoothingStack.Core;
using SoothingStack.Gameplay;
using UnityEngine;

namespace SoothingStack.Tests
{
    public class GelLookTests
    {
        [Test]
        public void GelShader_IsAvailable_AndTranslucent()
        {
            var shader = Shader.Find("SoothingStack/Gel");
            Assert.IsNotNull(shader);
            var m = new Material(shader);
            Assert.IsTrue(m.HasProperty("_BaseColor"), "existing colour changes keep working");
            Assert.Less(m.GetFloat("_Opacity"), 1f, "see-through");
            Assert.Greater(m.GetFloat("_EdgeOpacity"), m.GetFloat("_Opacity"), "edges thicken like jelly");
            Assert.GreaterOrEqual(m.renderQueue, 3000, "drawn as transparent");
            Object.DestroyImmediate(m);
        }

        [Test]
        public void SceneBricks_AreSolidGel_WithADimRockTexture()
        {
            var m = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>("Assets/_Project/Materials/GreyboxStone.mat");
            Assert.IsNotNull(m);
            Assert.AreEqual("SoothingStack/Gel", m.shader.name);
            Assert.IsTrue(GelMaterial.IsOpaque(m), "bricks are opaque");
            Assert.AreEqual(1f, m.GetFloat("_Opacity"));
            Assert.IsNotNull(m.GetTexture("_BaseMap"), "rock texture");
            Assert.Greater(m.GetFloat("_Cloud"), 0f);
            Assert.LessOrEqual(m.GetFloat("_Cloud"), 0.35f, "kept dim and subtle");
        }

        [Test]
        public void Core_StaysTranslucent_WhileBricksAreSolid()
        {
            var m = new Material(Shader.Find(GelMaterial.ShaderName));
            GelMaterial.SetOpaque(m);
            Assert.IsTrue(GelMaterial.IsOpaque(m));
            GelMaterial.SetTranslucent(m, MonolithGame.CoreOpacity);
            Assert.IsFalse(GelMaterial.IsOpaque(m));
            Assert.GreaterOrEqual(m.renderQueue, 3000);
            Object.DestroyImmediate(m);
        }

        [Test]
        public void Core_Is15PercentBigger()
        {
            Assert.AreEqual(3f * 1.15f, MonolithGame.CoreSize, 1e-4f);
        }

        [Test]
        public void Core_IsClearer_AndGlows()
        {
            var m = new Material(Shader.Find("SoothingStack/Gel"));
            Assert.Less(MonolithGame.CoreOpacity, m.GetFloat("_Opacity"));
            Assert.Greater(MonolithGame.CoreGlow, m.GetFloat("_Glow"));
            Object.DestroyImmediate(m);
            Color.RGBToHSV(MonolithGame.CoreGlowColour(new Color(0.3f, 0.3f, 0.4f)), out _, out _, out float v);
            Assert.GreaterOrEqual(v, 0.65f, "even the darkest environment's core is light");
        }

        [Test]
        public void LockedFaces_ArePale_NotDark()
        {
            for (int f = 0; f < CubeFaces.Count; f++)
            {
                Color.RGBToHSV(BlockPalette.Locked(f), out _, out _, out float v);
                Assert.GreaterOrEqual(v, 0.7f);
            }
        }
    }
}
