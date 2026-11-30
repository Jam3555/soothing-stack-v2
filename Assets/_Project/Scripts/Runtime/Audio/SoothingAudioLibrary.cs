using System.Collections.Generic;
using UnityEngine;

namespace SoothingStack.Audio
{
    /// <summary>
    /// James's sounds, grouped by cue family. Chime lists and stone lists are separate fields,
    /// so stone cues can never pick a chime clip (audio separation rule).
    /// Filled by Soothing Stack > Build Greybox Scene from Assets/_Project/Audio/V1.
    /// </summary>
    [CreateAssetMenu(fileName = "SoothingAudioLibrary", menuName = "Soothing Stack/Audio Library")]
    public class SoothingAudioLibrary : ScriptableObject
    {
        [Header("Success only: chimes and harmonics")]
        [Tooltip("Perfect drops (v1: Meditation_Power_Up_2/3/4).")]
        public List<AudioClip> perfectChimes = new List<AudioClip>();
        [Tooltip("Perfect combos and 15-block milestones (v1: CeleChime1-4).")]
        public List<AudioClip> celebrationChimes = new List<AudioClip>();
        [Tooltip("60-block super milestone (v1: SuperCeleChime).")]
        public AudioClip superCelebrationChime;

        [Header("Stone only: never harmonic")]
        [Tooltip("Overhang chops, played in sequence (v1: break1-7).")]
        public List<AudioClip> chopBreaks = new List<AudioClip>();
        [Tooltip("Falling pieces hitting the stack or floor, pitched by height (v1: CinderBreak1-7).")]
        public List<AudioClip> debrisImpacts = new List<AudioClip>();
        [Tooltip("Stone-on-stone rub while the block slides over the face (v1: BrickDrag_BW).")]
        public List<AudioClip> rubLoops = new List<AudioClip>();

        [Header("Music")]
        public AudioClip music;
    }
}
