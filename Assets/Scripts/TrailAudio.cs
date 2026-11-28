using UnityEngine;

namespace WordPuzzle
{
    internal sealed class TrailAudio : MonoBehaviour
    {
        private AudioSource music, effects, victory;
        private AudioClip tap, found, win, missed, coins;
        private bool sounds, musicEnabled;
        private int musicRegion = -1;
        private readonly float[] spectrum = new float[512];
        private static readonly float[] BandEdges = { 45, 120, 195, 285, 400, 580, 820, 1500 };
        internal static int MusicBandCount => BandEdges.Length - 1;

        private void Awake()
        {
            music = gameObject.AddComponent<AudioSource>();
            music.loop = true;
            music.volume = .286f;
            music.playOnAwake = false;
            effects = gameObject.AddComponent<AudioSource>();
            effects.playOnAwake = false;
            tap = Notes("Tap", new[] { 315f }, .07f, .17f, overtone: .035f);
            found = Notes("Found", new[] { 523.25f, 659.25f, 783.99f }, .075f, .28f);
            victory = gameObject.AddComponent<AudioSource>();
            victory.playOnAwake = false;
            victory.clip = Notes("Victory", new[] { 261.63f, 329.63f, 392f, 523.25f, 392f, 440f, 493.88f, 523.25f },
                .135f, .15f, overtone: .04f, softAttack: true);
            win = Notes("Puzzle won", new[] { 261.63f, 392f }, .12f, .13f, overtone: .035f, softAttack: true);
            missed = Notes("Target missed", new[] { 440f, 349.23f, 261.63f }, .16f, .27f);
            coins = Notes("Coins received", new[] { 392f, 493.88f, 587.33f }, .085f, .14f, overtone: .05f, softAttack: true);
        }

        internal void Configure(bool playMusic, bool playSounds)
        {
            sounds = playSounds;
            musicEnabled = playMusic;
            if (playMusic && music.clip != null && !music.isPlaying) music.Play();
            else if (!playMusic)
            {
                music.Stop();
                StopVictory();
            }
            if (!sounds) effects.Stop();
        }

        internal void SetDestination(int region)
        {
            if (region == musicRegion) return;
            var next = TrailMusic.Create(region);
            var previous = music.clip;
            music.Stop();
            music.clip = next;
            musicRegion = region;
            if (previous != null) Destroy(previous);
            if (musicEnabled) music.Play();
        }

        internal bool ReadMusicBands(float[] levels)
        {
            if (!music.isPlaying) return false;
            music.GetSpectrumData(spectrum, 0, FFTWindow.Hanning);
            float binsPerHertz = 2f * spectrum.Length / AudioSettings.outputSampleRate;
            for (int band = 0; band < levels.Length; band++)
            {
                int first = Mathf.CeilToInt(BandEdges[band] * binsPerHertz);
                int end = Mathf.Min(spectrum.Length, Mathf.CeilToInt(BandEdges[band + 1] * binsPerHertz));
                float peak = 0;
                for (int i = first; i < end; i++)
                    peak = Mathf.Max(peak, spectrum[i]);
                float bandRatio = (float)band / (MusicBandCount - 1);
                levels[band] = Mathf.Clamp01(Mathf.Sqrt(peak * Mathf.Lerp(70f, 210f, bandRatio)));
            }
            return true;
        }

        internal void PlayClick() => PlayEffect(tap);
        internal void PlayFound() => PlayEffect(found);
        internal void PlayCoins() => PlayEffect(coins);

        private void PlayEffect(AudioClip clip)
        {
            if (sounds) effects.PlayOneShot(clip);
        }

        internal void PlayResult(bool won)
        {
            PlayEffect(won ? win : missed);
            if (won && musicEnabled) victory.Play();
        }

        internal void StopVictory() => victory.Stop();

        private void OnDestroy()
        {
            Destroy(music.clip);
            Destroy(tap);
            Destroy(found);
            Destroy(victory.clip);
            Destroy(win);
            Destroy(missed);
            Destroy(coins);
        }

        private static AudioClip Notes(string name, float[] frequencies, float duration, float gain,
            float overtone = .16f, bool softAttack = false)
        {
            const int rate = 22050;
            int stride = Mathf.RoundToInt(rate * duration);
            var wave = new float[stride * frequencies.Length];
            for (int note = 0; note < frequencies.Length; note++)
            for (int sample = 0; sample < stride; sample++)
            {
                float time = (float)sample / rate;
                float normalized = (float)sample / stride;
                float attack = Mathf.Clamp01(normalized * (softAttack ? 5f : 12f));
                if (softAttack) attack = Mathf.SmoothStep(0f, 1f, attack);
                float envelope = attack * Mathf.Pow(1 - normalized, 2.8f);
                float phase = time * frequencies[note] * 2 * Mathf.PI;
                wave[note * stride + sample] = (Mathf.Sin(phase) + overtone * Mathf.Sin(2 * phase)) * envelope * gain;
            }

            var clip = AudioClip.Create(name, wave.Length, 1, rate, false);
            clip.SetData(wave, 0);
            return clip;
        }
    }
}
