using System;
using IceCreamWorld.Core;
using UnityEngine;

namespace IceCreamWorld.Bridge
{
    /// <summary>
    /// Single entry point for Flutter messages. Must live on a GameObject
    /// named exactly "FlutterBridge" (Flutter calls FlutterBridge.OnFlutterMessage).
    /// Survives scene loads.
    /// </summary>
    public class FlutterBridge : MonoBehaviour
    {
        public const string ObjectName = "FlutterBridge";
        public const int ProtocolVersion = 1;

        public static FlutterBridge Instance { get; private set; }

        int _lastSeq;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            gameObject.name = ObjectName;
            DontDestroyOnLoad(gameObject);
        }

        void Start()
        {
            SendSimple("gameReady");
        }

        /// <summary>Called by Flutter via sendToUnity("FlutterBridge","OnFlutterMessage", json).</summary>
        public void OnFlutterMessage(string json)
        {
            FlutterCommand cmd;
            try
            {
                cmd = JsonUtility.FromJson<FlutterCommand>(json);
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[FlutterBridge] bad JSON: {e.Message}");
                return;
            }
            if (cmd == null || string.IsNullOrEmpty(cmd.@event))
            {
                Debug.LogWarning("[FlutterBridge] message without event");
                return;
            }
            if (cmd.v != ProtocolVersion)
            {
                Debug.LogWarning($"[FlutterBridge] protocol v{cmd.v} != v{ProtocolVersion}");
            }
            // Duplicate / out-of-order protection. seq is strictly increasing
            // per Flutter app session; a restart of Flutter starts at 1 again.
            if (cmd.seq > 1 && cmd.seq <= _lastSeq)
            {
                Debug.Log($"[FlutterBridge] duplicate seq {cmd.seq} ignored");
                return;
            }
            _lastSeq = cmd.seq;

            var session = GameSession.Instance;
            if (session == null)
            {
                SendError("GameSession missing in scene");
                return;
            }

            switch (cmd.@event)
            {
                case "startGame":
                    session.StartGame();
                    break;
                case "startLevel":
                    if (!GameModes.IsValid(cmd.gameMode) || cmd.level < 1)
                    {
                        Debug.LogWarning($"[FlutterBridge] invalid startLevel {cmd.gameMode}/{cmd.level}");
                        return;
                    }
                    session.SetOwnedItems(cmd.ownedItems);
                    session.StartLevel(cmd.gameMode, cmd.level);
                    break;
                case "chooseOption":
                    if (string.IsNullOrEmpty(cmd.optionId)) return;
                    session.Choose(cmd.optionId);
                    break;
                case "changeGameMode":
                    if (!GameModes.IsValid(cmd.gameMode)) return;
                    session.StartLevel(cmd.gameMode, 1);
                    break;
                case "pauseGame":
                    session.SetPaused(true);
                    break;
                case "resumeGame":
                    session.SetPaused(false);
                    break;
                case "restartLevel":
                    session.RestartLevel();
                    break;
                case "setMusicEnabled":
                    session.SetMusicEnabled(cmd.enabled);
                    break;
                case "setSoundEnabled":
                    session.SetSoundEnabled(cmd.enabled);
                    break;
                default:
                    Debug.LogWarning($"[FlutterBridge] unknown event {cmd.@event}");
                    break;
            }
        }

        // ---------- Unity -> Flutter ----------

        static string NewId() => Guid.NewGuid().ToString("N");

        public static void SendSimple(string eventName) =>
            Post(JsonUtility.ToJson(new SimpleEvent { @event = eventName, eventId = NewId() }));

        public static void SendLevelCompleted(string mode, int level, int stars) =>
            Post(JsonUtility.ToJson(new LevelCompletedEvent
            {
                eventId = NewId(), gameMode = mode, level = level, stars = Mathf.Clamp(stars, 0, 3),
            }));

        public static void SendRecipeCompleted(string mode, string recipeId) =>
            Post(JsonUtility.ToJson(new RecipeCompletedEvent
            {
                eventId = NewId(), gameMode = mode, recipeId = recipeId,
            }));

        public static void SendRewardUnlocked(string rewardId) =>
            Post(JsonUtility.ToJson(new RewardUnlockedEvent { eventId = NewId(), rewardId = rewardId }));

        public static void SendStepChanged(int index, int total, string prompt,
            System.Collections.Generic.List<Gameplay.Choice> choices)
        {
            var opts = new OptionDto[choices?.Count ?? 0];
            for (int i = 0; i < opts.Length; i++)
                opts[i] = new OptionDto { id = choices[i].Id, label = choices[i].Label, emoji = choices[i].Emoji };
            Post(JsonUtility.ToJson(new StepChangedEvent
            {
                eventId = NewId(), stepIndex = index, totalSteps = total, prompt = prompt, options = opts,
            }));
        }

        public static void SendError(string message) =>
            Post(JsonUtility.ToJson(new GameErrorEvent { eventId = NewId(), message = message }));

        /// <summary>Raised for every outgoing message (used by automated tests).</summary>
        public static event Action<string> Sent;

        static void Post(string json)
        {
            try
            {
                Sent?.Invoke(json);
                SendToFlutter.Send(json);
            }
            catch (Exception e)
            {
                // Never let a bridge failure crash the game loop.
                Debug.LogError($"[FlutterBridge] send failed: {e.Message}");
            }
        }
    }
}
