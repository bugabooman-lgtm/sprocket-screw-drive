[assembly: System.Reflection.AssemblyVersion("0.0.0.0")]
namespace UnityEngine
{
    public class Rigidbody : Component
    {
        public Rigidbody(System.IntPtr p) : base(p) { }
        public float mass => throw null;
        public bool isKinematic => throw null;
        public Vector3 position => throw null;
        public Quaternion rotation => throw null;
        public Vector3 linearVelocity { get => throw null; set => throw null; }
        public Vector3 angularVelocity { get => throw null; set => throw null; }
    }
    public enum QueryTriggerInteraction { UseGlobal = 0, Ignore = 1, Collide = 2 }
    public class Collider : Component { public Collider(System.IntPtr p) : base(p) { } public bool enabled => throw null; }
    public struct RaycastHit
    {
        public float distance => throw null;
        public Collider collider => throw null;
        public Vector3 point => throw null;
        public Vector3 normal => throw null;
    }
    public class Physics : Il2CppSystem.Object
    {
        public Physics(System.IntPtr p) : base(p) { }
        public static Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<RaycastHit> RaycastAll(Vector3 origin, Vector3 direction, float maxDistance, int layerMask, QueryTriggerInteraction q) => throw null;
    }
}
