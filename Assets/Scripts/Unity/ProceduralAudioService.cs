using UnityEngine;

namespace BlockBlast.Unity
{
    public sealed class ProceduralAudioService : MonoBehaviour
    {
        // 22050 Hz halves startup CPU & audio RAM on mid-range Android devices
        private const int SampleRate = 22050;

        private AudioSource _sfxSource;
        private AudioSource _musicSource;

        private AudioClip _pickupClip;
        private AudioClip _placeClip;
        private AudioClip _clickClip;
        private AudioClip _gemClip;
        private AudioClip _victoryClip;
        private AudioClip _gameOverClip;
        private AudioClip _ambientClip;
        private AudioClip[] _comboClips;

        public void Initialize()
        {
            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.spatialBlend = 0f;

            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.playOnAwake = false;
            _musicSource.loop = true;
            _musicSource.spatialBlend = 0f;
            _musicSource.volume = 0.20f;

            _pickupClip = CreateToneClip("SfxPickup", 0.06f, 420f, 640f, 0.35f, false);
            _placeClip = CreateToneClip("SfxPlace", 0.08f, 240f, 160f, 0.45f, false);
            _clickClip = CreateToneClip("SfxClick", 0.045f, 700f, 920f, 0.28f, false);
            _gemClip = CreateArpeggioClip("SfxGem", new[] { 880f, 1174.66f, 1567.98f }, 0.07f, 0.35f);
            _victoryClip = CreateArpeggioClip("SfxVictory", new[] { 523.25f, 659.25f, 783.99f, 1046.50f }, 0.11f, 0.42f);
            _gameOverClip = CreateArpeggioClip("SfxGameOver", new[] { 392f, 349.23f, 293.66f, 220f }, 0.14f, 0.38f);

            // Ascending pentatonic combo chimes (Combo 1..6)
            float[] scaleRoots = { 440f, 493.88f, 554.37f, 659.25f, 739.99f, 880f };
            _comboClips = new AudioClip[scaleRoots.Length];
            for (int i = 0; i < scaleRoots.Length; i++)
            {
                float root = scaleRoots[i];
                _comboClips[i] = CreateArpeggioClip(
                    "SfxClear_" + i,
                    new[] { root, root * 1.25f, root * 1.5f },
                    0.065f,
                    0.42f);
            }

            _ambientClip = CreateAmbientLoopClip("NeonAmbientLoop", 4.0f);
            _musicSource.clip = _ambientClip;
            SyncMusicState();
        }

        public void SyncMusicState()
        {
            if (_musicSource == null)
            {
                return;
            }

            if (SettingsService.MusicEnabled)
            {
                if (!_musicSource.isPlaying)
                {
                    _musicSource.Play();
                }
            }
            else if (_musicSource.isPlaying)
            {
                _musicSource.Stop();
            }
        }

        public void PlayPickup() => PlaySfx(_pickupClip, 0.85f);
        public void PlayPlace() => PlaySfx(_placeClip, 1.0f);
        public void PlayClick() => PlaySfx(_clickClip, 0.75f);
        public void PlayGem() => PlaySfx(_gemClip, 0.95f);
        public void PlayVictory() => PlaySfx(_victoryClip, 1.0f);
        public void PlayGameOver() => PlaySfx(_gameOverClip, 0.95f);

        public void PlayLineClear(int comboCount, int linesCleared)
        {
            if (_comboClips == null || _comboClips.Length == 0)
            {
                return;
            }

            int idx = Mathf.Clamp(comboCount - 1 + Mathf.Max(0, linesCleared - 1), 0, _comboClips.Length - 1);
            PlaySfx(_comboClips[idx], 1.0f);
        }

        private void PlaySfx(AudioClip clip, float volume)
        {
            if (!SettingsService.SfxEnabled || clip == null || _sfxSource == null)
            {
                return;
            }

            _sfxSource.PlayOneShot(clip, volume);
        }

        private void OnDestroy()
        {
            DestroyClip(_pickupClip);
            DestroyClip(_placeClip);
            DestroyClip(_clickClip);
            DestroyClip(_gemClip);
            DestroyClip(_victoryClip);
            DestroyClip(_gameOverClip);
            DestroyClip(_ambientClip);
            if (_comboClips != null)
            {
                for (int i = 0; i < _comboClips.Length; i++)
                {
                    DestroyClip(_comboClips[i]);
                }
            }
        }

        private static void DestroyClip(AudioClip clip)
        {
            if (clip != null)
            {
                Destroy(clip);
            }
        }

        private static AudioClip CreateToneClip(string name, float duration, float startFreq, float endFreq, float gain, bool addHarmonic)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
            var samples = new float[count];
            float phase = 0f;

            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float freq = Mathf.Lerp(startFreq, endFreq, t);
                phase += 2f * Mathf.PI * freq / SampleRate;

                float env = Mathf.Sin(Mathf.Min(1f, t * 12f) * Mathf.PI * 0.5f) * Mathf.Pow(1f - t, 1.6f);
                float wave = Mathf.Sin(phase);
                if (addHarmonic)
                {
                    wave = wave * 0.75f + Mathf.Sin(phase * 2f) * 0.25f;
                }

                samples[i] = wave * env * gain;
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateArpeggioClip(string name, float[] notes, float noteDuration, float gain)
        {
            int samplesPerNote = Mathf.Max(1, Mathf.RoundToInt(SampleRate * noteDuration));
            int totalSamples = samplesPerNote * notes.Length;
            var samples = new float[totalSamples];

            for (int n = 0; n < notes.Length; n++)
            {
                float freq = notes[n];
                float phase = 0f;
                int offset = n * samplesPerNote;

                for (int i = 0; i < samplesPerNote; i++)
                {
                    float t = (float)i / samplesPerNote;
                    phase += 2f * Mathf.PI * freq / SampleRate;
                    float env = Mathf.Min(1f, t * 16f) * Mathf.Pow(1f - t, 1.4f);
                    float wave = Mathf.Sin(phase) * 0.72f + Mathf.Sin(phase * 2f) * 0.20f + Mathf.Sin(phase * 3f) * 0.08f;
                    samples[offset + i] = wave * env * gain;
                }
            }

            var clip = AudioClip.Create(name, totalSamples, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static AudioClip CreateAmbientLoopClip(string name, float duration)
        {
            int count = Mathf.Max(1, Mathf.RoundToInt(SampleRate * duration));
            var samples = new float[count];

            // Warm low cyber-pad chord (C3 + G3 + B3 + D4) with gentle breathing LFO
            float[] chord = { 130.81f, 196.00f, 246.94f, 293.66f };
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / SampleRate;
                float lfo = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * (t / duration));
                float mix = 0f;
                for (int c = 0; c < chord.Length; c++)
                {
                    mix += Mathf.Sin(2f * Mathf.PI * chord[c] * t);
                }

                // Seamless crossfade at loop boundaries
                float loopFade = 1f;
                if (i < 1000) loopFade = i / 1000f;
                else if (i > count - 1000) loopFade = (count - i) / 1000f;

                samples[i] = (mix / chord.Length) * lfo * loopFade * 0.22f;
            }

            var clip = AudioClip.Create(name, count, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
    }
}
