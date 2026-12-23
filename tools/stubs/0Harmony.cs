[assembly: System.Reflection.AssemblyVersion("2.10.2.0")]
namespace HarmonyLib
{
    public class Harmony
    {
        public Harmony(string id) { }
        public void PatchAll(System.Reflection.Assembly assembly) => throw null;
        public System.Reflection.MethodInfo Patch(System.Reflection.MethodBase original, HarmonyMethod prefix = null, HarmonyMethod postfix = null, HarmonyMethod transpiler = null, HarmonyMethod finalizer = null, HarmonyMethod ilmanipulator = null) => throw null;
    }
    public class HarmonyMethod { public HarmonyMethod(System.Type methodType, string methodName, System.Type[] argumentTypes = null) { } }
    [System.AttributeUsage(System.AttributeTargets.Class | System.AttributeTargets.Method, AllowMultiple = true)]
    public class HarmonyPatch : System.Attribute { public HarmonyPatch(System.Type declaringType, string methodName) { } }
}
