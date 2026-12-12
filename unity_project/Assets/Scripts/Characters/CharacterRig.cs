using UnityEngine;

namespace IceCreamWorld.Characters
{
    public enum Mood { Idle, Smile, Celebrate, Wave, Talk, Walk }

    /// <summary>
    /// Code-driven animation for the cartoon characters: breathing idle,
    /// blinking, smiling, waving, talking, walking and celebrating.
    /// Runs on unscaled time only while the game is not paused.
    /// </summary>
    public class CharacterRig : MonoBehaviour
    {
        public Transform Visual, Body, Head, EyeL, EyeR, Smile, OpenMouth, ArmL, ArmR;

        Mood _mood = Mood.Idle;
        float _moodTime, _blinkTimer, _blink, _phase;
        Vector3 _eyeScale;
        Vector3 _walkTarget;
        float _walkSpeed = 1.4f;
        System.Action _onArrive;

        public bool IsWalking => _mood == Mood.Walk;

        public void Init()
        {
            _eyeScale = EyeL.localScale;
            _phase = Random.value * 10f;
            _blinkTimer = Random.Range(1.5f, 4f);
        }

        public void SetMood(Mood m, float duration = 0)
        {
            _mood = m;
            _moodTime = duration;
            OpenMouth.gameObject.SetActive(m == Mood.Celebrate || m == Mood.Talk);
            Smile.gameObject.SetActive(!(m == Mood.Celebrate || m == Mood.Talk));
        }

        /// <summary>Walk to a world position (customer arrival/leaving).</summary>
        public void WalkTo(Vector3 target, System.Action onArrive = null, float speed = 1.4f)
        {
            _walkTarget = target;
            _walkSpeed = speed;
            _onArrive = onArrive;
            SetMood(Mood.Walk);
        }

        void Update()
        {
            float dt = Time.deltaTime;
            if (dt <= 0f) return; // paused
            float t = Time.time + _phase;

            if (_moodTime > 0)
            {
                _moodTime -= dt;
                if (_moodTime <= 0 && _mood != Mood.Walk) SetMood(Mood.Smile);
            }

            // blink
            _blinkTimer -= dt;
            if (_blinkTimer <= 0) { _blink = 0.15f; _blinkTimer = Random.Range(2f, 5f); }
            if (_blink > 0) _blink -= dt;
            float eyeY = _blink > 0 ? 0.15f : 1f;
            EyeL.localScale = new Vector3(_eyeScale.x, _eyeScale.y * eyeY, _eyeScale.z);
            EyeR.localScale = EyeL.localScale;

            Vector3 pos = Vector3.zero;
            Quaternion headRot = Quaternion.identity;
            float armL = -15, armR = 15, breathe = 1 + Mathf.Sin(t * 2.2f) * 0.015f;

            switch (_mood)
            {
                case Mood.Idle:
                    headRot = Quaternion.Euler(0, Mathf.Sin(t * 0.7f) * 8, Mathf.Sin(t * 1.1f) * 3);
                    break;
                case Mood.Smile:
                    headRot = Quaternion.Euler(-5, 0, Mathf.Sin(t * 2f) * 6);
                    Smile.localScale = Vector3.one * 1.2f;
                    break;
                case Mood.Talk:
                    headRot = Quaternion.Euler(Mathf.Sin(t * 6) * 4, 0, 0);
                    OpenMouth.localScale = new Vector3(1, 0.6f + 0.4f * Mathf.Abs(Mathf.Sin(t * 10)), 1);
                    armR = 15 + 40 * Mathf.Abs(Mathf.Sin(t * 3));
                    break;
                case Mood.Wave:
                    armR = 150 + Mathf.Sin(t * 10) * 25;
                    headRot = Quaternion.Euler(0, 0, -8);
                    break;
                case Mood.Celebrate:
                    float hop = Mathf.Abs(Mathf.Sin(t * 7));
                    pos.y = hop * 0.12f;
                    armL = -150 - Mathf.Sin(t * 14) * 15;
                    armR = 150 + Mathf.Sin(t * 14) * 15;
                    breathe = 1 + (1 - hop) * 0.06f;
                    headRot = Quaternion.Euler(-10, 0, Mathf.Sin(t * 7) * 8);
                    break;
                case Mood.Walk:
                    var delta = _walkTarget - transform.position;
                    delta.y = 0;
                    float step = _walkSpeed * dt;
                    if (delta.magnitude <= step)
                    {
                        transform.position = new Vector3(_walkTarget.x, transform.position.y, _walkTarget.z);
                        SetMood(Mood.Idle);
                        var cb = _onArrive;
                        _onArrive = null;
                        cb?.Invoke();
                    }
                    else
                    {
                        transform.position += delta.normalized * step;
                        var face = Quaternion.LookRotation(delta.normalized, Vector3.up);
                        transform.rotation = Quaternion.Slerp(transform.rotation, face, dt * 8);
                        pos.y = Mathf.Abs(Mathf.Sin(t * 12)) * 0.06f;
                        armL = -15 + Mathf.Sin(t * 12) * 30;
                        armR = 15 - Mathf.Sin(t * 12) * 30;
                    }
                    break;
            }

            Visual.localPosition = Vector3.Lerp(Visual.localPosition, pos, dt * 18);
            Body.localScale = new Vector3(1, breathe, 1);
            Head.localRotation = Quaternion.Slerp(Head.localRotation, headRot, dt * 8);
            ArmL.localRotation = Quaternion.Slerp(ArmL.localRotation, Quaternion.Euler(0, 0, armL), dt * 12);
            ArmR.localRotation = Quaternion.Slerp(ArmR.localRotation, Quaternion.Euler(0, 0, armR), dt * 12);
            if (_mood != Mood.Smile) Smile.localScale = Vector3.Lerp(Smile.localScale, Vector3.one, dt * 6);
        }
    }
}
