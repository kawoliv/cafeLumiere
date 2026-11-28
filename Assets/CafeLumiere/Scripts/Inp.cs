using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace CafeLumiere
{
    /// <summary>
    /// Leitura de teclado e mouse. Funciona tanto com o Input System novo
    /// (padrão do Unity 6) quanto com o Input Manager antigo.
    /// </summary>
    public static class Inp
    {
#if ENABLE_INPUT_SYSTEM
        static bool Segurando(Key k)
        {
            var kb = Keyboard.current;
            return kb != null && kb[k].isPressed;
        }

        static bool Apertou(Key k)
        {
            var kb = Keyboard.current;
            return kb != null && kb[k].wasPressedThisFrame;
        }

        public static Vector2 Mover()
        {
            float x = (Segurando(Key.D) || Segurando(Key.RightArrow) ? 1f : 0f) - (Segurando(Key.A) || Segurando(Key.LeftArrow) ? 1f : 0f);
            float y = (Segurando(Key.W) || Segurando(Key.UpArrow) ? 1f : 0f) - (Segurando(Key.S) || Segurando(Key.DownArrow) ? 1f : 0f);
            return new Vector2(x, y);
        }

        public static Vector2 Olhar()
        {
            var m = Mouse.current;
            return m == null ? Vector2.zero : m.delta.ReadValue() * 0.1f;
        }

        public static bool Correr() { return Segurando(Key.LeftShift) || Segurando(Key.RightShift); }
        public static bool Pular() { return Apertou(Key.Space); }
        public static bool Interagir() { return Apertou(Key.E); }
        public static bool DiaNoite() { return Apertou(Key.N); }
        public static bool Chuva() { return Apertou(Key.R); }
        public static bool Musica() { return Apertou(Key.M); }
        public static bool Ajuda() { return Apertou(Key.H); }
        public static bool Sair() { return Apertou(Key.Escape); }
        public static bool Depurar() { return Apertou(Key.F1); }
        public static bool Inspetor() { return Apertou(Key.F2); }

        public static bool Clique()
        {
            var m = Mouse.current;
            return m != null && m.leftButton.wasPressedThisFrame;
        }

        public static bool Beber() { return Apertou(Key.F) || Clique(); }

        public static bool Pousar()
        {
            var m = Mouse.current;
            return Apertou(Key.Q) || (m != null && m.rightButton.wasPressedThisFrame);
        }
#else
        public static Vector2 Mover() { return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")); }
        public static Vector2 Olhar() { return new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y")); }
        public static bool Correr() { return Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift); }
        public static bool Pular() { return Input.GetKeyDown(KeyCode.Space); }
        public static bool Interagir() { return Input.GetKeyDown(KeyCode.E); }
        public static bool DiaNoite() { return Input.GetKeyDown(KeyCode.N); }
        public static bool Chuva() { return Input.GetKeyDown(KeyCode.R); }
        public static bool Musica() { return Input.GetKeyDown(KeyCode.M); }
        public static bool Ajuda() { return Input.GetKeyDown(KeyCode.H); }
        public static bool Sair() { return Input.GetKeyDown(KeyCode.Escape); }
        public static bool Depurar() { return Input.GetKeyDown(KeyCode.F1); }
        public static bool Inspetor() { return Input.GetKeyDown(KeyCode.F2); }
        public static bool Clique() { return Input.GetMouseButtonDown(0); }
        public static bool Beber() { return Input.GetKeyDown(KeyCode.F) || Input.GetMouseButtonDown(0); }
        public static bool Pousar() { return Input.GetKeyDown(KeyCode.Q) || Input.GetMouseButtonDown(1); }
#endif
    }
}
