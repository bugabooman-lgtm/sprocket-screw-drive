[assembly: System.Reflection.AssemblyVersion("6.0.0.0")]
namespace BepInEx.Unity.IL2CPP
{
    public abstract class BasePlugin
    {
        protected BasePlugin() { }
        public BepInEx.Logging.ManualLogSource Log => throw null;
        public BepInEx.Configuration.ConfigFile Config => throw null;
        public abstract void Load();
    }
}
