using System;
using SoothingStack.Audio;
using UnityEngine;

namespace SoothingStack.Gameplay
{
    /// <summary>
    /// A cut-off overhang or a missed block. Gravity pulls it firmly straight into the face it came from (inward
    /// along that face's normal, which is "down" while the face is on top). It stays whole in the air. When it hits
    /// the cube or a stack it settles there under gravity, and only once it is at rest does it weld on and turn
    /// with the cube (welding on first contact froze pieces in mid-air: a fast piece reports contact a frame before
    /// it touches, and a corner hit froze it tilted on an edge). If it misses the cube it falls on and fades away.
    /// If it has fallen further than the break distance, it fractures into smaller bricks first, and those weld too.
    /// Every sound is a CinderBreak stone impact pitched by height, never a chime.
    /// Welded pieces are just visuals plus colliders for other debris. Stacking maths never reads physics,
    /// so they cannot change a slice.
    /// </summary>
    // No RequireComponent(Rigidbody): welding removes the body so the piece joins the cube's compound collider.
    public class DebrisPiece : MonoBehaviour
    {
        const float MinBreakSpeed = 3f;
        const int MaxFragments = 12;
        const float MaxFlightSeconds = 6f;
        const float LostDistance = 30f;
        const float ShrinkSeconds = 0.5f;
        const float FragmentSoundGap = 0.06f;
        /// <summary>Below this speed (m/s) a piece touching the cube counts as resting.</summary>
        public const float RestSpeed = 0.25f;
        /// <summary>How long a piece must rest on the cube before it welds.</summary>
        public const float RestSeconds = 0.12f;
        /// <summary>A piece still rocking on the cube after this long welds anyway.</summary>
        public const float MaxSettleSeconds = 1.5f;

        static PhysicsMaterial concrete;
        static float lastFragmentSound;

        MonolithAudio audioOut;
        Rigidbody rb;
        Transform core;
        float pull;
        Vector3 fallLocal = Vector3.down;
        float heightPitch;
        int maxImpacts;
        int impacts;
        float armedAt;
        Vector3 spawnPos;
        float breakDistance;
        bool canBreak;
        bool isFragment;
        bool welded;
        float flightTime;
        float shrinkT = -1f;
        bool touchingCore;
        float restTime;
        float touchTime;
        Vector3 shrinkFrom;
        Action<DebrisPiece> onWelded;

        public bool IsWelded => welded;

        /// <summary>Dense, high-friction, zero-bounce material shared by every brick.</summary>
        public static PhysicsMaterial Concrete
        {
            get
            {
                if (concrete == null)
                {
                    concrete = new PhysicsMaterial("Concrete")
                    {
                        bounciness = 0f,
                        dynamicFriction = 0.85f,
                        staticFriction = 0.95f,
                        bounceCombine = PhysicsMaterialCombine.Minimum,
                        frictionCombine = PhysicsMaterialCombine.Maximum
                    };
                }
                return concrete;
            }
        }

        /// <param name="coreTransform">The cube; pieces weld to it and it carries the gravity direction.</param>
        /// <param name="localFallDirection">Gravity direction in cube-local space: inward along the normal of the
        /// face the piece came from. It turns with the cube, so a piece always falls toward its own face.</param>
        /// <param name="gravity">Acceleration along that direction, in m/s².</param>
        /// <param name="breakFallDistance">Fall distance after which the piece fractures on impact (0 = never).</param>
        /// <param name="welded">Called once the piece has stuck to the cube.</param>
        public void Init(MonolithAudio audio, Transform coreTransform, Vector3 localFallDirection, float gravity, float pitch,
                         int soundedImpacts, float breakFallDistance, Action<DebrisPiece> welded)
        {
            audioOut = audio;
            core = coreTransform;
            fallLocal = localFallDirection.normalized;
            pull = gravity;
            heightPitch = pitch;
            maxImpacts = soundedImpacts;
            breakDistance = breakFallDistance;
            canBreak = breakFallDistance > 0f;
            onWelded = welded;
            spawnPos = transform.position;
            armedAt = Time.time + 0.05f;
            rb = GetComponent<Rigidbody>();
            rb.useGravity = false;
            // A sleeping body stops reporting contacts, which would stop it from ever welding.
            rb.sleepThreshold = 0f;
        }

