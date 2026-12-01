using UnityEngine;

namespace SoothingStack.Gameplay
{
    /// <summary>
    /// Three-quarter view of the central cube. It eases toward the active stack and pulls back as stacks grow,
    /// with a slow orbit on milestones (ruling E3). The player zooms (mouse wheel / pinch) and orbits (any drag) freely;
    /// the view stays wherever it is left. Only C / Home eases it back to the starting view.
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
        [Tooltip("Closest automatic zoom (fraction of the base distance), used for a fresh 0-block face.")]
        [SerializeField] float minZoom = 0.92f;

        [Header("Free view")]
        [Tooltip("Degrees of orbit per full screen width of drag.")]
        [SerializeField] float orbitDegreesPerScreen = 240f;
        [Tooltip("Zoom change per mouse-wheel notch (multiplicative).")]
        [SerializeField] float zoomPerNotch = 0.12f;
        [SerializeField] float viewSharpness = 10f;
        [SerializeField] float returnSharpness = 3f;

        /// <summary>Closest and furthest the player can zoom, as multiples of the automatic framing.</summary>
        public const float MinUserZoom = 0.45f;
        public const float MaxUserZoom = 3.5f;
        /// <summary>Pitch limits (degrees above the horizon); slightly below lets the player look up at the base.</summary>
        public const float MinPitch = -85f;
        public const float MaxPitch = 85f;
        /// <summary>Keyboard orbit steps.</summary>
        public const float YawStep = 90f;
        public const float PitchStep = 45f;
        /// <summary>Glide to a newly opened face: how long, and the view it ends on.</summary>
        public const float FlySeconds = 2.8f;
        public const float SidePitch = 8f;
        public const float BottomPitch = -75f;

        float flyT = -1f, flyFromYaw, flyToYaw, flyFromPitch, flyToPitch;
        public bool IsFlying => flyT >= 0f;

        Vector3 targetFocus, currentFocus;
        float targetScale = 1f, currentScale = 1f;
        float orbitT = -1f;

        float userZoomTarget = 1f, userZoom = 1f;
        float userYawTarget, userYaw;
        float userPitchTarget, userPitch;
        bool returning;

        public Camera Cam { get; private set; }
        public float BasePitch => Mathf.Atan2(elevation, distance) * Mathf.Rad2Deg;
        public float BaseDistance => Mathf.Sqrt(elevation * elevation + distance * distance);
        /// <summary>True while the player has turned the view away from the play view.</summary>
        public bool IsInspecting => Mathf.Abs(userYawTarget) > 0.5f || Mathf.Abs(userPitchTarget) > 0.5f;

        void Awake()
        {
            Cam = GetComponent<Camera>();
        }

        public void SnapTo(Vector3 focus, float radius)
        {
            Frame(focus, radius);
            currentFocus = targetFocus;
            currentScale = targetScale;
            orbitT = -1f;
            userYaw = userYawTarget = 0f;
            userPitch = userPitchTarget = 0f;
            returning = false;
            Apply(0f);
        }

        /// <summary>
        /// Look toward <paramref name="focus"/> (part way up the stack in play, on whichever face it is) and set the
        /// zoom from that stack's height: close in on a fresh face, pulling back smoothly for a tall one.
        /// </summary>
        public void Frame(Vector3 focus, float radius)
        {
            targetFocus = focus;
            targetScale = Mathf.Max(minZoom, (radius + baseRadius) / (2f * baseRadius));
        }

        public void PlayMilestoneOrbit()
        {
            if (orbitT < 0f && !IsFlying) orbitT = 0f;
        }

        /// <summary>
        /// Total yaw and pitch (degrees) of a view that looks straight at the face with world normal
        /// <paramref name="normal"/>: from the front for a side face, from above for the top, from below for the bottom.
        /// </summary>
        public static Vector2 ViewFor(Vector3 normal, float currentYaw, float basePitch)
        {
            if (normal.y > 0.7f) return new Vector2(currentYaw, basePitch);
            if (normal.y < -0.7f) return new Vector2(currentYaw, BottomPitch);
            return new Vector2(Mathf.Atan2(-normal.x, -normal.z) * Mathf.Rad2Deg, SidePitch);
        }

