using System;
using System.Collections.Generic;
using UnityEngine;

namespace TriviaSlop
{
    /// <summary>
    /// Synthesized placeholder audio (no asset files) plus a static gain layer.
    /// Every source multiplies through MusicVolume / SfxVolume, which the settings sliders own.
    /// Upgrade path: replace clips with recorded ones and route through an AudioMixer
    /// (Master → Music, SFX) with exposed MusicVol / SFXVol.
    /// </summary>
    public class Sfx : MonoBehaviour
    {
        public enum Id { Click, Hover, Blip, Lock, Correct, Wrong, Tick, Whoosh, Join, Sting, Reveal, CountTick, Punch, Ding, Slip, Boing }

        const int Rate = 44100;
        static Sfx _i;

        readonly Dictionary<Id, AudioClip> _clips = new();
        readonly List<AudioSource> _pool = new();
        AudioSource _music;
        AudioClip _musicLoop;
        float _musicDuck = 1f;

        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat("vol.music", 0.3f);
            set { PlayerPrefs.SetFloat("vol.music", Mathf.Clamp01(value)); if (_i) _i.ApplyMusicVolume(); }
        }

        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat("vol.sfx", 0.8f);
            set => PlayerPrefs.SetFloat("vol.sfx", Mathf.Clamp01(value));
        }

        public static void Init()
        {
            if (_i) return;
            if (PlayerPrefs.GetInt("vol.music.v2", 0) == 0)
            {
                if (PlayerPrefs.HasKey("vol.music")) PlayerPrefs.SetFloat("vol.music", PlayerPrefs.GetFloat("vol.music") * 0.5f);
                PlayerPrefs.SetInt("vol.music.v2", 1);
            }
            var go = new GameObject("Sfx");
            DontDestroyOnLoad(go);
            _i = go.AddComponent<Sfx>();
            _i.Build();
        }

        void Build()
        {
            for (int i = 0; i < 10; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                s.spatialBlend = 0f; // 2D: UI and milestone sounds
                _pool.Add(s);
            }
            _music = gameObject.AddComponent<AudioSource>();
            _music.loop = true;
            _music.playOnAwake = false;
            _music.spatialBlend = 0f;

            _clips[Id.Click] = Noise("click", 0.025f, 0.6f, 0.35f);
            _clips[Id.Hover] = Sweep("hover", 0.04f, 1400, 1600, Wave.Sine, 0.15f);
            _clips[Id.Blip] = Sweep("blip", 0.09f, 880, 1320, Wave.Sine, 0.5f);
            _clips[Id.Lock] = Notes("lock", new[] { 660f, 990f }, 0.07f, Wave.Square, 0.22f);
            _clips[Id.Correct] = Notes("correct", new[] { 523.25f, 659.25f, 783.99f, 1046.5f }, 0.09f, Wave.Square, 0.25f);
            _clips[Id.Wrong] = Notes("wrong", new[] { 311f, 233f }, 0.18f, Wave.Saw, 0.22f);
            _clips[Id.Tick] = Sweep("tick", 0.05f, 1800, 1200, Wave.Square, 0.18f);
            _clips[Id.Whoosh] = Whoosh("whoosh", 0.35f);
            _clips[Id.Join] = Notes("join", new[] { 783.99f, 1174.66f }, 0.08f, Wave.Sine, 0.4f);
            _clips[Id.Sting] = Notes("sting", new[] { 523.25f, 659.25f, 783.99f, 1046.5f, 783.99f, 1046.5f }, 0.12f, Wave.Square, 0.25f, 0.45f);
            _clips[Id.Reveal] = Sweep("reveal", 0.3f, 300, 900, Wave.Triangle, 0.35f);
            _clips[Id.CountTick] = Sweep("count", 0.03f, 1200, 1250, Wave.Sine, 0.18f);
            _clips[Id.Punch] = Punch();
            _clips[Id.Ding] = Notes("ding", new[] { 1567.98f, 2093f }, 0.06f, Wave.Sine, 0.3f, 0.5f);
            _clips[Id.Slip] = Sweep("slip", 0.35f, 900, 180, Wave.Triangle, 0.4f);
            _clips[Id.Boing] = Boing();

            _musicLoop = BuildMusic();
            _music.clip = _musicLoop;
            ApplyMusicVolume();
            _music.Play();
        }

        void ApplyMusicVolume() { if (_music) _music.volume = 0.35f * MusicVolume * _musicDuck; }

        /// <summary>Plays a one-shot. Pitch varies ±vary so repeats don't grate.</summary>
        public static void Play(Id id, float volume = 1f, float pitch = 1f, float vary = 0.04f)
        {
            if (!_i || !_i._clips.TryGetValue(id, out var clip)) return;
            AudioSource src = null;
            foreach (var s in _i._pool) if (!s.isPlaying) { src = s; break; }
            src ??= _i._pool[0];
            src.clip = clip;
            src.volume = volume * SfxVolume;
            src.pitch = pitch * (1f + UnityEngine.Random.Range(-vary, vary));
            src.Play();
        }

        /// <summary>Lowers the music under a moment (e.g. the podium sting). 1 = normal.</summary>
        public static void DuckMusic(float level)
        {
            if (!_i) return;
            float from = _i._musicDuck;
            Fx.Play(_i, "duck", Ease.Tween(0.3f, k => { _i._musicDuck = Mathf.Lerp(from, level, k); _i.ApplyMusicVolume(); }, Ease.OutCubic, _i));
        }

        public static void MusicTempo(float pitch)
        {
            if (_i && _i._music) _i._music.pitch = pitch;
        }

        // ---------------- synthesis ----------------

        enum Wave { Sine, Square, Saw, Triangle }

        static float Osc(Wave w, float phase)
        {
            float p = phase - Mathf.Floor(phase);
            switch (w)
            {
                case Wave.Square: return p < 0.5f ? 0.6f : -0.6f;
                case Wave.Saw: return (2f * p - 1f) * 0.6f;
                case Wave.Triangle: return 1f - 4f * Mathf.Abs(p - 0.5f);
                default: return Mathf.Sin(2f * Mathf.PI * p);
            }
        }

        static AudioClip Make(string name, float[] data)
        {
            // 5 ms fade in / out — raw edges click
            int fade = Mathf.Min(data.Length / 2, Rate / 200);
            for (int i = 0; i < fade; i++)
            {
                float k = i / (float)fade;
                data[i] *= k;
                data[data.Length - 1 - i] *= k;
            }
            var clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }

        static AudioClip Sweep(string name, float seconds, float f0, float f1, Wave w, float vol)
        {
            int n = (int)(Rate * seconds);
            var d = new float[n];
            double phase = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float f = Mathf.Lerp(f0, f1, Ease.OutCubic(t));
                phase += f / Rate;
                float env = Mathf.Pow(1f - t, 2f);
                d[i] = Osc(w, (float)phase) * env * vol;
            }
            return Make(name, d);
        }

        static AudioClip Notes(string name, float[] freqs, float noteLen, Wave w, float vol, float lastHold = 0f)
        {
            float total = noteLen * freqs.Length + Mathf.Max(lastHold, noteLen);
            int n = (int)(Rate * total);
            var d = new float[n];
            for (int k = 0; k < freqs.Length; k++)
            {
                int start = (int)(Rate * noteLen * k);
                float len = (k == freqs.Length - 1 && lastHold > 0) ? lastHold : noteLen * 1.6f; // slight overlap
                int count = Mathf.Min((int)(Rate * len), n - start);
                double phase = 0;
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)count;
                    phase += freqs[k] / Rate;
                    float env = Mathf.Min(1f, i / (Rate * 0.004f)) * Mathf.Pow(1f - t, 1.6f);
                    d[start + i] += (Osc(w, (float)phase) * 0.7f + Osc(Wave.Sine, (float)phase) * 0.3f) * env * vol;
                }
            }
            return Make(name, d);
        }

        static AudioClip Noise(string name, float seconds, float vol, float smooth)
        {
            int n = (int)(Rate * seconds);
            var d = new float[n];
            var rng = new System.Random(7);
            float y = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float x = (float)(rng.NextDouble() * 2 - 1);
                y = Mathf.Lerp(y, x, 1f - smooth);
                d[i] = (x - y) * Mathf.Pow(1f - t, 3f) * vol; // high-passed burst
            }
            return Make(name, d);
        }

        /// <summary>Cartoon punch: a low thump under a short noise smack.</summary>
        static AudioClip Punch()
        {
            int n = (int)(Rate * 0.22f);
            var d = new float[n];
            var rng = new System.Random(5);
            double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                ph += Mathf.Lerp(160f, 50f, Mathf.Min(1f, t / 0.12f)) / Rate;
                float thump = Mathf.Sin(2f * Mathf.PI * (float)ph) * Mathf.Exp(-t * 22f) * 0.8f;
                float smack = (float)(rng.NextDouble() * 2 - 1) * Mathf.Exp(-t * 60f) * 0.5f;
                d[i] = thump + smack;
            }
            return Make("punch", d);
        }

        /// <summary>Springy boing: a sine with a wobbling pitch.</summary>
        static AudioClip Boing()
        {
            int n = (int)(Rate * 0.35f);
            var d = new float[n];
            double ph = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)Rate;
                float f = 260f + 140f * Mathf.Sin(t * 40f) * Mathf.Exp(-t * 6f) + 120f * t;
                ph += f / Rate;
                d[i] = Mathf.Sin(2f * Mathf.PI * (float)ph) * Mathf.Exp(-t * 5f) * 0.45f;
            }
            return Make("boing", d);
        }

        static AudioClip Whoosh(string name, float seconds)
        {
            int n = (int)(Rate * seconds);
            var d = new float[n];
            var rng = new System.Random(11);
            float y = 0;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)n;
                float cutoff = Mathf.Lerp(0.02f, 0.25f, Mathf.Sin(t * Mathf.PI));
                y = Mathf.Lerp(y, (float)(rng.NextDouble() * 2 - 1), cutoff);
                d[i] = y * Mathf.Sin(t * Mathf.PI) * 0.5f;
            }
            return Make(name, d);
        }

        /// <summary>
        /// 8-second bouncy loop at 120 BPM: I–V–vi–IV in C, square bass, triangle arpeggio,
        /// kick on 1 and 3, soft hats on the off-beats.
        /// </summary>
        static AudioClip BuildMusic()
        {
            const float bpm = 120f;
            float beat = 60f / bpm;
            int bars = 4;
            float seconds = bars * 4 * beat;
            int n = (int)(Rate * seconds);
            var d = new float[n];
            float[][] chords =
            {
                new[] { 261.63f, 329.63f, 392.00f }, // C
                new[] { 196.00f, 246.94f, 293.66f }, // G
                new[] { 220.00f, 261.63f, 329.63f }, // Am
                new[] { 174.61f, 220.00f, 261.63f }, // F
            };
            var rng = new System.Random(3);

            void AddTone(float start, float len, float freq, Wave w, float vol, float decay)
            {
                int s0 = (int)(start * Rate);
                int count = Mathf.Min((int)(len * Rate), n - s0);
                double ph = 0;
                for (int i = 0; i < count; i++)
                {
                    float t = i / (float)Rate;
                    ph += freq / Rate;
                    float env = Mathf.Min(1f, i / (Rate * 0.005f)) * Mathf.Exp(-t * decay) * Mathf.Min(1f, (count - i) / (Rate * 0.005f));
                    d[s0 + i] += Osc(w, (float)ph) * env * vol;
                }
            }

            for (int bar = 0; bar < bars; bar++)
            {
                var ch = chords[bar];
                float barStart = bar * 4 * beat;
                // bass: root an octave down on every beat, octave hop on the "and"
                for (int b = 0; b < 4; b++)
                {
                    AddTone(barStart + b * beat, beat * 0.45f, ch[0] / 2f, Wave.Square, 0.11f, 6f);
                    AddTone(barStart + b * beat + beat * 0.5f, beat * 0.4f, ch[0], Wave.Square, 0.06f, 8f);
                }
                // arpeggio: 8th notes cycling chord tones, up an octave
                int[] pattern = { 0, 1, 2, 1, 0, 2, 1, 2 };
                for (int e = 0; e < 8; e++)
                {
                    float f = ch[pattern[e]] * 2f;
                    AddTone(barStart + e * beat * 0.5f, beat * 0.45f, f, Wave.Triangle, 0.10f, 5f);
                }
                // kick on 1 and 3
                for (int b = 0; b < 4; b += 2)
                {
                    int s0 = (int)((barStart + b * beat) * Rate);
                    int count = (int)(0.18f * Rate);
                    double ph = 0;
                    for (int i = 0; i < count && s0 + i < n; i++)
                    {
                        float t = i / (float)Rate;
                        float f = Mathf.Lerp(140f, 45f, Mathf.Min(1f, t / 0.12f));
                        ph += f / Rate;
                        d[s0 + i] += Mathf.Sin(2f * Mathf.PI * (float)ph) * Mathf.Exp(-t * 18f) * 0.35f;
                    }
                }
                // hats on off-beats
                for (int b = 0; b < 4; b++)
                {
                    int s0 = (int)((barStart + b * beat + beat * 0.5f) * Rate);
                    int count = (int)(0.04f * Rate);
                    float prev = 0;
                    for (int i = 0; i < count && s0 + i < n; i++)
                    {
                        float x = (float)(rng.NextDouble() * 2 - 1);
                        float hp = x - prev;
                        prev = x;
                        d[s0 + i] += hp * Mathf.Exp(-i / (Rate * 0.008f)) * 0.05f;
                    }
                }
            }
            // soft limiter
            for (int i = 0; i < n; i++) d[i] = (float)Math.Tanh(d[i] * 1.2f);
            var clip = AudioClip.Create("music", n, 1, Rate, false);
            clip.SetData(d, 0);
            return clip;
        }
    }
}

