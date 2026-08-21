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
            musicSource.spatialBlend = 0f;
            effectsSource.volume = .72f;
            effectsSource.spatialBlend = 0f;
            musicSource.clip = Resources.Load<AudioClip>("Audio/cafe-morning-loop");
            if (musicSource.clip != null)
            {
                musicSource.Play();
                Debug.Log($"[CoffeeTown.Audio] BGM playing: {musicSource.clip.name}");
            }
            else
            {
                Debug.LogError("[CoffeeTown.Audio] Missing BGM resource: Audio/cafe-morning-loop");
            }
        }

        public void Play(string clipName, float pitch = 1f)
        {
            var clip = Resources.Load<AudioClip>($"Audio/{clipName}");
            if (clip == null)
            {
                Debug.LogError($"[CoffeeTown.Audio] Missing SFX resource: Audio/{clipName}");
                return;
            }
            effectsSource.pitch = pitch;
            effectsSource.PlayOneShot(clip);
        }
    }
}
