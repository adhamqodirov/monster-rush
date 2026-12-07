using System;
using UnityEngine;

namespace MonsterRush.Infrastructure
{
    /// <summary>
    /// Synthesises the game's short sound effects at startup, so the project needs no audio assets.
    /// Everything is mono 44.1 kHz; noise is seeded so sounds are identical on every run.
    /// </summary>
    public static class SoundSynth
    {
        private const int Rate = 44100;

        public static AudioClip Create(SoundId id)
        {
            switch (id)
            {
                case SoundId.Tap: return Tone("tap", 0.035f, 1300f, 1100f, 0.35f, Wave.Sine, 6f);
                case SoundId.Shoot: return Tone("shoot", 0.09f, 900f, 420f, 0.3f, Wave.Triangle, 5f);
                case SoundId.Hit: return Noise("hit", 0.08f, 0.5f, 0.2f, 0.005f, 6f, 3000f, 900f);
                case SoundId.EnemyDie: return Tone("die", 0.16f, 420f, 110f, 0.45f, Wave.Square, 4f);
                case SoundId.Pickup: return Tone("pickup", 0.07f, 900f, 1500f, 0.3f, Wave.Sine, 5f);
                case SoundId.LevelUp: return Beeps("levelup", new[] { 523f, 659f, 784f, 1047f }, 0.09f, 0.01f, 0.35f, Wave.Triangle);
                case SoundId.Hurt: return Boom("hurt", 0.3f, 120f, 50f, 0.8f);
                case SoundId.Zap: return Noise("zap", 0.18f, 0.4f, 0.1f, 0.003f, 8f, 6000f, 1500f);
                case SoundId.Aura: return Tone("aura", 0.25f, 200f, 320f, 0.25f, Wave.Sine, 3f);
                case SoundId.BossAlarm: return Beeps("boss", new[] { 220f, 165f, 220f, 165f }, 0.22f, 0.03f, 0.5f, Wave.Square);
                case SoundId.Win: return Beeps("win", new[] { 523f, 659f, 784f, 1047f }, 0.13f, 0.01f, 0.35f, Wave.Triangle);
                case SoundId.Lose: return Beeps("lose", new[] { 392f, 330f, 262f, 196f }, 0.2f, 0.02f, 0.35f, Wave.Triangle);
                default: throw new ArgumentOutOfRangeException(nameof(id), id, null);
            }
        }

        private enum Wave
        {
            Sine,
            Triangle,
            Square
        }

        private static float Osc(Wave wave, float phase)
        {
            float p = phase - Mathf.Floor(phase);
            switch (wave)
            {
                case Wave.Triangle: return 4f * Mathf.Abs(p - 0.5f) - 1f;
                case Wave.Square: return p < 0.5f ? 0.6f : -0.6f;
                default: return Mathf.Sin(p * Mathf.PI * 2f);
            }
        }

        /// <summary>Pitch-swept tone with exponential decay.</summary>
        private static AudioClip Tone(string name, float seconds, float fromHz, float toHz, float volume, Wave wave, float decay)
        {
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float hz = Mathf.Lerp(fromHz, toHz, t);
                phase += hz / Rate;
                float envelope = Attack(i, 0.003f) * Mathf.Exp(-decay * t);
                data[i] = Osc(wave, phase) * envelope * volume * (1f - t);
            }

            return Build(name, data);
        }

        private static AudioClip Beeps(string name, float[] notes, float noteSeconds, float gapSeconds, float volume, Wave wave)
        {
            int noteSamples = Mathf.CeilToInt(noteSeconds * Rate);
            int gapSamples = Mathf.CeilToInt(gapSeconds * Rate);
            var data = new float[notes.Length * (noteSamples + gapSamples) + noteSamples];
            int offset = 0;
            for (int n = 0; n < notes.Length; n++)
            {
                float phase = 0f;
                bool last = n == notes.Length - 1;
                int length = last ? noteSamples * 2 : noteSamples;
                for (int i = 0; i < length && offset + i < data.Length; i++)
                {
                    float t = (float)i / length;
                    phase += notes[n] / Rate;
                    float envelope = Attack(i, 0.005f) * (1f - t) * (1f - t);
                    data[offset + i] += Osc(wave, phase) * envelope * volume;
                }

                offset += noteSamples + gapSamples;
            }

            return Build(name, data);
        }

        /// <summary>Filtered noise burst; the low-pass cutoff sweeps from <paramref name="fromCutoff"/> to <paramref name="toCutoff"/>.</summary>
        private static AudioClip Noise(string name, float seconds, float volume, float peakAt, float attack, float decay, float fromCutoff, float toCutoff)
        {
            var random = new System.Random(name.GetHashCode());
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            float low = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float cutoff = Mathf.Lerp(fromCutoff, toCutoff, t);
                float alpha = Mathf.Clamp01(2f * Mathf.PI * cutoff / Rate);
                float white = (float)(random.NextDouble() * 2.0 - 1.0);
                low += alpha * (white - low);
                float rise = Mathf.Clamp01(t / Mathf.Max(peakAt * 0.2f, attack));
                float envelope = rise * Mathf.Exp(-decay * t);
                data[i] = low * envelope * volume * 2.2f;
            }

            return Build(name, data);
        }

        /// <summary>Explosion: heavily low-passed noise plus a falling sine thump.</summary>
        private static AudioClip Boom(string name, float seconds, float fromHz, float toHz, float volume)
        {
            var random = new System.Random(name.GetHashCode());
            int count = Mathf.CeilToInt(seconds * Rate);
            var data = new float[count];
            float low = 0f;
            float phase = 0f;
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / count;
                float alpha = Mathf.Clamp01(2f * Mathf.PI * Mathf.Lerp(1800f, 250f, t) / Rate);
                float white = (float)(random.NextDouble() * 2.0 - 1.0);
                low += alpha * (white - low);
                phase += Mathf.Lerp(fromHz, toHz, t) / Rate;
                float envelope = Attack(i, 0.004f) * Mathf.Exp(-4.5f * t);
                data[i] = (low * 2.4f + Mathf.Sin(phase * Mathf.PI * 2f) * 0.7f) * envelope * volume;
            }

            return Build(name, data);
        }

        private static float Attack(int sample, float seconds) => Mathf.Clamp01(sample / (seconds * Rate));

        private static AudioClip Build(string name, float[] data)
        {
            for (int i = 0; i < data.Length; i++)
            {
                data[i] = Mathf.Clamp(data[i], -1f, 1f);
            }

            AudioClip clip = AudioClip.Create(name, data.Length, 1, Rate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
