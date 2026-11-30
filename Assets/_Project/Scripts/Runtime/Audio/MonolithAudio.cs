using System.Collections.Generic;
using UnityEngine;

namespace SoothingStack.Audio
{
    /// <summary>
    /// Plays James's v1 sounds through two separated cue families. Success cues only read the
    /// chime lists; material cues only read the stone lists.
    /// </summary>
    public class MonolithAudio : MonoBehaviour
    {
        [SerializeField] SoothingAudioLibrary library;
        [SerializeField, Range(0f, 1f)] float masterVolume = 1f;
        [SerializeField, Range(0f, 1f)] float musicVolume = 1f; // v1 level (its music source played at full volume)
        [SerializeField, Range(0f, 1f)] float rubVolume = 1f;
        [SerializeField] float rubFadeSeconds = 0.1f;

        AudioSource[] voices;
        int nextVoice;
        AudioSource rubSource;
        AudioSource musicSource;
        bool rubbing;
        int nextBreak;
        int nextCelebration;

        void Awake()
        {
            voices = new AudioSource[12];
            for (int i = 0; i < voices.Length; i++) voices[i] = NewSource(false);

            rubSource = NewSource(true);
            musicSource = NewSource(true);

            if (library == null)
            {
                Debug.LogWarning("[MonolithAudio] No SoothingAudioLibrary assigned: the game will be silent.");
                return;
            }

            if (library.music != null)
            {
                musicSource.clip = library.music;
                musicSource.volume = musicVolume * masterVolume;
                musicSource.Play();
            }
        }

        AudioSource NewSource(bool loop) => Configure(gameObject.AddComponent<AudioSource>(), loop);

        /// <summary>
        /// Flat 2D source. Doppler is OFF: Unity still applies Doppler to 2D sources when the listener moves,
        /// and the camera dollies in and out as the face on top changes (first at the 15-block face unlock),
        /// which bent the ambient music's pitch down.
        /// </summary>
        public static AudioSource Configure(AudioSource s, bool loop)
        {
            s.playOnAwake = false;
            s.loop = loop;
            s.spatialBlend = 0f;
            s.dopplerLevel = 0f;
            s.pitch = 1f;
            return s;
        }

        /// <summary>Stone rub while the sliding block overlaps the face below (v1 behaviour: new random drag clip each pass).</summary>
        public void SetRub(bool overlapping)
        {
            if (library == null || library.rubLoops.Count == 0) return;
            if (overlapping == rubbing)
            {
                float target = overlapping ? rubVolume * masterVolume : 0f;
                rubSource.volume = Mathf.MoveTowards(rubSource.volume, target, Time.deltaTime / rubFadeSeconds);
                if (!overlapping && rubSource.isPlaying && rubSource.volume <= 0f) rubSource.Stop();
                return;
            }

            rubbing = overlapping;
            if (overlapping)
            {
                if (!rubSource.isPlaying)
                {
                    rubSource.clip = library.rubLoops[Random.Range(0, library.rubLoops.Count)];
                    rubSource.volume = 0f;
                    rubSource.Play();
                }
            }
        }

        public void Play(CuePlan plan, float heightPitch, int perfectStreak)
        {
            foreach (var cue in plan.Material) PlayMaterial(cue, heightPitch);
            foreach (var cue in plan.Success) PlaySuccess(cue, perfectStreak);
        }

        public void PlaySuccess(SuccessCue cue, int perfectStreak = 1)
        {
            if (library == null) return;
            AudioClip clip = null;
            switch (cue)
            {
                case SuccessCue.PerfectChime:
                    clip = Pick(library.perfectChimes);
                    break;
                case SuccessCue.ComboChime:
                    clip = Pick(library.celebrationChimes);
                    break;
                case SuccessCue.MilestoneChime:
                    // Cycles in order, like v1's 15-block celebrations.
                    if (library.celebrationChimes.Count > 0)
                    {
                        clip = library.celebrationChimes[nextCelebration % library.celebrationChimes.Count];
                        nextCelebration++;
                    }
                    break;
                case SuccessCue.SuperMilestoneChime:
                    clip = library.superCelebrationChime != null ? library.superCelebrationChime : Pick(library.celebrationChimes);
                    break;
                default:
                    clip = Pick(library.celebrationChimes);
                    break;
            }
            PlayVoice(clip, 1f, 1f);
        }

        public void PlayMaterial(MaterialCue cue, float heightPitch = 1f)
        {
            if (library == null) return;
            switch (cue)
            {
                case MaterialCue.ChopBreak:
                    // Sequential, not random, like v1.
                    if (library.chopBreaks.Count == 0) return;
                    PlayVoice(library.chopBreaks[nextBreak % library.chopBreaks.Count], 1f, 1f);
                    nextBreak++;
                    break;
                case MaterialCue.DebrisImpact:
                    PlayVoice(Pick(library.debrisImpacts), 1f, heightPitch);
                    break;
            }
        }

        static AudioClip Pick(List<AudioClip> clips) => clips.Count == 0 ? null : clips[Random.Range(0, clips.Count)];

        void PlayVoice(AudioClip clip, float volume, float pitch)
        {
            if (clip == null) return;
            var v = voices[nextVoice];
            nextVoice = (nextVoice + 1) % voices.Length;
            v.pitch = pitch;
            v.PlayOneShot(clip, volume * masterVolume);
        }
    }
}
