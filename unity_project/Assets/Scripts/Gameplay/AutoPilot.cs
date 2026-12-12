using System;
using System.Collections;
using UnityEngine;

namespace IceCreamWorld.Gameplay
{
    /// <summary>
    /// Simulated finger used by automated play tests to complete steps the
    /// way a child would (taps, holds, swipes). Not used in normal play.
    /// </summary>
    public class AutoPilot : MonoBehaviour
    {
        static Camera Cam => Camera.main;

        public static Vector2 ToScreen(Vector3 world)
        {
            var s = Cam.WorldToScreenPoint(world);
            return new Vector2(s.x, s.y);
        }

        public IEnumerator Wait(float seconds)
        {
            for (float t = 0; t < seconds; t += Time.deltaTime) yield return null;
        }

        public IEnumerator Tap(Vector3 world)
        {
            TouchInput.SimulateHold(ToScreen(world));
            yield return null;
            TouchInput.SimulateHold(ToScreen(world));
            yield return null;
            TouchInput.SimulateRelease();
            yield return null;
            yield return null;
        }

        public IEnumerator HoldUntil(Func<bool> done, Func<Vector3> where, float timeout = 30f)
        {
            float t = 0;
            while (!done() && t < timeout)
            {
                TouchInput.SimulateHold(ToScreen(where()));
                t += Time.deltaTime;
                yield return null;
            }
            TouchInput.SimulateRelease();
            yield return null;
        }

        /// <summary>Horizontal swipe across the screen at mid height (fractions of width).</summary>
        public IEnumerator Swipe(float fromX, float toX, int frames)
        {
            float y = Cam.pixelHeight * 0.5f;
            for (int i = 0; i <= frames; i++)
            {
                TouchInput.SimulateHold(new Vector2(Mathf.Lerp(fromX, toX, i / (float)frames) * Cam.pixelWidth, y));
                yield return null;
            }
            TouchInput.SimulateRelease();
            yield return null;
            yield return null;
        }
    }
}