        void InitFragment(MonolithAudio audio, Transform coreTransform, Vector3 localFallDirection, float gravity, float pitch,
                          Action<DebrisPiece> welded)
        {
            Init(audio, coreTransform, localFallDirection, gravity, pitch, 1, 0f, welded);
            isFragment = true;
        }

        /// <summary>World-space gravity direction right now.</summary>
        Vector3 FallDirection => core != null ? core.rotation * fallLocal : Vector3.down;

        /// <summary>True once a piece touching the cube has rested long enough (or rocked too long) to weld.</summary>
        public static bool ShouldWeld(bool touching, float speed, float restSeconds, float touchSeconds)
            => touching && (restSeconds >= RestSeconds || touchSeconds >= MaxSettleSeconds);

        void FixedUpdate()
        {
            if (welded || rb == null || rb.isKinematic) return;
            rb.AddForce(FallDirection * pull, ForceMode.Acceleration);

            // Contacts from the last physics step. Weld only when the piece is really resting on the surface.
            if (touchingCore)
            {
                touchTime += Time.fixedDeltaTime;
                bool still = rb.linearVelocity.magnitude < RestSpeed && rb.angularVelocity.magnitude < RestSpeed * 4f;
                restTime = still ? restTime + Time.fixedDeltaTime : 0f;
                if (ShouldWeld(true, rb.linearVelocity.magnitude, restTime, touchTime))
                {
                    Weld();
                    return;
                }
            }
            else
            {
                restTime = 0f;
                touchTime = 0f;
            }
            touchingCore = false;
        }

        void Update()
        {
            if (shrinkT >= 0f)
            {
                shrinkT += Time.deltaTime / ShrinkSeconds;
                transform.localScale = shrinkFrom * (1f - Mathf.SmoothStep(0f, 1f, shrinkT));
                if (shrinkT >= 1f) Destroy(gameObject);
                return;
            }

            if (!welded)
            {
                // A piece that misses the cube entirely falls on into space and fades once it is well past it.
                if (touchTime <= 0f) flightTime += Time.deltaTime;
                bool gone = core == null || (transform.position - core.position).sqrMagnitude > LostDistance * LostDistance;
                if (gone || flightTime > MaxFlightSeconds) Retire();
            }
        }

        /// <summary>Shrinks the piece away quietly (used for the oldest welded pieces when there are too many).</summary>
        public void Retire()
        {
            if (shrinkT >= 0f) return;
            shrinkT = 0f;
            shrinkFrom = transform.localScale;
            if (rb != null) rb.isKinematic = true;
            var col = GetComponent<Collider>();
            if (col != null) col.enabled = false;
        }

        void OnCollisionEnter(Collision collision) => HandleContact(collision, true);

        // Catches a piece that was already touching the cube when it was armed.
        void OnCollisionStay(Collision collision) => HandleContact(collision, false);

        void HandleContact(Collision collision, bool fresh)
        {
            if (welded || shrinkT >= 0f || Time.time < armedAt) return;
            float speed = collision.relativeVelocity.magnitude;
            bool hitCore = core != null && collision.collider.transform.IsChildOf(core);

            if (fresh && canBreak && Vector3.Distance(spawnPos, transform.position) >= breakDistance && speed >= MinBreakSpeed)
            {
                Shatter();
                return;
            }

            if (hitCore)
            {
                // Sound on the hit; the weld waits until the piece has settled (see FixedUpdate).
                touchingCore = true;
                if (fresh && (speed >= 0.5f || impacts == 0)) PlayImpact();
                return;
            }

            // Two loose pieces knocking together in flight.
            if (fresh && speed >= 1f) PlayImpact();
        }

