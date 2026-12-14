using UnityEngine;

namespace SlotMachine.Audio
{
    /// <summary>
    /// Generates and plays simple sound effects procedurally — no audio asset
    /// files required. Each effect is a short synthesized tone sequence
    /// (spin click, reel tick, win arpeggio, bonus fanfare, lose buzz).
    /// </summary>
    public sealed class SoundManager : MonoBehaviour
    {
        private const int SampleRate = 44100;

        private AudioSource _source;
        private AudioClip _clickClip;
        private AudioClip _tickClip;
        private AudioClip _winClip;
        private AudioClip _bonusClip;
        private AudioClip _loseClip;

        private void Awake()
        {
            _source = gameObject.AddComponent<AudioSource>();
            _source.playOnAwake = false;

            _clickClip = BuildClip("Click", new[] { 880f }, 0.06f, 0.5f);
            _tickClip = BuildClip("Tick", new[] { 520f }, 0.07f, 0.5f);
            _winClip = BuildClip("Win", new[] { 523f, 659f, 784f }, 0.14f, 0.7f);
            _bonusClip = BuildClip("Bonus", new[] { 392f, 523f, 659f, 784f, 1047f }, 0.16f, 0.8f);
            _loseClip = BuildClip("Lose", new[] { 220f }, 0.28f, 0.4f);
        }

        public void PlayClick() => Play(_clickClip);
        public void PlayTick() => Play(_tickClip);
        public void PlayWin() => Play(_winClip);
        public void PlayBonus() => Play(_bonusClip);
        public void PlayLose() => Play(_loseClip);

        private void Play(AudioClip clip)
        {
            if (clip != null)
            {
                _source.PlayOneShot(clip);
            }
        }

        /// <summary>
        /// Synthesizes a clip made of sequential sine-wave notes with a simple
        /// per-note decay envelope.
        /// </summary>
        /// <param name="name">Clip name.</param>
        /// <param name="frequencies">One frequency per note, played back to back.</param>
        /// <param name="noteDuration">Duration of each note in seconds.</param>
        /// <param name="volume">Peak amplitude (0–1).</param>
        private static AudioClip BuildClip(string name, float[] frequencies, float noteDuration, float volume)
        {
            int samplesPerNote = Mathf.RoundToInt(noteDuration * SampleRate);
            int totalSamples = samplesPerNote * frequencies.Length;
            var data = new float[totalSamples];

            for (int n = 0; n < frequencies.Length; n++)
            {
                int offset = n * samplesPerNote;
                for (int i = 0; i < samplesPerNote; i++)
                {
                    float t = (float)i / SampleRate;
                    // Exponential decay gives each note a soft "pluck" tail.
                    float envelope = Mathf.Exp(-3f * t / noteDuration);
                    data[offset + i] = Mathf.Sin(2f * Mathf.PI * frequencies[n] * t) * envelope * volume;
                }
            }

            var clip = AudioClip.Create(name, totalSamples, 1, SampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
