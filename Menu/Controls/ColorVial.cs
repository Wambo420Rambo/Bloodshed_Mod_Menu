using System.Numerics;
using System.Runtime.CompilerServices;
using BloodshedMenu.Look;
using Laniakea;
using Laniakea.Rendering;

namespace BloodshedMenu.Controls;

/// <summary>Five vials instead of a colour wheel: <c>[ColorVial] public Vector4 EspColor = ColorVialControl.Blood</c>.</summary>
public sealed class ColorVialAttribute([CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    : ControlAttribute<ColorVialControl>(line, file);

public sealed class ColorVialControl : Control<Vector4>
{
    public static readonly Vector4[] Inks =
    [
        Theme.Rgb(0xFF3B2F), // Blutrot
        Theme.Rgb(0xEDE3D1), // Knochenweiß
        Theme.Rgb(0x7FB03A), // Giftgrün
        Theme.Rgb(0xFF8A1F), // Feuer
        Theme.Rgb(0x8E5BFF), // Geisterviolett
    ];

    private const float W = 16f;
    private const float H = 26f;
    private const float Gap = 10f;

    public override void Draw(ControlContext context, ref Vector4 value)
    {
        var (theme, painter, b) = (context.Theme, context.Painter, context.Bounds);
        var x = b.Right - Inks.Length * (W + Gap) + Gap;
        for (var i = 0; i < Inks.Length; i++)
        {
            var vial = new Rect(x + i * (W + Gap), b.Center.Y - H * 0.5f, W, H);
            if (context.Clicked(vial.Inset(-3f), out var hovered, "v" + i)) value = Inks[i];
            var chosen = Vector4.DistanceSquared(value, Inks[i]) < 0.001f;
            if (chosen) Blood.Glow(painter, vial, Inks[i], 0.8f);
            painter.Border(vial, chosen ? Blood.Bone : hovered ? theme.AccentLine : Blood.Rim, 3f, 2f);
            painter.Fill(new Rect(vial.X + 4f, vial.Y + 9f, W - 8f, H - 13f), Inks[i]);
            painter.Fill(new Rect(vial.X + 5f, vial.Y - 3f, W - 10f, 4f), Blood.Rim);
        }
    }

    public override void Sanitize(ref Vector4 value)
    {
        foreach (var ink in Inks)
            if (Vector4.DistanceSquared(value, ink) < 0.001f) return;
        value = Inks[0];
    }
}
