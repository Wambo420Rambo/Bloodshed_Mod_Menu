using System.Diagnostics;
using System.Numerics;
using BloodshedMenu.Controls;
using BloodshedMenu.Look;
using Laniakea;
using Laniakea.Rendering;

namespace BloodshedMenu.Codex;

/// <summary>
/// The whole window, handed to <see cref="LaniakeaOptions.DrawLayout"/>: the night sky, the stone bar, the ritual
/// circle that opens the chapters, the hunter's card and the open book that Laniakea UI fills with the page.
/// Saving, undo, scrolling and the controls stay Laniakea UI's: only the frame around them is drawn here.
/// </summary>
public sealed class CodexLayout(Settings settings)
{
    // Window 1240 × 720 (BloodTheme). Everything below is measured from its top left corner.
    private const float BarHeight = 56f;
    private const float BookX = 368f, BookY = 76f, BookW = 848f, BookH = 620f;
    private const float SpineW = 20f;
    private const float LeafW = (BookW - SpineW) / 2f;
    private const float PageInset = 28f;
    private const float HeaderH = 78f;
    private const float CircleY = 268f, CircleR = 118f, NodeR = 15f;
    private const float TurnSeconds = 0.55f;

    private static readonly Vector4 Leather = Theme.Rgb(0x2A1010);
    private static readonly Vector4 LeafPaper = Theme.Rgb(0x1D0F0D);

    private readonly Stopwatch _clock = Stopwatch.StartNew();
    private string? _shownPage;
    private float _turnStart = -10f;
    private bool _turnForward = true;

    private float Now => (float)_clock.Elapsed.TotalSeconds;

    /// <summary>Where the window was last frame, in overlay pixels: the radar handle doesn't take clicks under it.</summary>
    public static Rect LastWindow { get; private set; }

    public void Draw(MenuShell shell)
    {
        var (theme, painter, window) = (shell.Theme, shell.Painter, shell.Area);
        LastWindow = shell.Window;
        var chapter = Chapters.Of(shell.Page.Name);
        NoticePageTurn(shell.Page.Name);

        DrawNight(painter, theme, window);
        DrawCircle(shell, painter, theme, window, chapter);
        DrawHunter(painter, theme, new Rect(window.X + 20f, window.Y + 452f, 304f, 244f));

        var book = new Rect(window.X + BookX, window.Y + BookY, BookW, BookH);
        DrawBook(painter, theme, book, chapter);
        shell.DrawPage(new Rect(book.X + PageInset, book.Y + HeaderH, BookW - PageInset * 2f, BookH - HeaderH - 10f));
        DrawLeaf(painter, theme, book);

        DrawBar(shell, painter, theme, window);
        painter.Border(window, Blood.Rim, theme.WindowRadius, 1.2f);
    }

    // ── Night ──────────────────────────────────────────────────────────────────

    private void DrawNight(Painter painter, Theme theme, Rect window)
    {
        painter.GradientFill(window, Blood.Night, Blood.Night, Theme.Rgb(0x1A0606), Theme.Rgb(0x1A0606));

        if (settings.BloodMoon)
        {
            // The moon sits behind the ritual circle, so the circle reads as drawn across it.
            var centre = new Vector2(window.X + 172f, window.Y + CircleY);
            var pulse = settings.Motion ? 0.5f + 0.5f * MathF.Sin(Now * 0.8f) : 0.5f;
            for (var i = 5; i >= 1; i--)
                painter.CircleFill(centre, 132f + i * 10f, Painter.WithAlpha(theme.Accent, 0.025f + 0.012f * pulse), 64);
            painter.CircleFill(centre, 132f, Theme.Rgb(0x3A0B0A, 0.85f), 64);
            painter.CircleFill(centre + new Vector2(-34f, -28f), 30f, Theme.Rgb(0x2C0807, 0.8f), 32);
            painter.CircleFill(centre + new Vector2(40f, 36f), 20f, Theme.Rgb(0x2C0807, 0.8f), 32);
        }

        // Cathedral silhouettes along the bottom: towers, spires and a nave, all straight-edged.
        var ground = window.Bottom;
        var shade = Theme.Rgb(0x050202);
        float[] towers = [0, 60, 34, 120, 70, 90, 150, 140, 230, 74, 300, 104, 940, 96, 1010, 150, 1090, 80, 1160, 118];
        for (var i = 0; i < towers.Length; i += 2)
        {
            var x = window.X + towers[i];
            var h = towers[i + 1];
            painter.Fill(new Rect(x, ground - h, 44f, h), shade);
            painter.ConvexFill([new(x - 4f, ground - h), new(x + 22f, ground - h - 46f), new(x + 48f, ground - h)], shade);
        }
        painter.Fill(new Rect(window.X, ground - 28f, window.W, 28f), shade);
    }

