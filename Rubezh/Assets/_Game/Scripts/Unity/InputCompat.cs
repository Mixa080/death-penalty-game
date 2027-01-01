using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Rubezh.Unity
{
    /// <summary>
    /// Небольшой адаптер ввода. Работает и с Input System, и со старым Input Manager,
    /// поэтому проект запускается до настройки пакетов.
    /// </summary>
    public static class InputCompat
    {
        public enum GameKey
        {
            W, A, S, D, Q, E, H, R, F, G, T, X, Shift, Ctrl, Space, Escape, Tab,
            One, Two, Three, Four, Five, Six, Seven, Eight, Nine, F1, F2, F3, F5, F6, F7
        }

        public static Vector2 MousePosition
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
#else
                Vector3 position = Input.mousePosition;
                return new Vector2(position.x, position.y);
#endif
            }
        }

        public static bool LeftDown
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
#else
                return Input.GetMouseButtonDown(0);
#endif
            }
        }

        public static bool LeftUp
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null && Mouse.current.leftButton.wasReleasedThisFrame;
#else
                return Input.GetMouseButtonUp(0);
#endif
            }
        }

        public static bool LeftHeld
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null && Mouse.current.leftButton.isPressed;
#else
                return Input.GetMouseButton(0);
#endif
            }
        }

        public static bool RightDown
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
#else
                return Input.GetMouseButtonDown(1);
#endif
            }
        }

        public static bool RightHeld
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null && Mouse.current.rightButton.isPressed;
#else
                return Input.GetMouseButton(1);
#endif
            }
        }

        public static bool RightUp
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null && Mouse.current.rightButton.wasReleasedThisFrame;
#else
                return Input.GetMouseButtonUp(1);
#endif
            }
        }

        public static bool MiddleHeld
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null && Mouse.current.middleButton.isPressed;
#else
                return Input.GetMouseButton(2);
#endif
            }
        }

        public static float Scroll
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null ? Mouse.current.scroll.ReadValue().y / 120f : 0f;
#else
                return Input.mouseScrollDelta.y;
#endif
            }
        }

        public static Vector2 MouseDelta
        {
            get
            {
#if ENABLE_INPUT_SYSTEM
                return Mouse.current != null ? Mouse.current.delta.ReadValue() : Vector2.zero;
#else
                return new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * 8f;
#endif
            }
        }

        public static bool KeyDown(GameKey key)
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current == null)
            {
                return false;
            }

            var control = Keyboard.current[ToKey(key)];
            return control != null && control.wasPressedThisFrame;
#else
            return Input.GetKeyDown(ToKeyCode(key));
#endif
        }

        public static bool KeyHeld(GameKey key)
        {
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current == null)
            {
                return false;
            }

            var control = Keyboard.current[ToKey(key)];
            return control != null && control.isPressed;
#else
            return Input.GetKey(ToKeyCode(key));
#endif
        }

#if ENABLE_INPUT_SYSTEM
        private static Key ToKey(GameKey key)
        {
            switch (key)
            {
                case GameKey.W: return Key.W;
                case GameKey.A: return Key.A;
                case GameKey.S: return Key.S;
                case GameKey.D: return Key.D;
                case GameKey.Q: return Key.Q;
                case GameKey.E: return Key.E;
                case GameKey.H: return Key.H;
                case GameKey.R: return Key.R;
                case GameKey.F: return Key.F;
                case GameKey.G: return Key.G;
                case GameKey.T: return Key.T;
                case GameKey.X: return Key.X;
                case GameKey.Shift: return Key.LeftShift;
                case GameKey.Ctrl: return Key.LeftCtrl;
                case GameKey.Space: return Key.Space;
                case GameKey.Escape: return Key.Escape;
                case GameKey.Tab: return Key.Tab;
                case GameKey.One: return Key.Digit1;
                case GameKey.Two: return Key.Digit2;
                case GameKey.Three: return Key.Digit3;
                case GameKey.Four: return Key.Digit4;
                case GameKey.Five: return Key.Digit5;
                case GameKey.Six: return Key.Digit6;
                case GameKey.Seven: return Key.Digit7;
                case GameKey.Eight: return Key.Digit8;
                case GameKey.Nine: return Key.Digit9;
                case GameKey.F1: return Key.F1;
                case GameKey.F2: return Key.F2;
                case GameKey.F3: return Key.F3;
                case GameKey.F5: return Key.F5;
                case GameKey.F6: return Key.F6;
                case GameKey.F7: return Key.F7;
                default: return Key.None;
            }
        }
#else
        private static KeyCode ToKeyCode(GameKey key)
        {
            switch (key)
            {
                case GameKey.W: return KeyCode.W;
                case GameKey.A: return KeyCode.A;
                case GameKey.S: return KeyCode.S;
                case GameKey.D: return KeyCode.D;
                case GameKey.Q: return KeyCode.Q;
                case GameKey.E: return KeyCode.E;
                case GameKey.H: return KeyCode.H;
                case GameKey.R: return KeyCode.R;
                case GameKey.F: return KeyCode.F;
                case GameKey.G: return KeyCode.G;
                case GameKey.T: return KeyCode.T;
                case GameKey.X: return KeyCode.X;
                case GameKey.Shift: return KeyCode.LeftShift;
                case GameKey.Ctrl: return KeyCode.LeftControl;
                case GameKey.Space: return KeyCode.Space;
                case GameKey.Escape: return KeyCode.Escape;
                case GameKey.Tab: return KeyCode.Tab;
                case GameKey.One: return KeyCode.Alpha1;
                case GameKey.Two: return KeyCode.Alpha2;
                case GameKey.Three: return KeyCode.Alpha3;
                case GameKey.Four: return KeyCode.Alpha4;
                case GameKey.Five: return KeyCode.Alpha5;
                case GameKey.Six: return KeyCode.Alpha6;
                case GameKey.Seven: return KeyCode.Alpha7;
                case GameKey.Eight: return KeyCode.Alpha8;
                case GameKey.Nine: return KeyCode.Alpha9;
                case GameKey.F1: return KeyCode.F1;
                case GameKey.F2: return KeyCode.F2;
                case GameKey.F3: return KeyCode.F3;
                case GameKey.F5: return KeyCode.F5;
                case GameKey.F6: return KeyCode.F6;
                case GameKey.F7: return KeyCode.F7;
                default: return KeyCode.None;
            }
        }
#endif
    }
}
