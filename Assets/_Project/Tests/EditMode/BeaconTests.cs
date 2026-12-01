using NUnit.Framework;
using SoothingStack.Gameplay;
using UnityEngine;

namespace SoothingStack.Tests
{
    public class BeaconTests
    {
        [Test]
        public void Breath_IsSlowAndSmooth_NeverAFlash()
        {
            Assert.GreaterOrEqual(Beacon.BreathSeconds, 3f, "meditative, not urgent");
            float worstStep = 0f;
            for (float t = 0f; t < Beacon.BreathSeconds * 2f; t += 1f / 60f)
            {
                float b = Beacon.Breath(t);
                Assert.That(b, Is.InRange(0f, 1f));
                worstStep = Mathf.Max(worstStep, Mathf.Abs(Beacon.Breath(t + 1f / 60f) - b));
            }
            Assert.Less(worstStep, 0.02f, "no frame-to-frame jump: a breath, not a blink");
            Assert.AreEqual(Beacon.Breath(0.3f), Beacon.Breath(0.3f + Beacon.BreathSeconds), 1e-4f, "steady rhythm");
        }

        [Test]
        public void FaceGlow_AndTopBrick_BreatheTogether()
        {
            float inBreath = Beacon.BreathSeconds * 0.5f;
            Assert.Greater(FaceHalo.Level(true, true, inBreath), FaceHalo.Level(true, true, 0f), "brightest on the in-breath");
            Assert.AreEqual(FaceHalo.TargetLevel, FaceHalo.Level(true, true, inBreath), 1e-4f);
            Assert.Greater(Beacon.TopPulse, 0.3f, "the top brick visibly breathes");
        }

        [Test]
        public void EdgeCue_OnlyWhenTheBeaconFaceIsTurnedAway()
        {
            Assert.IsFalse(Beacon.NeedsCue(Vector3.up, new Vector3(0f, 1f, -1f)), "in view: no cue");
            Assert.IsTrue(Beacon.NeedsCue(Vector3.back, new Vector3(0f, 0.5f, 1f)), "far side: cue");
            Assert.IsTrue(Beacon.NeedsCue(Vector3.down, new Vector3(0f, 1f, -1f)), "underneath: cue");
            Assert.LessOrEqual(Beacon.CueAlpha(1f), 0.4f, "always faint");
            Assert.Greater(Beacon.CueAlpha(0f), 0f);
        }

        [Test]
        public void EdgeCue_SitsOnTheScreenEdge_OnTheSideToOrbitToward()
        {
            var size = new Vector2(600f, 1000f);
            Vector2 right = Beacon.EdgePoint(size, Vector2.right, 0f);
            Assert.AreEqual(600f, right.x, 1e-3f);
            Assert.AreEqual(500f, right.y, 1e-3f);
            Vector2 diag = Beacon.EdgePoint(size, new Vector2(1f, 1f).normalized, 20f);
            Assert.AreEqual(580f, diag.x, 1e-2f, "hits the nearer edge, inset by the margin");

            Assert.AreEqual(Vector2.left, Beacon.ScreenDirection(new Vector2(300f, 500f), new Vector2(100f, 500f), 5f));
            Assert.AreEqual(Vector2.right, Beacon.ScreenDirection(new Vector2(300f, 500f), new Vector2(100f, 500f), -5f), "behind the camera: flip");
            Assert.AreEqual(Vector2.down, Beacon.ScreenDirection(new Vector2(300f, 500f), new Vector2(300f, 500f), 5f), "dead behind: any way round");
        }
    }
}
