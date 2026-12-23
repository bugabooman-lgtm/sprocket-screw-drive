[assembly: System.Reflection.AssemblyVersion("1.0.0.0")]
namespace UnityEngine.EventSystems { public class UIBehaviour : UnityEngine.MonoBehaviour { public UIBehaviour(System.IntPtr p) : base(p) { } } }
namespace UnityEngine.UI
{
    public class Graphic : UnityEngine.EventSystems.UIBehaviour
    {
        public Graphic(System.IntPtr p) : base(p) { }
        public virtual UnityEngine.Color color { get => throw null; set => throw null; }
        public virtual bool raycastTarget { get => throw null; set => throw null; }
    }
    public class MaskableGraphic : Graphic { public MaskableGraphic(System.IntPtr p) : base(p) { } }
    public class Image : MaskableGraphic { public Image(System.IntPtr p) : base(p) { } }
    public class CanvasScaler : UnityEngine.EventSystems.UIBehaviour
    {
        public CanvasScaler(System.IntPtr p) : base(p) { }
        public enum ScaleMode { ConstantPixelSize = 0, ScaleWithScreenSize = 1 }
        public ScaleMode uiScaleMode { set => throw null; }
        public UnityEngine.Vector2 referenceResolution { set => throw null; }
        public float matchWidthOrHeight { set => throw null; }
    }
}
