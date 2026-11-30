using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SoothingStack.Controls
{
    /// <summary>
    /// New Input System gesture reader. Works the same for touch (phone) and mouse (desktop test builds):
    /// a short press with little movement is a tap (drop), and a horizontal drag is a swipe (rotate core).
    /// Keyboard: Space/Enter drop, Left/Right or A/D rotate.
    /// </summary>
    public class SwipeTapInput : MonoBehaviour
    {
        [Tooltip("Horizontal drag needed for a swipe, as a fraction of screen width.")]
        [SerializeField] float swipeFraction = 0.08f;
        [Tooltip("Longest press that still counts as a tap.")]
        [SerializeField] float maxTapSeconds = 0.4f;
        [Tooltip("Top part of the screen reserved for HUD buttons (fraction of height). Presses there are ignored.")]
        [SerializeField] float hudBandFraction = 0.12f;

        public event Action Tapped;
        /// <summary>+1 = swipe right, -1 = swipe left.</summary>
        public event Action<int> Swiped;

        bool tracking;
        bool swipeFired;
        Vector2 startPos;
        float startTime;

        void Update()
        {
            ReadKeyboard();
            ReadPointer();
        }

        void ReadKeyboard()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) Tapped?.Invoke();
            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) Swiped?.Invoke(-1);
            if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) Swiped?.Invoke(+1);
        }

        void ReadPointer()
        {
            var pointer = Pointer.current;
            if (pointer == null) return;

            Vector2 pos = pointer.position.ReadValue();

            if (pointer.press.wasPressedThisFrame)
            {
                tracking = pos.y < Screen.height * (1f - hudBandFraction);
                swipeFired = false;
                startPos = pos;
                startTime = Time.unscaledTime;
            }

            if (!tracking) return;

            float dx = pos.x - startPos.x;
            float dy = pos.y - startPos.y;
            float threshold = Screen.width * swipeFraction;

            // Fire the swipe as soon as the drag is long enough, so rotation feels immediate.
            if (!swipeFired && Mathf.Abs(dx) > threshold && Mathf.Abs(dx) > Mathf.Abs(dy) * 1.2f)
            {
                swipeFired = true;
                Swiped?.Invoke(dx > 0 ? 1 : -1);
            }

            if (pointer.press.wasReleasedThisFrame)
            {
                tracking = false;
                bool shortPress = Time.unscaledTime - startTime <= maxTapSeconds;
                bool barelyMoved = new Vector2(dx, dy).magnitude < threshold * 0.5f;
                if (!swipeFired && shortPress && barelyMoved) Tapped?.Invoke();
            }
        }
    }
}
