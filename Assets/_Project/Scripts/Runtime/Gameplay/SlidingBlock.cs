using UnityEngine;

namespace SoothingStack.Gameplay
{
    /// <summary>Moves a block back and forth across the active face, in core-local space.</summary>
    public class SlidingBlock : MonoBehaviour
    {
        public bool AlongX { get; private set; }
        public float Speed { get; set; }

        float range;
        float centerOther;
        float y;
        float position;
        int direction = 1;

        /// <param name="alongX">Slide along local X (else local Z).</param>
        /// <param name="slideCenter">Centre of travel on the slide axis.</param>
        /// <param name="otherCenter">Fixed coordinate on the other axis.</param>
        public void Begin(bool alongX, float slideCenter, float otherCenter, float halfRange, float localY, float speed, bool startFromMin)
        {
            AlongX = alongX;
            centerOther = otherCenter;
            range = halfRange;
            y = localY;
            Speed = speed;
            this.slideCenter = slideCenter;
            position = startFromMin ? -range : range;
            direction = startFromMin ? 1 : -1;
            Apply();
            enabled = true;
        }

        float slideCenter;

        /// <summary>Current centre on the slide axis (core-local).</summary>
        public float AxisPosition => slideCenter + position;

        void Update()
        {
            position += direction * Speed * Time.deltaTime;
            if (position > range) { position = range; direction = -1; }
            else if (position < -range) { position = -range; direction = 1; }
            Apply();
        }

        void Apply()
        {
            float a = slideCenter + position;
            transform.localPosition = AlongX ? new Vector3(a, y, centerOther) : new Vector3(centerOther, y, a);
        }
    }
}
