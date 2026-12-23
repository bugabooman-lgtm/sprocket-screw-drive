[assembly: System.Reflection.AssemblyVersion("6.0.0.0")]
namespace BepInEx
{
    [System.AttributeUsage(System.AttributeTargets.Class)]
    public class BepInPlugin : System.Attribute { public BepInPlugin(string GUID, string Name, string Version) { } }
    public static class Paths { public static string BepInExRootPath => throw null; }
}
namespace BepInEx.Logging
{
    public class ManualLogSource
    {
        public void LogInfo(object data) => throw null;
        public void LogWarning(object data) => throw null;
        public void LogError(object data) => throw null;
    }
}
namespace BepInEx.Configuration
{
    public abstract class AcceptableValueBase { }
    public class AcceptableValueList<T> : AcceptableValueBase { public AcceptableValueList(params T[] acceptableValues) { } }
    public class ConfigDescription { public ConfigDescription(string description, AcceptableValueBase acceptableValues = null, params object[] tags) { } }
    public abstract class ConfigEntryBase { }
    public sealed class ConfigEntry<T> : ConfigEntryBase { public T Value { get => throw null; set => throw null; } }
    public class ConfigFile
    {
        public ConfigEntry<T> Bind<T>(string section, string key, T defaultValue, ConfigDescription configDescription = null) => throw null;
        public ConfigEntry<T> Bind<T>(string section, string key, T defaultValue, string description) => throw null;
    }
}
