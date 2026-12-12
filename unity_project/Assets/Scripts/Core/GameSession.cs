using System;
using IceCreamWorld.Bridge;
using UnityEngine;

namespace IceCreamWorld.Core
{
    /// <summary>
    /// Holds the current mode/level, pause and audio state. Gameplay
    /// systems subscribe to the events below instead of talking to Flutter.
    /// </summary>
    public class GameSession : MonoBehaviour
    {
        public static GameSession Instance { get; private set; }

        public string CurrentMode { get; private set; } = GameModes.StrawberryLab;
        public int CurrentLevel { get; private set; } = 1;
        public bool IsPaused { get; private set; }
        public bool MusicEnabled { get; private set; } = true;
        public bool SoundEnabled { get; private set; } = true;

        public System.Collections.Generic.HashSet<string> OwnedItems { get; } = new();

        public event Action<string, int> LevelStarted;
        public event Action<string> OptionChosen;
        public event Action<bool> PausedChanged;
        public event Action<bool> MusicChanged;
        public event Action<bool> SoundChanged;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Application.targetFrameRate = 60;
        }

        public void StartGame() => StartLevel(CurrentMode, CurrentLevel);

        public void StartLevel(string mode, int level)
        {
            CurrentMode = mode;
            CurrentLevel = level;
            SetPaused(false);
            LevelStarted?.Invoke(mode, level);
        }

        public void RestartLevel() => StartLevel(CurrentMode, CurrentLevel);

        public void SetOwnedItems(string[] items)
        {
            OwnedItems.Clear();
            if (items != null) foreach (var i in items) if (!string.IsNullOrEmpty(i)) OwnedItems.Add(i);
        }

        public void Choose(string optionId) => OptionChosen?.Invoke(optionId);

        public void SetPaused(bool paused)
        {
            if (IsPaused == paused) return;
            IsPaused = paused;
            Time.timeScale = paused ? 0f : 1f;
            AudioListener.pause = paused;
            PausedChanged?.Invoke(paused);
            if (paused) FlutterBridge.SendSimple("gamePaused");
        }

        public void SetMusicEnabled(bool on)
        {
            MusicEnabled = on;
            MusicChanged?.Invoke(on);
        }

        public void SetSoundEnabled(bool on)
        {
            SoundEnabled = on;
            SoundChanged?.Invoke(on);
        }

        /// <summary>Report a finished level to Flutter (which saves progress).</summary>
        public void CompleteLevel(int stars)
        {
            FlutterBridge.SendRecipeCompleted(CurrentMode, $"{CurrentMode}_{CurrentLevel}");
            FlutterBridge.SendLevelCompleted(CurrentMode, CurrentLevel, stars);
        }

        void OnApplicationPause(bool pause)
        {
            if (pause) SetPaused(true);
        }
    }
}
