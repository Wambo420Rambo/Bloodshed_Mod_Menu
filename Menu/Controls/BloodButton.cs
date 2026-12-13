using System.Runtime.CompilerServices;
using BloodshedMenu.Look;
using Laniakea;
using Laniakea.Rendering;

namespace BloodshedMenu.Controls;

public enum Plate
{
    Plain,
    Success,
    Danger,
}

/// <summary>
/// A carved plate that splashes when pressed: <c>[BloodButton("ALLE TÖTEN", Plate = Plate.Danger)] public int KillAll</c>.
/// The int is a trigger: every press adds one, the setting goes over the bridge, and the plugin
/// runs the action when it sees the number go up (undo or reset lowers it and does nothing).
/// </summary>
public sealed class BloodButtonAttribute(string text, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    : ControlAttribute(line, file)
{
    public Plate Plate { get; set; }

    /// <summary>False for buttons that work without the game (sharing a code): no "not connected" warning.</summary>
    public bool NeedsGame { get; set; } = true;

    public override Control CreateControl(Type valueType)
    {
        RequireType(valueType, typeof(int));
        return new BloodButtonControl(text, Plate, NeedsGame);
    }
}

public sealed class BloodButtonControl(string text, Plate plate, bool needsGame = true) : Control<int>
{
    private long _splashAt;

    public override bool Wide => true;

    public override float Height(Theme theme) => theme.ButtonHeight + 6f;

    public override void Draw(ControlContext context, ref int value)
    {
        var (theme, painter) = (context.Theme, context.Painter);
        var box = context.Bounds with { Y = context.Bounds.Y + 3f, H = context.Bounds.H - 6f };
        if (context.Clicked(box, out var hovered))
        {
            value = value == int.MaxValue ? 1 : value + 1;
            _splashAt = Environment.TickCount64;
            if (needsGame && !Live.Connected) LaniakeaMenu.Notify(Lang.Pick("Bloodshed ist nicht verbunden. Starte zuerst das Spiel.", "Bloodshed is not connected. Start the game first."), NoticeKind.Error);
        }

        Paint(painter, theme, box, text, plate, Anim.Hover(context, hovered), (Environment.TickCount64 - _splashAt) / 450f);
    }

    /// <summary>The look alone. <paramref name="splash"/> runs from 0 (just pressed) past 1 (gone).</summary>
    public static void Paint(Painter painter, Theme theme, Rect box, string caption, Plate plate, float hover, float splash)
    {
        var (top, bottom, line) = plate switch
        {
            Plate.Danger => (Theme.Rgb(0xC42222), Theme.Rgb(0x7A1010), theme.Accent2),
            Plate.Success => (Theme.Rgb(0x4A6B22), Theme.Rgb(0x2A3D12), Theme.Rgb(0x9CCB4E)),
            _ => (Theme.Rgb(0x2A1414), Theme.Rgb(0x160A0A), Blood.Rim),
        };

        // A carved plate: notched corners, a darker lip underneath, lit a little from above.
        const float Notch = 7f, Lip = 3f;
        var lift = hover * 1f;
        var plateBox = new Rect(box.X, box.Y - lift, box.W, box.H - Lip);
        if (hover > 0.01f) Blood.Glow(painter, plateBox, line, hover * 1.2f);

        painter.ConvexFill(Notched(box with { Y = box.Y + Lip - lift }, Notch), Theme.Rgb(0x080303));
        var shape = Notched(plateBox, Notch);
        painter.ConvexFill(shape, bottom);
        var mid = plateBox.Y + plateBox.H * 0.55f;
        painter.ConvexFill([new(plateBox.X + Notch, plateBox.Y), new(plateBox.Right, plateBox.Y), new(plateBox.Right, mid), new(plateBox.X, mid), new(plateBox.X, plateBox.Y + Notch)], top);
        painter.ConvexFill(shape, Painter.WithAlpha(Blood.Bone, 0.07f * hover));
        painter.Polyline(shape, hover > 0.5f ? theme.Accent2 : line, 1.5f, closed: true);
        painter.Line(new System.Numerics.Vector2(plateBox.X + Notch + 2f, plateBox.Y + 2f), new System.Numerics.Vector2(plateBox.Right - 3f, plateBox.Y + 2f), Painter.WithAlpha(Blood.Bone, 0.18f), 1f);

        // Caption between two small runes.
        var width = Painter.Measure(TextStyle.Caption, caption).X;
        var c = plateBox.Center;
        painter.Text(TextStyle.Caption, plateBox, caption, Blood.Bone, Align.Center);
        var rune = plate == Plate.Plain ? theme.Accent2 : Blood.Bone;
        painter.Diamond(new System.Numerics.Vector2(c.X - width * 0.5f - 14f, c.Y), 3.5f, Painter.WithAlpha(rune, 0.85f));
        painter.Diamond(new System.Numerics.Vector2(c.X + width * 0.5f + 14f, c.Y), 3.5f, Painter.WithAlpha(rune, 0.85f));

        if (splash is >= 0f and < 1f)
        {
            // A short red burst from the middle: the "hit" every press gets.
            var fade = 1f - splash;
            for (var i = 0; i < 7; i++)
            {
                var angle = i * 0.9f + 0.4f;
                var reach = 10f + splash * (22f + i * 3f);
                var dot = c + new System.Numerics.Vector2(MathF.Cos(angle) * reach * 1.8f, MathF.Sin(angle) * reach * 0.6f);
                painter.CircleFill(dot, 2.5f * fade + 0.5f, Painter.WithAlpha(theme.Accent2, fade), 10);
            }
        }
    }

    private static System.Numerics.Vector2[] Notched(Rect r, float n) =>
    [
        new(r.X + n, r.Y), new(r.Right, r.Y), new(r.Right, r.Bottom - n),
        new(r.Right - n, r.Bottom), new(r.X, r.Bottom), new(r.X, r.Y + n),
    ];
}
