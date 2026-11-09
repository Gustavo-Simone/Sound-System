using UnityEngine;

namespace AudioSystem
{
    /// <summary>
    /// Applies random pitch variation to an AudioSource each time it plays.
    /// Prevents auditory fatigue and adds natural acoustic variation to repetitive SFX.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    [DisallowMultipleComponent]
    public class PitchRandomizer : MonoBehaviour
    {
        [Header("Pitch Bounds")]
        [Tooltip("Minimum pitch multiplier (1.0 = normal pitch).")]
        [Range(0.1f, 3.0f)] public float minPitch = 0.9f;

        [Tooltip("Maximum pitch multiplier (1.0 = normal pitch).")]
        [Range(0.1f, 3.0f)] public float maxPitch = 1.1f;

        [Header("Playback Behaviour")]
        [Tooltip("If true, replaying this SFX interrupts and restarts the clip instead of overlapping with PlayOneShot.")]
        public bool restartOnReplay = false;

        private AudioSource audioSource;

        private void Awake()
        {
            audioSource = GetComponent<AudioSource>();
        }

        /// <summary>
        /// Generates a randomized pitch within [minPitch, maxPitch].
        /// </summary>
        public float GetRandomPitchValue()
        {
            return Random.Range(minPitch, maxPitch);
        }

        /// <summary>
        /// Generates a random pitch and assigns it to the attached AudioSource.
        /// </summary>
        public void ApplyRandomPitch()
        {
            if (audioSource == null)
            {
                audioSource = GetComponent<AudioSource>();
            }

            if (audioSource != null)
            {
                audioSource.pitch = GetRandomPitchValue();
            }
        }
    }
}