    // ── Stone bar ──────────────────────────────────────────────────────────────

    private static void DrawBar(MenuShell shell, Painter painter, Theme theme, Rect window)
    {
        var bar = new Rect(window.X, window.Y, window.W, BarHeight);
        painter.Fill(bar, Blood.Stone);
        Blood.Drips(painter, new Rect(bar.X, bar.Bottom - 2f, bar.W, 2f), theme.Accent, 666);

        Blood.Skull(painter, new Rect(bar.X + 20f, bar.Y + 14f, 26f, 26f), Blood.Bone, Live.Connected ? theme.Accent2 : Blood.Stone);
        painter.Text(TextStyle.Title, new Rect(bar.X + 58f, bar.Y + 6f, 240f, 30f), "BLOODSHED", Blood.Bone);
        painter.Text(TextStyle.Caption, new Rect(bar.X + 60f, bar.Y + 34f, 240f, 16f), "Codex des Kults", Blood.Parchment);

        // Credits between the title and the run clock; both parts open their GitHub page.
        var creditX = bar.X + 250f;
        var creditY = bar.Y + BarHeight / 2f - 9f;
        creditX = BarLink(shell, painter, theme, creditX, creditY, "Powered by Laniakea Framework", "credit-laniakea", LaniakeaUrl);
        painter.Text(TextStyle.Caption, new Rect(creditX + 6f, creditY, 10f, 18f), "|", Blood.Ash);
        BarLink(shell, painter, theme, creditX + 20f, creditY, "Made by Wambo420Rambo", "credit-author", AuthorUrl);

        // The run clock above the spine.
        var clock = Live.InRun ? Live.Clock : "--:--";
        var spine = window.X + BookX + BookW / 2f;
        painter.Text(TextStyle.Title, new Rect(spine - 80f, bar.Y + 10f, 160f, 34f), clock, Live.InRun ? Blood.Bone : Blood.Ash, Align.Center);

        // Connection lamp and the close button.
        var close = new Rect(bar.Right - 50f, bar.Y + 12f, 32f, 32f);
        var lamp = Live.Connected ? Blood.Venom : Blood.Fire;
        var word = Live.Connected ? (Live.InRun ? "IM RUN" : "VERBUNDEN") : "WARTET AUF DAS SPIEL";
        var wordWidth = Painter.Measure(TextStyle.Caption, word).X;
        var wordX = close.X - 18f - wordWidth;
        painter.Text(TextStyle.Caption, new Rect(wordX, bar.Y, wordWidth + 2f, BarHeight), word, Blood.Bone);
        painter.Fill(new Rect(wordX - 18f, bar.Y + BarHeight / 2f - 4f, 8f, 8f), lamp);
        Blood.Glow(painter, new Rect(wordX - 18f, bar.Y + BarHeight / 2f - 4f, 8f, 8f), lamp, 1.4f, 0f);

        var clicked = shell.Clicked(close, "codex-close", out var hovered);
        painter.Fill(close, hovered ? theme.Accent : Blood.Well);
        painter.Border(close, hovered ? theme.Accent2 : Blood.Rim, 0f, 1f);
        var c = close.Center;
        var x = hovered ? Blood.Bone : Blood.Parchment;
        painter.Line(c + new Vector2(-7f, -7f), c + new Vector2(7f, 7f), x, 2.4f);
        painter.Line(c + new Vector2(7f, -7f), c + new Vector2(-7f, 7f), x, 2.4f);
        if (clicked) shell.Hide();
    }

    private const string LaniakeaUrl = "https://github.com/Wambo420Rambo/Laniakea_Framework";
    private const string AuthorUrl = "https://github.com/Wambo420Rambo";

