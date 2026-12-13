using System.Numerics;
using System.Runtime.CompilerServices;
using BloodshedMenu.Look;
using Laniakea;
using Laniakea.Rendering;

namespace BloodshedMenu.Controls;

/// <summary>A wide line graph of the last minute, oldest left: <c>[BloodGraph] public float[] KillRate => …</c>.</summary>
public sealed class BloodGraphAttribute([CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    : ControlAttribute<BloodGraphControl>(line, file);

public sealed class BloodGraphControl : Control<float[]>
{
    private Vector2[] _points = [];

    public override bool Wide => true;
    public override bool Saved => false;
    public override bool ReadOnly => true;
    public override float Height(Theme theme) => 96f;

    public override void Draw(ControlContext context, ref float[] value)
    {
        var (theme, painter, b) = (context.Theme, context.Painter, context.Bounds);
        var area = new Rect(b.X, b.Y + 6f, b.W, b.H - 12f);
        painter.Line(new Vector2(area.X, area.Bottom), new Vector2(area.Right, area.Bottom), Blood.Rim);
        painter.Line(new Vector2(area.X, area.Center.Y), new Vector2(area.Right, area.Center.Y), Blood.Rail);
        if (value is not { Length: > 1 }) return;

        var top = Math.Max(10f, value.Max() * 1.15f);
        if (_points.Length != value.Length) _points = new Vector2[value.Length];
        for (var i = 0; i < value.Length; i++)
            _points[i] = new Vector2(area.X + area.W * i / (value.Length - 1), area.Bottom - area.H * Math.Clamp(value[i] / top, 0f, 1f));

        // The area under the line in a thin wash, one strip per sample.
        for (var i = 0; i < _points.Length - 1; i++)
        {
            var a = _points[i];
            var c = _points[i + 1];
            painter.ConvexFill([a, c, new Vector2(c.X, area.Bottom), new Vector2(a.X, area.Bottom)], Painter.WithAlpha(theme.Accent, 0.18f));
        }

        painter.Polyline(_points, theme.Accent2, 2f);
        var last = _points[^1];
        painter.CircleFill(last, 3.5f, theme.Accent2, 12);
        painter.TextAt(new Vector2(area.Right, area.Y - 2f), $"{value[^1]:0} / min", theme.Ink2, 13f, Align.Right, outline: false);
    }
}
