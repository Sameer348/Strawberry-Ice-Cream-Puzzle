using System.Collections.Generic;
using IceCreamWorld.Audio;
using IceCreamWorld.Bridge;
using IceCreamWorld.Characters;
using IceCreamWorld.Core;
using UnityEngine;

namespace IceCreamWorld.Gameplay
{
    /// <summary>
    /// Runs a level's steps in order, tells Flutter about each step, forwards
    /// Flutter choices to the active step, and reports completion.
    /// </summary>
    public class StepRunner : MonoBehaviour
    {
        List<Step> _steps = new();
        int _index = -1;
        LevelContext _ctx;
        float _advanceDelay;
        bool _finished;
        int _runId;

        public Step Current => _index >= 0 && _index < _steps.Count ? _steps[_index] : null;

        public void Run(LevelContext ctx, List<Step> steps)
        {
            _runId++;
            _ctx = ctx;
            _steps = steps;
            _finished = false;
            foreach (var s in steps) s.Ctx = ctx;
            _index = -1;
            Next();
        }

        public void Stop()
        {
            _runId++;
            Current?.End();
            GameAudio.Instance?.StopLoop();
            _steps = new List<Step>();
            _index = -1;
            _finished = true;
        }

        void Next()
        {
            Current?.End();
            _index++;
            if (_index >= _steps.Count)
            {
                Finish();
                return;
            }
            try
            {
                Current.ResolvePrompt();
                Current.Begin();
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                FlutterBridge.SendError($"Step failed: {e.Message}");
                return;
            }
            Announce();
        }

        /// <summary>Sends (or re-sends) the current step to Flutter.</summary>
        public void Announce()
        {
            var s = Current;
            if (s == null) return;
            FlutterBridge.SendStepChanged(_index, _steps.Count, s.Prompt, s.Choices);
        }

        public void OnChoice(string id)
        {
            var s = Current;
            if (s == null || s.Done) return;
            s.OnChoice(id);
        }

        void Update()
        {
            if (_finished || Time.timeScale <= 0f) return;
            var s = Current;
            if (s == null) return;
            float dt = Time.deltaTime;
            if (s.Done)
            {
                _advanceDelay += dt;
                if (_advanceDelay > 0.45f)
                {
                    _advanceDelay = 0;
                    Next();
                }
                return;
            }
            try
            {
                s.Tick(dt);
                s.UpdateHint(dt);
            }
            catch (System.Exception e)
            {
                Debug.LogException(e);
                FlutterBridge.SendError($"Step failed: {e.Message}");
                _finished = true;
            }
        }

        void Finish()
        {
            _finished = true;
            GameAudio.Instance?.StopLoop();
            int stars = _ctx.Stars.Stars;
            _ctx.Chef?.SetMood(Mood.Celebrate, 3f);
            Fx.Fx.Instance?.Confetti(_ctx.Dessert != null ? _ctx.Dessert.TopWorld + Vector3.up * 0.3f : Vector3.up);
            GameAudio.Instance?.Play("sfx_reward");
            // Let the celebration play before Flutter shows the results screen.
            int run = _runId;
            Wiggle.Delay(1.8f, () =>
            {
                if (run != _runId) return; // level was restarted meanwhile
                if (GameSession.Instance != null) GameSession.Instance.CompleteLevel(stars);
            });
        }
    }
}