    /// <summary>A caption link in the stone bar, underlined on hover; returns its right edge.</summary>
    private static float BarLink(MenuShell shell, Painter painter, Theme theme, float x, float y, string label, string id, string url)
    {
        var width = Painter.Measure(TextStyle.Caption, label).X + 2f;
        var link = new Rect(x, y, width, 18f);
        var clicked = shell.Clicked(link, id, out var hovered);
        painter.Text(TextStyle.Caption, link, label, hovered ? theme.Accent2 : Blood.Parchment);
        if (hovered) painter.Fill(new Rect(link.X, link.Bottom - 1f, width - 2f, 1f), theme.Accent2);
        if (clicked)
        {
            try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
            catch (Exception) { /* no browser: nothing to do */ }
        }
        return link.Right;
    }

    // ── Ritual circle ──────────────────────────────────────────────────────────

    private void DrawCircle(MenuShell shell, Painter painter, Theme theme, Rect window, Chapter open)
    {
        var centre = new Vector2(window.X + 172f, window.Y + CircleY);
        var turn = settings.Motion ? Now * 0.06f : 0f;

        painter.Circle(centre, CircleR + 8f, Blood.Rim, 1f, 96);
        painter.Circle(centre, CircleR, theme.Accent, 2f, 96);
        painter.Circle(centre, CircleR - 26f, Blood.Rim, 1f, 96);

        // Small runes riding the outer ring.
        for (var i = 0; i < 24; i++)
        {
            var a = turn + i * MathF.Tau / 24f;
            var p = centre + new Vector2(MathF.Cos(a), MathF.Sin(a)) * (CircleR + 4f);
            painter.Diamond(p, 2f, Painter.WithAlpha(theme.Accent2, i % 2 == 0 ? 0.7f : 0.3f));
        }

        var count = Chapters.Circle.Length;
        var nodes = new Vector2[count];
        for (var i = 0; i < count; i++)
        {
            var a = -MathF.PI / 2f + i * MathF.Tau / count;
            nodes[i] = centre + new Vector2(MathF.Cos(a), MathF.Sin(a)) * CircleR;
        }

        // The hexagram: two triangles through every second node.
        for (var i = 0; i < count; i++)
            painter.Line(nodes[i], nodes[(i + 2) % count], Painter.WithAlpha(theme.Accent, 0.55f), 1.2f);

        for (var i = 0; i < count; i++)
        {
            var chapter = Chapters.Circle[i];
            var page = Find(shell, chapter.Page);
            var hit = new Rect(nodes[i].X - NodeR - 6f, nodes[i].Y - NodeR - 6f, (NodeR + 6f) * 2f, (NodeR + 6f) * 2f);
            var hovered = false;
            if (page is not null && shell.Clicked(hit, "codex-node-" + chapter.Page, out hovered) && page != shell.Page)
                shell.Open(page);

            var lit = chapter.Page == open.Page;
            if (lit) Blood.Glow(painter, hit.Inset(4f), theme.Accent2, 2f, NodeR);
            Blood.Rune(painter, nodes[i], NodeR, lit ? theme.Accent : hovered ? Blood.Rail : Blood.Well, lit ? theme.Accent2 : hovered ? theme.Accent : Blood.Rim);
            painter.Text(TextStyle.Caption, new Rect(nodes[i].X - 20f, nodes[i].Y - 9f, 40f, 18f), chapter.Numeral, lit ? Blood.Bone : Blood.Parchment, Align.Center);

            // The chapter's name just outside the circle.
            var outward = Vector2.Normalize(nodes[i] - centre);
            var at = centre + outward * (CircleR + 34f);
            painter.Text(TextStyle.Caption, new Rect(at.X - 50f, at.Y - 9f, 100f, 18f), chapter.Rune, lit ? Blood.Bone : hovered ? Blood.Parchment : Blood.Ash, Align.Center);
        }

        // The heart of the circle: a skull whose eyes burn while the game is connected, and the open chapter.
        var eyes = Live.Connected ? theme.Accent2 : Blood.Stone;
        Blood.Skull(painter, new Rect(centre.X - 24f, centre.Y - 34f, 48f, 48f), Blood.Bone, eyes);
        painter.Text(TextStyle.Caption, new Rect(centre.X - 60f, centre.Y + 18f, 120f, 18f), Lang.Pick("KAPITEL ", "CHAPTER ") + open.Numeral, Blood.Parchment, Align.Center);
    }

