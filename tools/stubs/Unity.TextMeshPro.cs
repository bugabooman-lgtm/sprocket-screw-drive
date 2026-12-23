[assembly: System.Reflection.AssemblyVersion("0.0.0.0")]
namespace TMPro
{
    public enum TextAlignmentOptions { TopLeft = 257 }
    public class TMP_FontAsset : UnityEngine.ScriptableObject { public TMP_FontAsset(System.IntPtr p) : base(p) { } }
    public class TMP_Settings : UnityEngine.ScriptableObject { public TMP_Settings(System.IntPtr p) : base(p) { } public static TMP_FontAsset defaultFontAsset => throw null; }
    public class TMP_Text : UnityEngine.UI.MaskableGraphic
    {
        public TMP_Text(System.IntPtr p) : base(p) { }
        public virtual string text { get => throw null; set => throw null; }
        public TMP_FontAsset font { set => throw null; }
        public float fontSize { set => throw null; }
        public TextAlignmentOptions alignment { get => throw null; set => throw null; }
        public bool richText { set => throw null; }
        public bool enableWordWrapping { set => throw null; }
    }
    public class TextMeshProUGUI : TMP_Text { public TextMeshProUGUI(System.IntPtr p) : base(p) { } }
}
