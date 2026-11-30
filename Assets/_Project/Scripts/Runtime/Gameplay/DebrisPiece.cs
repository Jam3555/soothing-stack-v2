using SoothingStack.Audio;
using UnityEngine;

namespace SoothingStack.Gameplay
{
    /// <summary>
    /// A cut-off overhang or a missed block. Falls under real gravity as a heavy, non-bouncy brick,
    /// stays whole (no crumble, no dissolve), and plays v1 stone impacts pitched by height.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public class DebrisPiece : MonoBehaviour
    {
        static PhysicsMaterial concrete;

        MonolithAudio audioOut;
        float heightPitch;
        int maxImpacts;
        int impacts;
        float armedAt;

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

        public void Init(MonolithAudio audio, float pitch, int soundedImpacts)
        {
            audioOut = audio;
            heightPitch = pitch;
            maxImpacts = soundedImpacts;
            armedAt = Time.time + 0.05f;
        }

        void Update()
        {
            if (transform.position.y < -80f) Destroy(gameObject);
        }

        void OnCollisionEnter(Collision collision)
        {
            if (audioOut == null || impacts >= maxImpacts || Time.time < armedAt) return;
            if (collision.relativeVelocity.magnitude < 1f) return;
            impacts++;
            // Stone only: debris never requests a success cue.
            audioOut.PlayMaterial(MaterialCue.DebrisImpact, heightPitch);
        }
    }
}
