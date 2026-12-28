using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace WobbleRun
{
    /// <summary>
    /// One finger does everything. Reads touch, mouse or space bar through the Input System.
    /// A touch that starts on a button (pause, home...) is not given to the game.
    /// </summary>
    public class InputReader
    {
        public readonly List<RectTransform> blockers = new List<RectTransform>(8);
        bool gameTouch;
        bool pendingPress;

        public bool PressedThisFrame { get; private set; }
        public bool ReleasedThisFrame { get; private set; }
        public Vector2 Position { get; private set; }

        public void Update()
        {
            bool held = false, pressed = false, released = false;
            var ts = Touchscreen.current;
            if (ts != null && (ts.primaryTouch.press.isPressed || ts.primaryTouch.press.wasReleasedThisFrame))
            {
                var t = ts.primaryTouch;
                held = t.press.isPressed;
                pressed = t.press.wasPressedThisFrame;
                released = t.press.wasReleasedThisFrame;
                Position = t.position.ReadValue();
            }
            else if (Mouse.current != null)
            {
                var m = Mouse.current;
                held = m.leftButton.isPressed;
                pressed = m.leftButton.wasPressedThisFrame;
                released = m.leftButton.wasReleasedThisFrame;
                Position = m.position.ReadValue();
            }
            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.spaceKey.isPressed) held = true;
                if (kb.spaceKey.wasPressedThisFrame) { pressed = true; }
                if (kb.spaceKey.wasReleasedThisFrame) released = true;
            }

            if (pressed)
            {
                bool onButton = kb != null && kb.spaceKey.wasPressedThisFrame ? false : OverBlocker(Position);
                gameTouch = !onButton;
                if (gameTouch) pendingPress = true;
            }
            if (!held) gameTouch = false;
            PressedThisFrame = pressed;
            ReleasedThisFrame = released;
        }

        /// <summary>Is the game finger down for the next rules step? A very quick tap still counts for one step.</summary>
        public bool TakeStepDown()
        {
            bool down = gameTouch || pendingPress;
            pendingPress = false;
            return down;
        }

        public bool GamePressedThisFrame => PressedThisFrame && gameTouch;

        public void Reset() { gameTouch = false; pendingPress = false; }

        bool OverBlocker(Vector2 pos)
        {
            for (int i = 0; i < blockers.Count; i++)
            {
                var b = blockers[i];
                if (b != null && b.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint(b, pos, null)) return true;
            }
            return false;
        }

        /// <summary>How many fingers are inside these screen rectangles (for the adult check).</summary>
        public static bool BothHeld(RectTransform a, RectTransform b)
        {
            bool ha = false, hb = false;
            var ts = Touchscreen.current;
            if (ts != null)
            {
                foreach (var t in ts.touches)
                {
                    if (!t.press.isPressed) continue;
                    var p = t.position.ReadValue();
                    if (RectTransformUtility.RectangleContainsScreenPoint(a, p, null)) ha = true;
                    if (RectTransformUtility.RectangleContainsScreenPoint(b, p, null)) hb = true;
                }
            }
#if UNITY_EDITOR || UNITY_STANDALONE || UNITY_WEBGL
            // No multi-touch with a mouse: holding either dot with the mouse counts.
            var m = Mouse.current;
            if (m != null && m.leftButton.isPressed)
            {
                var p = m.position.ReadValue();
                if (RectTransformUtility.RectangleContainsScreenPoint(a, p, null) || RectTransformUtility.RectangleContainsScreenPoint(b, p, null)) { ha = hb = true; }
            }
#endif
            return ha && hb;
        }
    }
}
