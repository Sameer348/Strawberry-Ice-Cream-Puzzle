using UnityEngine;

namespace IceCreamWorld.Gameplay
{
    /// <summary>
    /// Unified touch / mouse input for children: one finger only, generous
    /// tap tolerance, and helpers to raycast scene objects or project the
    /// finger onto a horizontal plane for dragging.
    /// </summary>
    public static class TouchInput
    {
        const float TapMaxMove = 40f;   // pixels
        const float TapMaxTime = 0.6f;  // seconds

        static Vector2 _downPos;
        static float _downTime;
        static int _frame = -1;
        static bool _down, _held, _up, _tap;
        static Vector2 _pos;

        public static bool Enabled = true;

        // Simulated finger for automated play tests (never used by players).
        static bool _sim, _simHeld, _simPrevHeld;
        static Vector2 _simPos;

        public static void SimulateHold(Vector2 screenPos)
        {
            _sim = true;
            _simHeld = true;
            _simPos = screenPos;
        }

        public static void SimulateRelease() => _simHeld = false;

        public static void EndSimulation()
        {
            _sim = false;
            _simHeld = _simPrevHeld = false;
        }

        static void Poll()
        {
            if (_frame == Time.frameCount) return;
            _frame = Time.frameCount;
            _down = _up = _tap = false;
            if (!Enabled || Time.timeScale <= 0f)
            {
                _held = false;
                return;
            }

            if (_sim)
            {
                _pos = _simPos;
                _held = _simHeld;
                _down = _simHeld && !_simPrevHeld;
                _up = !_simHeld && _simPrevHeld;
                _simPrevHeld = _simHeld;
            }
            else if (Input.touchCount > 0)
            {
                var t = Input.GetTouch(0);
                _pos = t.position;
                _down = t.phase == TouchPhase.Began;
                _up = t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled;
                _held = !_up;
            }
            else
            {
                _pos = Input.mousePosition;
                _down = Input.GetMouseButtonDown(0);
                _up = Input.GetMouseButtonUp(0);
                _held = Input.GetMouseButton(0);
            }

            if (_down)
            {
                _downPos = _pos;
                _downTime = Time.unscaledTime;
            }
            if (_up)
            {
                _tap = (_pos - _downPos).magnitude < TapMaxMove * (Screen.dpi > 0 ? Screen.dpi / 160f : 1f)
                       && Time.unscaledTime - _downTime < TapMaxTime;
            }
        }

        public static bool Down { get { Poll(); return _down; } }
        public static bool Held { get { Poll(); return _held; } }
        public static bool Up { get { Poll(); return _up; } }
        public static bool Tap { get { Poll(); return _tap; } }
        public static Vector2 Position { get { Poll(); return _pos; } }

        public static Ray Ray => Camera.main.ScreenPointToRay(Position);

        /// <summary>True if the finger is over (or near) the given collider.</summary>
        public static bool Over(Collider c)
        {
            if (c == null || Camera.main == null) return false;
            return c.Raycast(Ray, out _, 100f);
        }

        public static bool RaycastAny(out RaycastHit hit) =>
            Physics.Raycast(Ray, out hit, 100f);

        /// <summary>Finger projected onto the horizontal plane y = height.</summary>
        public static bool OnPlane(float height, out Vector3 point)
        {
            var plane = new Plane(Vector3.up, new Vector3(0, height, 0));
            var ray = Ray;
            if (plane.Raycast(ray, out float d))
            {
                point = ray.GetPoint(d);
                return true;
            }
            point = default;
            return false;
        }

        /// <summary>Finger projected onto a vertical plane facing the camera through a point.</summary>
        public static bool OnFacingPlane(Vector3 through, out Vector3 point)
        {
            var cam = Camera.main;
            var n = -cam.transform.forward;
            n.y = 0;
            var plane = new Plane(n.normalized, through);
            var ray = Ray;
            if (plane.Raycast(ray, out float d))
            {
                point = ray.GetPoint(d);
                return true;
            }
            point = default;
            return false;
        }
    }
}
