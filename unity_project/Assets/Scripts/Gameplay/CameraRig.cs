using UnityEngine;

namespace IceCreamWorld.Gameplay
{
    /// <summary>
    /// Smooth camera that eases between framing points chosen by each step.
    /// Uses a fixed shot for simple tasks; dessert rotation is done on the
    /// object itself so the camera never disorients small players.
    /// </summary>
    public class CameraRig : MonoBehaviour
    {
        public static CameraRig Instance { get; private set; }

        const float Pitch = 50f;

        Vector3 _targetPos, _lookAt, _currentLook;
        float _fov = 42f;
        Camera _cam;
        float _shake;

        void Awake()
        {
            Instance = this;
            _cam = GetComponent<Camera>();
            _targetPos = transform.position;
            _lookAt = _currentLook = transform.position + transform.forward * 3f;
        }

        /// <summary>Frame a point from a friendly front-top angle.</summary>
        /// <summary>
        /// Frame a point from a friendly high angle (looking down onto the
        /// counter so the work area fills the middle of a portrait screen).
        /// </summary>
        public void Focus(Vector3 point, float distance = 2.2f, float height = 1.1f, float fov = 42f, bool snap = false)
        {
            float d = Mathf.Sqrt(distance * distance + height * height) * 0.85f;
            _lookAt = point + Vector3.up * 0.04f;
            _targetPos = _lookAt + Quaternion.Euler(Pitch, 0, 0) * Vector3.back * d;
            _fov = fov * 0.92f;
            if (snap)
            {
                transform.position = _targetPos;
                _currentLook = _lookAt;
                transform.LookAt(_currentLook);
                if (_cam != null) _cam.fieldOfView = VerticalFov(_fov, _cam.aspect);
            }
        }

        /// <summary>
        /// Steps give a horizontal field of view so the same width of counter
        /// is visible on tall phones and wide tablets (portrait).
        /// </summary>
        static float VerticalFov(float horizontal, float aspect)
        {
            float t = Mathf.Tan(horizontal * 0.5f * Mathf.Deg2Rad) / Mathf.Max(0.3f, aspect);
            return Mathf.Clamp(2f * Mathf.Atan(t) * Mathf.Rad2Deg, 30f, 82f);
        }

        public void Shake(float amount = 0.03f) => _shake = amount;

        void LateUpdate()
        {
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
            if (Time.timeScale <= 0f) return;
            transform.position = Vector3.Lerp(transform.position, _targetPos, dt * 3.5f);
            _currentLook = Vector3.Lerp(_currentLook, _lookAt, dt * 4f);
            transform.LookAt(_currentLook);
            if (_shake > 0)
            {
                transform.position += Random.insideUnitSphere * _shake;
                _shake = Mathf.Max(0, _shake - dt * 0.2f);
            }
            if (_cam != null) _cam.fieldOfView = Mathf.Lerp(_cam.fieldOfView, VerticalFov(_fov, _cam.aspect), dt * 3f);
        }
    }
}
