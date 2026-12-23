[assembly: System.Reflection.AssemblyVersion("0.0.0.0")]
namespace Sprocket.ContinuousTracks
{
    public class ITrackBehaviour : Il2CppSystem.Object { public ITrackBehaviour(System.IntPtr p) : base(p) { } }
    public class TrackBehaviour : UnityEngine.MonoBehaviour
    {
        public TrackBehaviour(System.IntPtr p) : base(p) { }
        public float maxBrake { get => throw null; set => throw null; }
        public bool inContact => throw null;
        public float trackVelocity => throw null;
        public bool broken => throw null;
    }
    public class ITrackBeltRenderer : Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase { public ITrackBeltRenderer(System.IntPtr p) : base(p) { } public static ITrackBeltRenderer NullRenderer => throw null; }
    public class TrackBeltRenderer : Il2CppSystem.Object
    {
        public TrackBeltRenderer(System.IntPtr p) : base(p) { }
        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<UnityEngine.MeshFilter> models => throw null;
    }
}
