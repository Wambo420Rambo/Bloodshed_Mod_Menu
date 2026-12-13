using System.ComponentModel;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using BloodshedMenu.Look;
using Laniakea;
using Laniakea.Rendering;

namespace BloodshedMenu.Controls;

/// <summary>Turns through an enum's values with ‹ and ›, no popup: <c>[BloodStepper] public AimTarget Target</c>.</summary>
public sealed class BloodStepperAttribute([CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    : ControlAttribute(line, file)
{
    public override Control CreateControl(Type valueType)
    {
        if (!valueType.IsEnum) throw new NotSupportedException("[BloodStepper] needs an enum");
        return (Control)Activator.CreateInstance(typeof(BloodStepperControl<>).MakeGenericType(valueType))!;
    }
}

public sealed class BloodStepperControl<TEnum> : Control<TEnum> where TEnum : struct, Enum
{
    private const float Arrow = 26f;
    private static readonly TEnum[] Values = Enum.GetValues<TEnum>();
    private static readonly Dictionary<TEnum, string> Words = Values.ToDictionary(v => v, WordsOf);

    public override void Draw(ControlContext context, ref TEnum value)
    {
        var (theme, painter, b) = (context.Theme, context.Painter, context.Bounds);
        var y = b.Center.Y - Arrow * 0.5f;
        var left = new Rect(b.X, y, Arrow, Arrow);
        var right = new Rect(b.Right - Arrow, y, Arrow, Arrow);
        var index = Math.Max(0, Array.IndexOf(Values, value));

        if (context.Clicked(left, out var hoverLeft, "prev")) index = (index - 1 + Values.Length) % Values.Length;
        if (context.Clicked(right, out var hoverRight, "next")) index = (index + 1) % Values.Length;
        value = Values[index];

        ArrowButton(painter, theme, left, Direction.Left, hoverLeft);
        ArrowButton(painter, theme, right, Direction.Right, hoverRight);
        painter.Text(TextStyle.Caption, new Rect(left.Right, b.Y, right.X - left.Right, b.H), Words[value], theme.Ink, Align.Center);
    }

    public override void Sanitize(ref TEnum value)
    {
        if (!Enum.IsDefined(value)) value = Values[0];
    }

    public static void ArrowButton(Painter painter, Theme theme, Rect box, Direction direction, bool hovered)
    {
        painter.Fill(box, hovered ? theme.Surface3 : Blood.Well);
        painter.Border(box, hovered ? theme.AccentLine : Blood.Rim, 2f);
        painter.Chevron(box.Center, 7f, direction, theme.Accent2);
    }

    /// <summary>The value's [Description], else its name in words.</summary>
    private static string WordsOf(TEnum value) =>
        typeof(TEnum).GetField(value.ToString())?.GetCustomAttribute<DescriptionAttribute>()?.Description ?? Spaced(value.ToString());

    /// <summary>"LowestHealth" → "Lowest health".</summary>
    private static string Spaced(string name)
    {
        var text = new StringBuilder(name.Length + 4);
        for (var i = 0; i < name.Length; i++)
        {
            var c = name[i];
            if (i > 0 && char.IsUpper(c)) text.Append(' ').Append(char.ToLowerInvariant(c));
            else text.Append(c);
        }
        return text.ToString();
    }
}
