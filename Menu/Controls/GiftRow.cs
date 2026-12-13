using System.Numerics;
using System.Runtime.CompilerServices;
using BloodshedMenu.Look;
using Laniakea;
using Laniakea.Rendering;

namespace BloodshedMenu.Controls;

/// <summary>
/// One offering: an amount you can step or type, and its own "give" button.
/// <c>[GiftRow(1, 999)] public Vector2 GiftRevives = new(99, 0)</c>: X is the amount, Y counts the presses
/// of the row's button (the plugin adds X of that currency each time Y goes up). The section's big button
/// still gives every row at once.
/// </summary>
public sealed class GiftRowAttribute(int min, int max, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    : ControlAttribute(line, file)
{
    public override Control CreateControl(Type valueType)
    {
        RequireType(valueType, typeof(Vector2));
        return new GiftRowControl(min, max);
    }
}

public sealed class GiftRowControl(int min, int max) : Control<Vector2>
{
    private const float Step = 24f;
    private const float Tally = 76f;
    private const float Give = 30f;
    private readonly TextCache<int> _text = new(NumberEntry.Short);
    private readonly NumberEntry _entry = new();
    private long _givenAt;

    public override void Draw(ControlContext context, ref Vector2 value)
    {
        var (theme, painter, b) = (context.Theme, context.Painter, context.Bounds);
        var y = b.Center.Y - Step * 0.5f;
        var give = new Rect(b.Right - Give, y, Give, Step);
        var plus = new Rect(give.X - 8f - Step, y, Step, Step);
        var tally = new Rect(plus.X - 3f - Tally, y, Tally, Step);
        var minus = new Rect(tally.X - 3f - Step, y, Step, Step);

        var amount = (int)value.X;
        Counter.Draw(context, ref amount, min, max, minus, tally, plus, _entry, _text);
        value.X = amount;

        if (context.Clicked(give, out var hoverGive, "give"))
        {
            value.Y = value.Y >= 1_000_000f ? 1f : value.Y + 1f;
            _givenAt = Environment.TickCount64;
            if (!Live.Connected) LaniakeaMenu.Notify(Lang.Pick("Bloodshed ist nicht verbunden. Starte zuerst das Spiel.", "Bloodshed is not connected. Start the game first."), NoticeKind.Error);
        }

        // The give button: a small offering bowl with a drop falling in.
        var flash = Math.Clamp(1f - (Environment.TickCount64 - _givenAt) / 400f, 0f, 1f);
        painter.Fill(give, hoverGive || flash > 0f ? Painter.WithAlpha(theme.Accent, 0.6f + 0.4f * flash) : Blood.Well);
        painter.Border(give, hoverGive ? theme.Accent2 : Blood.Rim, 2f);
        var c = give.Center;
        Blood.Drop(painter, new Vector2(c.X, give.Y + 4f - flash * 2f), 3.2f, hoverGive ? Blood.Bone : theme.Accent2);
        painter.Fill(new Rect(c.X - 7f, give.Bottom - 7f, 14f, 3f), Blood.Bone);
    }

    public override void Sanitize(ref Vector2 value) => value = new Vector2(Math.Clamp(MathF.Round(value.X), min, max), MathF.Max(0f, MathF.Round(value.Y)));
}
