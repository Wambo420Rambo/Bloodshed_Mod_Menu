using System.Numerics;
using System.Runtime.CompilerServices;
using BloodshedMenu.Look;
using Laniakea;
using Laniakea.Rendering;

namespace BloodshedMenu.Controls;

/// <summary>
/// The game screen in small with the radar on it at its real size: drag it where you want it.
/// The value is the radar's centre as a share of the screen (0–1); the plugin keeps it fully on screen.
/// <c>[RadarPlacer] public Vector2 RadarPos = new(0.9f, 0.18f)</c>.
/// </summary>
public sealed class RadarPlacerAttribute([CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    : ControlAttribute(line, file)
{
    public override Control CreateControl(Type valueType)
    {
        RequireType(valueType, typeof(Vector2));
        return new RadarPlacerControl();
    }
}

public sealed class RadarPlacerControl : Control<Vector2>
{
    private const float FrameHeight = 140f;
    private const float CaptionHeight = 20f;

    public override bool Wide => true;

    public override float Height(Theme theme) => FrameHeight + CaptionHeight + 6f;

    public override void Draw(ControlContext context, ref Vector2 value)
    {
        var (theme, painter, b) = (context.Theme, context.Painter, context.Bounds);
        var screen = Live.GameScreen ?? Painter.ScreenSize;
        if (screen.X < 320f || screen.Y < 200f) screen = new Vector2(1920f, 1080f);

        var width = MathF.Min(b.W, FrameHeight * screen.X / screen.Y);
        var frame = new Rect(b.X + (b.W - width) * 0.5f, b.Y + 2f, width, FrameHeight);
        var scale = frame.W / screen.X;
        var size = App.Settings?.RadarSize ?? 180f;
        var r = size * 0.5f * scale;

        var dragging = context.Held(frame, out var hovered);
        if (dragging)
        {
            var x = (context.Mouse.X - frame.X) / frame.W;
            var y = (context.Mouse.Y - frame.Y) / frame.H;
            value = new Vector2(MathF.Round(Math.Clamp(x, 0f, 1f), 3), MathF.Round(Math.Clamp(y, 0f, 1f), 3));
        }

        // Same clamp as the plugin: the whole radar stays on screen.
        var centre = new Vector2(
            Math.Clamp(frame.X + value.X * frame.W, frame.X + r + 1f, frame.Right - r - 1f),
            Math.Clamp(frame.Y + value.Y * frame.H, frame.Y + r + 1f, frame.Bottom - r - 1f));

        painter.PushClip(frame);
        painter.GradientFill(frame, Theme.Rgb(0x0E0606), Theme.Rgb(0x0E0606), Theme.Rgb(0x220C0A), Theme.Rgb(0x220C0A));
        // A thirds grid to aim by, and the crosshair in the middle.
        for (var k = 1; k < 3; k++)
        {
            painter.Line(new Vector2(frame.X + frame.W * k / 3f, frame.Y), new Vector2(frame.X + frame.W * k / 3f, frame.Bottom), Painter.WithAlpha(Blood.Rim, 0.35f), 1f);
            painter.Line(new Vector2(frame.X, frame.Y + frame.H * k / 3f), new Vector2(frame.Right, frame.Y + frame.H * k / 3f), Painter.WithAlpha(Blood.Rim, 0.35f), 1f);
        }
        var mid = frame.Center;
        painter.Line(mid - new Vector2(4f, 0f), mid + new Vector2(4f, 0f), Blood.Parchment, 1f);
        painter.Line(mid - new Vector2(0f, 4f), mid + new Vector2(0f, 4f), Blood.Parchment, 1f);

        // The radar as the plugin draws it: disc, rings, cross, a few dots.
        var ink = App.Settings?.EspColor ?? theme.Accent;
        painter.CircleFill(centre, r, Painter.WithAlpha(Theme.Rgb(0x120505), 0.85f), 48);
        painter.Circle(centre, r, Painter.WithAlpha(ink, dragging || hovered ? 1f : 0.8f), dragging ? 2f : 1.5f, 48);
        painter.Circle(centre, r * 0.66f, Painter.WithAlpha(ink, 0.3f), 1f, 40);
        painter.Circle(centre, r * 0.33f, Painter.WithAlpha(ink, 0.3f), 1f, 32);
        painter.Line(centre - new Vector2(r, 0f), centre + new Vector2(r, 0f), Painter.WithAlpha(ink, 0.2f), 1f);
        painter.Line(centre - new Vector2(0f, r), centre + new Vector2(0f, r), Painter.WithAlpha(ink, 0.2f), 1f);
        painter.CircleFill(centre + new Vector2(r * 0.35f, -r * 0.4f), 1.8f, ink, 8);
        painter.CircleFill(centre + new Vector2(-r * 0.5f, r * 0.2f), 1.8f, ink, 8);
        painter.CircleFill(centre + new Vector2(r * 0.1f, r * 0.6f), 2.4f, Blood.Gold, 8);
        painter.Fill(new Rect(centre.X - 1f, centre.Y - 3f, 2f, 6f), Blood.Bone);
        painter.PopClip();
        painter.Border(frame, hovered || dragging ? theme.AccentLine : Blood.Rim, 0f, 1.5f);

        var words = Lang.Pick($"Radar ziehen, um es zu platzieren · {value.X * 100f:0} % / {value.Y * 100f:0} %",
            $"Drag the radar to place it · {value.X * 100f:0} % / {value.Y * 100f:0} %");
        painter.Text(TextStyle.Caption, new Rect(b.X, frame.Bottom + 3f, b.W, CaptionHeight), words, theme.Ink3, Align.Center);
    }

    public override void Sanitize(ref Vector2 value) =>
        value = new Vector2(float.IsFinite(value.X) ? Math.Clamp(value.X, 0f, 1f) : 0.9f, float.IsFinite(value.Y) ? Math.Clamp(value.Y, 0f, 1f) : 0.18f);
}
