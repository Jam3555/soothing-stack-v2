using System.Collections.Generic;
using NUnit.Framework;
using SoothingStack.Atmosphere;
using SoothingStack.Controls;
using SoothingStack.Core;
using SoothingStack.Gameplay;
using UnityEngine;

namespace SoothingStack.Tests
{
    public class VisualsAndViewTests
    {
        // ---------- Floating blocks fix ----------

        [Test]
        public void Debris_WeldsOnlyOnceItHasSettledOnTheCube()
        {
            // First contact alone (a fast piece reports it a frame early) must not freeze it in the air.
            Assert.IsFalse(DebrisPiece.ShouldWeld(true, 6f, 0f, 0.02f));
            Assert.IsFalse(DebrisPiece.ShouldWeld(false, 0f, 1f, 1f));
            Assert.IsTrue(DebrisPiece.ShouldWeld(true, 0.1f, DebrisPiece.RestSeconds, 0.2f));
            // A piece still rocking on the cube welds in the end.
            Assert.IsTrue(DebrisPiece.ShouldWeld(true, 1f, 0f, DebrisPiece.MaxSettleSeconds));
        }

        // ---------- Palette ----------

        [Test]
        public void Bricks_MatchTheirFaceHue_AtTheBottom()
        {
            for (int face = 0; face < CubeFaces.Count; face++)
            {
                Color.RGBToHSV(BlockPalette.Block(face, 0), out float h, out _, out _);
                Color.RGBToHSV(BlockPalette.Plate(face), out float ph, out _, out _);
                Assert.AreEqual(ph, h, 0.01f, $"face {face}");
            }
        }

        [Test]
        public void Bricks_GetPalerAndBrighterUpTheStack_WithASubtleHueDrift()
        {
            for (int face = 0; face < CubeFaces.Count; face++)
            {
                Color.RGBToHSV(BlockPalette.Block(face, 0), out float h0, out float s0, out float v0);
                Color.RGBToHSV(BlockPalette.Block(face, BlockPalette.GradientLayers / 2), out _, out float s1, out float v1);
                Color.RGBToHSV(BlockPalette.Block(face, BlockPalette.GradientLayers), out float h2, out float s2, out float v2);
                Assert.Greater(s0, s1);
                Assert.Greater(s1, s2);
                Assert.Less(v0, v1);
                Assert.Less(v1, v2 + 1e-4f);
                float drift = Mathf.Abs(Mathf.DeltaAngle(h0 * 360f, h2 * 360f)) / 360f;
                Assert.That(drift, Is.InRange(0.02f, 0.06f), "the hue warms a touch as it climbs, staying in its family");
            }
        }

        [Test]
        public void Bricks_ArePastel()
        {
            for (int face = 0; face < CubeFaces.Count; face++)
            for (int layer = 0; layer < 60; layer += 5)
            {
                Color.RGBToHSV(BlockPalette.Block(face, layer), out _, out float s, out float v);
                Assert.LessOrEqual(s, 0.55f);
                Assert.GreaterOrEqual(v, 0.75f);
            }
        }

        // ---------- Concrete ----------

        [Test]
        public void Concrete_IsDeterministic_InRange_AndTiles()
        {
            const int size = 64;
            float seamX = 0f, inner = 0f;
            for (int y = 0; y < size; y++)
            {
                float a = ConcreteNoise.Height(0, y, size, 7), b = ConcreteNoise.Height(size - 1, y, size, 7);
                Assert.That(a, Is.InRange(0f, 1f));
                Assert.AreEqual(a, ConcreteNoise.Height(0, y, size, 7));
                seamX += Mathf.Abs(a - b);
                inner += Mathf.Abs(ConcreteNoise.Height(size / 2, y, size, 7) - ConcreteNoise.Height(size / 2 - 1, y, size, 7));
            }
            // Across the wrap edge the surface changes no more than between any two neighbours inside.
            Assert.Less(seamX, inner * 2.5f + 0.5f);
        }

        [Test]
        public void Concrete_AlbedoIsLightStone_SoTheBrickColourShows()
        {
            for (int i = 0; i < 200; i++)
                Assert.That(ConcreteNoise.Albedo(i * 7 % 256, i * 13 % 256, 256, 7), Is.InRange(0.6f, 1f));
        }

