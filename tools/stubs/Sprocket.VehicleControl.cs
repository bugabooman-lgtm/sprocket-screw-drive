[assembly: System.Reflection.AssemblyVersion("0.0.0.0")]
namespace Sprocket.VehicleControl
{
    public struct DriveSolution { public float Steer; public float Throttle; public DriveSolution(float steer, float throttle) { Steer = steer; Throttle = throttle; } }
}
