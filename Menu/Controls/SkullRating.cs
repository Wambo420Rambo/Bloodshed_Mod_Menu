using System.Runtime.CompilerServices;
using BloodshedMenu.Look;
using Laniakea;
using Laniakea.Rendering;

namespace BloodshedMenu.Controls;

/// <summary>
/// Five skulls for a level from 0 to 5: <c>[SkullRating(Words = ["×1", "×2", …])] public int DamageLevel = 1</c>.
/// Click a skull to set it, click the lit last one again to go one down.
/// </summary>
public sealed class SkullRatingAttribute([CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    : ControlAttribute(line, file)
{
    /// <summary>The text beside the skulls for 0 to 5; empty shows the number.</summary>
    public string[] Words { get; set; } = [];

    public override Control CreateControl(Type valueType)
    {
        RequireType(valueType, typeof(int));
        if (Words.Length is not (0 or 6)) throw new NotSupportedException("Words needs six entries, for 0 to 5");
        return new SkullRatingControl(Words);
    }
}

public sealed class SkullRatingControl(string[] words) : Control<int>
{
    public const int Max = 5;
    private const float Size = 20f;
    private const float Gap = 4f;
    private const float WordWidth = 52f;

    public override void Draw(ControlContext context, ref int value)
    {
        var (theme, painter, b) = (context.Theme, context.Painter, context.Bounds);
        var x = b.Right - WordWidth - Max * (Size + Gap);
        var y = b.Center.Y - Size * 0.5f;
        var hovered = -1;

        for (var i = 0; i < Max; i++)
        {
            var box = new Rect(x + i * (Size + Gap), y, Size, Size);
            if (context.Clicked(box.Inset(-2f), out var over, "s" + i))
                value = value == i + 1 ? i : i + 1;
            if (over) hovered = i;
        }

        for (var i = 0; i < Max; i++)
        {
            var box = new Rect(x + i * (Size + Gap), y, Size, Size);
            var lit = i < value;
            var preview = hovered >= 0 && i <= hovered && !lit;
            var bone = lit ? theme.Accent2 : preview ? Painter.WithAlpha(theme.Accent2, 0.4f) : Theme.Rgb(0x3A2020);
            Blood.Skull(painter, box, bone, lit || preview ? Blood.Page : null);
        }

        var word = words.Length == 6 ? words[Math.Clamp(value, 0, Max)] : value.ToString();
        painter.Text(TextStyle.Caption, new Rect(b.Right - WordWidth, b.Y, WordWidth, b.H), word, theme.Ink, Align.Right);
    }

    public override void Sanitize(ref int value) => value = Math.Clamp(value, 0, Max);
}
