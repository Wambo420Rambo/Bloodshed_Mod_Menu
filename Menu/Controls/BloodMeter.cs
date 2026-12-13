using System.Runtime.CompilerServices;
using BloodshedMenu.Look;
using Laniakea;
using Laniakea.Rendering;

namespace BloodshedMenu.Controls;

public enum MeterKind
{
    Health,
    Experience,
}

/// <summary>
/// A segmented bar like the game's HUD, for a live value from 0 to 1:
/// <c>[BloodMeter(MeterKind.Health)] public float Life => Live.Hp / Live.MaxHp</c>. It only shows; nothing is saved.
/// </summary>
public sealed class BloodMeterAttribute(MeterKind kind, [CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    : ControlAttribute(line, file)
{
    public override Control CreateControl(Type valueType)
    {
        RequireType(valueType, typeof(float));
        return new BloodMeterControl(kind);
    }
}

public sealed class BloodMeterControl(MeterKind kind) : Control<float>
{
    private const int Segments = 12;
    private const float Cell = 12f;
    private const float Gap = 2f;

    public override bool Saved => false;
    public override bool ReadOnly => true;

    public override void Draw(ControlContext context, ref float value)
    {
        var (theme, painter, b) = (context.Theme, context.Painter, context.Bounds);
        Paint(painter, theme, new Rect(b.Right - Segments * (Cell + Gap), b.Center.Y - Cell * 0.5f, Segments * (Cell + Gap), Cell), value, kind);
    }

    /// <summary>The bar alone, so the hunter card draws the same thing.</summary>
    public static void Paint(Painter painter, Theme theme, Rect area, float amount, MeterKind kind, int segments = Segments)
    {
        var colour = kind == MeterKind.Health ? Theme.Rgb(0xFF3B2F) : theme.Mint;
        var cell = (area.W - (segments - 1) * Gap) / segments;
        var lit = (int)MathF.Ceiling(Math.Clamp(amount, 0f, 1f) * segments - 0.001f);
        for (var i = 0; i < segments; i++)
            painter.Fill(new Rect(area.X + i * (cell + Gap), area.Y, cell, area.H), i < lit ? colour : Blood.Rail);
    }
}
