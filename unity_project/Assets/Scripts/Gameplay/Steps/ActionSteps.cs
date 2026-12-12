using System;
using System.Collections;
using System.Collections.Generic;
using IceCreamWorld.Audio;
using IceCreamWorld.Procedural;
using IceCreamWorld.Props;
using UnityEngine;
using IceCreamWorld.Gameplay.Levels;

namespace IceCreamWorld.Gameplay.Steps
{
    /// <summary>Chop fruit on the board: each tap (or swipe) brings the knife down.</summary>
    public class CutStep : Step
    {
        readonly Func<LevelContext, Transform> _spawnWhole;
        readonly Action<LevelContext, Transform> _onCut;
        readonly int _cuts;
        readonly Color _juice;
        Transform _whole, _knife;
        int _done;
        float _chop;

        public CutStep(string prompt, Func<LevelContext, Transform> spawnWhole, Action<LevelContext, Transform> onCut, int cuts, Color juice)
            : base(prompt)
        {
            _spawnWhole = spawnWhole;
            _onCut = onCut;
            _cuts = cuts;
            _juice = juice;
        }

        public override Transform HintTarget => _whole;

        public override IEnumerator Auto(AutoPilot p)
        {
            while (!Done && _done < _cuts)
            {
                yield return p.Tap(_whole.GetComponent<Collider>().bounds.center);
                yield return p.Wait(0.35f);
            }
        }

        public override void Begin()
        {
            _whole = _spawnWhole(Ctx);
            if (_whole.GetComponent<Collider>() == null) Prop.AddTapTarget(_whole.gameObject, Wiggle.LocalRadius(_whole, 0.25f), Vector3.up * 0.05f);
            _knife = Prop.Make("Knife", KitchenMeshes.Knife(), Ctx.Stage).transform;
            _knife.position = _whole.position + new Vector3(0.05f, 0.35f, 0);
            _knife.rotation = Quaternion.Euler(0, 90, 90);
            CameraRig.Instance?.Focus(_whole.position, 1.5f, 0.9f, 40);
        }

        public override void Tick(float dt)
        {
            if (_chop > 0)
            {
                _chop -= dt * 4f;
                float down = Mathf.Sin(Mathf.Clamp01(_chop) * Mathf.PI);
                _knife.position = _whole.position + new Vector3(0.12f - _done * 0.06f, 0.35f - down * 0.3f, 0);
                return;
            }
            bool swipe = TouchInput.Held && TouchInput.Over(_whole.GetComponent<Collider>()) && Time.frameCount % 12 == 0;
            if ((TouchInput.Down && TouchInput.Over(_whole.GetComponent<Collider>())) || swipe)
            {
                _chop = 1f;
                _done++;
                Progressed();
                GameAudio.Instance?.Play("sfx_cut");
                Fx.Fx.Instance?.Crumbs(_whole.position + Vector3.up * 0.1f, _juice, 8);
                Wiggle.Squash(_whole, 0.12f, 0.15f);
                if (_done >= _cuts)
                {
                    Wiggle.Delay(0.3f, () =>
                    {
                        if (_knife != null) Kit.Away(_knife);
                        _onCut(Ctx, _whole);
                        Done = true;
                    });
                    _chop = 999; // block further input
                }
            }
        }
    }

    /// <summary>
    /// Press and hold to pour (milk, juice, mixture, sauce layers). The bottle
    /// moves over each target in turn and tilts; a stream appears; the
    /// callback grows the liquid with progress 0..1 per target.
    /// </summary>
    public class PourStep : Step
    {
        readonly Func<LevelContext, Transform> _spawnSource;
        readonly Func<LevelContext, List<Vector3>> _targets;
        readonly Action<LevelContext, int, float> _onFlow;
        readonly Action<LevelContext> _onDone;
        readonly float _secondsPerTarget;
        readonly Color _color;
        readonly string _loop;
        Transform _source, _stream;
        List<Vector3> _points;
        Vector3 _home;
        int _target;
        float _amount;
        bool _pouring;

