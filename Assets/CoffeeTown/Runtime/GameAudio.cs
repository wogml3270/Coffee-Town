using UnityEngine;

namespace CoffeeTown.Runtime
{
    public sealed class GameAudio : MonoBehaviour
    {
        private const string MusicVolumeKey = "coffee-town.music-volume";
        private const string EffectsVolumeKey = "coffee-town.effects-volume";
        private const string MusicMutedKey = "coffee-town.music-muted";
        private const string EffectsMutedKey = "coffee-town.effects-muted";

        public static GameAudio Instance { get; private set; }
        public float MusicVolume { get; private set; }
        public float EffectsVolume { get; private set; }
        public bool MusicMuted { get; private set; }
        public bool EffectsMuted { get; private set; }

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
            musicSource.spatialBlend = 0f;
            effectsSource.spatialBlend = 0f;
            MusicVolume = PlayerPrefs.GetFloat(MusicVolumeKey, .45f);
            EffectsVolume = PlayerPrefs.GetFloat(EffectsVolumeKey, .75f);
            MusicMuted = PlayerPrefs.GetInt(MusicMutedKey, 0) == 1;
            EffectsMuted = PlayerPrefs.GetInt(EffectsMutedKey, 0) == 1;
            ApplyVolumes();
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
            if (EffectsMuted) return;
            var clip = Resources.Load<AudioClip>($"Audio/{clipName}");
            if (clip == null)
            {
                Debug.LogError($"[CoffeeTown.Audio] Missing SFX resource: Audio/{clipName}");
                return;
            }
            effectsSource.pitch = pitch;
            effectsSource.PlayOneShot(clip);
        }

        public void SetMusicVolume(float value)
        {
            MusicVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(MusicVolumeKey, MusicVolume);
            ApplyVolumes();
        }

        public void SetEffectsVolume(float value)
        {
            EffectsVolume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(EffectsVolumeKey, EffectsVolume);
            ApplyVolumes();
        }

        public void SetMusicMuted(bool value)
        {
            MusicMuted = value;
            PlayerPrefs.SetInt(MusicMutedKey, value ? 1 : 0);
            ApplyVolumes();
        }

        public void SetEffectsMuted(bool value)
        {
            EffectsMuted = value;
            PlayerPrefs.SetInt(EffectsMutedKey, value ? 1 : 0);
            ApplyVolumes();
        }

        private void ApplyVolumes()
        {
            if (musicSource != null) musicSource.volume = MusicMuted ? 0f : MusicVolume;
            if (effectsSource != null) effectsSource.volume = EffectsMuted ? 0f : EffectsVolume;
            PlayerPrefs.Save();
        }
    }
}
