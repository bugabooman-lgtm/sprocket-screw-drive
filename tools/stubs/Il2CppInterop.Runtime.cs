[assembly: System.Reflection.AssemblyVersion("1.5.3.0")]
namespace Il2CppInterop.Runtime.InteropTypes
{
    public class Il2CppObjectBase
    {
        public Il2CppObjectBase(System.IntPtr p) { }
        public System.IntPtr Pointer => throw null;
        public bool WasCollected => throw null;
        public T TryCast<T>() where T : Il2CppObjectBase => throw null;
    }
}
namespace Il2CppInterop.Runtime.InteropTypes.Arrays
{
    public abstract class Il2CppArrayBase<T> : Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase
    {
        protected Il2CppArrayBase(System.IntPtr p) : base(p) { }
        public int Length => throw null;
        public T this[int i] { get => throw null; set => throw null; }
        public System.Collections.Generic.IEnumerator<T> GetEnumerator() => throw null;
    }
    public class Il2CppReferenceArray<T> : Il2CppArrayBase<T> where T : Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase
    {
        public Il2CppReferenceArray(System.IntPtr p) : base(p) { }
    }
}
namespace Il2CppInterop.Runtime.InteropTypes.Arrays
{
    public class Il2CppStructArray<T> : Il2CppArrayBase<T> where T : unmanaged
    {
        public Il2CppStructArray(System.IntPtr p) : base(p) { }
        public static implicit operator Il2CppStructArray<T>(T[] arr) => throw null;
    }
}
