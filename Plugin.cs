using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;
using Il2CppInterop.Runtime.Injection;

namespace mod_menu
{
    [BepInPlugin(MyPluginInfo.PLUGIN_GUID, MyPluginInfo.PLUGIN_NAME, MyPluginInfo.PLUGIN_VERSION)]
    public class Plugin : BasePlugin
    {
        internal static new ManualLogSource Log;

        public override void Load()
        {
            Log = base.Log;

            // Godmode, damage and XP multipliers hook the game's own Damage/AddXp.
            new Harmony(MyPluginInfo.PLUGIN_GUID).PatchAll(typeof(Patches));

            // IL2CPP requires all MonoBehaviour types to be registered
            // before they are attached to any GameObject
            ClassInjector.RegisterTypeInIl2Cpp<ModMenuBehaviour>();
            AddComponent<ModMenuBehaviour>();

            // The Codex is its own process: start it with the game unless it already runs.
            MenuLauncher.Start(Config);

            Log.LogInfo($"{MyPluginInfo.PLUGIN_NAME} {MyPluginInfo.PLUGIN_VERSION} loaded.");
        }
    }
}
