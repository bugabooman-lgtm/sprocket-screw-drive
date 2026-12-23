[assembly: System.Reflection.AssemblyVersion("0.0.0.0")]
namespace Sprocket.Vehicles.Tracks
{
    public class TrackAssembly : Sprocket.Vehicles.VehicleComponent
    {
        public TrackAssembly(System.IntPtr p) : base(p) { }
        public Sprocket.ContinuousTracks.ITrackBehaviour Controller => throw null;
        public bool LeftSide => throw null;
        public Sprocket.Vehicles.Tracks.Belts.TrackBelt Belt => throw null;
    }
    public class WheelArray : Sprocket.Vehicles.VehicleComponent
    {
        public WheelArray(System.IntPtr p) : base(p) { }
        public float Radius => throw null;
        public float width => throw null;
        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppReferenceArray<Sprocket.Vehicles.VehicleMeshRenderer> bakedModels => throw null;
        public Sprocket.Vehicles.VehicleMeshRenderer bakedShadowProxyRenderer => throw null;
    }
    public class WheelMount : Sprocket.Vehicles.VehicleComponent { public WheelMount(System.IntPtr p) : base(p) { } }
    public class WheelMountArray : Sprocket.Vehicles.VehicleComponent { public WheelMountArray(System.IntPtr p) : base(p) { } }
    public class SuspensionArm : Sprocket.Vehicles.VehicleComponent { public SuspensionArm(System.IntPtr p) : base(p) { } }
    public class Suspension : Sprocket.Vehicles.VehicleComponent { public Suspension(System.IntPtr p) : base(p) { } }
    public class SuspensionSpring : Sprocket.Vehicles.VehicleComponent { public SuspensionSpring(System.IntPtr p) : base(p) { } }
    public class Axle : Sprocket.Vehicles.VehicleComponent { public Axle(System.IntPtr p) : base(p) { } }
    public class AxleBogie : Sprocket.Vehicles.VehicleComponent { public AxleBogie(System.IntPtr p) : base(p) { } }
    public class AxleRod : Sprocket.Vehicles.VehicleComponent { public AxleRod(System.IntPtr p) : base(p) { } }
}
namespace Sprocket.Vehicles.Tracks.Belts
{
    public class TrackBelt : Sprocket.Vehicles.VehicleComponent
    {
        public TrackBelt(System.IntPtr p) : base(p) { }
        public bool segmentsVisible { get => throw null; set => throw null; }
        public bool segmentsVisibleInOverlay { get => throw null; set => throw null; }
        public UnityEngine.Transform beltParent => throw null;
        public Sprocket.Vehicles.VehicleMeshRenderer minDetailBeltRenderer => throw null;
        public Sprocket.ContinuousTracks.ITrackBeltRenderer beltRenderer { get => throw null; set => throw null; }
    }
    public class TrackBeltSegmentArray : Sprocket.Vehicles.VehicleComponent { public TrackBeltSegmentArray(System.IntPtr p) : base(p) { } }
}
