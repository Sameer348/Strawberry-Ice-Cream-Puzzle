using IceCreamWorld.Audio;
using IceCreamWorld.Bridge;
using IceCreamWorld.Core;
using IceCreamWorld.Gameplay.Levels;
using IceCreamWorld.Procedural;
using IceCreamWorld.Props;
using UnityEngine;

namespace IceCreamWorld.Gameplay
{
    /// <summary>
    /// Owns the 3D world: builds the stage and recipe for each startLevel /
    /// restartLevel from Flutter, routes Flutter option taps to the active
    /// step, and tears everything down cleanly between levels.
    /// </summary>
    public class GameDirector : MonoBehaviour
    {
        [SerializeField] Shader toonShader;
        [SerializeField] Shader particleShader;

        StepRunner _runner;
        Transform _stageRoot;
        LevelContext _ctx;
        GameSession _session;

        void Awake()
        {
            var shader = toonShader != null ? toonShader : Shader.Find("IceCreamWorld/CandyToon");
            if (shader == null)
            {
                Debug.LogError("[GameDirector] CandyToon shader missing, falling back to URP Lit");
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }
            Materials.Init(shader, particleShader);

            if (Fx.Fx.Instance == null) new GameObject("Fx").AddComponent<Fx.Fx>();
            if (GameAudio.Instance == null) new GameObject("GameAudio").AddComponent<GameAudio>();
            _runner = gameObject.AddComponent<StepRunner>();

            var cam = Camera.main;
            if (cam != null && cam.GetComponent<CameraRig>() == null) cam.gameObject.AddComponent<CameraRig>();
        }

        void Start()
        {
            _session = GameSession.Instance;
            if (_session != null)
            {
                _session.LevelStarted += OnLevelStarted;
                _session.OptionChosen += OnOption;
            }
            // Friendly idle scene until Flutter asks for a level.
            BuildIdle();
        }

        void OnDestroy()
        {
            if (_session != null)
            {
                _session.LevelStarted -= OnLevelStarted;
                _session.OptionChosen -= OnOption;
            }
        }

        void OnOption(string id) => _runner.OnChoice(id);

        void ClearStage()
        {
            _runner.Stop();
            Wiggle.StopAll();
            GameAudio.Instance?.StopLoop();
            if (_stageRoot != null)
            {
                _stageRoot.gameObject.SetActive(false);
                Destroy(_stageRoot.gameObject);
            }
            _stageRoot = new GameObject("Stage").transform;
        }

        void BuildIdle()
        {
            ClearStage();
            _ctx = new LevelContext { Mode = GameModes.StrawberryLab, Level = 1, Stage = _stageRoot, Runner = _runner };
            StageBuilder.Build(_ctx, false);
            CameraRig.Instance?.Focus(new Vector3(0, 0.15f, 0.4f), 2.3f, 1.0f, 52, true);
        }

        void OnLevelStarted(string mode, int level)
        {
            try
            {
                ClearStage();
                _ctx = new LevelContext { Mode = mode, Level = level, Stage = _stageRoot, Runner = _runner };
                foreach (var id in _session.OwnedItems) _ctx.Owned.Add(id);
                StageBuilder.Build(_ctx, LevelLibrary.IsOutdoor(mode, level));
                CameraRig.Instance?.Focus(new Vector3(0, 0.15f, 0.4f), 2.3f, 1.0f, 52, true);
                GameAudio.Instance?.SetMusic(mode == GameModes.GelatoTruck ? "music_truck" : "music_game");
                var steps = LevelLibrary.Build(_ctx);
                _runner.Run(_ctx, steps);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                FlutterBridge.SendError($"Could not start level: {e.Message}");
            }
        }
    }
}
