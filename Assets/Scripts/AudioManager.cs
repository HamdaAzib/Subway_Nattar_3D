using UnityEngine;

namespace SubwayRunner
{
    /// <summary>
    /// Simple singleton audio manager for Subway Runner 3D.
    /// Plays coin pickup with a rising pitch combo, jump, roll, lane switch, crash,
    /// UI click, and background subway synth loop.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public static AudioManager Instance { get; private set; }

        [Header("Sound Effects")]
        public AudioClip coinPickupClip;
        public AudioClip jumpClip;
        public AudioClip rollClip;
        public AudioClip laneSwitchClip;
        public AudioClip crashClip;
        public AudioClip buttonClickClip;
        public AudioClip policeWhistleClip;

        [Header("Music")]
        public AudioClip musicLoopClip;

        [Header("Volumes")]
        [Range(0f, 1f)] public float sfxVolume = 0.8f;
        [Range(0f, 1f)] public float musicVolume = 0.28f;

        private AudioSource sfxSource;
        private AudioSource musicSource;
        private float lastCoinTime = -10f;
        private int coinCombo;
        private const string MutePrefKey = "Subway_Muted";

        public bool IsMuted { get; private set; }

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.playOnAwake = false;
            sfxSource.spatialBlend = 0f;

            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.playOnAwake = false;
            musicSource.loop = true;
            musicSource.spatialBlend = 0f;
            musicSource.volume = musicVolume;

            IsMuted = PlayerPrefs.GetInt(MutePrefKey, 0) == 1;
            ApplyMute();
        }

        private void Start()
        {
            StartMusic();
        }

        public void StartMusic()
        {
            if (musicLoopClip == null) return;
            if (musicSource.clip != musicLoopClip)
                musicSource.clip = musicLoopClip;
            musicSource.volume = IsMuted ? 0f : musicVolume;
            if (!musicSource.isPlaying)
                musicSource.Play();
        }

        public void ToggleMute()
        {
            IsMuted = !IsMuted;
            PlayerPrefs.SetInt(MutePrefKey, IsMuted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyMute();
        }

        private void ApplyMute()
        {
            sfxSource.mute = IsMuted;
            musicSource.volume = IsMuted ? 0f : musicVolume;
        }

        public void PlayCoinPickup()
        {
            if (coinPickupClip == null || IsMuted) return;

            if (Time.time - lastCoinTime < 0.75f)
                coinCombo = Mathf.Min(coinCombo + 1, 8);
            else
                coinCombo = 0;

            lastCoinTime = Time.time;

            float originalPitch = sfxSource.pitch;
            sfxSource.pitch = 1f + coinCombo * 0.045f;
            sfxSource.PlayOneShot(coinPickupClip, sfxVolume);
            sfxSource.pitch = originalPitch;
        }

        public void PlayJump() => PlayOneShot(jumpClip, sfxVolume * 0.75f);
        public void PlayRoll() => PlayOneShot(rollClip, sfxVolume * 0.75f);
        public void PlayLaneSwitch() => PlayOneShot(laneSwitchClip, sfxVolume * 0.45f);
        public void PlayCrash() => PlayOneShot(crashClip, sfxVolume);
        public void PlayButtonClick() => PlayOneShot(buttonClickClip, sfxVolume * 0.65f);
        public void PlayPoliceWhistle() => PlayOneShot(policeWhistleClip, sfxVolume * 0.65f);

        private void PlayOneShot(AudioClip clip, float volume)
        {
            if (clip == null || IsMuted) return;
            sfxSource.pitch = 1f;
            sfxSource.PlayOneShot(clip, volume);
        }
    }
}
