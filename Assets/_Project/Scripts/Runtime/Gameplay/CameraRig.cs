using UnityEngine;

namespace SoothingStack.Gameplay
{
    /// <summary>
    /// Three-quarter view of the central cube. Every face has its own resting view: the default view of the top face,
    /// turned so that face is "up" (its stack rises up the screen, blocks fall down the screen toward it). The camera
    /// glides to a face's resting view when that face opens, and C / Home glides back to the resting view of the face
    /// in play. Any drag orbits freely and the view stays where it is left. It eases toward the active stack and pulls
    /// back as stacks grow, with a slow orbit on milestones (ruling E3); zoom with the wheel or a pinch.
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

        /// <summary>Closest and furthest the player can zoom, as multiples of the automatic framing.</summary>
        public const float MinUserZoom = 0.45f;
        public const float MaxUserZoom = 3.5f;
        /// <summary>Elevation limits (degrees above the resting face's plane) for free orbit.</summary>
        public const float MinPitch = -85f;
        public const float MaxPitch = 85f;
        /// <summary>Keyboard orbit steps.</summary>
        public const float YawStep = 90f;
        public const float PitchStep = 45f;
        /// <summary>Glide to a newly opened face's resting view, and the quicker glide home on C / Home.</summary>
        public const float FlySeconds = 2.8f;
        public const float ReturnSeconds = 1.4f;

        Vector3 targetFocus, currentFocus;
        float targetScale = 1f, currentScale = 1f;
        float orbitT = -1f;
        float userZoomTarget = 1f, userZoom = 1f;

        // The view: direction from the focus to the camera, and the "up" it is built around (the resting face's normal).
        Vector3 dir, dirTarget, up = Vector3.up;
        Quaternion restFrame = Quaternion.identity;

        float flyT = -1f, flySeconds = FlySeconds;
        Vector3 flyFromDir, flyToDir, flyFromUp, flyToUp;

        public Camera Cam { get; private set; }
        public bool IsFlying => flyT >= 0f;
        public float BasePitch => Mathf.Atan2(elevation, distance) * Mathf.Rad2Deg;
        public float BaseDistance => Mathf.Sqrt(elevation * elevation + distance * distance);
        /// <summary>Direction to the camera in the current face's resting view.</summary>
        public Vector3 RestDirection => RestDirectionFor(restFrame, baseYaw, BasePitch);
        /// <summary>True while the player has turned the view away from the resting view.</summary>
        public bool IsInspecting => !IsFlying && (Vector3.Angle(dirTarget, RestDirection) > 0.5f || Vector3.Angle(up, RestUpFor(restFrame)) > 0.5f);

        /// <summary>The default camera direction (yaw, pitch above the face) carried onto a face: same view, that face as "up".</summary>
        public static Vector3 RestDirectionFor(Quaternion faceFrame, float yawDegrees, float pitchDegrees)
            => faceFrame * Offset(yawDegrees, pitchDegrees, 1f).normalized;

        public static Vector3 RestUpFor(Quaternion faceFrame) => faceFrame * Vector3.up;

        /// <summary>Camera offset from the focus for a yaw, pitch (degrees above the horizon) and distance.</summary>
        public static Vector3 Offset(float yawDegrees, float pitchDegrees, float dist)
            => Quaternion.Euler(pitchDegrees, yawDegrees, 0f) * new Vector3(0f, 0f, -dist);

        public static float ClampZoom(float zoom) => Mathf.Clamp(zoom, MinUserZoom, MaxUserZoom);

        void Awake()
        {
            Cam = GetComponent<Camera>();
            dir = dirTarget = RestDirection;
        }

