using System.Runtime.CompilerServices;
using BloodshedMenu.Look;
using Laniakea;
using Laniakea.Rendering;

namespace BloodshedMenu.Controls;

/// <summary>
/// A live line of text on the right of a row, with an optional lamp:
/// <c>[BloodStatus(Lamp = true)] public string Connection => Live.Connected ? "VERBUNDEN" : "WARTET"</c>.
/// A text that starts with "!" is drawn in the warning colour (the "!" is not shown).
/// </summary>
public sealed class BloodStatusAttribute([CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    : ControlAttribute(line, file)
{
    public bool Lamp { get; set; }

    public override Control CreateControl(Type valueType)
    {
        RequireType(valueType, typeof(string));
        return new BloodStatusControl(Lamp);
    }
}

public sealed class BloodStatusControl(bool lamp) : Control<string>
{
    public override bool Saved => false;
    public override bool ReadOnly => true;

    public override void Draw(ControlContext context, ref string value)
    {
        var (theme, painter, b) = (context.Theme, context.Painter, context.Bounds);
        var text = value ?? "";
        var warn = text.StartsWith('!');
        if (warn) text = text[1..];
        var colour = warn ? theme.Accent2 : theme.Ink;
        painter.Text(TextStyle.Caption, b, text, colour, Align.Right);
        if (!lamp) return;

        var width = Painter.Measure(TextStyle.Caption, text).X;
        var dot = new Rect(b.Right - width - 16f, b.Center.Y - 4f, 8f, 8f);
        var on = warn ? theme.Accent2 : theme.Mint;
        Blood.Glow(painter, dot, on, 1f, 0f);
        painter.Fill(dot, on);
    }
}
