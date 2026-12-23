[assembly: System.Reflection.AssemblyVersion("0.0.0.0")]
namespace UnityEngine
{
    public class Object : Il2CppSystem.Object
    {
        public Object(System.IntPtr p) : base(p) { }
        public string name { get => throw null; set => throw null; }
        public static void DontDestroyOnLoad(Object o) => throw null;
        public static void Destroy(Object o) => throw null;
        public HideFlags hideFlags { set => throw null; }
        public static Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppArrayBase<T> FindObjectsOfType<T>() where T : Object => throw null;
        public static bool operator ==(Object a, Object b) => throw null;
        public static bool operator !=(Object a, Object b) => throw null;
        public override bool Equals(object o) => throw null;
        public override int GetHashCode() => throw null;
    }
    public class Component : Object
    {
        public Component(System.IntPtr p) : base(p) { }
        public Transform transform => throw null;
        public GameObject gameObject => throw null;
        public T GetComponentInChildren<T>(bool includeInactive) => throw null;
        public T GetComponent<T>() => throw null;
        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppArrayBase<T> GetComponentsInChildren<T>(bool includeInactive) => throw null;
    }
    public class Behaviour : Component { public Behaviour(System.IntPtr p) : base(p) { } }
    public class MonoBehaviour : Behaviour { public MonoBehaviour(System.IntPtr p) : base(p) { } }
    public class ScriptableObject : Object { public ScriptableObject(System.IntPtr p) : base(p) { } }
    public class Camera : Behaviour { public Camera(System.IntPtr p) : base(p) { } }
    public sealed class GameObject : Object
    {
        public GameObject(System.IntPtr p) : base(p) { }
        public GameObject(string name) : base(System.IntPtr.Zero) { }
        public T AddComponent<T>() => throw null;
        public T GetComponent<T>() => throw null;
        public void SetActive(bool v) => throw null;
        public bool activeSelf => throw null;
        public Transform transform => throw null;
        public int layer { get => throw null; set => throw null; }
    }
    public class Transform : Component
    {
        public Transform(System.IntPtr p) : base(p) { }
        public void SetParent(Transform parent, bool worldPositionStays) => throw null;
        public Vector3 position => throw null;
        public Quaternion rotation => throw null;
        public Transform parent => throw null;
        public Vector3 localPosition { get => throw null; set => throw null; }
        public Quaternion localRotation { get => throw null; set => throw null; }
        public Vector3 localScale { get => throw null; set => throw null; }
        public Vector3 InverseTransformPoint(Vector3 p) => throw null;
        public Vector3 TransformPoint(Vector3 p) => throw null;
        public bool IsChildOf(Transform t) => throw null;
    }
    public sealed class RectTransform : Transform
    {
        public RectTransform(System.IntPtr p) : base(p) { }
        public Vector2 anchorMin { get => throw null; set => throw null; }
        public Vector2 anchorMax { set => throw null; }
        public Vector2 pivot { set => throw null; }
        public Vector2 anchoredPosition { get => throw null; set => throw null; }
        public Vector2 sizeDelta { set => throw null; }
    }
    public struct Vector2
    {
        public float x, y;
        public Vector2(float x, float y) { this.x = x; this.y = y; }
    }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 forward => throw null;
        public static Vector3 up => throw null;
        public static Vector3 right => throw null;
        public static float Dot(Vector3 a, Vector3 b) => throw null;
        public static Vector3 operator +(Vector3 a, Vector3 b) => throw null;
        public static Vector3 operator -(Vector3 a, Vector3 b) => throw null;
        public static Vector3 operator *(Vector3 a, float d) => throw null;
        public static Vector3 operator *(float d, Vector3 a) => throw null;
        public static Vector3 operator -(Vector3 a) => throw null;
        public static Vector3 operator /(Vector3 a, float d) => throw null;
        public static Vector3 zero => throw null;
        public static Vector3 one => throw null;
        public static Vector3 down => throw null;
        public static Vector3 Cross(Vector3 a, Vector3 b) => throw null;
        public Vector3 normalized => throw null;
        public float magnitude => throw null;
        public float sqrMagnitude => throw null;
    }
    public struct Quaternion
    {
        public float x, y, z, w;
        public Vector3 eulerAngles => throw null;
        public static Vector3 operator *(Quaternion r, Vector3 p) => throw null;
        public static Quaternion operator *(Quaternion a, Quaternion b) => throw null;
        public static Quaternion identity => throw null;
        public static Quaternion AngleAxis(float angle, Vector3 axis) => throw null;
        public static Quaternion Euler(float x, float y, float z) => throw null;
        public static Quaternion Inverse(Quaternion q) => throw null;
    }
    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public Color(float r, float g, float b) { this.r = r; this.g = g; this.b = b; this.a = 1f; }
        public static Color white => throw null;
    }
    public static class Time
    {
        public static float time => throw null;
        public static float deltaTime => throw null;
        public static float fixedDeltaTime => throw null;
        public static float realtimeSinceStartup => throw null;
        public static float unscaledTime => throw null;
    }
    public static class Mathf
    {
        public static float Clamp(float v, float a, float b) => throw null;
        public static float Clamp01(float v) => throw null;
        public static float Max(float a, float b) => throw null;
        public static float Min(float a, float b) => throw null;
        public static float Abs(float v) => throw null;
        public static float Sin(float v) => throw null;
        public static float Cos(float v) => throw null;
        public static float Sqrt(float v) => throw null;
        public static float Lerp(float a, float b, float t) => throw null;
        public static float Repeat(float t, float length) => throw null;
    }
    public class Cursor : Il2CppSystem.Object { public Cursor(System.IntPtr p) : base(p) { } public static bool visible => throw null; }
    public class Resources : Il2CppSystem.Object
    {
        public Resources(System.IntPtr p) : base(p) { }
        public static Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppArrayBase<T> FindObjectsOfTypeAll<T>() where T : Object => throw null;
    }
}

