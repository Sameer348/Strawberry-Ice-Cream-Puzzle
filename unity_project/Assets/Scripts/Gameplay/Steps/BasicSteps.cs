using System;
using System.Collections;
using System.Collections.Generic;
using IceCreamWorld.Audio;
using IceCreamWorld.Characters;
using UnityEngine;

namespace IceCreamWorld.Gameplay.Steps
{
    /// <summary>Pick one option in the Flutter bar. Optional validator for customer orders.</summary>
    public class ChooseStep : Step
    {
        readonly Action<LevelContext, string> _onChosen;
        readonly Func<LevelContext, string, bool> _isCorrect;
        readonly Func<LevelContext, List<Choice>> _choices;

        public ChooseStep(string prompt, Func<LevelContext, List<Choice>> choices, Action<LevelContext, string> onChosen,
            Func<LevelContext, string, bool> isCorrect = null) : base(prompt)
        {
            _choices = choices;
            _onChosen = onChosen;
            _isCorrect = isCorrect;
            IdleHintAfter = 9f;
        }

        public override void Begin()
        {
            Choices = _choices(Ctx);
            if (Choices.Count == 0) Done = true;
        }

        public override IEnumerator Auto(AutoPilot p)
        {
            yield return p.Wait(0.3f);
            foreach (var c in Choices)
                if (_isCorrect == null || _isCorrect(Ctx, c.Id))
                {
                    Ctx.Runner.OnChoice(c.Id);
                    yield break;
                }
        }

        public override void OnChoice(string id)
        {
            if (!Choices.Exists(c => c.Id == id)) return;
            if (_isCorrect != null && !_isCorrect(Ctx, id))
            {
                Ctx.Stars.Mistake();
                GameAudio.Instance?.Play("sfx_pop", 0.6f, 0.7f);
                Ctx.Get<CharacterRig>("customer")?.SetMood(Mood.Talk, 1.2f);
                Reannounce("Oops! Look at the order bubble 💭", Choices);
                return;
            }
            Progressed();
            _onChosen(Ctx, id);
            GameAudio.Instance?.Play("sfx_pop");
            Done = true;
        }
    }

    /// <summary>Tap every highlighted object once (pick, wash, add, insert sticks, unmould...).</summary>
    public class TapEachStep : Step
    {
        readonly Func<LevelContext, List<Transform>> _spawn;
        readonly Action<LevelContext, Transform, int> _onTap;
        readonly string _sfx;
        List<Transform> _pending;
        int _count;

        public TapEachStep(string prompt, Func<LevelContext, List<Transform>> spawn, Action<LevelContext, Transform, int> onTap, string sfx = "sfx_pop")
            : base(prompt)
        {
            _spawn = spawn;
            _onTap = onTap;
            _sfx = sfx;
        }

        public override Transform HintTarget => _pending != null && _pending.Count > 0 ? _pending[0] : null;

        public override void Begin()
        {
            _pending = _spawn(Ctx) ?? new List<Transform>();
            _pending.RemoveAll(t => t == null);
            foreach (var t in _pending)
            {
                EnsureCollider(t);
                t.GetComponent<Collider>().enabled = true;
            }
            if (_pending.Count == 0) Done = true;
        }

        static void EnsureCollider(Transform t)
        {
            if (t.GetComponent<Collider>() != null) return;
            // Use the mesh's local bounds so an object still popping in gets a correctly sized target.
            var mf = t.GetComponent<MeshFilter>();
            var c = t.gameObject.AddComponent<SphereCollider>();
            float minLocal = Wiggle.LocalRadius(t, 0.11f);
            if (mf != null && mf.sharedMesh != null)
            {
                var b = mf.sharedMesh.bounds;
                c.center = b.center;
                c.radius = Mathf.Max(minLocal, b.extents.magnitude * 0.9f);
            }
            else c.radius = minLocal;
        }