        public void SnapTo(Vector3 focus, float radius)
        {
            Frame(focus, radius);
            currentFocus = targetFocus;
            currentScale = targetScale;
            orbitT = -1f;
            flyT = -1f;
            restFrame = Quaternion.identity;
            up = Vector3.up;
            dir = dirTarget = RestDirection;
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
        /// Glide (eased, like the milestone orbit) to the resting view of the face whose world rotation is
        /// <paramref name="faceFrame"/>: the default view, carried onto that face. Dragging takes over at any moment.
        /// </summary>
        public void FlyToFace(Quaternion faceFrame, float seconds = FlySeconds)
        {
            restFrame = faceFrame;
            flyFromDir = dir;
            flyFromUp = up;
            flyToDir = RestDirectionFor(faceFrame, baseYaw, BasePitch);
            flyToUp = RestUpFor(faceFrame);
            flySeconds = Mathf.Max(0.1f, seconds);
            flyT = 0f;
            orbitT = -1f;
        }

        /// <summary>Glides back to the current face's resting view. Zoom stays where the player left it.</summary>
        public void ReturnToPlayView()
        {
            if (IsInspecting) FlyToFace(restFrame, ReturnSeconds);
        }

        /// <summary>Zoom by wheel notches or pinch steps (positive = closer).</summary>
        public void Zoom(float steps)
        {
            userZoomTarget = ClampZoom(userZoomTarget * Mathf.Exp(-steps * zoomPerNotch));
        }

        /// <summary>Free orbit from a pointer drag in pixels.</summary>
        public void Orbit(Vector2 pixelDelta)
        {
            StopFlight();
            float k = orbitDegreesPerScreen / Mathf.Max(1f, Screen.width);
            Turn(pixelDelta.x * k, -pixelDelta.y * k);
        }

        /// <summary>Keyboard orbit: quarter turns round the cube (x), and tilting over or under it (y).</summary>
        public void OrbitSteps(Vector2Int steps)
        {
            StopFlight();
            Turn(-steps.x * YawStep, -steps.y * PitchStep);
        }

        void StopFlight()
        {
            if (flyT < 0f) return;
            flyT = -1f;
            dirTarget = dir;
        }

        /// <summary>Turns the view round the current "up" (yaw) and toward or away from it (pitch), keeping clear of the poles.</summary>
        void Turn(float yawDegrees, float pitchDegrees)
        {
            Vector3 d = Quaternion.AngleAxis(yawDegrees, up) * dirTarget;
            float elev = 90f - Vector3.Angle(up, d);
            float newElev = Mathf.Clamp(elev + pitchDegrees, MinPitch, MaxPitch) * Mathf.Deg2Rad;
            Vector3 flat = Vector3.ProjectOnPlane(d, up);
            if (flat.sqrMagnitude < 1e-6f) flat = Vector3.ProjectOnPlane(transform.up, up);
            if (flat.sqrMagnitude < 1e-6f) flat = Vector3.ProjectOnPlane(restFrame * Vector3.back, up);
            flat.Normalize();
            dirTarget = (flat * Mathf.Cos(newElev) + up * Mathf.Sin(newElev)).normalized;
        }

        void LateUpdate()
        {
            float k = 1f - Mathf.Exp(-followSharpness * Time.deltaTime);
            currentFocus = Vector3.Lerp(currentFocus, targetFocus, k);
            currentScale = Mathf.Lerp(currentScale, targetScale, k);

            if (flyT >= 0f)
            {
                flyT += Time.deltaTime / flySeconds;
                float s = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(flyT));
                dir = Vector3.Slerp(flyFromDir, flyToDir, s).normalized;
                up = Vector3.Slerp(flyFromUp, flyToUp, s).normalized;
                dirTarget = dir;
                if (flyT >= 1f) flyT = -1f;
            }
            else
            {
                dir = Vector3.Slerp(dir, dirTarget, 1f - Mathf.Exp(-viewSharpness * Time.deltaTime)).normalized;
            }
            userZoom = Mathf.Lerp(userZoom, userZoomTarget, 1f - Mathf.Exp(-viewSharpness * Time.deltaTime));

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
            Vector3 d = Quaternion.AngleAxis(orbitYaw, up) * dir;
            transform.position = currentFocus + d * (BaseDistance * currentScale * userZoom);
            Vector3 u = up;
            if (Mathf.Abs(Vector3.Dot(d, u)) > 0.995f) u = Vector3.ProjectOnPlane(transform.up, d);
            if (u.sqrMagnitude < 1e-6f) u = restFrame * Vector3.forward;
            transform.rotation = Quaternion.LookRotation(-d, u);
        }
    }
}