        public PourStep(string prompt, Func<LevelContext, Transform> spawnSource, Func<LevelContext, List<Vector3>> targets,
            Action<LevelContext, int, float> onFlow, Color color, float secondsPerTarget = 1.8f, string loop = "sfx_pour",
            Action<LevelContext> onDone = null) : base(prompt)
        {
            _spawnSource = spawnSource;
            _targets = targets;
            _onFlow = onFlow;
            _color = color;
            _secondsPerTarget = secondsPerTarget;
            _loop = loop;
            _onDone = onDone;
        }

        public override Transform HintTarget => _source;

        public override IEnumerator Auto(AutoPilot p) => p.HoldUntil(() => Done, () => _source.position);

        public override void Begin()
        {
            _source = _spawnSource(Ctx);
            _home = _source.position;
            _points = _targets(Ctx);
            if (_source.GetComponent<Collider>() == null) Prop.AddTapTarget(_source.gameObject, Wiggle.LocalRadius(_source, 0.2f));
            _stream = Prop.Make("Stream", KitchenMeshes.LiquidColumn(), Ctx.Stage, Materials.Glossy, Prop.Col.None, false).transform;
            Prop.Tint(_stream.GetComponent<Renderer>(), _color);
            _stream.gameObject.SetActive(false);
            CameraRig.Instance?.Focus(_points[0], 1.7f, 0.9f, 42);
        }

        Vector3 PourPos => _points[_target] + new Vector3(-0.27f, 0.42f, 0);

        public override void Tick(float dt)
        {
            bool hold = TouchInput.Held;
            var desiredPos = hold ? PourPos : Vector3.Lerp(_home, PourPos, 0.6f);
            _source.position = Vector3.Lerp(_source.position, desiredPos, dt * 6);
            var tilt = Quaternion.Euler(0, 0, hold ? -115 : 0);
            _source.rotation = Quaternion.Slerp(_source.rotation, tilt, dt * 8);

            bool flowing = hold && Vector3.Distance(_source.position, PourPos) < 0.08f;
            if (flowing != _pouring)
            {
                _pouring = flowing;
                _stream.gameObject.SetActive(flowing);
                if (flowing) GameAudio.Instance?.StartLoop(_loop); else GameAudio.Instance?.StopLoop();
            }
            if (!flowing) return;

            Progressed();
            var spout = _source.position + _source.up * 0.32f * _source.lossyScale.y;
            var end = _points[_target];
            _stream.position = end;
            _stream.localScale = new Vector3(0.018f, Mathf.Max(0.01f, spout.y - end.y), 0.018f);

            _amount += dt / _secondsPerTarget;
            _onFlow(Ctx, _target, Mathf.Clamp01(_amount));
            if (Time.frameCount % 10 == 0) Fx.Fx.Instance?.Splash(end + Vector3.up * 0.02f, _color, 2);

            if (_amount >= 1f)
            {
                _amount = 0;
                _target++;
                if (_target >= _points.Count) Finish();
            }
        }

        void Finish()
        {
            _stream.gameObject.SetActive(false);
            GameAudio.Instance?.StopLoop();
            _pouring = false;
            Wiggle.FlyTo(_source, _home, 0.4f, 0.1f, null, Quaternion.identity);
            _onDone?.Invoke(Ctx);
            Done = true;
        }

        public override void End()
        {
            if (_stream != null) _stream.gameObject.SetActive(false);
            GameAudio.Instance?.StopLoop();
        }
    }

    /// <summary>Stir in circles (any finger movement over the bowl counts) until the colour blends.</summary>
    public class MixStep : Step
    {
        readonly Func<LevelContext, Vector3> _centre;
        readonly Func<LevelContext, Renderer> _mixture;
        readonly Func<LevelContext, Color> _from, _to;
        readonly float _distanceNeeded;
        readonly bool _whisk;
        Transform _tool;
        Vector3 _c, _last;
        bool _hasLast;
        float _moved;
        Renderer _mix;
        Color _a, _b;

