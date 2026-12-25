using System.Collections.Generic;
using UnityEngine;

namespace ButterflyGarden.Game
{
    public enum Sfx { Tap, Flutter, Land, Bloom, Blocked, Undo, Hint, Gem, Win, Click, Unlock, Whoosh, Chirp, Praise, Star }

    /// <summary>All audio is synthesized at startup: soft bells, wing whooshes and a gentle music loop.</summary>
    public sealed class AudioManager : MonoBehaviour
    {
        const int Rate = 44100;
        readonly Dictionary<Sfx, AudioClip> _clips = new Dictionary<Sfx, AudioClip>();
        readonly List<AudioSource> _pool = new List<AudioSource>();
        AudioSource _music;
        float _sfxVolume = 0.8f, _musicVolume = 0.6f;

        public void Init(float music, float sfx)
        {
            _clips[Sfx.Tap] = Bell("tap", new[] { 880f }, 0.18f, 0.5f);
            _clips[Sfx.Flutter] = Flutter("flutter", 0.45f);
            _clips[Sfx.Land] = Bell("land", new[] { 1046.5f, 1318.5f }, 0.5f, 0.55f);
            _clips[Sfx.Bloom] = Bell("bloom", new[] { 784f, 1046.5f, 1568f }, 0.9f, 0.5f, 0.06f);
            _clips[Sfx.Blocked] = Thud("blocked");
            _clips[Sfx.Undo] = Sweep("undo", 900f, 500f, 0.22f);
            _clips[Sfx.Hint] = Bell("hint", new[] { 1318.5f, 1760f }, 0.7f, 0.4f, 0.09f);
            _clips[Sfx.Gem] = Bell("gem", new[] { 1975.5f, 2637f }, 0.35f, 0.35f, 0.05f);
            _clips[Sfx.Win] = Bell("win", new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 1318.5f }, 1.6f, 0.5f, 0.11f);
            _clips[Sfx.Click] = Bell("click", new[] { 1200f }, 0.08f, 0.35f);
            _clips[Sfx.Unlock] = Bell("unlock", new[] { 659.25f, 987.77f, 1318.5f, 1975.5f }, 1.1f, 0.45f, 0.07f);
            _clips[Sfx.Whoosh] = Flutter("whoosh", 0.3f);
            _clips[Sfx.Chirp] = Chirp("chirp");
            _clips[Sfx.Praise] = Bell("praise", new[] { 783.99f, 987.77f, 1174.66f, 1567.98f }, 0.8f, 0.45f, 0.05f);
            _clips[Sfx.Star] = Bell("star", new[] { 1567.98f, 2093f }, 0.5f, 0.4f, 0.03f);

            _music = gameObject.AddComponent<AudioSource>();
            _music.clip = MusicLoop();
            _music.loop = true;
            _music.playOnAwake = false;
            SetVolumes(music, sfx);
            _music.Play();
        }

        public void SetVolumes(float music, float sfx)
        {
            _musicVolume = music;
            _sfxVolume = sfx;
            if (_music != null) _music.volume = 0.35f * music * _duck;
        }

        float _duck = 1f, _duckTarget = 1f, _nextChirp = 4f;

        /// <summary>Softens the music under popups and celebrations.</summary>
        public void Duck(bool on) => _duckTarget = on ? 0.4f : 1f;

        void Update()
        {
            if (_music == null) return;
            if (!Mathf.Approximately(_duck, _duckTarget))
            {
                _duck = Mathf.MoveTowards(_duck, _duckTarget, Time.unscaledDeltaTime * 1.5f);
                _music.volume = 0.35f * _musicVolume * _duck;
            }
            // Garden ambience: an occasional distant bird call.
            if (Time.unscaledTime > _nextChirp)
            {
                _nextChirp = Time.unscaledTime + Random.Range(7f, 16f);
                Play(Sfx.Chirp, Random.Range(0.85f, 1.2f), Random.Range(0.12f, 0.25f));
            }
        }

