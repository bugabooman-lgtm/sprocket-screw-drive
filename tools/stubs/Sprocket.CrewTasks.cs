[assembly: System.Reflection.AssemblyVersion("0.0.0.0")]
namespace Sprocket.Vehicles.CrewSystems
{
    public class Driver : CrewTask
    {
        public Driver(System.IntPtr p) : base(p) { }
        public Sprocket.VehicleControl.DriveSolution Solution { get => throw null; set => throw null; }
    }
}
