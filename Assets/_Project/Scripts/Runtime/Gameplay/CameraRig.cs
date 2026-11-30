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
        [SerializeField] float followSharpness = 3f;
        [SerializeField] float orbitSeconds = 6f;
        [Tooltip("Structure radius that still fits at the base distance.")]
        [SerializeField] float baseRadius = 3f;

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

        /// <summary>Look toward <paramref name="focusY"/> and stay far enough back to see a structure of this radius.</summary>
        public void Frame(float focusY, float radius)
        {
            targetY = focusY;
            targetScale = Mathf.Max(1f, (radius + baseRadius) / (2f * baseRadius));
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
