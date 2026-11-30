using UnityEngine;

namespace SoothingStack.Gameplay
{
    /// <summary>
    /// Fixed three-quarter view of the central cube. It eases up toward the active stack and pulls back as
    /// the stacks grow outward, plus a slow orbit on milestones (ruling E3).
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class CameraRig : MonoBehaviour
    {
        [SerializeField] float distance = 11f;
        [SerializeField] float elevation = 7.5f;
        [SerializeField] float baseYaw = -40f;
        [SerializeField] float followSharpness = 2.5f;
        [SerializeField] float orbitSeconds = 6f;
        [Tooltip("Structure radius that still fits at the base distance.")]
        [SerializeField] float baseRadius = 3f;
        [Tooltip("Closest zoom (fraction of the base distance), used for a fresh 0-block face.")]
        [SerializeField] float minZoom = 0.92f;

        float targetY, currentY;
        float targetScale = 1f, currentScale = 1f;
        float orbitT = -1f;

        public Camera Cam { get; private set; }

        void Awake()
        {
            Cam = GetComponent<Camera>();
        }

        public void SnapTo(float focusY, float radius)
        {
            Frame(focusY, radius);
            currentY = targetY;
            currentScale = targetScale;
            orbitT = -1f;
            Apply(0f);
        }

        /// <summary>
        /// Look toward <paramref name="focusY"/> and set the zoom from the height of the stack now on top:
        /// close in on a fresh face, pulling back smoothly for a tall one.
        /// </summary>
        public void Frame(float focusY, float radius)
        {
            targetY = focusY;
            targetScale = Mathf.Max(minZoom, (radius + baseRadius) / (2f * baseRadius));
        }

        public void PlayMilestoneOrbit()
        {
            if (orbitT < 0f) orbitT = 0f;
        }

        void LateUpdate()
        {
            float k = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
            currentY = Mathf.Lerp(currentY, targetY, k);
            currentScale = Mathf.Lerp(currentScale, targetScale, k);

            float orbitYaw = 0f;
            if (orbitT >= 0f)
            {
                orbitT += Time.deltaTime / orbitSeconds;
                orbitYaw = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(orbitT)) * 360f;
                if (orbitT >= 1f) orbitT = -1f;
            }
            Apply(orbitYaw);
        }

        void Apply(float orbitYaw)
        {
            Quaternion yaw = Quaternion.Euler(0f, baseYaw + orbitYaw, 0f);
            Vector3 focus = new Vector3(0f, currentY, 0f);
            transform.position = focus + yaw * new Vector3(0f, elevation * currentScale, -distance * currentScale);
            transform.LookAt(focus);
        }
    }
}