        /// <summary>A short two-to-three note bird call: fast upward sweeps with a warble.</summary>
        static AudioClip Chirp(string name)
        {
            float dur = 0.42f;
            int n = (int)(dur * Rate);
            var d = new float[n];
            float phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                int note = (int)(t / 0.14f);
                float lt = t - note * 0.14f;
                float env = lt < 0.09f ? Mathf.Sin(Mathf.PI * lt / 0.09f) : 0f;
                float f = 2600f + note * 350f + lt * 14000f + Mathf.Sin(t * 260f) * 180f;
                phase += 2 * Mathf.PI * f / Rate;
                d[i] = Mathf.Sin(phase) * env * 0.35f;
            }
            return Make(name, d);
        }

        public void Play(Sfx s, float pitch = 1f, float volume = 1f)
        {
            if (_sfxVolume <= 0.001f || !_clips.TryGetValue(s, out var clip)) return;
            AudioSource src = null;
            foreach (var a in _pool) if (!a.isPlaying) { src = a; break; }
            if (src == null)
            {
                if (_pool.Count >= 12) src = _pool[0];
                else { src = gameObject.AddComponent<AudioSource>(); src.playOnAwake = false; _pool.Add(src); }
            }
            src.pitch = pitch;
            src.volume = _sfxVolume * volume;
            src.clip = clip;
            src.Play();
        }

        // ------------------------------------------------------------ synthesis

        static AudioClip Make(string name, float[] data, int rate = Rate)
        {
            var clip = AudioClip.Create(name, data.Length, 1, rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        /// <summary>Struck bell: a few partials with exponential decay; notes optionally staggered into an arpeggio.</summary>
        static AudioClip Bell(string name, float[] notes, float duration, float gain, float stagger = 0f)
        {
            int n = (int)((duration + stagger * notes.Length) * Rate);
            var d = new float[n];
            for (int k = 0; k < notes.Length; k++)
            {
                int start = (int)(k * stagger * Rate);
                float f = notes[k];
                for (int i = start; i < n; i++)
                {
                    float t = (i - start) / (float)Rate;
                    float env = Mathf.Exp(-t * 6f / duration) * Mathf.Min(1f, t * 400f);
                    float s = Mathf.Sin(2 * Mathf.PI * f * t) + 0.35f * Mathf.Sin(2 * Mathf.PI * f * 2.01f * t) * Mathf.Exp(-t * 10f) + 0.15f * Mathf.Sin(2 * Mathf.PI * f * 3.02f * t) * Mathf.Exp(-t * 16f);
                    d[i] += s * env * gain / Mathf.Sqrt(notes.Length);
                }
            }
            return Make(name, d);
        }

        static AudioClip Flutter(string name, float duration)
        {
            int n = (int)(duration * Rate);
            var d = new float[n];
            var rng = new ButterflyGarden.Core.Rng(42);
            float lp = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float noise = rng.NextFloat() * 2 - 1;
                lp += (noise - lp) * 0.08f;
                float flap = 0.5f + 0.5f * Mathf.Sin(2 * Mathf.PI * 22f * t);
                float env = Mathf.Sin(Mathf.PI * t / duration);
                d[i] = lp * flap * env * 0.9f;
            }
            return Make(name, d);
        }

        static AudioClip Thud(string name)
        {
            int n = (int)(0.25f * Rate);
            var d = new float[n];
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float f = Mathf.Lerp(220f, 120f, t / 0.25f);
                d[i] = Mathf.Sin(2 * Mathf.PI * f * t) * Mathf.Exp(-t * 18f) * 0.6f + Mathf.Sin(2 * Mathf.PI * f * 1.5f * t) * Mathf.Exp(-t * 25f) * 0.2f;
            }
            return Make(name, d);
        }

        static AudioClip Sweep(string name, float f0, float f1, float duration)
        {
            int n = (int)(duration * Rate);
            var d = new float[n];
            float phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                phase += 2 * Mathf.PI * Mathf.Lerp(f0, f1, t) / Rate;
                d[i] = Mathf.Sin(phase) * Mathf.Sin(Mathf.PI * t) * 0.35f;
            }
            return Make(name, d);
        }

        /// <summary>A calm 16-bar loop: soft pad chords with a pentatonic music-box melody.</summary>
        static AudioClip MusicLoop()
        {
            const int rate = 22050;
            const float bpm = 84f;
            float beat = 60f / bpm;
            int bars = 8;
            float len = bars * 4 * beat;
            int n = (int)(len * rate);
            var d = new float[n];
            float[][] chords =
            {
                new[] { 261.63f, 329.63f, 392.00f }, new[] { 220.00f, 261.63f, 329.63f },
                new[] { 174.61f, 220.00f, 261.63f }, new[] { 196.00f, 246.94f, 293.66f },
            };
            float[] scale = { 523.25f, 587.33f, 659.25f, 783.99f, 880.00f, 1046.5f };
            int[] melody = { 0, 2, 4, 2, 3, 2, 1, -1, 2, 4, 5, 4, 3, 1, 2, -1, 4, 3, 2, 0, 1, 2, 3, -1, 2, 1, 0, 2, 1, 0, -1, -1 };

            for (int bar = 0; bar < bars; bar++)
            {
                var ch = chords[bar % 4];
                int s0 = (int)(bar * 4 * beat * rate), s1 = (int)((bar + 1) * 4 * beat * rate);
                for (int i = s0; i < s1 && i < n; i++)
                {
                    float t = (i - s0) / (float)rate;
                    float barLen = 4 * beat;
                    float env = Mathf.Min(1f, t / 0.8f) * Mathf.Min(1f, (barLen - t) / 0.6f);
                    float v = 0;
                    foreach (float f in ch) v += Mathf.Sin(2 * Mathf.PI * f * 0.5f * t + Mathf.Sin(t * 3f) * 0.2f) + 0.3f * Mathf.Sin(2 * Mathf.PI * f * t);
                    d[i] += v * env * 0.05f;
                }
            }
            for (int k = 0; k < melody.Length; k++)
            {
                if (melody[k] < 0) continue;
                float f = scale[melody[k]];
                int s0 = (int)(k * beat * rate);
                int dur = (int)(beat * 1.8f * rate);
                for (int i = 0; i < dur; i++)
                {
                    int idx = (s0 + i) % n;
                    float t = i / (float)rate;
                    float env = Mathf.Exp(-t * 3.2f) * Mathf.Min(1f, t * 300f);
                    d[idx] += (Mathf.Sin(2 * Mathf.PI * f * t) + 0.25f * Mathf.Sin(2 * Mathf.PI * f * 3f * t) * Mathf.Exp(-t * 8f)) * env * 0.12f;
                }
            }
            return Make("music", d, rate);
        }
    }
}
