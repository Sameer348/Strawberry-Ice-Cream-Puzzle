using System.Collections.Generic;
using IceCreamWorld.Core;
using UnityEngine;

namespace IceCreamWorld.Audio
{
    /// <summary>
    /// Plays the game's original, locally bundled sounds (Resources/Audio).
    /// Honours the music / sound toggles sent from Flutter.
    /// </summary>
    public class GameAudio : MonoBehaviour
    {
        public static GameAudio Instance { get; private set; }

        readonly Dictionary<string, AudioClip> _clips = new();
        AudioSource _music, _ambience, _loop;
        readonly List<AudioSource> _sfx = new();
        int _next;
        string _currentMusic;

        void Awake()
        {
            Instance = this;
            _music = gameObject.AddComponent<AudioSource>();
            _music.loop = true;
            _music.volume = 0.35f;
            _ambience = gameObject.AddComponent<AudioSource>();
            _ambience.loop = true;
            _ambience.volume = 0.18f;
            _loop = gameObject.AddComponent<AudioSource>();
            _loop.loop = true;
            _loop.volume = 0.6f;
            for (int i = 0; i < 6; i++)
            {
                var s = gameObject.AddComponent<AudioSource>();
                s.playOnAwake = false;
                _sfx.Add(s);
            }
        }

        GameSession _session;

        void Start()
        {
            _session = GameSession.Instance;
            if (_session != null)
            {
                _session.MusicChanged += OnMusicChanged;
                _session.SoundChanged += OnSoundChanged;
            }
        }

        void OnDestroy()
        {
            if (_session != null)
            {
                _session.MusicChanged -= OnMusicChanged;
                _session.SoundChanged -= OnSoundChanged;
            }
            if (Instance == this) Instance = null;
        }

        void OnMusicChanged(bool _) => ApplyMusic();

        void OnSoundChanged(bool on)
        {
            if (!on && _loop != null) _loop.Stop();
        }

        AudioClip Clip(string name)
        {
            if (_clips.TryGetValue(name, out var c)) return c;
            c = Resources.Load<AudioClip>("Audio/" + name);
            if (c == null) Debug.LogWarning($"[GameAudio] missing clip {name}");
            _clips[name] = c;
            return c;
        }

        static bool SoundOn => GameSession.Instance == null || GameSession.Instance.SoundEnabled;
        static bool MusicOn => GameSession.Instance == null || GameSession.Instance.MusicEnabled;

        public void Play(string name, float volume = 0.9f, float pitch = 1f)
        {
            if (!SoundOn) return;
            var clip = Clip(name);
            if (clip == null) return;
            var s = _sfx[_next];
            _next = (_next + 1) % _sfx.Count;
            s.pitch = pitch * Random.Range(0.96f, 1.04f);
            s.PlayOneShot(clip, volume);
        }

        /// <summary>Looping effect while an action continues (pouring, mixing, blender).</summary>
        public void StartLoop(string name)
        {
            if (!SoundOn) return;
            var clip = Clip(name);
            if (clip == null || (_loop.isPlaying && _loop.clip == clip)) return;
            _loop.clip = clip;
            _loop.Play();
        }

        public void StopLoop() => _loop.Stop();

        public void SetMusic(string name)
        {
            _currentMusic = name;
            ApplyMusic();
        }

        void ApplyMusic()
        {
            if (!MusicOn || string.IsNullOrEmpty(_currentMusic))
            {
                _music.Stop();
                _ambience.Stop();
                return;
            }
            var clip = Clip(_currentMusic);
            if (clip != null && (_music.clip != clip || !_music.isPlaying))
            {
                _music.clip = clip;
                _music.Play();
            }
            var amb = Clip("ambience_shop");
            if (amb != null && !_ambience.isPlaying)
            {
                _ambience.clip = amb;
                _ambience.Play();
            }
        }
    }
}