        [Test]
        public void BrickUVs_KeepTheSameGrainWhateverTheBrickSize()
        {
            // The top of a 3 x 0.5 x 3 slab spans 2 tiles; its 0.5-high side spans a third of a tile, not a full stretched tile.
            Vector2 a = BrickMesh.BoxUV(new Vector3(-0.5f, 0.5f, -0.5f), Vector3.up, new Vector3(3f, 0.5f, 3f));
            Vector2 b = BrickMesh.BoxUV(new Vector3(0.5f, 0.5f, 0.5f), Vector3.up, new Vector3(3f, 0.5f, 3f));
            Assert.AreEqual(2f, b.x - a.x, 1e-4f);
            Vector2 lo = BrickMesh.BoxUV(new Vector3(0.5f, -0.5f, 0f), Vector3.right, new Vector3(3f, 0.5f, 3f));
            Vector2 hi = BrickMesh.BoxUV(new Vector3(0.5f, 0.5f, 0f), Vector3.right, new Vector3(3f, 0.5f, 3f));
            Assert.AreEqual(0.5f / BrickMesh.UnitsPerTile, hi.y - lo.y, 1e-4f);
        }

        [TestCase(0f)]
        [TestCase(0.001f)]
        [TestCase(0.004f)]
        public void TinyBricks_StillHaveUsableTangents(float edge)
        {
            // A zero tangent on a normal-mapped brick lights to NaN, and bloom spreads NaN across the screen.
            var mesh = BrickMesh.For(new Vector3(edge, 0.5f, 3f));
            foreach (var t in mesh.tangents)
            {
                Assert.IsFalse(float.IsNaN(t.x) || float.IsNaN(t.y) || float.IsNaN(t.z));
                Assert.Greater(new Vector3(t.x, t.y, t.z).sqrMagnitude, 0.5f);
            }
        }

        // ---------- Camera ----------

        [Test]
        public void Camera_DefaultView_IsUnchanged()
        {
            // The old rig placed the camera at (0, 7.5, -11) rotated by the yaw.
            float pitch = Mathf.Atan2(7.5f, 11f) * Mathf.Rad2Deg;
            float dist = Mathf.Sqrt(7.5f * 7.5f + 11f * 11f);
            Vector3 expected = Quaternion.Euler(0f, -40f, 0f) * new Vector3(0f, 7.5f, -11f);
            Vector3 got = CameraRig.Offset(-40f, pitch, dist);
            Assert.Less(Vector3.Distance(expected, got), 1e-3f);
        }

        [Test]
        public void Camera_ZoomIsBounded()
        {
            Assert.AreEqual(CameraRig.MinUserZoom, CameraRig.ClampZoom(0.01f));
            Assert.AreEqual(CameraRig.MaxUserZoom, CameraRig.ClampZoom(50f));
            Assert.AreEqual(1f, CameraRig.ClampZoom(1f));
            Assert.GreaterOrEqual(CameraRig.MaxUserZoom, 3f, "far enough to see the whole monolith");
        }

        [Test]
        public void Input_WheelAndPinch_MapToNotches()
        {
            Assert.AreEqual(1f, PointerDragInput.WheelNotches(120f), 1e-4f);
            Assert.AreEqual(-1f, PointerDragInput.WheelNotches(-1f), 1e-4f);
            Assert.AreEqual(1f, PointerDragInput.PinchNotches(100f, 100f * PointerDragInput.PinchRatioPerNotch), 1e-3f);
            Assert.Less(PointerDragInput.PinchNotches(200f, 100f), 0f, "pinching in zooms out");
            Assert.AreEqual(0f, PointerDragInput.PinchNotches(0f, 100f));
        }

        // ---------- Environment ----------

        [Test]
        public void EachCoreShape_HasItsOwnEnvironment()
        {
            var names = new HashSet<string>();
            var horizons = new HashSet<Color>();
            foreach (CoreShape shape in System.Enum.GetValues(typeof(CoreShape)))
            {
                var style = EnvironmentPresets.For(shape);
                Assert.IsTrue(names.Add(style.name), $"{shape} needs its own name");
                Assert.IsTrue(horizons.Add(style.start.horizon), $"{shape} needs its own sky");
                Assert.Greater(style.fogDensity, 0f);
            }
        }

        [Test]
        public void Environment_SkyDriftsFromStartToGrown()
        {
            var style = EnvironmentPresets.For(CoreShape.Cube);
            Assert.AreEqual(style.start.top, style.SkyAt(0f).top);
            Assert.AreEqual(style.grown.top, style.SkyAt(1f).top);
            Assert.AreEqual(style.grown.top, style.SkyAt(5f).top);
            Assert.AreEqual(style.SkyAt(0.5f).horizon, style.FogAt(0.5f));
        }
    }
}
