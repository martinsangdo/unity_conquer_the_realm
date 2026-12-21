using UnityEngine;

namespace CaravanShift
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class AudioManager : MonoBehaviour
    {
        public AudioClip match, strike, breath, parry, hurt, victory;
        AudioSource source;
        void Awake() => source = GetComponent<AudioSource>();
        public void Play(AudioClip clip)
        {
            if (clip && source) source.PlayOneShot(clip);
        }
    }
}