        public MixStep(string prompt, Func<LevelContext, Vector3> centre, Func<LevelContext, Renderer> mixture,
            Func<LevelContext, Color> from, Func<LevelContext, Color> to, float distanceNeeded = 6f, bool whisk = true) : base(prompt)
        {
            _centre = centre;
            _mixture = mixture;
            _from = from;
            _to = to;
            _distanceNeeded = distanceNeeded;
            _whisk = whisk;
        }

        public override Transform HintTarget => _tool;

        public override IEnumerator Auto(AutoPilot p)
        {
            float a = 0;
            return p.HoldUntil(() => Done, () =>
            {
                a += 0.25f;
                return _c + new Vector3(Mathf.Cos(a) * 0.15f, 0.1f, Mathf.Sin(a) * 0.15f);
            });
        }

        public override void Begin()
        {
            _c = _centre(Ctx);
            _mix = _mixture(Ctx);
            _a = _from(Ctx);
            _b = _to(Ctx);
            _tool = Prop.Make(_whisk ? "Whisk" : "Spoon", _whisk ? KitchenMeshes.Whisk() : KitchenMeshes.Spoon(), Ctx.Stage).transform;
            _tool.position = _c + Vector3.up * 0.15f;
            if (!_whisk) _tool.rotation = Quaternion.Euler(-60, 0, 0);
            Wiggle.PopIn(_tool);
            CameraRig.Instance?.Focus(_c, 1.5f, 1.1f, 40);
        }

        public override void Tick(float dt)
        {
            if (TouchInput.Held && TouchInput.OnPlane(_c.y + 0.1f, out var p))
            {
                var off = p - _c;
                off.y = 0;
                off = Vector3.ClampMagnitude(off, 0.2f);
                var target = _c + off + Vector3.up * 0.1f;
                _tool.position = Vector3.Lerp(_tool.position, target, dt * 15);
                if (_hasLast)
                {
                    float d = Vector3.Distance(_last, target);
                    _moved += d;
                    if (d > 0.002f)
                    {
                        Progressed();
                        GameAudio.Instance?.StartLoop("sfx_mix");
                    }
                }
                _last = target;
                _hasLast = true;
                _tool.Rotate(0, 720 * dt, 0, Space.World);
            }
            else
            {
                _hasLast = false;
                GameAudio.Instance?.StopLoop();
            }

            float k = Mathf.Clamp01(_moved / _distanceNeeded);
            if (_mix != null)
            {
                // swirl stripes fade into the final colour
                Prop.Tint(_mix, Color.Lerp(_a, _b, Mathf.SmoothStep(0, 1, k)));
                _mix.transform.Rotate(0, 200 * dt * (TouchInput.Held ? 1 : 0), 0, Space.Self);
            }
            if (k >= 1f)
            {
                GameAudio.Instance?.StopLoop();
                Fx.Fx.Instance?.Sparkle(_c + Vector3.up * 0.1f, 12);
                if (_tool != null) Wiggle.FlyTo(_tool, _tool.position + new Vector3(0.5f, 0.4f, 0.3f), 0.35f, 0.1f, () =>
                {
                    if (_tool != null) _tool.gameObject.SetActive(false);
                });
                Done = true;
            }
        }

        public override void End() => GameAudio.Instance?.StopLoop();
    }

    /// <summary>Hold the big button: the blender whirs and the contents blend.</summary>
    public class BlenderStep : Step
    {
        readonly Func<LevelContext, (Transform button, Transform blade, Renderer contents, Transform jar)> _get;
        readonly Func<LevelContext, Color> _from, _to;
        readonly float _seconds;
        readonly Action<LevelContext> _onDone;
        Transform _button, _blade, _jar;
        Renderer _contents;
        float _t;
        Color _a, _b;

        public BlenderStep(string prompt, Func<LevelContext, (Transform, Transform, Renderer, Transform)> get,
            Func<LevelContext, Color> from, Func<LevelContext, Color> to, float seconds = 2.2f,
            Action<LevelContext> onDone = null) : base(prompt)
        {
            _onDone = onDone;
            _get = get;
            _from = from;
            _to = to;
            _seconds = seconds;
        }