        void Weld()
        {
            welded = true;
            if (impacts == 0) PlayImpact();
            if (rb != null)
            {
                rb.isKinematic = true;
                Destroy(rb);
                rb = null;
            }
            // Becomes part of the cube: turns with it, and other debris can land on it.
            transform.SetParent(core, true);
            onWelded?.Invoke(this);
        }

        void PlayImpact()
        {
            if (audioOut == null || impacts >= maxImpacts) return;
            if (isFragment)
            {
                // A shower of fragments should rattle, not roar.
                if (Time.time - lastFragmentSound < FragmentSoundGap) return;
                lastFragmentSound = Time.time;
            }
            impacts++;
            // Stone only: debris never requests a success cue.
            audioOut.PlayMaterial(MaterialCue.DebrisImpact, heightPitch);
        }

        void Shatter()
        {
            Vector3 size = transform.localScale;
            int nx = Splits(size.x), ny = Splits(size.y), nz = Splits(size.z);
            while (nx * ny * nz > MaxFragments)
            {
                if (nx >= nz && nx > 1) nx--;
                else if (nz > 1) nz--;
                else ny--;
            }
            if (nx * ny * nz <= 1)
            {
                // Too small to split: it just lands as a thud and welds.
                canBreak = false;
                return;
            }

            PlayImpact(); // CinderBreak, never a chime

            var mat = GetComponent<Renderer>().sharedMaterial;
            Vector3 cell = new Vector3(size.x / nx, size.y / ny, size.z / nz);
            float fragmentMass = Mathf.Max(0.05f, rb.mass / (nx * ny * nz));
            Vector3 inherited = rb.linearVelocity * 0.2f;
            Vector3 awayFromCore = -FallDirection; // bounce back off the surface it hit

            for (int x = 0; x < nx; x++)
            for (int y = 0; y < ny; y++)
            for (int z = 0; z < nz; z++)
            {
                Vector3 offset = new Vector3(
                    -size.x * 0.5f + cell.x * (x + 0.5f),
                    -size.y * 0.5f + cell.y * (y + 0.5f),
                    -size.z * 0.5f + cell.z * (z + 0.5f));
                Vector3 worldOffset = transform.rotation * offset;

                var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Fragment";
                go.transform.SetParent(transform.parent, false);
                go.transform.SetPositionAndRotation(transform.position + worldOffset + awayFromCore * 0.03f, transform.rotation);
                go.transform.localScale = cell * 0.94f;
                BrickMesh.Fit(go, cell * 0.94f);
                go.GetComponent<Renderer>().sharedMaterial = mat;
                go.GetComponent<Collider>().sharedMaterial = Concrete;

                var frb = go.AddComponent<Rigidbody>();
                frb.mass = fragmentMass;
                frb.angularDamping = 0.3f;
                frb.interpolation = RigidbodyInterpolation.Interpolate;
                frb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                Vector3 spread = worldOffset.sqrMagnitude > 1e-6f ? worldOffset.normalized : UnityEngine.Random.onUnitSphere;
                frb.linearVelocity = inherited + spread * UnityEngine.Random.Range(0.5f, 1.2f) + awayFromCore * UnityEngine.Random.Range(0.4f, 1f);
                frb.angularVelocity = UnityEngine.Random.insideUnitSphere * 4f;

                go.AddComponent<DebrisPiece>().InitFragment(audioOut, core, fallLocal, pull, heightPitch, onWelded);
            }

            welded = true; // stop any further handling on this frame
            Destroy(gameObject);
        }

        /// <summary>How many pieces to cut an edge into.</summary>
        static int Splits(float extent) => extent > 1.6f ? 3 : extent > 0.6f ? 2 : 1;
    }
}
