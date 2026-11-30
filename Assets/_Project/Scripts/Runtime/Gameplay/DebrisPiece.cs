using SoothingStack.Audio;
using UnityEngine;

namespace SoothingStack.Gameplay
{
    /// <summary>
    /// A cut-off overhang or a missed block. Falls under real gravity as a heavy, non-bouncy brick and stays
    /// whole in the air (no mid-air crumble). If it has fallen further than the break distance when it hits,
    /// it fractures into smaller bricks (ruling C1). Every sound is a stone impact pitched by height, never a
    /// chime. Pieces clean themselves up a few seconds after coming to rest (ruling C3).
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class DebrisPiece : MonoBehaviour
    {
        const float RestSeconds = 2.5f;
        const float FragmentRestSeconds = 1.5f;
        const float ShrinkSeconds = 0.5f;
        const float MinBreakSpeed = 3f;
        const int MaxFragments = 12;

        static PhysicsMaterial concrete;

        MonolithAudio audioOut;
        Rigidbody rb;
        float heightPitch;
        int maxImpacts;
        int impacts;
        float armedAt;
        float spawnY;
        float breakDistance;
        bool canBreak;
        bool broken;
        bool isFragment;
        float restTime;
        float shrinkT = -1f;
        Vector3 shrinkFrom;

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

        /// <param name="breakFallDistance">Fall distance after which the piece fractures on impact (0 = never).</param>
        public void Init(MonolithAudio audio, float pitch, int soundedImpacts, float breakFallDistance)
        {
            audioOut = audio;
            heightPitch = pitch;
            maxImpacts = soundedImpacts;
            breakDistance = breakFallDistance;
            canBreak = breakFallDistance > 0f;
            spawnY = transform.position.y;
            armedAt = Time.time + 0.05f;
            rb = GetComponent<Rigidbody>();
        }

        void InitFragment(MonolithAudio audio, float pitch)
        {
            Init(audio, pitch, 0, 0f);
            isFragment = true;
        }

        void Update()
        {
            if (transform.position.y < -200f)
            {
                Destroy(gameObject);
                return;
            }

            if (shrinkT >= 0f)
            {
                shrinkT += Time.deltaTime / ShrinkSeconds;
                transform.localScale = shrinkFrom * (1f - Mathf.SmoothStep(0f, 1f, shrinkT));
                if (shrinkT >= 1f) Destroy(gameObject);
                return;
            }

            bool resting = rb != null && (rb.IsSleeping()
                || (rb.linearVelocity.sqrMagnitude < 0.0025f && rb.angularVelocity.sqrMagnitude < 0.01f));
            restTime = resting ? restTime + Time.deltaTime : 0f;

            if (restTime > (isFragment ? FragmentRestSeconds : RestSeconds))
            {
                // Settled on the ground: tidy away quietly.
                shrinkT = 0f;
                shrinkFrom = transform.localScale;
                rb.isKinematic = true;
                var col = GetComponent<Collider>();
                if (col != null) col.enabled = false;
            }
        }

        void OnCollisionEnter(Collision collision)
        {
            if (broken || Time.time < armedAt) return;
            float speed = collision.relativeVelocity.magnitude;

            if (canBreak && spawnY - transform.position.y >= breakDistance && speed >= MinBreakSpeed)
            {
                Shatter();
                return;
            }

            if (audioOut == null || impacts >= maxImpacts || speed < 1f) return;
            impacts++;
            // Stone only: debris never requests a success cue.
            audioOut.PlayMaterial(MaterialCue.DebrisImpact, heightPitch);
        }

        void Shatter()
        {
            broken = true;
            audioOut?.PlayMaterial(MaterialCue.DebrisImpact, heightPitch); // CinderBreak, never a chime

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
                // Too small to split: it just lands as a thud.
                canBreak = false;
                broken = false;
                impacts++;
                return;
            }

            var mat = GetComponent<Renderer>().sharedMaterial;
            Vector3 cell = new Vector3(size.x / nx, size.y / ny, size.z / nz);
            float fragmentMass = Mathf.Max(0.05f, rb.mass / (nx * ny * nz));
            Vector3 inherited = rb.linearVelocity * 0.3f;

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
                go.transform.SetPositionAndRotation(transform.position + worldOffset + Vector3.up * 0.02f, transform.rotation);
                go.transform.localScale = cell * 0.94f;
                go.GetComponent<Renderer>().sharedMaterial = mat;
                go.GetComponent<Collider>().sharedMaterial = Concrete;

                var frb = go.AddComponent<Rigidbody>();
                frb.mass = fragmentMass;
                frb.angularDamping = 0.3f;
                frb.interpolation = RigidbodyInterpolation.Interpolate;
                frb.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
                Vector3 outward = worldOffset.sqrMagnitude > 1e-6f ? worldOffset.normalized : Random.onUnitSphere;
                outward.y = Mathf.Abs(outward.y);
                frb.linearVelocity = inherited + outward * Random.Range(0.8f, 1.8f) + Vector3.up * Random.Range(0.4f, 1.2f);
                frb.angularVelocity = Random.insideUnitSphere * 4f;

                go.AddComponent<DebrisPiece>().InitFragment(audioOut, heightPitch);
            }

            Destroy(gameObject);
        }

        /// <summary>How many pieces to cut an edge into.</summary>
        static int Splits(float extent) => extent > 1.6f ? 3 : extent > 0.6f ? 2 : 1;
    }
}
