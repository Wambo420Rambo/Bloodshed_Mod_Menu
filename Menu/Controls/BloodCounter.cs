using System.Runtime.CompilerServices;
using Laniakea;
using Laniakea.Rendering;

namespace BloodshedMenu.Controls;

/// <summary>
/// A red tally with minus and plus: <c>[BloodCounter(1, 999)] public int Revives = 99</c>.
/// Shift steps by ten; click the tally to type a number.
/// </summary>
public sealed class BloodCounterAttribute(int min, int max, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    : ControlAttribute(line, file)
{
    /// <summary>Zero-padded digits ("099"); 0 writes big numbers short ("100K", "1.5M").</summary>
    public int Digits { get; set; } = 3;

    public override Control CreateControl(Type valueType)
    {
        RequireType(valueType, typeof(int));
        if (max < min) throw new NotSupportedException("max must be at least min");
        return new BloodCounterControl(min, max, Digits);
    }
}

public sealed class BloodCounterControl(int min, int max, int digits) : Control<int>
{
    private const float Step = 26f;
    private const float Tally = 84f;
    private readonly TextCache<int> _text = new(v => digits > 0 ? v.ToString(new string('0', digits)) : NumberEntry.Short(v));
    private readonly NumberEntry _entry = new();

    public override void Draw(ControlContext context, ref int value)
    {
        var (theme, painter, b) = (context.Theme, context.Painter, context.Bounds);
        var y = b.Center.Y - Step * 0.5f;
        var plus = new Rect(b.Right - Step, y, Step, Step);
        var tally = new Rect(plus.X - 4f - Tally, y, Tally, Step);
        var minus = new Rect(tally.X - 4f - Step, y, Step, Step);

        Counter.Draw(context, ref value, min, max, minus, tally, plus, _entry, _text);
    }

    public override void Sanitize(ref int value) => value = Math.Clamp(value, min, max);
}

/// <summary>The minus / tally / plus row, shared by the counter and the offering row.</summary>
internal static class Counter
{
    public static void Draw(ControlContext context, ref int value, int min, int max, Rect minus, Rect tally, Rect plus,
        NumberEntry entry, TextCache<int> text)
    {
        var (theme, painter) = (context.Theme, context.Painter);
        var stride = context.IsKeyDown(Key.Shift) ? 10 : 1;

        if (context.Clicked(minus, out var hoverMinus, "minus")) value = Math.Max(min, value - stride);
        if (context.Clicked(plus, out var hoverPlus, "plus")) value = Math.Min(max, value + stride);
        if (entry.Update(context, tally, "tally", max.ToString().Length) is { } typed) value = Math.Clamp(typed, min, max);
        var hoverTally = tally.Contains(context.Mouse);

        NumberEntry.Sign(painter, theme, minus, false, hoverMinus);
        NumberEntry.Sign(painter, theme, plus, true, hoverPlus);
        NumberEntry.PaintTally(painter, theme, tally, entry.Editing ? entry.Shown : text.Get(value), entry.Editing, hoverTally);
    }
}
