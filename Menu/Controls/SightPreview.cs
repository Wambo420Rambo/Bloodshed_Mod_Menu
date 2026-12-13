using System.Numerics;
using System.Runtime.CompilerServices;
using BloodshedMenu.Look;
using Laniakea;
using Laniakea.Rendering;

namespace BloodshedMenu.Controls;

/// <summary>What the preview shows: the aim circle and the ESP as they are set right now.</summary>
public readonly record struct Sight(
    float AimRadius, bool Circle, AimSpot Spot,
    bool Boxes, bool Health, bool Names, bool Elite, Vector4 Colour);

/// <summary>
/// The game screen in small, true to scale: the aim circle at its real size against your screen, three
/// enemies of different size with the ESP on them, and where the aimbot would hit.
/// <c>[SightPreview] public Sight Preview => new(...)</c>.
/// </summary>
public sealed class SightPreviewAttribute([CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    : ControlAttribute(line, file)
{
    public override Control CreateControl(Type valueType)
    {
        RequireType(valueType, typeof(Sight));
        return new SightPreviewControl();
    }
}

public sealed class SightPreviewControl : Control<Sight>
{
    private const float FrameHeight = 150f;
    private const float CaptionHeight = 20f;

    // Feet position (0–1 of the frame), height (share of the frame), health, name, elite.
    private static readonly (float X, float Y, float H, float Life, string Name, bool Elite)[] Foes =
    [
        (0.30f, 0.64f, 0.17f, 0.45f, "Kultist", false),
        (0.55f, 0.80f, 0.36f, 0.80f, "Ghul", false),
        (0.80f, 0.90f, 0.50f, 1.00f, "Schlächter", true),
    ];

    public override bool Wide => true;
    public override bool ReadOnly => true;
    public override bool Saved => false;

    public override float Height(Theme theme) => FrameHeight + CaptionHeight + 6f;

    public override void Draw(ControlContext context, ref Sight value)
    {
        var (theme, painter, b) = (context.Theme, context.Painter, context.Bounds);
        // The aim circle is in the game's own pixels: measure against the game's render size when it is known.
        var screen = Live.GameScreen ?? Painter.ScreenSize;
        if (screen.X < 320f || screen.Y < 200f) screen = new Vector2(1920f, 1080f);

        var width = MathF.Min(b.W, FrameHeight * screen.X / screen.Y);
        var frame = new Rect(b.X + (b.W - width) * 0.5f, b.Y + 2f, width, FrameHeight);
        var scale = frame.W / screen.X;

        painter.PushClip(frame);
        // Night sky over blood-dark ground.
        var horizon = frame.Y + frame.H * 0.55f;
        painter.GradientFill(frame with { H = horizon - frame.Y }, Theme.Rgb(0x0E0606), Theme.Rgb(0x0E0606), Theme.Rgb(0x1E0B0A), Theme.Rgb(0x1E0B0A));
        painter.GradientFill(new Rect(frame.X, horizon, frame.W, frame.Bottom - horizon), Theme.Rgb(0x1A0807), Theme.Rgb(0x1A0807), Theme.Rgb(0x2A0E0C), Theme.Rgb(0x2A0E0C));
        painter.Line(new Vector2(frame.X, horizon), new Vector2(frame.Right, horizon), Painter.WithAlpha(Blood.Rim, 0.8f), 1f);

        var centre = frame.Center;
        var radius = value.AimRadius * scale;
        int? target = null;
        var best = float.MaxValue;

        for (var i = 0; i < Foes.Length; i++)
        {
            var foe = Foes[i];
            var body = Body(frame, foe.X, foe.Y, foe.H);
            DrawFoe(painter, body);

            var spot = Spot(body, value.Spot);
            var distance = Vector2.Distance(spot, centre);
            if (distance <= radius && distance < best) { best = distance; target = i; }

            var elite = value.Elite && foe.Elite;
            var ink = elite ? Blood.Gold : value.Colour;
            if (value.Boxes) Outline(painter, body, ink, elite ? 2f : 1.2f);
            if (value.Health)
            {
                var bar = new Rect(body.X - 5f, body.Y, 2.5f, body.H);
                painter.Fill(bar, Blood.Rail);
                painter.Fill(new Rect(bar.X, bar.Bottom - bar.H * foe.Life, bar.W, bar.H * foe.Life), Blood.Venom);
            }
            if (value.Names)
                painter.TextAt(new Vector2(body.Center.X, body.Y - 13f), (elite ? "ELITE " : "") + (Lang.Translate(foe.Name) ?? foe.Name), ink, 11f, Align.Center, outline: true);
        }

        // The aim circle at its real size, the crosshair, and the line to the spot the aimbot would take.
        if (value.Circle) painter.Circle(centre, radius, Painter.WithAlpha(target is null ? Blood.Bone : value.Colour, 0.8f), 1.5f, 64);
        painter.Line(centre - new Vector2(4f, 0f), centre + new Vector2(4f, 0f), Blood.Bone, 1f);
        painter.Line(centre - new Vector2(0f, 4f), centre + new Vector2(0f, 4f), Blood.Bone, 1f);
        if (target is { } t)
        {
            var foe = Foes[t];
            var spot = Spot(Body(frame, foe.X, foe.Y, foe.H), value.Spot);
            painter.Line(centre, spot, Painter.WithAlpha(theme.Accent2, 0.7f), 1f);
            painter.Diamond(spot, 3.5f, theme.Accent2);
        }
        painter.PopClip();
        painter.Border(frame, Blood.Rim, 0f, 1.5f);

        var words = Lang.Pick($"{screen.X:0}×{screen.Y:0} · Kreis {value.AimRadius:0} px · Ziel: {SpotWord(value.Spot)}",
            $"{screen.X:0}×{screen.Y:0} · circle {value.AimRadius:0} px · aim: {SpotWord(value.Spot)}");
        painter.Text(TextStyle.Caption, new Rect(b.X, frame.Bottom + 3f, b.W, CaptionHeight), words, theme.Ink3, Align.Center);
    }

    private static Rect Body(Rect frame, float x, float y, float h)
    {
        var height = frame.H * h;
        var width = height * 0.48f;
        var feet = new Vector2(frame.X + frame.W * x, frame.Y + frame.H * y);
        return new Rect(feet.X - width * 0.5f, feet.Y - height, width, height);
    }

    /// <summary>Head near the top, chest a third down, body in the middle: the same split the plugin uses.</summary>
    private static Vector2 Spot(Rect body, AimSpot spot) => new(body.Center.X, body.Y + body.H * spot switch
    {
        AimSpot.Head => 0.12f,
        AimSpot.Chest => 0.33f,
        _ => 0.5f,
    });

    private static string SpotWord(AimSpot spot) => spot switch
    {
        AimSpot.Head => Lang.Pick("Kopf", "head"),
        AimSpot.Chest => Lang.Pick("Brust", "chest"),
        _ => Lang.Pick("Körpermitte", "body"),
    };

    /// <summary>A hunched silhouette: head, shoulders, legs, two red eyes.</summary>
    private static void DrawFoe(Painter painter, Rect body)
    {
        var shade = Theme.Rgb(0x070202);
        var head = body.H * 0.2f;
        painter.Fill(new Rect(body.Center.X - head * 0.45f, body.Y, head * 0.9f, head), shade);
        painter.Fill(new Rect(body.X, body.Y + head, body.W, body.H * 0.45f), shade);
        painter.Fill(new Rect(body.X + body.W * 0.12f, body.Y + head + body.H * 0.45f, body.W * 0.3f, body.H - head - body.H * 0.45f), shade);
        painter.Fill(new Rect(body.Right - body.W * 0.42f, body.Y + head + body.H * 0.45f, body.W * 0.3f, body.H - head - body.H * 0.45f), shade);
        var eye = MathF.Max(1.5f, head * 0.14f);
        painter.Fill(new Rect(body.Center.X - head * 0.25f, body.Y + head * 0.4f, eye, eye), Blood.Bright);
        painter.Fill(new Rect(body.Center.X + head * 0.25f - eye, body.Y + head * 0.4f, eye, eye), Blood.Bright);
    }

    private static void Outline(Painter painter, Rect r, Vector4 colour, float width)
    {
        painter.Fill(new Rect(r.X, r.Y, r.W, width), colour);
        painter.Fill(new Rect(r.X, r.Bottom - width, r.W, width), colour);
        painter.Fill(new Rect(r.X, r.Y, width, r.H), colour);
        painter.Fill(new Rect(r.Right - width, r.Y, width, r.H), colour);
    }
}
