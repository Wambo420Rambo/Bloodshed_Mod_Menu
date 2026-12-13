using System.Runtime.CompilerServices;
using BloodshedMenu.Look;
using Laniakea;
using Laniakea.Rendering;

namespace BloodshedMenu.Controls;

/// <summary>The Codex switch: <c>[BloodSwitch] public bool Godmode</c>. Empty chamber = off, a glowing red charge = on.</summary>
public sealed class BloodSwitchAttribute([CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    : ControlAttribute<BloodSwitchControl>(line, file);

public sealed class BloodSwitchControl : Control<bool>
{
    public const float Width = 46f;
    public const float TrackHeight = 22f;

    public override void Draw(ControlContext context, ref bool value)
    {
        var b = context.Bounds;
        var track = new Rect(b.Right - Width, b.Center.Y - TrackHeight * 0.5f, Width, TrackHeight);
        if (context.Clicked(track.Inset(-4f), out var hovered)) value = !value;
        Paint(context.Painter, context.Theme, track, Anim.On(context, value), Anim.Hover(context, hovered));
    }

    /// <summary>The look alone, for previews: <paramref name="on"/> and <paramref name="hover"/> run 0 to 1.</summary>
    public static void Paint(Painter painter, Theme theme, Rect track, float on, float hover)
    {
        var lit = theme.Accent2;
        if (on > 0.01f) Blood.Glow(painter, track, lit, on);
        painter.Fill(track, Blood.Well);
        painter.Fill(track, Painter.WithAlpha(theme.Accent, on));
        painter.Border(track, on > 0.5f ? lit : hover > 0.5f ? theme.AccentLine : Blood.Rim, 2f, 1f);

        const float Knob = 14f;
        var x = track.X + 4f + (track.W - 8f - Knob) * on;
        var knob = new Rect(x, track.Center.Y - Knob * 0.5f, Knob, Knob);
        painter.Fill(knob, on > 0.5f ? Blood.Bone : Painter.WithAlpha(Blood.Parchment, 0.45f + 0.4f * hover));
    }
}
