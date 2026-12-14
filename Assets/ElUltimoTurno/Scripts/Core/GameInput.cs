using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace ElUltimoTurno
{
    /// <summary>
    /// Capa de entrada única. Funciona tanto con el nuevo Input System (por defecto en Unity 6)
    /// como con el Input Manager clásico, según la configuración "Active Input Handling" del proyecto.
    /// </summary>
    public static class GameInput
    {
#if ENABLE_INPUT_SYSTEM
        static bool Held(Key k) { var kb = Keyboard.current; return kb != null && kb[k].isPressed; }
        static bool Down(Key k) { var kb = Keyboard.current; return kb != null && kb[k].wasPressedThisFrame; }

        public static Vector2 Move
        {
            get
            {
                float x = 0f, y = 0f;
                if (Held(Key.A) || Held(Key.LeftArrow)) x -= 1f;
                if (Held(Key.D) || Held(Key.RightArrow)) x += 1f;
                if (Held(Key.S) || Held(Key.DownArrow)) y -= 1f;
                if (Held(Key.W) || Held(Key.UpArrow)) y += 1f;
                return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
            }
        }
        public static Vector2 Look
        {
            get { var m = Mouse.current; return m == null ? Vector2.zero : m.delta.ReadValue() * 0.1f; }
        }
        public static bool Run => Held(Key.LeftShift) || Held(Key.RightShift);
        public static bool Crouch => Held(Key.LeftCtrl) || Held(Key.RightCtrl) || Held(Key.C);
        public static bool Interact => Down(Key.E);
        public static bool Flashlight => Down(Key.F);
        public static bool Inventory => Down(Key.I) || Down(Key.Tab);
        public static bool Journal => Down(Key.J);
        public static bool Pause => Down(Key.Escape);
        public static bool Skip => Down(Key.Space) || Down(Key.Enter) || Down(Key.Escape) || Down(Key.E);
#else
        public static Vector2 Move
        {
            get
            {
                float x = 0f, y = 0f;
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) x -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) x += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) y -= 1f;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) y += 1f;
                return Vector2.ClampMagnitude(new Vector2(x, y), 1f);
            }
        }
        public static Vector2 Look => new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y"));
        public static bool Run => Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
        public static bool Crouch => Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl) || Input.GetKey(KeyCode.C);
        public static bool Interact => Input.GetKeyDown(KeyCode.E);
        public static bool Flashlight => Input.GetKeyDown(KeyCode.F);
        public static bool Inventory => Input.GetKeyDown(KeyCode.I) || Input.GetKeyDown(KeyCode.Tab);
        public static bool Journal => Input.GetKeyDown(KeyCode.J);
        public static bool Pause => Input.GetKeyDown(KeyCode.Escape);
        public static bool Skip => Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.E);
#endif
    }
}
