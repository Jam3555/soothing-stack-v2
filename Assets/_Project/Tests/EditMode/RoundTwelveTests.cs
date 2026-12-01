using NUnit.Framework;
using SoothingStack.Core;
using SoothingStack.Gameplay;
using UnityEngine;

namespace SoothingStack.Tests
{
    public class RoundTwelveTests
    {
        static int Presented(float yaw, float pitch, int current, System.Func<int, bool> open)
        {
            Vector3 camPos = CameraRig.Offset(yaw, pitch, 13f);
            Quaternion look = Quaternion.LookRotation(-camPos);
            return CubeFaces.PresentedFace(Quaternion.identity, camPos.normalized, look * Vector3.up, current, open);
        }

        [Test]
        public void OrbitingPastALockedFace_KeepsPlayOnTheOpenFace()
        {
            // Only the top is open: from the side, and even from below, play stays on top.
            System.Func<int, bool> topOnly = i => i == 0;
            Assert.AreEqual(0, Presented(0f, 5f, 0, topOnly));
            Assert.AreEqual(0, Presented(-90f, -80f, 0, topOnly));
        }

        [Test]
        public void OrbitingToAnOpenSideFace_MovesPlayThere()
        {
            System.Func<int, bool> topAndFront = i => i == 0 || i == 1;
            Assert.AreEqual(1, Presented(0f, 5f, 0, topAndFront));
            Assert.AreEqual(0, Presented(-90f, 5f, 0, topAndFront), "the right face is locked, so the top keeps play");
        }

        [Test]
        public void TheBottomFace_CanBeReachedByOrbitingUnderneath()
        {
            Assert.LessOrEqual(CameraRig.MinPitch, -80f);
            int bottom = Presented(-40f, CameraRig.MinPitch, -1, null);
            Assert.AreEqual(Vector3.down, CubeFaces.Normal(bottom));
        }
    }
}