namespace UnityEngine
{
    public enum HideFlags { None = 0, DontSave = 52, HideAndDontSave = 61 }
    public enum MeshTopology { Triangles = 0, Lines = 3 }
    public struct Vector4 { public float x, y, z, w; }
    public struct Bounds
    {
        public Bounds(Vector3 center, Vector3 size) { throw null; }
        public Vector3 center => throw null;
        public Vector3 size => throw null;
    }
    public class Shader : Object { public Shader(System.IntPtr p) : base(p) { } public static Shader Find(string name) => throw null; }
    public class Material : Object
    {
        public Material(System.IntPtr p) : base(p) { }
        public Material(Shader shader) : base(System.IntPtr.Zero) { }
        public Shader shader => throw null;
        public bool HasProperty(string name) => throw null;
        public void SetColor(string name, Color c) => throw null;
        public void SetFloat(string name, float v) => throw null;
        public Color color { set => throw null; }
    }
    public sealed class Mesh : Object
    {
        public Mesh() : base(System.IntPtr.Zero) { }
        public Mesh(System.IntPtr p) : base(p) { }
        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector3> vertices { get => throw null; set => throw null; }
        public Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<Vector3> normals { get => throw null; set => throw null; }
        public UnityEngine.Rendering.IndexFormat indexFormat { set => throw null; }
        public Bounds bounds { get => throw null; set => throw null; }
        public void SetIndices(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<int> indices, MeshTopology topology, int submesh) => throw null;
        public void RecalculateBounds() => throw null;
        public void Clear() => throw null;
    }
    public class Renderer : Component
    {
        public Renderer(System.IntPtr p) : base(p) { }
        public bool enabled { get => throw null; set => throw null; }
        public Material sharedMaterial { get => throw null; set => throw null; }
        public UnityEngine.Rendering.ShadowCastingMode shadowCastingMode { set => throw null; }
        public bool receiveShadows { set => throw null; }
        public Bounds bounds => throw null;
        public void SetPropertyBlock(MaterialPropertyBlock b) => throw null;
    }
    public class MeshRenderer : Renderer { public MeshRenderer(System.IntPtr p) : base(p) { } }
    public sealed class MeshFilter : Component { public MeshFilter(System.IntPtr p) : base(p) { } public Mesh sharedMesh { get => throw null; set => throw null; } }
    public sealed class MaterialPropertyBlock : Il2CppSystem.Object
    {
        public MaterialPropertyBlock() : base(System.IntPtr.Zero) { }
        public void Clear() => throw null;
        public void SetColor(string name, Color c) => throw null;
    }
}
namespace UnityEngine.Rendering
{
    public enum IndexFormat { UInt16 = 0, UInt32 = 1 }
    public enum ShadowCastingMode { Off = 0, On = 1 }
}
