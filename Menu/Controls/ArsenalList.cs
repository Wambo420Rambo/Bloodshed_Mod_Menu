using System.Numerics;
using System.Runtime.CompilerServices;
using BloodshedMenu.Look;
using Laniakea;
using Laniakea.Rendering;

namespace BloodshedMenu.Controls;

/// <summary>Which part of the catalog a list shows: W weapons, P passives, A active abilities, T weapon traits.</summary>
public readonly record struct ArsenalView(char Kind);

/// <summary>
/// One part of the Arsenal: what the game has of a kind, owned ones first, a page at a time. + adds the item
/// (or levels it up when owned), − removes it, HAND puts an owned weapon in your hand. A trait goes onto the
/// weapon in your hand. <c>[ArsenalList(8)] public ArsenalView Weapons => new('W')</c>.
/// </summary>
public sealed class ArsenalListAttribute(int rows, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    : ControlAttribute(line, file)
{
    public override Control CreateControl(Type valueType)
    {
        RequireType(valueType, typeof(ArsenalView));
        return new ArsenalListControl(Math.Max(3, rows));
    }
}

public sealed class ArsenalListControl(int rows) : Control<ArsenalView>
{
    private const float RowH = 30f;
    private const float PagerH = 30f;
    private int _page;
    private IReadOnlyList<ArsenalItem>? _source;
    private char _kind;
    private List<ArsenalItem> _shown = [];

    public override bool Wide => true;
    public override bool ReadOnly => true;
    public override bool Saved => false;

    public override float Height(Theme theme) => rows * RowH + PagerH;

    public override void Draw(ControlContext context, ref ArsenalView value)
    {
        var (theme, painter, b) = (context.Theme, context.Painter, context.Bounds);
        var items = Arsenal.Items;
        if (!ReferenceEquals(items, _source) || value.Kind != _kind)
        {
            _source = items;
            _kind = value.Kind;
            var kind = value.Kind;
            _shown = items.Where(i => i.Kind == kind)
                .OrderByDescending(i => i.Held).ThenByDescending(i => i.Owned).ThenBy(i => i.Name, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        if (_shown.Count == 0)
        {
            var box = new Rect(b.X, b.Y, b.W, rows * RowH);
            painter.Fill(box, Painter.WithAlpha(Blood.Night, 0.6f));
            painter.Border(box, Painter.WithAlpha(Blood.Rim, 0.6f), 0f, 1f);
            var why = !Live.Connected ? Lang.Pick("Wartet auf Bloodshed.", "Waiting for Bloodshed.")
                : !Live.InRun ? Lang.Pick("Starte einen Run, dann öffnet sich das Arsenal.", "Start a run to open the arsenal.")
                : Lang.Pick("Das Spiel lädt die Liste noch.", "The game is still loading the list.");
            painter.Text(TextStyle.Caption, box, why, Blood.Parchment, Align.Center);
            return;
        }

        var pages = (_shown.Count + rows - 1) / rows;
        _page = Math.Clamp(_page, 0, pages - 1);

        for (var row = 0; row < rows; row++)
        {
            var index = _page * rows + row;
            if (index >= _shown.Count) break;
            DrawRow(context, new Rect(b.X, b.Y + row * RowH, b.W, RowH), _shown[index]);
        }

        // Pager: ‹ 2 / 5 ›, and how many are owned.
        var pager = new Rect(b.X, b.Y + rows * RowH + 4f, b.W, PagerH - 6f);
        var prev = new Rect(pager.X, pager.Y, 30f, pager.H);
        var next = new Rect(pager.X + 30f + 64f, pager.Y, 30f, pager.H);
        if (Arrow(context, prev, left: true, enabled: _page > 0)) _page--;
        painter.Text(TextStyle.Caption, new Rect(prev.Right, pager.Y, 64f, pager.H), $"{_page + 1} / {pages}", Blood.Bone, Align.Center);
        if (Arrow(context, next, left: false, enabled: _page < pages - 1)) _page++;
        var owned = _shown.Count(i => i.Owned);
        var tally = value.Kind == 'T'
            ? Lang.Pick($"{owned} auf der Waffe · {_shown.Count} gesamt", $"{owned} on your weapon · {_shown.Count} in all")
            : Lang.Pick($"{owned} im Besitz · {_shown.Count} gesamt", $"{owned} owned · {_shown.Count} in all");
        painter.Text(TextStyle.Caption, new Rect(next.Right + 8f, pager.Y, pager.Right - next.Right - 8f, pager.H), tally, Blood.Parchment, Align.Right);
    }

    private static void DrawRow(ControlContext context, Rect line, ArsenalItem item)
    {
        var (theme, painter) = (context.Theme, context.Painter);
        if (item.Held)
        {
            painter.Fill(new Rect(line.X, line.Y + 2f, line.W, line.H - 4f), Painter.WithAlpha(theme.Accent, 0.18f));
            painter.Fill(new Rect(line.X, line.Y + 2f, 3f, line.H - 4f), theme.Accent2);
        }
        painter.Line(new Vector2(line.X, line.Bottom - 0.5f), new Vector2(line.Right, line.Bottom - 0.5f), Painter.WithAlpha(Blood.Rim, 0.5f), 1f);
        Blood.Rune(painter, new Vector2(line.X + 12f, line.Center.Y), 5f,
            item.Held ? Blood.Gold : item.Owned ? theme.Accent : Blood.Well, item.Owned ? theme.Accent2 : Blood.Rim);

        // Buttons from the right: HAND (owned weapons not in hand), −, +.
        var x = line.Right;
        var by = line.Y + 3f;
        var bh = line.H - 6f;
        if (item.Kind == 'W' && item.Owned && !item.Held)
        {
            x -= 58f;
            if (TextButton(context, new Rect(x, by, 58f, bh), Lang.Pick("HAND", "HOLD"), "hold" + item.Id)) Arsenal.Send("hold", item);
            x -= 4f;
        }
        if (item.Kind != 'T')
        {
            x -= 26f;
            if (item.Owned && SignButton(context, new Rect(x, by, 26f, bh), plus: false, "rm" + item.Id)) Arsenal.Send("remove", item);
            x -= 4f;
        }
        var canAdd = item.Kind == 'T' ? !item.Owned : !item.Owned || item.Level < item.Max || item.Max <= 0;
        x -= 26f;
        if (canAdd && SignButton(context, new Rect(x, by, 26f, bh), plus: true, "add" + item.Id)) Arsenal.Send("add", item);

        // Level, then the name in what is left.
        var levelW = 0f;
        if (item.Kind != 'T' && item.Owned)
        {
            var level = item.Max > 0 ? $"{item.Level}/{item.Max}" : $"{item.Level}";
            levelW = 44f;
            painter.Text(TextStyle.Caption, new Rect(x - levelW - 4f, line.Y, levelW, line.H), level,
                item.Max > 0 && item.Level >= item.Max ? Blood.Gold : theme.Accent2, Align.Right);
        }
        var nameBox = new Rect(line.X + 24f, line.Y, x - line.X - 24f - levelW - 8f, line.H);
        painter.PushClip(nameBox);
        painter.Text(TextStyle.Caption, nameBox, item.Name, item.Owned ? Blood.Bone : Blood.Parchment);
        painter.PopClip();
    }

    private static bool SignButton(ControlContext context, Rect box, bool plus, string part)
    {
        var clicked = context.Clicked(box, out var hovered, part);
        NumberEntry.Sign(context.Painter, context.Theme, box, plus, hovered);
        return clicked;
    }

    private static bool TextButton(ControlContext context, Rect box, string caption, string part)
    {
        var (theme, painter) = (context.Theme, context.Painter);
        var clicked = context.Clicked(box, out var hovered, part);
        painter.Fill(box, hovered ? Painter.WithAlpha(theme.Accent, 0.55f) : Blood.Well);
        painter.Border(box, hovered ? theme.Accent2 : Blood.Rim, 1.5f);
        painter.Text(TextStyle.Caption, box, caption, Blood.Bone, Align.Center);
        return clicked;
    }

    private static bool Arrow(ControlContext context, Rect box, bool left, bool enabled)
    {
        var (theme, painter) = (context.Theme, context.Painter);
        var clicked = context.Clicked(box, out var hovered, left ? "prev" : "next");
        hovered &= enabled;
        painter.Fill(box, hovered ? theme.Surface3 : Blood.Well);
        painter.Border(box, hovered ? theme.AccentLine : Blood.Rim, 1.5f);
        var c = box.Center;
        var d = left ? -1f : 1f;
        Vector2[] tip = [c + new Vector2(-3f * d, -6f), c + new Vector2(4f * d, 0f), c + new Vector2(-3f * d, 6f)];
        painter.Polyline(tip, enabled ? (hovered ? theme.Accent2 : Blood.Bone) : Blood.Ash, 2f, closed: false);
        return clicked && enabled;
    }
}
