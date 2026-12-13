using System.Numerics;
using Laniakea;
using Laniakea.Rendering;

namespace BloodshedMenu.Look;

/// <summary>
/// The Codex palette and the small drawings every part shares: pixel skulls, blood drops,
/// glows and the carved panels. Everything here is drawn from code; no game art is used.
/// </summary>
public static class Blood
{
    public static readonly Vector4 Night = Theme.Rgb(0x0A0606);
    public static readonly Vector4 Page = Theme.Rgb(0x160B0A);
    public static readonly Vector4 Stone = Theme.Rgb(0x120808);
    public static readonly Vector4 Well = Theme.Rgb(0x1E0E0E);
    public static readonly Vector4 Rail = Theme.Rgb(0x2A1414);
    public static readonly Vector4 Rim = Theme.Rgb(0x5A2A24);
    public static readonly Vector4 Red = Theme.Rgb(0xB51D1D);
    public static readonly Vector4 Bright = Theme.Rgb(0xFF3B2F);
    public static readonly Vector4 Bone = Theme.Rgb(0xEDE3D1);
    public static readonly Vector4 Parchment = Theme.Rgb(0xA8957C);
    public static readonly Vector4 Ash = Theme.Rgb(0x5A4A3C);
    public static readonly Vector4 Venom = Theme.Rgb(0x7FB03A);
    public static readonly Vector4 Fire = Theme.Rgb(0xFF8A1F);
    public static readonly Vector4 Gold = Theme.Rgb(0xE8C45A);
    public static readonly Vector4 Shadow = new(0f, 0f, 0f, 1f);

    // An 8×8 skull, row by row: '#' bone, '.' empty, 'o' eye socket.
    private static readonly string[] SkullRows =
    [
        ".######.",
        "########",
        "#oo##oo#",
        "#oo##oo#",
        "########",
        ".##..##.",
        "..####..",
        "..#.##..",
    ];

    /// <summary>A pixel skull filling <paramref name="box"/> (square). Eyes take <paramref name="eyes"/>, null leaves them out.</summary>
    public static void Skull(Painter painter, Rect box, Vector4 bone, Vector4? eyes)
    {
        var cell = MathF.Floor(MathF.Min(box.W, box.H) / 8f);
        if (cell < 1f) cell = 1f;
        var x0 = MathF.Round(box.X + (box.W - cell * 8f) * 0.5f);
        var y0 = MathF.Round(box.Y + (box.H - cell * 8f) * 0.5f);
        for (var y = 0; y < 8; y++)
        for (var x = 0; x < 8; x++)
        {
            var c = SkullRows[y][x];
            if (c == '.') continue;
            var colour = c == 'o' ? eyes : bone;
            if (colour is { } fill) painter.Fill(new Rect(x0 + x * cell, y0 + y * cell, cell, cell), fill);
        }
    }

    /// <summary>A falling drop with its tip at <paramref name="tip"/>: a circle and the point above it.</summary>
    public static void Drop(Painter painter, Vector2 tip, float radius, Vector4 colour)
    {
        var centre = tip + new Vector2(0f, radius * 1.6f);
        painter.CircleFill(centre, radius, colour, 16);
        painter.ConvexFill([tip, centre + new Vector2(radius * 0.92f, -radius * 0.38f), centre + new Vector2(-radius * 0.92f, -radius * 0.38f)], colour);
    }

    /// <summary>Blood running down from the top edge of <paramref name="edge"/>: a band with a few drips of different length.</summary>
    public static void Drips(Painter painter, Rect edge, Vector4 colour, int seed)
    {
        painter.Fill(new Rect(edge.X, edge.Y, edge.W, 2f), colour);
        var rng = new Random(seed);
        var count = Math.Max(2, (int)(edge.W / 46f));
        for (var i = 0; i < count; i++)
        {
            var x = edge.X + 8f + (float)rng.NextDouble() * (edge.W - 16f);
            var w = 3f + (float)rng.NextDouble() * 4f;
            var h = 4f + (float)rng.NextDouble() * 14f;
            painter.Fill(new Rect(x - w * 0.5f, edge.Y, w, h), colour, w * 0.5f, Corners.Bottom);
            painter.CircleFill(new Vector2(x, edge.Y + h), w * 0.62f, colour, 12);
        }
    }

    /// <summary>Soft light around <paramref name="area"/>: a few widening, fading borders.</summary>
    public static void Glow(Painter painter, Rect area, Vector4 colour, float strength = 1f, float radius = 2f)
    {
        for (var i = 1; i <= 4; i++)
            painter.Border(area.Inset(-i * 1.5f), Painter.WithAlpha(colour, 0.16f * strength / i), radius + i * 1.5f, 1.5f);
    }

    /// <summary>A carved panel: dark stone, an outline and notched corners.</summary>
    public static void Panel(Painter painter, Rect area, Vector4 fill, Vector4 line)
    {
        const float Notch = 10f;
        Vector2[] shape =
        [
            new(area.X, area.Y), new(area.Right - Notch, area.Y), new(area.Right, area.Y + Notch),
            new(area.Right, area.Bottom), new(area.X + Notch, area.Bottom), new(area.X, area.Bottom - Notch),
        ];
        painter.ConvexFill(shape, fill);
        painter.Polyline(shape, line, 1f, closed: true);
    }

    /// <summary>A small rotated square (a diamond) with an outline.</summary>
    public static void Rune(Painter painter, Vector2 centre, float radius, Vector4 fill, Vector4 line)
    {
        painter.Diamond(centre, radius, fill);
        Vector2[] edge = [centre + new Vector2(0, -radius), centre + new Vector2(radius, 0), centre + new Vector2(0, radius), centre + new Vector2(-radius, 0)];
        painter.Polyline(edge, line, 2f, closed: true);
    }
}
