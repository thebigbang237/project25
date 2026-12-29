using System.Collections.Generic;
using UnityEngine;

namespace Game.Presentation.Audio
{
    /// <summary>
    /// Plays sound effects and the ambient loop. Music and effects have separate switches
    /// (<see cref="GameSettings"/>). Audio never affects the match; it only follows it.
    /// </summary>
    public sealed class AudioDirector : MonoBehaviour
    {
        private const int Voices = 6;
        private const float MusicVolume = 0.32f;

        private readonly AudioSource[] _voices = new AudioSource[Voices];
        private AudioSource _music;
        private Dictionary<Sfx, AudioClip> _clips;
        private int _next;

        /// <summary>Silences everything regardless of settings (used by automated play tests).</summary>
        public bool Muted;

        public IReadOnlyDictionary<Sfx, AudioClip> Clips { get { return _clips; } }
        public AudioClip Ambient { get { return _music != null ? _music.clip : null; } }

        public void Build()
        {
            if (FindAnyListener() == null)
            {
                var camera = Camera.main;
                (camera != null ? camera.gameObject : gameObject).AddComponent<AudioListener>();
            }

            _clips = SoundBank.BuildEffects();
            ApplyOverrides();
            for (int i = 0; i < Voices; i++)
            {
                _voices[i] = gameObject.AddComponent<AudioSource>();
                _voices[i].playOnAwake = false;
                _voices[i].spatialBlend = 0f;
            }

            _music = gameObject.AddComponent<AudioSource>();
            var ownMusic = Resources.Load<AudioClip>(OverrideFolder + "/Music");
            if (ownMusic != null) Replaced.Add("Music");
            _music.clip = ownMusic != null ? ownMusic : SoundBank.BuildAmbientLoop();
            _music.loop = true;
            _music.playOnAwake = false;
            _music.spatialBlend = 0f;
            ApplySettings();
        }

        /// <summary>Folder under any Resources folder where the studio's own sounds go.</summary>
        public const string OverrideFolder = "Audio";

        /// <summary>Names of the sounds that came from files instead of being generated.</summary>
        public readonly List<string> Replaced = new List<string>();

        // A file named after an effect (Capture.wav, Victory.ogg ...) in Resources/Audio replaces the
        // generated placeholder. Music.* replaces the ambient loop. Nothing else needs to change.
        private void ApplyOverrides()
        {
            foreach (Sfx sound in System.Enum.GetValues(typeof(Sfx)))
            {
                var own = Resources.Load<AudioClip>(OverrideFolder + "/" + sound);
                if (own == null) continue;
                _clips[sound] = own;
                Replaced.Add(sound.ToString());
            }
        }

        private static AudioListener FindAnyListener()
        {
            var camera = Camera.main;
            return camera != null ? camera.GetComponent<AudioListener>() : null;
        }

        /// <summary>Call after a setting changes.</summary>
        public void ApplySettings()
        {
            if (_music == null) return;
            bool on = GameSettings.MusicOn && !Muted;
            _music.volume = on ? MusicVolume : 0f;
            if (on && !_music.isPlaying) _music.Play();
            if (!on && _music.isPlaying) _music.Pause();
        }

        public void Play(Sfx sound, float pitch = 1f, float volume = 1f)
        {
            // Vibration has its own switch, so it still works with the sound turned off.
            if (!Muted) Haptics.For(sound);
            if (Muted || !GameSettings.SoundOn || _clips == null) return;
            AudioClip clip;
            if (!_clips.TryGetValue(sound, out clip)) return;

            var voice = _voices[_next];
            _next = (_next + 1) % Voices;
            voice.pitch = pitch;
            voice.volume = volume;
            voice.clip = clip;
            voice.Play();
        }
    }
}
