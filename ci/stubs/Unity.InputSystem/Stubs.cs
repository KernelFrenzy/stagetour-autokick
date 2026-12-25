namespace UnityEngine.InputSystem
{
    public enum Key
    {
        None = 0
    }

    public class Keyboard
    {
        public static Keyboard current => null;

        public Controls.KeyControl this[Key key] => null;
    }
}

namespace UnityEngine.InputSystem.Controls
{
    public class ButtonControl
    {
        public bool wasPressedThisFrame => false;
    }

    public class KeyControl : ButtonControl
    {
    }
}
