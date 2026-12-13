using System.Text.Json;
using Laniakea;

namespace BloodshedMenu;

/// <summary>
/// The sigil book: the current settings as a share code, and four slots to keep configs in.
/// Slots are plain text files with a code each, in %LocalAppData%\BloodshedCodex\sigils.
/// </summary>
public static class Vault
{
    public const int Slots = 4;

    private static LaniakeaApp<Settings>? _menu;
    private static Settings? _settings;
    private static string? _code;
    private static readonly string Folder = Path.Combine(Prefs.Folder, "sigils");

    public static void Start(LaniakeaApp<Settings> menu, Settings settings)
    {
        _menu = menu;
        _settings = settings;
        menu.Changed += _ => _code = null; // rebuilt on the next draw
    }

    /// <summary>The share code of the settings as they are now.</summary>
    public static string Code => _code ??= _settings is null ? "" : ConfigCode.Export(_settings);

    public static void Copy()
    {
        Clipboard.SetText(Code);
        LaniakeaMenu.Notify(Lang.Pick("Code kopiert. Schick ihn einfach weiter.", "Code copied. Just send it on."), NoticeKind.Success);
    }

    public static void Paste() => Apply(Clipboard.GetText(), Lang.Pick("Code übernommen", "Code applied"));

    public static string? SlotInfo(int slot)
    {
        var file = SlotFile(slot);
        return File.Exists(file) ? File.GetLastWriteTime(file).ToString("dd.MM. HH:mm") : null;
    }

    public static void Save(int slot)
    {
        Directory.CreateDirectory(Folder);
        File.WriteAllText(SlotFile(slot), Code);
        Active = slot;
        LaniakeaMenu.Notify(Lang.Pick($"{Name(slot)} gespeichert.", $"{Name(slot)} saved."), NoticeKind.Success);
    }

    public static void Load(int slot)
    {
        var file = SlotFile(slot);
        if (!File.Exists(file)) { LaniakeaMenu.Notify(Lang.Pick($"{Name(slot)} ist leer.", $"{Name(slot)} is empty."), NoticeKind.Error); return; }
        if (Apply(File.ReadAllText(file), Lang.Pick($"{Name(slot)} geladen", $"{Name(slot)} loaded"))) Active = slot;
    }

    // ── Names and the slot in use ─────────────────────────────────────

    private static int? _active;
    private static readonly Dictionary<int, string?> Names = new();

    /// <summary>The slot last saved to or loaded from (-1: none), kept in sigils/active.txt.</summary>
    public static int Active
    {
        get
        {
            if (_active is { } a) return a;
            var file = Path.Combine(Folder, "active.txt");
            _active = File.Exists(file) && int.TryParse(File.ReadAllText(file).Trim(), out var n) && n is >= 0 and < Slots ? n : -1;
            return _active.Value;
        }
        private set
        {
            _active = value;
            Directory.CreateDirectory(Folder);
            File.WriteAllText(Path.Combine(Folder, "active.txt"), value.ToString());
        }
    }

    /// <summary>True when the settings no longer match what the active slot holds.</summary>
    public static bool ActiveChanged
    {
        get
        {
            var slot = Active;
            if (slot < 0) return false;
            var stored = StoredCode(slot);
            return stored is not null && stored != Code;
        }
    }

    private static readonly Dictionary<int, (DateTime At, string Code)> Stored = new();

    private static string? StoredCode(int slot)
    {
        var file = SlotFile(slot);
        if (!File.Exists(file)) return null;
        var at = File.GetLastWriteTimeUtc(file);
        if (Stored.TryGetValue(slot, out var known) && known.At == at) return known.Code;
        var code = File.ReadAllText(file).Trim();
        Stored[slot] = (at, code);
        return code;
    }

    /// <summary>The slot's own name, or "Siegel I" / "Sigil I".</summary>
    public static string Name(int slot)
    {
        if (!Names.TryGetValue(slot, out var name))
        {
            var file = NameFile(slot);
            name = File.Exists(file) ? File.ReadAllText(file).Trim() : null;
            Names[slot] = name = string.IsNullOrWhiteSpace(name) ? null : name;
        }
        return name ?? Lang.Pick("Siegel ", "Sigil ") + Roman(slot);
    }

    public static void Rename(int slot, string name)
    {
        name = name.Trim();
        Directory.CreateDirectory(Folder);
        if (name.Length == 0) { if (File.Exists(NameFile(slot))) File.WriteAllText(NameFile(slot), ""); }
        else File.WriteAllText(NameFile(slot), name);
        Names.Remove(slot);
    }

    private static string NameFile(int slot) => Path.Combine(Folder, $"sigil{slot + 1}.name");

    public static string Roman(int slot) => slot switch { 0 => "I", 1 => "II", 2 => "III", _ => "IV" };

    private static bool Apply(string? text, string done)
    {
        if (_menu is null) return false;
        if (ConfigCode.Read(text, out var problem) is not { } values)
        {
            LaniakeaMenu.Notify(problem, NoticeKind.Error);
            return false;
        }
        _menu.Set(s => ConfigCode.Apply(s, values));
        _code = null;
        LaniakeaMenu.Notify($"{done} ({values.Count}).", NoticeKind.Success);
        return true;
    }

    private static string SlotFile(int slot) => Path.Combine(Folder, $"sigil{slot + 1}.txt");
}

/// <summary>The running settings, for controls that need a neighbour's value (the radar placer reads the size).</summary>
public static class App
{
    public static Settings? Settings { get; set; }
}

/// <summary>
/// The two choices Laniakea UI only takes at start-up (language, notice corner), kept in a small file so the
/// Codex can start with them; changing either restarts the Codex.
/// </summary>
public static class Prefs
{
    public static readonly string Folder = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "BloodshedCodex");
    private static readonly string File_ = Path.Combine(Folder, "prefs.json");

    public sealed record Values(Language Language = Language.English, NoticeCorner Notices = NoticeCorner.BottomRight);

    public static Values Read()
    {
        try { return System.IO.File.Exists(File_) ? JsonSerializer.Deserialize<Values>(System.IO.File.ReadAllText(File_)) ?? new() : new(); }
        catch (Exception) { return new(); }
    }

    public static void Write(Values values)
    {
        Directory.CreateDirectory(Folder);
        System.IO.File.WriteAllText(File_, JsonSerializer.Serialize(values));
    }

    public static ScreenCorner Corner(NoticeCorner corner) => corner switch
    {
        NoticeCorner.BottomLeft => ScreenCorner.BottomLeft,
        NoticeCorner.TopRight => ScreenCorner.TopRight,
        NoticeCorner.TopLeft => ScreenCorner.TopLeft,
        _ => ScreenCorner.BottomRight,
    };
}
