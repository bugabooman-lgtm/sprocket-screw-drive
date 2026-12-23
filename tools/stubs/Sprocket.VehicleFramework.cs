[assembly: System.Reflection.AssemblyVersion("0.0.0.0")]
namespace Sprocket.Vehicles.Control { public enum ControlType { None = 0, Player = 1 } }
namespace Sprocket.Vehicles.CrewSystems { public class CrewTask : Il2CppSystem.Object { public CrewTask(System.IntPtr p) : base(p) { } } }
namespace Sprocket.Vehicles
{
    public class VehicleModule : Il2CppSystem.Object { public VehicleModule(System.IntPtr p) : base(p) { } }
    public class VehicleComponent : UnityEngine.MonoBehaviour
    {
        public VehicleComponent(System.IntPtr p) : base(p) { }
        public Il2CppSystem.Collections.Generic.List<VehicleRendererGroup> models => throw null;
    }
    public class VehicleRendererGroup : UnityEngine.MonoBehaviour
    {
        public VehicleRendererGroup(System.IntPtr p) : base(p) { }
        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<VehicleRenderer> lods => throw null;
    }
    public class VehicleRenderer : Il2CppSystem.Object { public VehicleRenderer(System.IntPtr p) : base(p) { } public UnityEngine.Renderer renderer => throw null; }
    public class VehicleMeshRenderer : Il2CppSystem.Object { public VehicleMeshRenderer(System.IntPtr p) : base(p) { } }
    public class VehicleBehaviour : UnityEngine.MonoBehaviour
    {
        public VehicleBehaviour(System.IntPtr p) : base(p) { }
        public Sprocket.Vehicles.Control.ControlType ControlType => throw null;
        public UnityEngine.Rigidbody Rigidbody => throw null;
        public Il2CppSystem.Collections.Generic.List<VehicleModule> modules => throw null;
        public UnityEngine.Bounds WorldBounds => throw null;
    }
}
