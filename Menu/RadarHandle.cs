using System.Numerics;
using BloodshedMenu.Codex;
using BloodshedMenu.Look;
using Laniakea;
using Laniakea.Rendering;

namespace BloodshedMenu;

/// <summary>
/// The radar, movable on the game itself: while the Codex is open the plugin hides its radar, so this draws
/// it in the same place and size over the game (Laniakea UI's OnDraw) and lets the user drag it anywhere
/// that isn't under the Codex window. Letting go keeps the spot in RadarPos, the same value the
/// "Radar-Position" placer on the Look page writes; the plugin then draws the real radar there once the Codex closes.
/// </summary>
public sealed class RadarHandle(Settings settings)
{
    private bool _dragging;
    private Vector2 _grab; // where in the radar it was picked up, so it doesn't jump to the cursor

    /// <summary>The running Codex, set right after it is created (OnDraw needs it to read Visible and save the spot).</summary>
    public LaniakeaApp<Settings>? Menu { get; set; }

    public void Draw(DrawContext draw)
    {
        if (Menu is not { Visible: true } menu || !settings.ShowRadar || !Live.Connected)
        {
            _dragging = false;
            return;
        }

        // The plugin works in the game's own pixels (Unity's Screen); the overlay sees the game as draw.Target.
        var area = draw.Target;
        var game = Live.GameScreen ?? area.Size;
        var scale = area.W / MathF.Max(1f, game.X);
        var r = Math.Clamp(settings.RadarSize, 80f, 400f) * 0.5f;

        // Same clamp as the plugin (Cheats/Radar.cs): the whole radar stays on the game's screen.
        Vector2 CentreOf(Vector2 pos) => area.Min + new Vector2(
            Math.Clamp(pos.X * game.X, r + 4f, MathF.Max(r + 4f, game.X - r - 4f)),
            Math.Clamp(pos.Y * game.Y, r + 4f, MathF.Max(r + 4f, game.Y - r - 4f))) * scale;

        var centre = CentreOf(settings.RadarPos);
        var radius = r * scale;
        var mouse = Mouse.Position;
        var hovered = Vector2.Distance(mouse, centre) <= radius && !CodexLayout.LastWindow.Contains(mouse);

        if (!_dragging && hovered && Mouse.Clicked())
        {
            _dragging = true;
            _grab = mouse - centre;
        }
        if (_dragging)
        {
            if (!Mouse.Down()) _dragging = false;
            else
            {
                var want = (mouse - _grab - area.Min) / scale;
                var pos = new Vector2(
                    MathF.Round(Math.Clamp(want.X / game.X, 0f, 1f), 3),
                    MathF.Round(Math.Clamp(want.Y / game.Y, 0f, 1f), 3));
                if (pos != settings.RadarPos) menu.Set(s => s.RadarPos = pos);
                centre = CentreOf(pos);
            }
        }

        // The radar as the plugin draws it: disc, rings, cross, the player in the middle.
        var painter = draw.Painter;
        var ink = settings.EspColor;
        var lit = _dragging || hovered;
        painter.CircleFill(centre, radius, Painter.WithAlpha(Theme.Rgb(0x120505), 0.8f), 64);
        painter.Circle(centre, radius, Painter.WithAlpha(ink, lit ? 1f : 0.8f), lit ? 2.5f : 1.5f, 64);
        painter.Circle(centre, radius * 0.66f, Painter.WithAlpha(ink, 0.3f), 1f, 48);
        painter.Circle(centre, radius * 0.33f, Painter.WithAlpha(ink, 0.3f), 1f, 32);
        painter.Line(centre - new Vector2(radius, 0f), centre + new Vector2(radius, 0f), Painter.WithAlpha(ink, 0.2f), 1f);
        painter.Line(centre - new Vector2(0f, radius), centre + new Vector2(0f, radius), Painter.WithAlpha(ink, 0.2f), 1f);
        painter.Fill(new Rect(centre.X - 1.5f, centre.Y - 6f, 3f, 10f), Blood.Bone);
        painter.Fill(new Rect(centre.X - 5f, centre.Y + 2f, 10f, 2f), Blood.Bone);

        var words = _dragging ? Lang.Pick("Loslassen zum Ablegen", "Let go to place it") : Lang.Pick("Radar ziehen", "Drag the radar");
        var below = centre.Y + radius + 18f < area.Bottom;
        draw.Text(new Vector2(centre.X, below ? centre.Y + radius + 4f : centre.Y - radius - 20f), words,
            lit ? Blood.Bone : Blood.Parchment, 0f, Align.Center);
    }
}