        public override IEnumerator Auto(AutoPilot p)
        {
            while (_pending.Count > 0)
            {
                var t = _pending[0];
                if (t == null) { _pending.RemoveAt(0); continue; }
                yield return p.Tap(t.GetComponent<Collider>().bounds.center);
                yield return p.Wait(0.15f);
            }
        }

        public override void Tick(float dt)
        {
            if (!TouchInput.Down) return;
            Transform hit = null;
            foreach (var t in _pending)
                if (t != null && TouchInput.Over(t.GetComponent<Collider>())) { hit = t; break; }
            if (hit == null) return;
            _pending.Remove(hit);
            var col = hit.GetComponent<Collider>();
            if (col != null) col.enabled = false;
            GameAudio.Instance?.Play(_sfx);
            Progressed();
            _onTap(Ctx, hit, _count++);
            if (_pending.Count == 0) Done = true;
        }
    }

    /// <summary>Drag items into a target (tapping an item also sends it there, for little hands).</summary>
    public class DragIntoStep : Step
    {
        readonly Func<LevelContext, List<Transform>> _spawn;
        readonly Func<LevelContext, Vector3> _target;
        readonly Action<LevelContext, Transform> _onArrive;
        readonly float _radius;
        List<Transform> _pending;
        Transform _dragging;
        Vector3 _home;
        float _dragHeight;
        int _flying;

        public DragIntoStep(string prompt, Func<LevelContext, List<Transform>> spawn, Func<LevelContext, Vector3> target,
            Action<LevelContext, Transform> onArrive, float radius = 0.45f) : base(prompt)
        {
            _spawn = spawn;
            _target = target;
            _onArrive = onArrive;
            _radius = radius;
        }

        public override Transform HintTarget => _pending != null && _pending.Count > 0 ? _pending[0] : null;

        public override void Begin()
        {
            _pending = _spawn(Ctx) ?? new List<Transform>();
            _pending.RemoveAll(t => t == null);
            foreach (var t in _pending)
            {
                if (t.GetComponent<Collider>() == null) Props.Prop.AddTapTarget(t.gameObject, Wiggle.LocalRadius(t, 0.16f));
                t.GetComponent<Collider>().enabled = true;
            }
            if (_pending.Count == 0) Done = true;
        }

        public override IEnumerator Auto(AutoPilot p)
        {
            while (_pending.Count > 0)
            {
                var t = _pending[0];
                yield return p.Tap(t.GetComponent<Collider>().bounds.center);
                yield return p.Wait(0.2f);
            }
        }

        public override void Tick(float dt)
        {
            if (_dragging == null && TouchInput.Down)
            {
                foreach (var t in _pending)
                    if (t != null && TouchInput.Over(t.GetComponent<Collider>()))
                    {
                        _dragging = t;
                        _home = t.position;
                        _dragHeight = t.position.y + 0.15f;
                        Wiggle.Squash(t, 0.15f, 0.15f);
                        break;
                    }
            }

            if (_dragging != null)
            {
                if (TouchInput.Held && TouchInput.OnPlane(_dragHeight, out var p))
                {
                    _dragging.position = Vector3.Lerp(_dragging.position, p, dt * 18);
                    Progressed();
                }
                if (TouchInput.Up)
                {
                    var t = _dragging;
                    _dragging = null;
                    var target = _target(Ctx);
                    var flat = t.position - target;
                    flat.y = 0;
                    bool tapped = TouchInput.Tap;
                    if (tapped || flat.magnitude < _radius) Deliver(t, target);
                    else Wiggle.FlyTo(t, _home, 0.3f, 0.1f);
                }
            }
            if (_pending.Count == 0 && _flying == 0) Done = true;
        }

