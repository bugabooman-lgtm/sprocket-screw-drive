[assembly: System.Reflection.AssemblyVersion("1.20.0.0")]
namespace UnityEngine.InputSystem.Controls
{
    public class ButtonControl : UnityEngine.InputSystem.InputControl<float>
    {
        public ButtonControl(System.IntPtr p) : base(p) { }
        public bool isPressed => throw null;
        public bool wasPressedThisFrame => throw null;
    }
    public class KeyControl : ButtonControl { public KeyControl(System.IntPtr p) : base(p) { } }
    public class Vector2Control : UnityEngine.InputSystem.InputControl<UnityEngine.Vector2> { public Vector2Control(System.IntPtr p) : base(p) { } }
}
namespace UnityEngine.InputSystem
{
    public enum Key { None = 0 }
    public class InputControl : Il2CppSystem.Object { public InputControl(System.IntPtr p) : base(p) { } }
    public class InputControl<TValue> : InputControl { public InputControl(System.IntPtr p) : base(p) { } public TValue ReadValue() => throw null; }
    public class InputDevice : InputControl { public InputDevice(System.IntPtr p) : base(p) { } }
    public class Keyboard : InputDevice
    {
        public Keyboard(System.IntPtr p) : base(p) { }
        public static Keyboard current => throw null;
        public Controls.KeyControl this[Key key] => throw null;
    }
    public class Pointer : InputDevice { public Pointer(System.IntPtr p) : base(p) { } public Controls.Vector2Control position => throw null; }
    public class Mouse : Pointer
    {
        public Mouse(System.IntPtr p) : base(p) { }
        public static Mouse current => throw null;
        public Controls.ButtonControl leftButton => throw null;
    }
}
