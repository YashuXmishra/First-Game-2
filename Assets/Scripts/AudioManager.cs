using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace BubbleShooter
{
    /// <summary>
    /// Synthesizes procedural AudioClips so all sound effects work out-of-the-box,
    /// while supporting an AudioMixer and mute toggle.
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        [Header("Mixer & Sources")]
        [SerializeField] private UnityEngine.Audio.AudioMixer audioMixer;
        [SerializeField] private string masterVolumeParam = "MasterVolume";
        [SerializeField] private AudioSource sfxSource;

        [Header("Optional Custom Clips (auto-generated if empty)")]
        [SerializeField] private AudioClip shootClip;
        [SerializeField] private AudioClip bounceClip;
        [SerializeField] private AudioClip stickClip;
        [SerializeField] private AudioClip popClip;
        [SerializeField] private AudioClip comboClip;
        [SerializeField] private AudioClip warningClip;
        [SerializeField] private AudioClip rushStartClip;
        [SerializeField] private AudioClip rushEndClip;
        [SerializeField] private AudioClip powerUpClip;
        [SerializeField] private AudioClip bombClip;
        [SerializeField] private AudioClip lightningClip;
        [SerializeField] private AudioClip captureClip;
        [SerializeField] private AudioClip rainbowClip;
        [SerializeField] private AudioClip splashClip;
        [SerializeField] private AudioClip freezeClip;
        [SerializeField] private AudioClip rewindClip;
        [SerializeField] private AudioClip gameOverClip;

        public bool IsMuted { get; private set; }

        private void Awake()
        {
            if (sfxSource == null)
            {
                sfxSource = gameObject.AddComponent<AudioSource>();
                sfxSource.playOnAwake = false;
            }

            GenerateMissingClips();
        }

        private void GenerateMissingClips()
        {
            if (shootClip == null) shootClip = CreateSweepClip("Shoot", 280f, 620f, 0.10f, 0.25f);
            if (bounceClip == null) bounceClip = CreateSweepClip("Bounce", 460f, 300f, 0.06f, 0.16f);
            if (stickClip == null) stickClip = CreateSweepClip("Stick", 190f, 130f, 0.07f, 0.18f);
            if (popClip == null) popClip = CreateSweepClip("Pop", 380f, 780f, 0.11f, 0.28f);
            if (comboClip == null) comboClip = CreateSequenceClip("Combo", new[] { 440f, 554f, 659f }, 0.07f, 0.26f);
            if (warningClip == null) warningClip = CreateSequenceClip("Warning", new[] { 580f, 440f }, 0.11f, 0.20f);
            if (rushStartClip == null) rushStartClip = CreateSequenceClip("RushStart", new[] { 330f, 440f, 554f, 659f, 880f }, 0.065f, 0.26f);
            if (rushEndClip == null) rushEndClip = CreateSequenceClip("RushEnd", new[] { 659f, 523f, 392f }, 0.09f, 0.24f);
            if (powerUpClip == null) powerUpClip = CreateSweepClip("PowerUp", 220f, 920f, 0.22f, 0.28f);
            if (bombClip == null) bombClip = CreateSweepClip("Bomb", 180f, 48f, 0.34f, 0.35f);
            if (lightningClip == null) lightningClip = CreateSequenceClip("Lightning", new[] { 1200f, 880f, 1450f, 620f }, 0.045f, 0.26f);
            if (captureClip == null) captureClip = CreateSweepClip("Capture", 260f, 780f, 0.45f, 0.25f);
            if (rainbowClip == null) rainbowClip = CreateSequenceClip("Rainbow", new[] { 523f, 659f, 784f, 1046f }, 0.06f, 0.25f);
            if (splashClip == null) splashClip = CreateSweepClip("Splash", 640f, 340f, 0.22f, 0.28f);
            if (freezeClip == null) freezeClip = CreateSequenceClip("Freeze", new[] { 1046f, 1318f, 1568f }, 0.08f, 0.22f);
            if (rewindClip == null) rewindClip = CreateSweepClip("Rewind", 760f, 320f, 0.22f, 0.24f);
            if (gameOverClip == null) gameOverClip = CreateSequenceClip("GameOver", new[] { 392f, 349f, 311f, 220f }, 0.14f, 0.26f);
        }

        public bool ToggleMute()
        {
            IsMuted = !IsMuted;
            if (sfxSource != null) sfxSource.mute = IsMuted;
            if (audioMixer != null && !string.IsNullOrEmpty(masterVolumeParam))
            {
                audioMixer.SetFloat(masterVolumeParam, IsMuted ? -80f : 0f);
            }
            return IsMuted;
        }

        public void PlayShoot() => PlayOneShot(shootClip, 1f);
        public void PlayBounce() => PlayOneShot(bounceClip, 1f);
        public void PlayStick() => PlayOneShot(stickClip, 1f);
        public void PlayPop(int combo) => PlayOneShot(popClip, 1f + Mathf.Min(combo - 1, 6) * 0.07f);
        public void PlayCombo() => PlayOneShot(comboClip, 1f);
        public void PlayWarning() => PlayOneShot(warningClip, 1f);
        public void PlayRushStart() => PlayOneShot(rushStartClip, 1f);
        public void PlayRushEnd() => PlayOneShot(rushEndClip, 1f);
        public void PlayPowerUp() => PlayOneShot(powerUpClip, 1f);
        public void PlayBomb() => PlayOneShot(bombClip, 1f);
        public void PlayLightning() => PlayOneShot(lightningClip, 1f);
        public void PlayCapture() => PlayOneShot(captureClip, 1f);
        public void PlayRainbow() => PlayOneShot(rainbowClip, 1f);
        public void PlaySplash() => PlayOneShot(splashClip, 1f);
        public void PlayFreeze() => PlayOneShot(freezeClip, 1f);
        public void PlayRewind() => PlayOneShot(rewindClip, 1f);
        public void PlayGameOver() => PlayOneShot(gameOverClip, 1f);

        private void PlayOneShot(AudioClip clip, float pitch)
        {
            if (IsMuted || clip == null || sfxSource == null) return;
            sfxSource.pitch = pitch;
            sfxSource.PlayOneShot(clip);
        }

        private static AudioClip CreateSweepClip(string clipName, float startFreq, float endFreq, float duration, float volume)
        {
            int sampleRate = 44100;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];
            float phase = 0f;

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += (2f * Mathf.PI * freq) / sampleRate;
                float env = 1f - t;
                data[i] = Mathf.Sin(phase) * env * volume;
            }

            AudioClip clip = AudioClip.Create(clipName, samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateSequenceClip(string clipName, float[] freqs, float noteDur, float volume)
        {
            int sampleRate = 44100;
            int noteSamples = Mathf.RoundToInt(sampleRate * noteDur);
            int totalSamples = noteSamples * freqs.Length;
            float[] data = new float[totalSamples];

            for (int n = 0; n < freqs.Length; n++)
            {
                float phase = 0f;
                for (int i = 0; i < noteSamples; i++)
                {
                    float t = (float)i / noteSamples;
                    phase += (2f * Mathf.PI * freqs[n]) / sampleRate;
                    float env = 1f - t;
                    data[n * noteSamples + i] = Mathf.Sin(phase) * env * volume;
                }
            }

            AudioClip clip = AudioClip.Create(clipName, totalSamples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
