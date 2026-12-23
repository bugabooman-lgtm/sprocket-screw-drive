[assembly: System.Reflection.AssemblyVersion("4.0.0.0")]
namespace Il2CppSystem
{
    public class Object : Il2CppInterop.Runtime.InteropTypes.Il2CppObjectBase { public Object(System.IntPtr p) : base(p) { } public Type GetIl2CppType() => throw null; }
    public class Type : Object { public Type(System.IntPtr p) : base(p) { } public virtual string FullName => throw null; }
}
namespace Il2CppSystem.Collections.Generic
{
    public class List<T> : Il2CppSystem.Object
    {
        public List(System.IntPtr p) : base(p) { }
        public int Count => throw null;
        public T this[int i] { get => throw null; set => throw null; }
    }
}