        public override Transform HintTarget => _button;

        public override IEnumerator Auto(AutoPilot p) => p.HoldUntil(() => Done, () => _button.position);

        public override void Begin()
        {
            (_button, _blade, _contents, _jar) = _get(Ctx);
            _a = _from(Ctx);
            _b = _to(Ctx);
            if (_button.GetComponent<Collider>() == null) Prop.AddTapTarget(_button.gameObject, Wiggle.LocalRadius(_button, 0.2f));
            CameraRig.Instance?.Focus(_jar.position, 1.6f, 0.9f, 42);
        }

        public override void Tick(float dt)
        {
            bool on = TouchInput.Held;
            if (on)
            {
                _t += dt;
                Progressed();
                _blade.Rotate(0, 1800 * dt, 0, Space.Self);
                _jar.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 60) * 1.2f, 0, Mathf.Cos(Time.time * 55) * 1.2f);
                _button.localScale = new Vector3(1, 0.6f, 1);
                GameAudio.Instance?.StartLoop("sfx_blender");
                CameraRig.Instance?.Shake(0.004f);
            }
            else
            {
                _button.localScale = Vector3.one;
                _jar.localRotation = Quaternion.identity;
                GameAudio.Instance?.StopLoop();
            }
            float k = Mathf.Clamp01(_t / _seconds);
            if (_contents != null)
            {
                Prop.Tint(_contents, Color.Lerp(_a, _b, k));
                _contents.transform.Rotate(0, (on ? 900 : 0) * dt, 0, Space.Self);
            }
            if (k >= 1)
            {
                GameAudio.Instance?.StopLoop();
                _jar.localRotation = Quaternion.identity;
                _button.localScale = Vector3.one;
                Fx.Fx.Instance?.Sparkle(_jar.position + Vector3.up * 0.3f, 14);
                _onDone?.Invoke(Ctx);
                Done = true;
            }
        }

        public override void End() => GameAudio.Instance?.StopLoop();
    }

    /// <summary>Tap the machine's button, then watch it work (freezing / churning) with live progress.</summary>
    public class MachineStep : Step
    {
        readonly Func<LevelContext, Transform> _button;
        readonly Action<LevelContext, float> _onProgress;
        readonly Action<LevelContext> _onStart, _onDone;
        readonly float _seconds;
        readonly string _busyPrompt, _sfx;
        Transform _btn;
        bool _running;
        float _t;

        public MachineStep(string prompt, string busyPrompt, Func<LevelContext, Transform> button, float seconds,
            Action<LevelContext> onStart, Action<LevelContext, float> onProgress, Action<LevelContext> onDone, string sfx = "sfx_freezer")
            : base(prompt)
        {
            _button = button;
            _seconds = seconds;
            _onStart = onStart;
            _onProgress = onProgress;
            _onDone = onDone;
            _busyPrompt = busyPrompt;
            _sfx = sfx;
        }

        public override Transform HintTarget => _running ? null : _btn;

        public override IEnumerator Auto(AutoPilot p)
        {
            yield return p.Wait(0.3f);
            yield return p.Tap(_btn.GetComponent<Collider>().bounds.center);
        }

        public override void Begin()
        {
            _btn = _button(Ctx);
            if (_btn.GetComponent<Collider>() == null) Prop.AddTapTarget(_btn.gameObject, Wiggle.LocalRadius(_btn, 0.2f));
            CameraRig.Instance?.Focus(_btn.position + Vector3.up * 0.1f, 1.9f, 0.8f, 44);
        }

        public override void Tick(float dt)
        {
            if (!_running)
            {
                if (TouchInput.Down && TouchInput.Over(_btn.GetComponent<Collider>()))
                {
                    _running = true;
                    Progressed();
                    Wiggle.Squash(_btn, 0.35f, 0.2f);
                    GameAudio.Instance?.Play("sfx_click");
                    GameAudio.Instance?.StartLoop(_sfx);
                    _onStart?.Invoke(Ctx);
                    Reannounce(_busyPrompt);
                }
                return;
            }
            Progressed();
            _t += dt;
            float k = Mathf.Clamp01(_t / _seconds);
            _onProgress?.Invoke(Ctx, k);
            if (k >= 1f)
            {
                GameAudio.Instance?.StopLoop();
                GameAudio.Instance?.Play("sfx_ding");
                _onDone?.Invoke(Ctx);
                Done = true;
            }
        }

        public override void End() => GameAudio.Instance?.StopLoop();
    }

    /// <summary>
    /// Tap a tub to scoop: the scooper dips in and drops a scoop on the treat.
    /// With a required list (customer orders) only the right flavours count.
    /// </summary>
    public class ScoopStep : Step
    {
        readonly Func<LevelContext, List<(string flavor, Transform tub)>> _tubs;
        readonly Func<LevelContext, List<string>> _required;
        readonly int _count;
        List<(string flavor, Transform tub)> _list;
        List<string> _need;
        Transform _scooper;
        int _made;
        bool _busy;

        public ScoopStep(string prompt, Func<LevelContext, List<(string, Transform)>> tubs, int count,
            Func<LevelContext, List<string>> required = null) : base(prompt)
        {
            _tubs = tubs;
            _count = count;
            _required = required;
        }

        public override Transform HintTarget => _list != null && _list.Count > 0 ? _list[0].tub : null;

        public override IEnumerator Auto(AutoPilot p)
        {
            while (!Done)
            {
                if (_busy) { yield return null; continue; }
                var tub = _list[0].tub;
                if (_need != null && _need.Count > 0)
                    foreach (var (flavor, t) in _list)
                        if (flavor == _need[0]) { tub = t; break; }
                yield return p.Tap(tub.GetComponent<Collider>().bounds.center);
                yield return p.Wait(0.2f);
            }
        }

        public override void Begin()
        {
            _list = _tubs(Ctx);
            _need = _required?.Invoke(Ctx);
            foreach (var (_, tub) in _list)
                if (tub.GetComponent<Collider>() == null) Prop.AddTapTarget(tub.gameObject, Wiggle.LocalRadius(tub, 0.2f));
            _scooper = Prop.Make("Scooper", KitchenMeshes.Scooper(), Ctx.Stage).transform;
            _scooper.position = Ctx.Dessert.TopWorld + new Vector3(0.35f, 0.3f, 0);
            var mid = (_list[0].tub.position + Ctx.Dessert.transform.position) * 0.5f;
            CameraRig.Instance?.Focus(mid + Vector3.up * 0.2f, 2.0f, 1.0f, 44);
        }

        public override void Tick(float dt)
        {
            if (_busy || !TouchInput.Down) return;
            foreach (var (flavor, tub) in _list)
            {
                if (!TouchInput.Over(tub.GetComponent<Collider>())) continue;
                if (_need != null && _need.Count > 0)
                {
                    int i = _need.IndexOf(flavor);
                    if (i < 0)
                    {
                        Ctx.Stars.Mistake();
                        Wiggle.Play(tub, 0.1f);
                        GameAudio.Instance?.Play("sfx_pop", 0.6f, 0.7f);
                        Ctx.Get<Characters.CharacterRig>("customer")?.SetMood(Characters.Mood.Talk, 1f);
                        return;
                    }
                    _need.RemoveAt(i);
                }
                Progressed();
                _busy = true;
                var f = flavor;
                Wiggle.FlyTo(_scooper, tub.position + Vector3.up * 0.25f, 0.25f, 0.1f, () =>
                {
                    GameAudio.Instance?.Play("sfx_scoop");
                    Wiggle.Squash(tub, 0.08f, 0.2f);
                    Wiggle.FlyTo(_scooper, Ctx.Dessert.TopWorld + Vector3.up * 0.25f, 0.35f, 0.2f, () =>
                    {
                        Ctx.Dessert.AddScoop(f);
                        _made++;
                        _busy = false;
                        if (_made >= _count)
                        {
                            Wiggle.FlyTo(_scooper, _scooper.position + new Vector3(0.6f, 0.2f, 0.3f), 0.3f, 0.1f);
                            Done = true;
                        }
                    });
                });
                return;
            }
        }
    }

    /// <summary>
    /// Decorate: pick a topping in the Flutter bar, then tap the treat to add it.
    /// "Done" appears after the minimum number of toppings. A required topping
    /// (customer order) must be among those placed.
    /// </summary>
    public class DecorateStep : Step
    {
        public struct Topping
        {
            public string Id, Label, Emoji;
            public Action<LevelContext, Vector3> Place; // world point on the treat
        }

        readonly Func<LevelContext, List<Topping>> _toppings;
        readonly int _min, _max;
        readonly Func<LevelContext, string> _required;
        List<Topping> _list;
        Topping? _selected;
        int _placed;
        string _need;
        bool _needMet;

        public DecorateStep(string prompt, Func<LevelContext, List<Topping>> toppings, int min = 1, int max = 8,
            Func<LevelContext, string> required = null) : base(prompt)
        {
            _toppings = toppings;
            _min = min;
            _max = max;
            _required = required;
        }

        public override Transform HintTarget => Ctx.Dessert != null ? Ctx.Dessert.transform : null;

        public override IEnumerator Auto(AutoPilot p)
        {
            int count = Mathf.Max(_min, _list.Count);
            for (int i = 0; i < count && !Done; i++)
            {
                Ctx.Runner.OnChoice(_list[i % _list.Count].Id);
                yield return p.Wait(0.15f);
                yield return p.Tap(TapPoint(i));
                yield return p.Wait(0.25f);
            }
            if (!_needMet && !Done)
            {
                Ctx.Runner.OnChoice(_need);
                yield return p.Tap(TapPoint(0));
            }
            yield return p.Wait(0.3f);
            if (!Done) Ctx.Runner.OnChoice("done");
        }

        Vector3 TapPoint(int i)
        {
            var d = Ctx.Dessert;
            var off = new Vector3(((i % 3) - 1) * 0.05f, 0, 0);
            if (d.Kind == VesselKind.Popsicle) return d.TapArea.bounds.center + off;
            return d.TopWorld + off;
        }

        public override void Begin()
        {
            _list = _toppings(Ctx);
            _need = _required?.Invoke(Ctx);
            _needMet = string.IsNullOrEmpty(_need);
            if (_list.Count == 0) { Done = true; return; }
            CameraRig.Instance?.Focus(Ctx.Dessert.TopWorld - Vector3.up * 0.1f, 1.45f, 0.75f, 40);
            Select(_list[0].Id, false);
        }

        List<Choice> BuildChoices()
        {
            var c = new List<Choice>();
            foreach (var t in _list) c.Add(new Choice(t.Id, t.Label, t.Emoji));
            if (_placed >= _min && _needMet) c.Add(new Choice("done", "Done!", "✅"));
            return c;
        }

        void Select(string id, bool announce = true)
        {
            var t = _list.Find(x => x.Id == id);
            if (t.Id == null) return;
            _selected = t;
            Prompt = $"Tap the treat to add {t.Label.ToLowerInvariant()} {t.Emoji}";
            Choices = BuildChoices();
            if (announce) Ctx.Runner.Announce();
        }

        public override void OnChoice(string id)
        {
            if (id == "done")
            {
                if (_placed >= _min && _needMet) Done = true;
                return;
            }
            Progressed();
            Select(id);
        }

        public override void Tick(float dt)
        {
            if (!_selected.HasValue || !TouchInput.Down) return;
            var d = Ctx.Dessert;
            if (d == null || !d.TapArea.Raycast(TouchInput.Ray, out var hit, 100f)) return;
            Progressed();
            var point = d.SurfacePoint(hit.point);
            var t = _selected.Value;
            t.Place(Ctx, point);
            _placed++;
            if (t.Id == _need) _needMet = true;
            Choices = BuildChoices();
            Ctx.Runner.Announce();
            if (_placed >= _max && _needMet) Done = true;
        }
    }
}
