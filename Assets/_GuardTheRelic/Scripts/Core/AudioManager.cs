using UnityEngine;

namespace GuardTheRelic
{
    [RequireComponent(typeof(AudioSource))]
    public sealed class AudioManager : MonoBehaviour
    {
        public AudioClip deploy, merge, breath, victory, defeat, upgrade, revive;
        public bool SoundOn { get; set; }
        AudioSource source;

        void Awake() => source = GetComponent<AudioSource>();

        public void Play(AudioClip clip)
        {
            if (SoundOn && clip && source) source.PlayOneShot(clip);
        }
    }
}
