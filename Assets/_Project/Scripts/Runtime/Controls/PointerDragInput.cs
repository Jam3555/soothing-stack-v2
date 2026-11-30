using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SoothingStack.Controls
{
    /// <summary>
    /// New Input System reader, the same for touch (phone) and mouse (desktop test builds).
    /// One finger / left mouse: a short press with little movement is a tap (drop); press and drag turns the cube.
    /// Free view: mouse wheel or pinch zooms; right- or middle-drag, or a two-finger drag, orbits the camera.
    /// Keyboard: Space/Enter drop, arrows or WASD turn a quarter, +/- zoom, C recentres the view,
    /// N unlocks the next face (playtest), Esc ends the run.
    /// </summary>
    public class PointerDragInput : MonoBehaviour
    {
        [Tooltip("Movement (fraction of screen width) before a press becomes a drag.")]
        [SerializeField] float dragStartFraction = 0.02f;
        [Tooltip("Longest press that still counts as a tap.")]
        [SerializeField] float maxTapSeconds = 0.35f;
        [Tooltip("Top part of the screen reserved for HUD buttons (fraction of height). Presses there are ignored.")]
        [SerializeField] float hudBandFraction = 0.07f;

        public event Action Tapped;
        public event Action DragBegan;
        /// <summary>Pointer movement in pixels since the last call.</summary>
        public event Action<Vector2> Dragged;
        public event Action DragEnded;
        /// <summary>Keyboard quarter turns: (x = +1 right / -1 left, y = +1 up / -1 down).</summary>
        public event Action<Vector2Int> Turned;
        /// <summary>Zoom in wheel notches (positive = closer).</summary>
        public event Action<float> Zoomed;
        /// <summary>Free camera orbit, in pixels of drag.</summary>
        public event Action<Vector2> Orbited;
        public event Action RecentrePressed;
        public event Action UnlockNextPressed;
        public event Action EndRunPressed;

        public float HudBandFraction => hudBandFraction;

        /// <summary>A pinch that changes finger spacing by this ratio counts as one wheel notch.</summary>
        public const float PinchRatioPerNotch = 1.12f;

        bool tracking;
        bool dragging;
        Vector2 startPos;
        Vector2 lastPos;
        float startTime;

        bool twoFinger;
        float lastPinch;
        Vector2 lastMid;

        bool orbiting;
        Vector2 lastOrbitPos;

        void Update()
        {
            ReadKeyboard();
            if (ReadTwoFingers()) return;
            ReadMouseView();
            ReadPointer();
        }

        void ReadKeyboard()
        {
            var kb = Keyboard.current;
            if (kb == null) return;
            if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame) Tapped?.Invoke();
            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) Turned?.Invoke(new Vector2Int(-1, 0));
            if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) Turned?.Invoke(new Vector2Int(1, 0));
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) Turned?.Invoke(new Vector2Int(0, 1));
            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) Turned?.Invoke(new Vector2Int(0, -1));
            if (kb.equalsKey.wasPressedThisFrame || kb.numpadPlusKey.wasPressedThisFrame) Zoomed?.Invoke(1f);
            if (kb.minusKey.wasPressedThisFrame || kb.numpadMinusKey.wasPressedThisFrame) Zoomed?.Invoke(-1f);
            if (kb.cKey.wasPressedThisFrame || kb.homeKey.wasPressedThisFrame) RecentrePressed?.Invoke();
            if (kb.nKey.wasPressedThisFrame) UnlockNextPressed?.Invoke();
            if (kb.escapeKey.wasPressedThisFrame) EndRunPressed?.Invoke();
        }

        /// <summary>Mouse wheel zoom and right/middle-drag orbit.</summary>
        void ReadMouseView()
        {
            var mouse = Mouse.current;
            if (mouse == null) return;

            float wheel = mouse.scroll.ReadValue().y;
            if (Mathf.Abs(wheel) > 0.01f) Zoomed?.Invoke(WheelNotches(wheel));

            bool held = mouse.rightButton.isPressed || mouse.middleButton.isPressed;
            Vector2 pos = mouse.position.ReadValue();
            if (held && !orbiting)
            {
                orbiting = true;
                lastOrbitPos = pos;
            }
            else if (held)
            {
                if (pos != lastOrbitPos) Orbited?.Invoke(pos - lastOrbitPos);
                lastOrbitPos = pos;
            }
            else
            {
                orbiting = false;
            }
        }

        /// <summary>Windows reports 120 per wheel notch; some devices report 1. Either becomes notches.</summary>
        public static float WheelNotches(float raw) => Mathf.Abs(raw) >= 20f ? raw / 120f : raw;

        /// <summary>Wheel-notch equivalent of a pinch from <paramref name="before"/> to <paramref name="after"/> spacing.</summary>
        public static float PinchNotches(float before, float after)
            => before <= 0f || after <= 0f ? 0f : Mathf.Log(after / before) / Mathf.Log(PinchRatioPerNotch);

        /// <summary>Two fingers: pinch to zoom and drag to orbit. Returns true while it owns the touch input.</summary>
        bool ReadTwoFingers()
        {
            var ts = Touchscreen.current;
            if (ts == null)
            {
                twoFinger = false;
                return false;
            }

            int count = 0;
            Vector2 a = default, b = default;
            foreach (var touch in ts.touches)
            {
                if (!touch.press.isPressed) continue;
                if (count == 0) a = touch.position.ReadValue();
                else if (count == 1) b = touch.position.ReadValue();
                count++;
            }

            if (count >= 2)
            {
                float spacing = Vector2.Distance(a, b);
                Vector2 mid = (a + b) * 0.5f;
                if (!twoFinger)
                {
                    twoFinger = true;
                    // The first finger's press must not become a tap or a cube turn.
                    if (dragging) DragEnded?.Invoke();
                    dragging = false;
                    tracking = false;
                }
                else
                {
                    float notches = PinchNotches(lastPinch, spacing);
                    if (Mathf.Abs(notches) > 0.001f) Zoomed?.Invoke(notches);
                    if (mid != lastMid) Orbited?.Invoke(mid - lastMid);
                }
                lastPinch = spacing;
                lastMid = mid;
                return true;
            }

            if (twoFinger)
            {
                // Stay out of the way until every finger has lifted, so the last finger is not read as a tap.
                if (count == 0) twoFinger = false;
                return true;
            }
            return false;
        }

        void ReadPointer()
        {
            var pointer = Pointer.current;
            if (pointer == null) return;

            Vector2 pos = pointer.position.ReadValue();

            if (pointer.press.wasPressedThisFrame)
            {
                tracking = pos.y < Screen.height * (1f - hudBandFraction);
                dragging = false;
                startPos = lastPos = pos;
                startTime = Time.unscaledTime;
            }

            if (!tracking) return;

            if (pointer.press.isPressed)
            {
                if (!dragging && (pos - startPos).magnitude > Screen.width * dragStartFraction)
                {
                    dragging = true;
                    DragBegan?.Invoke();
                    Dragged?.Invoke(pos - startPos);
                }
                else if (dragging && pos != lastPos)
                {
                    Dragged?.Invoke(pos - lastPos);
                }
                lastPos = pos;
            }

            if (pointer.press.wasReleasedThisFrame)
            {
                tracking = false;
                if (dragging)
                {
                    dragging = false;
                    DragEnded?.Invoke();
                }
                else if (Time.unscaledTime - startTime <= maxTapSeconds)
                {
                    Tapped?.Invoke();
                }
            }
        }
    }
}