        void Deliver(Transform t, Vector3 target)
        {
            _pending.Remove(t);
            var col = t.GetComponent<Collider>();
            if (col != null) col.enabled = false;
            _flying++;
            Wiggle.FlyTo(t, target + UnityEngine.Random.insideUnitSphere * 0.05f, 0.35f, 0.25f, () =>
            {
                _flying--;
                GameAudio.Instance?.Play("sfx_drop");
                if (t != null) _onArrive(Ctx, t);
            });
        }
    }

    /// <summary>Spin the treat with a sideways swipe to admire it.</summary>
    public class RotateStep : Step
    {
        float _turned, _lastX;
        bool _tracking;
        readonly float _needed;

        public RotateStep(string prompt, float degrees = 300f) : base(prompt) { _needed = degrees; }

        public override Transform HintTarget => Ctx.Dessert != null ? Ctx.Dessert.transform : null;

        public override void Begin()
        {
            if (Ctx.Dessert == null) { Done = true; return; }
            CameraRig.Instance?.Focus(Ctx.Dessert.TopWorld - Vector3.up * 0.15f, 1.6f, 0.6f, 40);
        }

        public override IEnumerator Auto(AutoPilot p)
        {
            while (!Done) yield return p.Swipe(0.25f, 0.75f, 20);
        }

        public override void Tick(float dt)
        {
            if (TouchInput.Down) { _tracking = true; _lastX = TouchInput.Position.x; }
            if (_tracking && TouchInput.Held)
            {
                float dx = TouchInput.Position.x - _lastX;
                _lastX = TouchInput.Position.x;
                float deg = -dx / Mathf.Max(1, Screen.width) * 540f;
                Ctx.Dessert.transform.Rotate(0, deg, 0, Space.World);
                _turned += Mathf.Abs(deg);
                if (Mathf.Abs(deg) > 0.1f) Progressed();
            }
            if (TouchInput.Up) _tracking = false;
            if (_turned >= _needed)
            {
                Fx.Fx.Instance?.Sparkle(Ctx.Dessert.TopWorld);
                GameAudio.Instance?.Play("sfx_star");
                Done = true;
            }
        }
    }

    /// <summary>Final presentation: treat on a pedestal, sparkle, chef celebrates.</summary>
    public class PresentStep : Step
    {
        float _t;

        public PresentStep(string prompt = "Ta-da! Look what you made! ✨") : base(prompt) { IdleHintAfter = 999; }

        public override void Begin()
        {
            var d = Ctx.Dessert;
            if (d == null) { Done = true; return; }
            var spot = Ctx.Spot("present");
            Wiggle.FlyTo(d.transform, spot, 0.6f, 0.3f);
            CameraRig.Instance?.Focus(spot + Vector3.up * 0.3f, 1.7f, 0.55f, 40);
            Ctx.Chef?.SetMood(Mood.Celebrate, 2.5f);
            GameAudio.Instance?.Play("sfx_ding");
        }

        public override void Tick(float dt)
        {
            _t += dt;
            if (Ctx.Dessert != null) Ctx.Dessert.transform.Rotate(0, 60 * dt, 0, Space.World);
            if (_t > 0.7f && _t - dt <= 0.7f && Ctx.Dessert != null)
            {
                Fx.Fx.Instance?.Sparkle(Ctx.Dessert.TopWorld + Vector3.up * 0.1f, 30);
                Fx.Fx.Instance?.Hearts(Ctx.Dessert.TopWorld + Vector3.up * 0.2f);
            }
            if (_t > 1.6f) Done = true;
        }
    }

    /// <summary>Runs an action instantly (camera moves, spawning) without asking anything.</summary>
    public class ActionStep : Step
    {
        readonly Action<LevelContext> _action;
        readonly float _wait;
        float _t;

        public ActionStep(string prompt, Action<LevelContext> action, float wait = 0.6f) : base(prompt)
        {
            _action = action;
            _wait = wait;
            IdleHintAfter = 999;
        }

        public override void Begin() => _action(Ctx);

        public override void Tick(float dt)
        {
            _t += dt;
            if (_t >= _wait) Done = true;
        }
    }
}
