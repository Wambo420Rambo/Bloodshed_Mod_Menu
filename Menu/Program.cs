using BloodshedMenu;
using BloodshedMenu.Codex;
using BloodshedMenu.Look;
using Laniakea;

// The menu process: the Codex of the Cult. The plugin inside Bloodshed connects to the same
// Laniakea.Bridge name and reads these settings every frame.
// Started by the plugin with the game ("--with-game"): close together with Bloodshed.
// Started by hand: stay open across game restarts.
var withGame = args.Contains("--with-game");

var prefs = Prefs.Read();
var PixelFont = Path.Combine(AppContext.BaseDirectory, "Fonts", "PixelifySans.ttf");
Lang.Current = prefs.Language;

var settings = new Settings();
var radar = new RadarHandle(settings);
using var menu = LaniakeaMenu.Create(settings, new LaniakeaOptions
{
    Title = "Bloodshed",
    MenuKey = Key.M,
    PanicKey = Key.End,
    Target = "Bloodshed.exe",
    StartHidden = true,
    CloseWhenTargetExits = withGame,
    AutoSave = true,
    // The Look chapter replaces the standard theme and configs pages (theme, sigil book).
    ConfigsPage = false,
    ThemePage = false,
    // One pixel face for the whole book: Pixelify Sans (SIL OFL, shipped in Fonts/).
    Fonts = new FontFiles
    {
        Regular = PixelFont,
        Medium = PixelFont,
        SemiBold = PixelFont,
    },
    Translate = Lang.Translate,
    NotificationCorner = Prefs.Corner(prefs.Notices),
    Theme = BloodTheme.For(settings.Ink, settings.Motion),
    DrawLayout = new CodexLayout(settings).Draw,
    // While the Codex is open: the radar over the game, dragged to where it should sit.
    OnDraw = radar.Draw,
});
radar.Menu = menu;

// The theme follows the Look chapter, whatever changed it (a click, undo, the settings file).
menu.Changed += _ => menu.Theme = BloodTheme.For(settings.Ink, settings.Motion);

// The sigil book (share code and config slots on the Look page).
Vault.Start(menu, settings);
Arsenal.Start(menu, settings);

// Language and notice corner: kept in prefs.json so the Codex also starts with them, and switched live on the
// next frame (LiveLook); only if that fails does the Codex restart itself.
App.Settings = settings;
menu.Loaded += () => menu.Set(s =>
{
    s.Language = prefs.Language;
    s.Notices = prefs.Notices;
});
var lookPending = false;
menu.Changed += change =>
{
    if (change.Name is not (nameof(Settings.Language) or nameof(Settings.Notices))) return;
    if (settings.Language == prefs.Language && settings.Notices == prefs.Notices) return;
    lookPending = true;
};

var bridge = menu.OpenBridge("Bloodshed");
Live.Bridge = bridge;
bridge.GameConnected += () => menu.Log.Info("Bloodshed connected.");
bridge.GameDisconnected += () => menu.Log.Warn("Bloodshed left; every feature is off until it returns.");

// Quick rites: F1–F5 flip the most used switches, menu open or not.
(KeyWatcher Key, string Name, Func<bool> Read, Action<bool> Write)[] hotkeys =
[
    (new KeyWatcher(Key.F1), "Aimbot", () => settings.Aimbot, on => settings.Aimbot = on),
    (new KeyWatcher(Key.F2), "Bunnyhop", () => settings.Bunnyhop, on => settings.Bunnyhop = on),
    (new KeyWatcher(Key.F3), "Godmode", () => settings.Godmode, on => settings.Godmode = on),
    (new KeyWatcher(Key.F4), "Unendlich Munition", () => settings.InfiniteAmmo, on => settings.InfiniteAmmo = on),
    (new KeyWatcher(Key.F5), "ESP", () => settings.EspBoxes, on => settings.EspBoxes = on),
];

menu.Frame += () =>
{
    Live.Tick();
    if (lookPending)
    {
        lookPending = false;
        prefs = new Prefs.Values(settings.Language, settings.Notices);
        Prefs.Write(prefs);
        Lang.Current = settings.Language;
        if (!LiveLook.Apply(Lang.Translate, Prefs.Corner(settings.Notices))) Restart(menu);
    }
    foreach (var hotkey in hotkeys)
    {
        if (!hotkey.Key.Pressed()) continue;
        var on = !hotkey.Read();
        menu.Set(_ => hotkey.Write(on));
        var name = Lang.Translate(hotkey.Name) ?? hotkey.Name;
        LaniakeaMenu.Notify($"{name}: {(on ? Lang.Pick("AN", "ON") : Lang.Pick("AUS", "OFF"))}", on ? NoticeKind.Success : NoticeKind.Info);
    }
};

menu.Loaded += () => menu.Log.Info("Codex loaded; press M in game.");
menu.Run();

/// <summary>Starts a fresh Codex a moment after this one has closed (only one may run), then closes this one.</summary>
static void Restart(LaniakeaApp<Settings> menu)
{
    var exe = Environment.ProcessPath;
    if (exe is null) return;
    var arguments = string.Join(" ", Environment.GetCommandLineArgs().Skip(1));
    System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
    {
        FileName = "cmd.exe",
        Arguments = $"/c ping -n 3 127.0.0.1 >nul & start \"\" \"{exe}\" {arguments}",
        CreateNoWindow = true,
        UseShellExecute = false,
    });
    menu.Stop();
}
