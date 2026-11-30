using SoothingStack.Core;
using UnityEngine;

namespace SoothingStack.Gameplay
{
    /// <summary>
    /// Turns the central cube freely in 360 degrees from drag input, with smooth damping, and snaps gently
    /// to the nearest face-up orientation on release. Horizontal drag spins about the world up axis;
    /// vertical drag tips the cube toward or away from the camera.
    /// </summary>
    public class MonolithCube : MonoBehaviour
    {
        [Tooltip("Degrees the cube turns for a drag the full width of the screen.")]
        [SerializeField] float degreesPerScreenWidth = 300f;
        [Tooltip("How tightly the cube follows the finger while dragging.")]
        [SerializeField] float dragSharpness = 18f;
        [Tooltip("How quickly it settles onto a face after release (lower = softer magnet).")]
        [SerializeField] float snapSharpness = 9f;

        Quaternion target = Quaternion.identity;
        bool dragging;
        Camera cam;

        /// <summary>While true (a block is dropping), new turns are ignored.</summary>
        public bool Locked { get; set; }
        public bool IsDragging => dragging;
        public bool IsSettled => !dragging && Quaternion.Angle(transform.rotation, target) < 1.5f;
        public int UpFace => CubeFaces.FaceUp(transform.rotation);

        public void Init(Camera camera)
        {
            cam = camera;
            target = Quaternion.identity;
            transform.rotation = target;
            dragging = false;
        }

        public void BeginDrag()
        {
            if (!Locked) dragging = true;
        }

        public void Drag(Vector2 deltaPixels)
        {
            if (!dragging) return;
            float k = degreesPerScreenWidth / Mathf.Max(1, Screen.width);
            // Drag right: the face toward you moves right. Drag up: the face toward you rises to the top.
            Quaternion spin = Quaternion.AngleAxis(-deltaPixels.x * k, Vector3.up);
            Quaternion tip = Quaternion.AngleAxis(deltaPixels.y * k, TipAxis());
            target = spin * tip * target;
        }

        public void EndDrag()
        {
            if (!dragging) return;
            dragging = false;
            target = CubeFaces.Snap(target);
        }

        /// <summary>Keyboard quarter turns (x: right/left, y: up/down).</summary>
        public void Turn(Vector2Int steps)
        {
            if (Locked || dragging) return;
            Quaternion spin = Quaternion.AngleAxis(-90f * steps.x, Vector3.up);
            Quaternion tip = Quaternion.AngleAxis(90f * steps.y, TipAxis());
            target = CubeFaces.Snap(spin * tip * CubeFaces.Snap(target));
        }

        /// <summary>Camera right, rounded to the nearest world axis so tipping stays on a clean axis.</summary>
        Vector3 TipAxis()
        {
            Vector3 r = cam != null ? cam.transform.right : Vector3.right;
            return Mathf.Abs(r.x) >= Mathf.Abs(r.z)
                ? Vector3.right * Mathf.Sign(r.x)
                : Vector3.forward * Mathf.Sign(r.z);
        }

        void Update()
        {
            float sharpness = dragging ? dragSharpness : snapSharpness;
            transform.rotation = Quaternion.Slerp(transform.rotation, target, 1f - Mathf.Exp(-sharpness * Time.deltaTime));
            if (!dragging && Quaternion.Angle(transform.rotation, target) < 0.05f) transform.rotation = target;
        }
    }
}
