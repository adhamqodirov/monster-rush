using System.Collections.Generic;
using MonsterRush.Application;
using UnityEngine;

namespace MonsterRush.Infrastructure
{
    /// <summary>Plays synthesised sound effects. Lives on a persistent GameObject created by the bootstrapper.</summary>
    public sealed class AudioService
    {
        private const int Voices = 6;

        private readonly Dictionary<SoundId, AudioClip> _clips = new Dictionary<SoundId, AudioClip>();
        private readonly AudioSource[] _sources = new AudioSource[Voices];
        private readonly GameSettings _settings;
        private int _next;

        public AudioService(GameObject host, GameSettings settings)
        {
            _settings = settings;
            for (int i = 0; i < Voices; i++)
            {
                AudioSource source = host.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 0f;
                _sources[i] = source;
            }

            foreach (SoundId id in System.Enum.GetValues(typeof(SoundId)))
            {
                _clips[id] = SoundSynth.Create(id);
            }
        }

        public void Play(SoundId id, float volume = 1f, float pitch = 1f)
        {
            if (!_settings.SoundEnabled || !_clips.TryGetValue(id, out AudioClip clip))
            {
                return;
            }

            // Round-robin voices so overlapping effects do not cut each other off.
            AudioSource source = _sources[_next];
            _next = (_next + 1) % Voices;
            source.pitch = pitch;
            source.volume = volume;
            source.clip = clip;
            source.Play();
        }
    }
}
