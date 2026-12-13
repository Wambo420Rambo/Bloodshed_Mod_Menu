using System.Globalization;
using System.Numerics;
using System.Runtime.CompilerServices;
using BloodshedMenu.Look;
using Laniakea;
using Laniakea.Rendering;

namespace BloodshedMenu.Controls;

/// <summary>
/// A thread of blood that fills with the value, a drop as the handle:
/// <c>[BloodSlider(0.5f, 3f, Step = 0.1f, Format = "0.0", Suffix = "x")] public float Speed = 1</c>.
/// </summary>
public sealed class BloodSliderAttribute(float min, float max, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    : ControlAttribute(line, file)
{
    public float Step { get; set; }
    public string Format { get; set; } = "0";
    public string Suffix { get; set; } = "";

    public override Control CreateControl(Type valueType)
    {
        RequireType(valueType, typeof(float));
        if (!(max > min)) throw new NotSupportedException("max must be greater than min");
        return new BloodSliderControl(min, max, Step, Format, Suffix);
    }
}

public sealed class BloodSliderControl(float min, float max, float step, string format, string suffix) : Control<float>
{
    private const float ValueWidth = 56f;
    private const float Gap = 12f;
    private readonly TextCache<float> _text = new(v => v.ToString(format, CultureInfo.InvariantCulture) + suffix);

    public override void Draw(ControlContext context, ref float value)
    {
        var (theme, painter, b) = (context.Theme, context.Painter, context.Bounds);
        var track = new Rect(b.X, b.Y, b.W - ValueWidth - Gap, b.H);

        var dragging = context.Held(track, out var hovered);
        if (dragging)
        {
            var t = Math.Clamp((context.Mouse.X - track.X) / track.W, 0f, 1f);
            value = Snap(min + t * (max - min));
        }

        var amount = Anim.Toward(context.Id + ".fill", (value - min) / (max - min), 22f);
        var lit = dragging || hovered;
        var rail = new Rect(track.X, track.Center.Y - 2f, track.W, 4f);
        painter.Fill(rail, Blood.Rail);
        var filled = rail with { W = rail.W * amount };
        if (lit) Blood.Glow(painter, filled, theme.Accent2, 0.8f, 1f);
        painter.Fill(filled, theme.Accent);

        var x = rail.X + rail.W * amount;
        Blood.Drop(painter, new Vector2(x, rail.Y - 8f), lit ? 6.5f : 5.5f, theme.Accent2);

        painter.Text(TextStyle.Caption, new Rect(b.Right - ValueWidth, b.Y, ValueWidth, b.H), _text.Get(value), theme.Ink, Align.Right);
    }

    public override void Sanitize(ref float value) =>
        value = float.IsFinite(value) ? Snap(Math.Clamp(value, min, max)) : min;

    private float Snap(float v) => step > 0f ? Math.Clamp(min + MathF.Round((v - min) / step) * step, min, max) : v;
}