    private static MenuPage? Find(MenuShell shell, string name)
    {
        foreach (var page in shell.Pages)
            if (string.Equals(page.Name, name, StringComparison.OrdinalIgnoreCase)) return page;
        return null;
    }

    // ── Hunter card ────────────────────────────────────────────────────────────

    private static void DrawHunter(Painter painter, Theme theme, Rect card)
    {
        Blood.Panel(painter, card, Theme.Rgb(0x120808, 0.94f), Blood.Rim);
        var x = card.X + 18f;
        var w = card.W - 36f;

        painter.Text(TextStyle.Body, new Rect(x, card.Y + 12f, w, 22f), "DER JÄGER", Blood.Bone);
        var level = Live.Connected ? $"Level {Live.Level}" : Lang.Pick("kein Spiel", "no game");
        painter.Text(TextStyle.Caption, new Rect(x, card.Y + 12f, w, 22f), level, Blood.Parchment, Align.Right);

        painter.Text(TextStyle.Caption, new Rect(x, card.Y + 44f, w, 16f), "Leben", Blood.Parchment);
        painter.Text(TextStyle.Caption, new Rect(x, card.Y + 44f, w, 16f), $"{Live.Hp:0} / {Live.MaxHp:0}", Blood.Bone, Align.Right);
        BloodMeterControl.Paint(painter, theme, new Rect(x, card.Y + 64f, w, 14f), Live.Connected ? Live.Hp / Live.MaxHp : 0f, MeterKind.Health);

        painter.Text(TextStyle.Caption, new Rect(x, card.Y + 90f, w, 16f), "Erfahrung", Blood.Parchment);
        painter.Text(TextStyle.Caption, new Rect(x, card.Y + 90f, w, 16f), $"{Live.XpPercent:0} %", Blood.Bone, Align.Right);
        BloodMeterControl.Paint(painter, theme, new Rect(x, card.Y + 110f, w, 14f), Live.XpPercent / 100f, MeterKind.Experience);

        painter.Line(new Vector2(x, card.Y + 142f), new Vector2(x + w, card.Y + 142f), Blood.Rim, 1f);

        (string Name, string Value)[] stats =
        [
            ("Kills", Live.Kills.ToString()),
            ("Gold", Live.Gold.ToString("N0")),
            ("Revives", Live.Revives.ToString()),
        ];
        var cell = w / stats.Length;
        for (var i = 0; i < stats.Length; i++)
        {
            var box = new Rect(x + i * cell, card.Y + 154f, cell, 70f);
            painter.Text(TextStyle.Title, new Rect(box.X, box.Y, box.W, 36f), stats[i].Value, Blood.Bone, Align.Center);
            painter.Text(TextStyle.Caption, new Rect(box.X, box.Y + 40f, box.W, 18f), stats[i].Name, Blood.Parchment, Align.Center);
        }
    }

    // ── Book ───────────────────────────────────────────────────────────────────

