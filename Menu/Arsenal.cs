using Laniakea;

namespace BloodshedMenu;

/// <summary>One line of the plugin's catalog: a weapon (W), passive (P), active ability (A) or weapon trait (T).</summary>
public sealed record ArsenalItem(char Kind, string Id, string Name, int Level, int Max, bool Owned, bool Held);

/// <summary>
/// The Arsenal chapter's data: the catalog the plugin publishes ("Catalog", one item per line) and the
/// actions the Codex sends back through the CatalogAction setting as "n:verb:kind:id" (n rises per click).
/// </summary>
public static class Arsenal
{
    private static LaniakeaApp<Settings>? _menu;
    private static string? _parsedFrom;
    private static IReadOnlyList<ArsenalItem> _items = [];
    private static int _next;

    public static void Start(LaniakeaApp<Settings> menu, Settings settings)
    {
        _menu = menu;
        menu.Loaded += () => _next = Number(settings.CatalogAction);
    }

    /// <summary>All items the plugin listed, parsed again only when the text changed.</summary>
    public static IReadOnlyList<ArsenalItem> Items
    {
        get
        {
            var text = Live.Connected ? Live.Get("Catalog", "") : "";
            if (ReferenceEquals(text, _parsedFrom) || text == _parsedFrom) return _items;
            _parsedFrom = text;
            var list = new List<ArsenalItem>();
            foreach (var line in text.Split('\n', StringSplitOptions.RemoveEmptyEntries))
            {
                var p = line.Split('|');
                if (p.Length < 7 || p[0].Length != 1) continue;
                int.TryParse(p[3], out var level);
                int.TryParse(p[4], out var max);
                list.Add(new ArsenalItem(p[0][0], p[1], p[2], level, max, p[5] == "1", p[6] == "1"));
            }
            _items = list;
            return _items;
        }
    }

    public static void Send(string verb, ArsenalItem item)
    {
        if (_menu is null) return;
        if (!Live.Connected) { LaniakeaMenu.Notify(Lang.Pick("Bloodshed ist nicht verbunden.", "Bloodshed is not connected."), NoticeKind.Error); return; }
        var action = $"{Math.Max(_next, Number(_menu.Settings.CatalogAction)) + 1}:{verb}:{item.Kind}:{item.Id}";
        _next = Number(action);
        _menu.Set(s => s.CatalogAction = action);
    }

    private static int Number(string? action)
    {
        if (string.IsNullOrEmpty(action)) return 0;
        var colon = action.IndexOf(':');
        return int.TryParse(colon < 0 ? action : action[..colon], out var n) ? n : 0;
    }
}
