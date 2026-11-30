using UnityEngine;

namespace SoothingStack.Gameplay
{
    /// <summary>Fixed three-quarter view that rises with the monolith, plus a slow orbit on milestones (ruling B8).</summary>
    [RequireComponent(typeof(Camera))]
    public class CameraRig : MonoBehaviour
    {
        [SerializeField] float distance = 11f;
        [SerializeField] float elevation = 7.5f;
        [SerializeField] float baseYaw = -40f;
        [SerializeField] float followSharpness = 3f;
        [SerializeField] float orbitSeconds = 6f;

        float targetY;
        float currentY;
        float orbitT = -1f;

        public Camera Cam { get; private set; }

        void Awake()
        {
            Cam = GetComponent<Camera>();
        }

        public void SnapTo(float y)
        {
            targetY = currentY = y;
            orbitT = -1f;
            Apply(0f);
        }

        public void Follow(float y) => targetY = y;

        public void PlayMilestoneOrbit()
        {
            if (orbitT < 0f) orbitT = 0f;
        }

        void LateUpdate()
        {
            currentY = Mathf.Lerp(currentY, targetY, 1f - Mathf.Exp(-followSharpness * Time.deltaTime));

            float orbitYaw = 0f;
            if (orbitT >= 0f)
            {
                orbitT += Time.deltaTime / orbitSeconds;
                float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(orbitT));
                orbitYaw = s * 360f;
                if (orbitT >= 1f) orbitT = -1f;
            }
            Apply(orbitYaw);
        }

        void Apply(float orbitYaw)
        {
            Quaternion yaw = Quaternion.Euler(0f, baseYaw + orbitYaw, 0f);
            Vector3 focus = new Vector3(0f, currentY, 0f);
            transform.position = focus + yaw * new Vector3(0f, elevation, -distance);
            transform.LookAt(focus + Vector3.up * 0.5f);
        }
    }
}