    private static void DrawBook(Painter painter, Theme theme, Rect book, Chapter chapter)
    {
        // Shadow, leather cover, then the two leaves and the spine.
        painter.Fill(book.Offset(10f, 12f).Inset(-6f), Theme.Rgb(0x000000, 0.55f), 6f);
        painter.Fill(book.Inset(-10f), Leather, 4f);
        painter.Border(book.Inset(-10f), Blood.Rim, 4f, 1.2f);

        var left = new Rect(book.X, book.Y, LeafW, book.H);
        var right = new Rect(book.X + LeafW + SpineW, book.Y, LeafW, book.H);
        painter.Fill(left, Blood.Page);
        painter.Fill(right, Blood.Page);
        var dark = Theme.Rgb(0x000000, 0.45f);
        var clear = Theme.Rgb(0x000000, 0f);
        painter.GradientFill(new Rect(left.Right - 60f, left.Y, 60f, left.H), clear, dark, dark, clear);
        painter.GradientFill(new Rect(right.X, right.Y, 60f, right.H), dark, clear, clear, dark);
        painter.Border(left, Blood.Rim, 0f, 1f);
        painter.Border(right, Blood.Rim, 0f, 1f);

        var spine = new Rect(left.Right, book.Y, SpineW, book.H);
        var mid = Theme.Rgb(0x2A1410);
        painter.GradientFill(spine with { W = SpineW / 2f }, Theme.Rgb(0x050202), mid, mid, Theme.Rgb(0x050202));
        painter.GradientFill(new Rect(spine.X + SpineW / 2f, spine.Y, SpineW / 2f, spine.H), mid, Theme.Rgb(0x050202), Theme.Rgb(0x050202), mid);

        // Ribbon bookmark hanging from the top of the right page.
        var rx = right.Right - 62f;
        painter.ConvexFill([new(rx, right.Y), new(rx + 26f, right.Y), new(rx + 26f, right.Y + 96f), new(rx + 13f, right.Y + 84f), new(rx, right.Y + 96f)], theme.Accent);

        // Chapter header: number and title on the left page, the motto on the right one.
        var lx = left.X + PageInset;
        painter.Text(TextStyle.Caption, new Rect(lx, left.Y + 14f, 200f, 18f), Lang.Pick("Kapitel ", "Chapter ") + chapter.Numeral, Blood.Parchment);
        painter.Text(TextStyle.Title, new Rect(lx, left.Y + 32f, LeafW - PageInset * 2f, 36f), chapter.Rune, Blood.Bone);
        painter.Text(TextStyle.Body, new Rect(right.X + PageInset, right.Y + 22f, LeafW - PageInset * 2f - 70f, 40f), chapter.Quote, Blood.Parchment);
        painter.Line(new Vector2(lx, left.Y + HeaderH - 6f), new Vector2(left.Right - PageInset, left.Y + HeaderH - 6f), Blood.Rim, 1f);
        painter.Line(new Vector2(right.X + PageInset, right.Y + HeaderH - 6f), new Vector2(right.Right - PageInset - 70f, right.Y + HeaderH - 6f), Blood.Rim, 1f);

        // Page numbers.
        var n = chapter.FirstPageNumber;
        painter.Text(TextStyle.Caption, new Rect(left.X, left.Bottom - 26f, LeafW, 18f), $"· {n} ·", Blood.Parchment, Align.Center);
        painter.Text(TextStyle.Caption, new Rect(right.X, right.Bottom - 26f, LeafW - PageInset, 18f), $"· {n + 1} ·", Blood.Parchment, Align.Right);
    }

    // ── Page turn ──────────────────────────────────────────────────────────────

    private void NoticePageTurn(string page)
    {
        if (_shownPage is null) { _shownPage = page; return; }
        if (page == _shownPage) return;
        _turnForward = Chapters.Order(page) >= Chapters.Order(_shownPage);
        _shownPage = page;
        if (settings.PageTurn && settings.Motion) _turnStart = Now;
    }

    /// <summary>
    /// A blank leaf swinging over the spine: it lifts off one page, stands up (thinnest) at the spine and lays down on
    /// the other. It is drawn over the new page, so the new chapter shows from under it as it turns.
    /// </summary>
    private void DrawLeaf(Painter painter, Theme theme, Rect book)
    {
        var p = (Now - _turnStart) / TurnSeconds;
        if (p is < 0f or >= 1f) return;

        var eased = p * p * (3f - 2f * p);
        var hinge = book.X + LeafW + SpineW / 2f;
        var reach = (LeafW + SpineW / 2f) * MathF.Cos(MathF.PI * eased);
        var edge = hinge + (_turnForward ? reach : -reach);
        var lift = MathF.Sin(MathF.PI * eased) * 22f;

        Vector2[] leaf =
        [
            new(hinge, book.Y), new(edge, book.Y - lift), new(edge, book.Bottom + lift), new(hinge, book.Bottom),
        ];
        // Order the corners so the shape stays convex whichever side the free edge is on.
        if (edge < hinge) Array.Reverse(leaf);

        var light = 0.55f + 0.45f * MathF.Abs(MathF.Cos(MathF.PI * eased));
        painter.ConvexFill(leaf, new Vector4(LeafPaper.X * light, LeafPaper.Y * light, LeafPaper.Z * light, 1f));
        painter.Polyline(leaf, Blood.Rim, 1f, closed: true);
        painter.Line(new Vector2(edge, book.Y - lift), new Vector2(edge, book.Bottom + lift), Painter.WithAlpha(theme.Accent, 0.6f), 2f);
    }
}
