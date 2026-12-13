using System.Diagnostics;
using System.IO;
using BepInEx;
using BepInEx.Configuration;

namespace mod_menu
{
    /// <summary>
    /// Starts the Codex (BloodshedMenu.exe) together with the game, so starting Bloodshed is all it takes.
    /// The menu build puts it in &lt;Bloodshed&gt;\BepInEx\BloodshedMenu; "--with-game" makes it close with the game.
    /// </summary>
    internal static class MenuLauncher
    {
        private const string ExeName = "BloodshedMenu";

        public static void Start(ConfigFile config)
        {
            var autoStart = config.Bind("Codex", "AutoStart", true,
                "Start BloodshedMenu.exe together with the game.");
            var path = config.Bind("Codex", "MenuPath", "",
                "Full path to BloodshedMenu.exe. Empty: BepInEx\\BloodshedMenu\\BloodshedMenu.exe.");

            if (!autoStart.Value) return;

            var exe = string.IsNullOrWhiteSpace(path.Value)
                ? Path.Combine(Paths.BepInExRootPath, ExeName, ExeName + ".exe")
                : path.Value;

            if (Process.GetProcessesByName(ExeName).Length > 0)
            {
                Plugin.Log.LogInfo("Codex is already running.");
                return;
            }

            if (!File.Exists(exe))
            {
                Plugin.Log.LogWarning($"Codex not found at {exe}. Build Menu/BloodshedMenu.csproj or set Codex.MenuPath in the config.");
                return;
            }

            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = exe,
                    Arguments = "--with-game",
                    WorkingDirectory = Path.GetDirectoryName(exe),
                    UseShellExecute = true,
                });
                Plugin.Log.LogInfo($"Codex started: {exe}");
            }
            catch (System.Exception error)
            {
                Plugin.Log.LogError($"Could not start the Codex: {error.Message}");
            }
        }
    }
}
