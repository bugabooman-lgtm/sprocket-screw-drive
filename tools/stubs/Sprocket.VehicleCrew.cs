[assembly: System.Reflection.AssemblyVersion("0.0.0.0")]
namespace Sprocket.Vehicles.CrewSystems
{
    public class InjectedTask : Il2CppSystem.Object { public InjectedTask(System.IntPtr p) : base(p) { } public CrewTask internalTask => throw null; }
    public class VehicleCrewWorkspaceModule : Sprocket.Vehicles.VehicleModule
    {
        public VehicleCrewWorkspaceModule(System.IntPtr p) : base(p) { }
        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<InjectedTask> tasks => throw null;
    }
}
