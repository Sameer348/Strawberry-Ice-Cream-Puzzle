using System.Collections.Generic;

namespace IceCreamWorld.Gameplay
{
    /// <summary>A choice shown by Flutter as a big button.</summary>
    public struct Choice
    {
        public string Id, Label, Emoji;
        public Choice(string id, string label, string emoji) { Id = id; Label = label; Emoji = emoji; }
    }

    /// <summary>
    /// One instruction in a recipe ("Wash the strawberries"). Steps build or
    /// reuse scene objects through the LevelContext, react to touch in Tick,
    /// and set Done when finished. The StepRunner announces each step to
    /// Flutter (prompt + optional choices).
    /// </summary>
    public abstract class Step
    {
        public LevelContext Ctx { get; set; }
        public string Prompt { get; protected set; }
        public List<Choice> Choices { get; protected set; } = new();
        public bool Done { get; protected set; }

        /// <summary>Seconds without progress before a visual hint plays.</summary>
        protected float IdleHintAfter = 6f;
        float _idle;
        int _hintsThisStep;

        protected Step(string prompt) { Prompt = prompt; }

        System.Func<LevelContext, string> _promptFn;

        /// <summary>Prompt computed when the step starts (e.g. from a customer's order).</summary>
        public Step WithPrompt(System.Func<LevelContext, string> fn)
        {
            _promptFn = fn;
            return this;
        }

        internal void ResolvePrompt()
        {
            if (_promptFn != null) Prompt = _promptFn(Ctx);
        }

        public virtual void Begin() { }
        public virtual void Tick(float dt) { }
        public virtual void OnChoice(string id) { }
        public virtual void End() { }

        /// <summary>How an automated play test completes this step (simulated touches).</summary>
        public virtual System.Collections.IEnumerator Auto(AutoPilot p) { yield break; }

        /// <summary>Object the hint wiggles when the child seems stuck.</summary>
        public virtual UnityEngine.Transform HintTarget => null;

        /// <summary>Call whenever the child makes progress (resets the hint timer).</summary>
        protected void Progressed() => _idle = 0;

        internal void UpdateHint(float dt)
        {
            _idle += dt;
            if (_idle >= IdleHintAfter)
            {
                _idle = 0;
                var t = HintTarget;
                if (t != null)
                {
                    Wiggle.Play(t);
                    // Pausing to look around is normal for young children: only a
                    // step that needed a second hint counts as "stuck", once per step.
                    if (++_hintsThisStep == 2) Ctx.Stars.StuckOnStep();
                }
            }
        }

        /// <summary>Re-send prompt/choices to Flutter after they change mid-step.</summary>
        protected void Reannounce(string prompt, List<Choice> choices = null)
        {
            Prompt = prompt;
            Choices = choices ?? new List<Choice>();
            Ctx.Runner.Announce();
        }
    }
}
