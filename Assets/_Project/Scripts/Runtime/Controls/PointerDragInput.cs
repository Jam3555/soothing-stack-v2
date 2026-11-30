using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace SoothingStack.Controls
{
    /// <summary>
    /// New Input System reader, the same for touch (phone) and mouse (desktop test builds).
    /// A short press with little movement is a tap (drop). Pressing and dragging turns the cube freely.
    /// Keyboard: Space/Enter drop, arrows or WASD turn a quarter, N unlocks the next face (playtest), Esc ends the run.
    /// </summary>
    public class PointerDragInput : MonoBehaviour
    {
        [Tooltip("Movement (fraction of screen width) before a press becomes a drag.")]
        [SerializeField] float dragStartFraction = 0.02f;
        [Tooltip("Longest press that still counts as a tap.")]
        [SerializeField] float maxTapSeconds = 0.35f;
        [Tooltip("Top part of the screen reserved for HUD buttons (fraction of height). Presses there are ignored.")]
        [SerializeField] float hudBandFraction = 0.12f;

        public event Action Tapped;
        public event Action DragBegan;
        /// <summary>Pointer movement in pixels since the last call.</summary>
        public event Action<Vector2> Dragged;
        public event Action DragEnded;
        /// <summary>Keyboard quarter turns: (x = +1 right / -1 left, y = +1 up / -1 down).</summary>
        public event Action<Vector2Int> Turned;
        public event Action UnlockNextPressed;
        public event Action EndRunPressed;

        public float HudBandFraction => hudBandFraction;

        bool tracking;
        bool dragging;
        Vector2 startPos;
        Vector2 lastPos;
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
            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) Turned?.Invoke(new Vector2Int(-1, 0));
            if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) Turned?.Invoke(new Vector2Int(1, 0));
            if (kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame) Turned?.Invoke(new Vector2Int(0, 1));
            if (kb.downArrowKey.wasPressedThisFrame || kb.sKey.wasPressedThisFrame) Turned?.Invoke(new Vector2Int(0, -1));
            if (kb.nKey.wasPressedThisFrame) UnlockNextPressed?.Invoke();
            if (kb.escapeKey.wasPressedThisFrame) EndRunPressed?.Invoke();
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
