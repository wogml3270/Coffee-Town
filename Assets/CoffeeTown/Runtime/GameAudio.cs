using UnityEngine;

namespace CoffeeTown.Runtime
{
    public sealed class GameAudio : MonoBehaviour
    {
        public static GameAudio Instance { get; private set; }

        private AudioSource musicSource;
        private AudioSource effectsSource;

        private void Awake()
        {
            if (Instance != null)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            musicSource = gameObject.AddComponent<AudioSource>();
            effectsSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = true;
            musicSource.volume = .34f;
            effectsSource.volume = .72f;
            musicSource.clip = Resources.Load<AudioClip>("Audio/cafe-morning-loop");
            if (musicSource.clip != null) musicSource.Play();
        }

        public void Play(string clipName, float pitch = 1f)
        {
            var clip = Resources.Load<AudioClip>($"Audio/{clipName}");
            if (clip == null) return;
            effectsSource.pitch = pitch;
            effectsSource.PlayOneShot(clip);
        }
    }
}