        /// <summary>A slow, eased glide round the cube to face <paramref name="worldNormal"/> (like the milestone orbit).
        /// The player can take over at any moment by dragging.</summary>
        public void FlyTo(Vector3 worldNormal)
        {
            Vector2 view = ViewFor(worldNormal, baseYaw + userYaw, BasePitch);
            float toUser = view.x - baseYaw;
            flyFromYaw = userYaw;
            flyToYaw = userYaw + Mathf.DeltaAngle(userYaw, toUser);
            flyFromPitch = userPitch;
            flyToPitch = Mathf.Clamp(view.y - BasePitch, MinPitch - BasePitch, MaxPitch - BasePitch);
            flyT = 0f;
            orbitT = -1f;
            returning = false;
        }

        /// <summary>Zoom by wheel notches or pinch steps (positive = closer).</summary>
        public void Zoom(float steps)
        {
            userZoomTarget = ClampZoom(userZoomTarget * Mathf.Exp(-steps * zoomPerNotch));
        }

        /// <summary>Free orbit from a pointer drag in pixels.</summary>
        public void Orbit(Vector2 pixelDelta)
        {
            returning = false;
            flyT = -1f;
            float k = orbitDegreesPerScreen / Mathf.Max(1f, Screen.width);
            userYawTarget += pixelDelta.x * k;
            userPitchTarget = Mathf.Clamp(userPitchTarget - pixelDelta.y * k, MinPitch - BasePitch, MaxPitch - BasePitch);
        }

        /// <summary>Keyboard orbit: quarter turns round the cube (x), and tilting over or under it (y).</summary>
        public void OrbitSteps(Vector2Int steps)
        {
            returning = false;
            flyT = -1f;
            userYawTarget -= steps.x * YawStep;
            userPitchTarget = Mathf.Clamp(userPitchTarget - steps.y * PitchStep, MinPitch - BasePitch, MaxPitch - BasePitch);
        }

        /// <summary>Eases the orbit back to the play view. Zoom stays where the player left it.</summary>
        public void ReturnToPlayView()
        {
            if (!IsInspecting) return;
            returning = true;
            // Come home the short way round.
            userYawTarget = Mathf.Repeat(userYawTarget + 180f, 360f) - 180f;
            userYaw = userYawTarget + Mathf.DeltaAngle(userYawTarget, userYaw);
            userYawTarget = 0f;
            userPitchTarget = 0f;
        }

        public static float ClampZoom(float zoom) => Mathf.Clamp(zoom, MinUserZoom, MaxUserZoom);

        /// <summary>Camera offset from the focus for a yaw, pitch (degrees above the horizon) and distance.</summary>
        public static Vector3 Offset(float yawDegrees, float pitchDegrees, float dist)
            => Quaternion.Euler(pitchDegrees, yawDegrees, 0f) * new Vector3(0f, 0f, -dist);

        void LateUpdate()
        {
            float k = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
            currentFocus = Vector3.Lerp(currentFocus, targetFocus, k);
            currentScale = Mathf.Lerp(currentScale, targetScale, k);

            if (flyT >= 0f)
            {
                flyT += Time.deltaTime / FlySeconds;
                float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(flyT));
                userYaw = userYawTarget = Mathf.Lerp(flyFromYaw, flyToYaw, s);
                userPitch = userPitchTarget = Mathf.Lerp(flyFromPitch, flyToPitch, s);
                if (flyT >= 1f) flyT = -1f;
            }
            else
            {
                float kv = 1f - Mathf.Exp(-(returning ? returnSharpness : viewSharpness) * Time.deltaTime);
                userYaw = Mathf.Lerp(userYaw, userYawTarget, kv);
                userPitch = Mathf.Lerp(userPitch, userPitchTarget, kv);
            }
            userZoom = Mathf.Lerp(userZoom, userZoomTarget, 1f - Mathf.Exp(-viewSharpness * Time.deltaTime));
            if (returning && Mathf.Abs(userYaw) < 0.05f && Mathf.Abs(userPitch) < 0.05f) returning = false;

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
            Vector3 focus = currentFocus;
            float pitch = Mathf.Clamp(BasePitch + userPitch, MinPitch, MaxPitch);
            transform.position = focus + Offset(baseYaw + orbitYaw + userYaw, pitch, BaseDistance * currentScale * userZoom);
            transform.LookAt(focus);
        }
    }
}
