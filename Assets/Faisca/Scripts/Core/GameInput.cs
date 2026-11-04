using UnityEngine;
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
using UnityEngine.InputSystem;
#endif

namespace Faisca
{
    /// <summary>
    /// Camada única de entrada do jogo. Funciona tanto com o Input Manager antigo
    /// quanto com o novo Input System (o projeto compila nos dois modos), assim o
    /// restante do código nunca depende diretamente de teclas.
    /// </summary>
    public static class GameInput
    {
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
        static Keyboard K => Keyboard.current;
        static Gamepad P => Gamepad.current;

        static bool Held(params Key[] keys)
        {
            if (K == null) return false;
            foreach (var k in keys) if (K[k].isPressed) return true;
            return false;
        }

        static bool Down(params Key[] keys)
        {
            if (K == null) return false;
            foreach (var k in keys) if (K[k].wasPressedThisFrame) return true;
            return false;
        }

        static bool Up(params Key[] keys)
        {
            if (K == null) return false;
            foreach (var k in keys) if (K[k].wasReleasedThisFrame) return true;
            return false;
        }

        public static float Horizontal
        {
            get
            {
                float v = 0f;
                if (Held(Key.LeftArrow, Key.A)) v -= 1f;
                if (Held(Key.RightArrow, Key.D)) v += 1f;
                if (P != null && Mathf.Abs(P.leftStick.x.ReadValue()) > 0.3f) v = Mathf.Sign(P.leftStick.x.ReadValue());
                if (P != null && P.dpad.left.isPressed) v = -1f;
                if (P != null && P.dpad.right.isPressed) v = 1f;
                return v;
            }
        }

        public static float Vertical
        {
            get
            {
                float v = 0f;
                if (Held(Key.DownArrow, Key.S)) v -= 1f;
                if (Held(Key.UpArrow, Key.W)) v += 1f;
                if (P != null && Mathf.Abs(P.leftStick.y.ReadValue()) > 0.5f) v = Mathf.Sign(P.leftStick.y.ReadValue());
                if (P != null && P.dpad.down.isPressed) v = -1f;
                if (P != null && P.dpad.up.isPressed) v = 1f;
                return v;
            }
        }

        public static bool JumpPressed => Down(Key.Space, Key.Z, Key.K) || (P != null && P.buttonSouth.wasPressedThisFrame);
        public static bool JumpHeld => Held(Key.Space, Key.Z, Key.K) || (P != null && P.buttonSouth.isPressed);
        public static bool RunHeld => Held(Key.LeftShift, Key.RightShift, Key.X, Key.J) || (P != null && (P.buttonWest.isPressed || P.rightTrigger.isPressed));
        public static bool PausePressed => Down(Key.Escape, Key.P) || (P != null && P.startButton.wasPressedThisFrame);
        public static bool ConfirmPressed => Down(Key.Enter, Key.NumpadEnter, Key.Space, Key.Z) || (P != null && P.buttonSouth.wasPressedThisFrame);
        public static bool BackPressed => Down(Key.Escape, Key.Backspace) || (P != null && P.buttonEast.wasPressedThisFrame);
        public static bool MenuUpPressed => Down(Key.UpArrow, Key.W) || (P != null && P.dpad.up.wasPressedThisFrame);
        public static bool MenuDownPressed => Down(Key.DownArrow, Key.S) || (P != null && P.dpad.down.wasPressedThisFrame);
        public static bool MuteTogglePressed => Down(Key.M);
        public static bool ScreenshotPressed => Down(Key.F12);
        public static bool FullscreenTogglePressed => Down(Key.F11);
        public static Vector2 MousePosition => Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;
        public static bool MouseClicked => Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame;
        public static bool MouseMoved => Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 0.5f;
#else
        static bool Held(params KeyCode[] keys)
        {
            foreach (var k in keys) if (Input.GetKey(k)) return true;
            return false;
        }

        static bool Down(params KeyCode[] keys)
        {
            foreach (var k in keys) if (Input.GetKeyDown(k)) return true;
            return false;
        }

        public static float Horizontal
        {
            get
            {
                float v = 0f;
                if (Held(KeyCode.LeftArrow, KeyCode.A)) v -= 1f;
                if (Held(KeyCode.RightArrow, KeyCode.D)) v += 1f;
                return v;
            }
        }

        public static float Vertical
        {
            get
            {
                float v = 0f;
                if (Held(KeyCode.DownArrow, KeyCode.S)) v -= 1f;
                if (Held(KeyCode.UpArrow, KeyCode.W)) v += 1f;
                return v;
            }
        }

        public static bool JumpPressed => Down(KeyCode.Space, KeyCode.Z, KeyCode.K, KeyCode.JoystickButton0);
        public static bool JumpHeld => Held(KeyCode.Space, KeyCode.Z, KeyCode.K, KeyCode.JoystickButton0);
        public static bool RunHeld => Held(KeyCode.LeftShift, KeyCode.RightShift, KeyCode.X, KeyCode.J, KeyCode.JoystickButton2);
        public static bool PausePressed => Down(KeyCode.Escape, KeyCode.P, KeyCode.JoystickButton7);
        public static bool ConfirmPressed => Down(KeyCode.Return, KeyCode.KeypadEnter, KeyCode.Space, KeyCode.Z, KeyCode.JoystickButton0);
        public static bool BackPressed => Down(KeyCode.Escape, KeyCode.Backspace, KeyCode.JoystickButton1);
        public static bool MenuUpPressed => Down(KeyCode.UpArrow, KeyCode.W);
        public static bool MenuDownPressed => Down(KeyCode.DownArrow, KeyCode.S);
        public static bool MuteTogglePressed => Down(KeyCode.M);
        public static bool ScreenshotPressed => Down(KeyCode.F12);
        public static bool FullscreenTogglePressed => Down(KeyCode.F11);
        public static Vector2 MousePosition => Input.mousePosition;
        public static bool MouseClicked => Input.GetMouseButtonDown(0);

        static Vector3 _lastMouse;
        public static bool MouseMoved
        {
            get
            {
                bool moved = (Input.mousePosition - _lastMouse).sqrMagnitude > 0.5f;
                _lastMouse = Input.mousePosition;
                return moved;
            }
        }
#endif
    }
}
