[assembly: System.Reflection.AssemblyVersion("0.0.0.0")]
namespace UnityEngine
{
    public enum RenderMode { ScreenSpaceOverlay = 0 }
    public sealed class Canvas : Behaviour
    {
        public Canvas(System.IntPtr p) : base(p) { }
        public RenderMode renderMode { get => throw null; set => throw null; }
        public int sortingOrder { set => throw null; }
    }
    public sealed class RectTransformUtility : Il2CppSystem.Object
    {
        public RectTransformUtility(System.IntPtr p) : base(p) { }
        public static bool RectangleContainsScreenPoint(RectTransform rect, Vector2 screenPoint, Camera cam) => throw null;
    }
}
