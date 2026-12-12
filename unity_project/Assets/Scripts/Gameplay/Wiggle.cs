using System.Collections;
using UnityEngine;

namespace IceCreamWorld.Gameplay
{
    /// <summary>Small reusable tweens: hint wiggle, pop-in, fly-to and bounce.</summary>
    public class Wiggle : MonoBehaviour
    {
        static Wiggle _runner;
        static readonly System.Collections.Generic.Dictionary<Transform, Vector3> Popping = new();

        // Resting pose shared by overlapping wiggle/squash tweens on the same object, so a tween that
        // starts mid-animation never mistakes a temporary size (e.g. half-way through a pop-in) for the
        // real one and leaves the object stuck at that size.
        struct Rest { public Vector3 Scale; public Quaternion Rot; public int Count; }
        static readonly System.Collections.Generic.Dictionary<Transform, Rest> Resting = new();

        /// <summary>Local scale an object will have once its pop-in animation finishes.</summary>
        public static Vector3 IntendedScale(Transform t) =>
            Popping.TryGetValue(t, out var s) ? s : Resting.TryGetValue(t, out var r) ? r.Scale : t.localScale;

        static Rest AcquireRest(Transform t)
        {
            if (Resting.TryGetValue(t, out var r)) r.Count++;
            else r = new Rest { Scale = IntendedScale(t), Rot = t.localRotation, Count = 1 };
            Resting[t] = r;
            return r;
        }

        static void ReleaseRest(Transform t)
        {
            if (t == null || !Resting.TryGetValue(t, out var r)) return;
            if (--r.Count > 0) { Resting[t] = r; return; }
            Resting.Remove(t);
            if (!Popping.ContainsKey(t)) t.localScale = r.Scale;
            t.localRotation = r.Rot;
        }

        /// <summary>Collider radius (local units) giving the requested world radius at the object's final size.</summary>
        public static float LocalRadius(Transform t, float worldRadius)
        {
            var parentScale = t.parent != null ? t.parent.lossyScale.x : 1f;
            return worldRadius / Mathf.Max(0.01f, parentScale * IntendedScale(t).x);
        }

        static Wiggle Runner
        {
            get
            {
                if (_runner == null) _runner = new GameObject("Tweens").AddComponent<Wiggle>();
                return _runner;
            }
        }

        public static void Play(Transform t, float amount = 0.18f) => Runner.StartCoroutine(Runner.DoWiggle(t, amount));

        public static Coroutine PopIn(Transform t, float duration = 0.35f) => Runner.StartCoroutine(Runner.DoPopIn(t, duration));

        public static Coroutine FlyTo(Transform t, Vector3 target, float duration, float arc = 0.4f, System.Action done = null,
            Quaternion? endRot = null) =>
            Runner.StartCoroutine(Runner.DoFly(t, target, duration, arc, done, endRot));

        public static Coroutine Delay(float seconds, System.Action action) => Runner.StartCoroutine(Runner.DoDelay(seconds, action));

        public static Coroutine Squash(Transform t, float amount = 0.2f, float duration = 0.25f) =>
            Runner.StartCoroutine(Runner.DoSquash(t, amount, duration));

        public static void StopAll()
        {
            if (_runner != null) _runner.StopAllCoroutines();
            foreach (var kv in Resting)
                if (kv.Key != null) { kv.Key.localScale = kv.Value.Scale; kv.Key.localRotation = kv.Value.Rot; }
            Resting.Clear();
            foreach (var kv in Popping) if (kv.Key != null) kv.Key.localScale = kv.Value;
            Popping.Clear();
        }

        IEnumerator DoWiggle(Transform t, float amount)
        {
            if (t == null) yield break;
            var rest = AcquireRest(t);
            for (float e = 0; e < 0.8f; e += Time.deltaTime)
            {
                if (t == null) { Resting.Remove(t); yield break; }
                float k = Mathf.Sin(e * 25) * (1 - e / 0.8f);
                if (!Popping.ContainsKey(t)) t.localScale = rest.Scale * (1 + Mathf.Abs(k) * amount);
                t.localRotation = rest.Rot * Quaternion.Euler(0, 0, k * 12);
                yield return null;
            }
            ReleaseRest(t);
        }

        IEnumerator DoPopIn(Transform t, float duration)
        {
            if (t == null) yield break;
            var target = IntendedScale(t);
            Popping[t] = target;
            for (float e = 0; e < duration; e += Time.deltaTime)
            {
                if (t == null) { Popping.Remove(t); yield break; }
                float x = e / duration;
                float s = 1 + 2.7f * Mathf.Pow(x - 1, 3) + 1.7f * Mathf.Pow(x - 1, 2); // ease-out-back
                t.localScale = target * Mathf.Max(0.01f, s);
                yield return null;
            }
            Popping.Remove(t);
            if (t != null) t.localScale = target;
        }

        IEnumerator DoFly(Transform t, Vector3 target, float duration, float arc, System.Action done, Quaternion? endRot)
        {
            if (t == null) yield break;
            var start = t.position;
            var startRot = t.rotation;
            for (float e = 0; e < duration; e += Time.deltaTime)
            {
                if (t == null) yield break;
                float x = Mathf.SmoothStep(0, 1, e / duration);
                t.position = Vector3.Lerp(start, target, x) + Vector3.up * Mathf.Sin(x * Mathf.PI) * arc;
                if (endRot.HasValue) t.rotation = Quaternion.Slerp(startRot, endRot.Value, x);
                yield return null;
            }
            if (t != null)
            {
                t.position = target;
                if (endRot.HasValue) t.rotation = endRot.Value;
            }
            done?.Invoke();
        }

        IEnumerator DoDelay(float s, System.Action a)
        {
            for (float e = 0; e < s; e += Time.deltaTime) yield return null;
            a?.Invoke();
        }

        IEnumerator DoSquash(Transform t, float amount, float duration)
        {
            if (t == null) yield break;
            var b = AcquireRest(t).Scale;
            for (float e = 0; e < duration; e += Time.deltaTime)
            {
                if (t == null) { Resting.Remove(t); yield break; }
                float k = Mathf.Sin(e / duration * Mathf.PI) * amount;
                if (!Popping.ContainsKey(t)) t.localScale = new Vector3(b.x * (1 + k), b.y * (1 - k), b.z * (1 + k));
                yield return null;
            }
            ReleaseRest(t);
        }
    }
}
