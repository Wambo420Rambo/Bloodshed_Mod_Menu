using System.Runtime.CompilerServices;
using BloodshedMenu.Look;
using Laniakea;
using Laniakea.Rendering;

namespace BloodshedMenu.Controls;

/// <summary>
/// A pixel keycap and its mode: <c>[BloodBind] public Bind AimKey = new(Key.Mouse4, BindMode.Hold)</c>.
/// Click the cap and press a key (Esc cancels, Backspace clears); click the mode to turn it.
/// </summary>
public sealed class BloodBindAttribute([CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    : ControlAttribute<BloodBindControl>(line, file);

public sealed class BloodBindControl : Control<Bind>
{
    private const float ModeWidth = 78f;
    private static readonly Key[] Candidates = Enum.GetValues<Key>().Where(k => k != Key.None).ToArray();
    private static readonly BindMode[] Modes = [BindMode.Hold, BindMode.Toggle, BindMode.Always, BindMode.Off];

    private readonly HashSet<Key> _held = [];
    private bool _capturing;

    public override void Draw(ControlContext context, ref Bind value)
    {
        value ??= new Bind();
        var (theme, painter, b) = (context.Theme, context.Painter, context.Bounds);
        var cap = new Rect(b.X, b.Y + 3f, b.W - ModeWidth - 6f, b.H - 6f);
        var mode = new Rect(b.Right - ModeWidth, b.Y + 3f, ModeWidth, b.H - 6f);

        if (_capturing) Capture(context, ref value);

        if (context.Clicked(cap, out var hoverCap, "key") && !_capturing)
        {
            _capturing = true;
            _held.Clear();
            foreach (var key in Candidates.Where(context.IsKeyDown)) _held.Add(key);
            context.StartKeyCapture();
        }

        if (context.Clicked(mode, out var hoverMode, "mode"))
        {
            var next = Modes[(Array.IndexOf(Modes, value.Mode) + 1) % Modes.Length];
            value = new Bind(value.Key, next);
        }

        // The cap: dark stone with a blood-red lower lip, like a key pressed into the page.
        painter.Fill(cap, _capturing ? Painter.WithAlpha(theme.Accent, 0.35f) : Blood.Well);
        painter.Border(cap, _capturing || hoverCap ? theme.Accent2 : Blood.Rim, 2f);
        painter.Fill(new Rect(cap.X, cap.Bottom - 3f, cap.W, 3f), theme.Accent);
        var caption = _capturing ? "Taste drücken …" : value.Key == Key.None ? "—" : Keys.Name(value.Key).ToUpperInvariant();
        painter.Text(TextStyle.Caption, cap, caption, theme.Ink, Align.Center);

        painter.Fill(mode, hoverMode ? theme.Surface3 : Blood.Well);
        painter.Border(mode, hoverMode ? theme.AccentLine : Blood.Rim, 2f);
        painter.Text(TextStyle.Caption, mode, ModeWord(value.Mode), theme.Ink2, Align.Center);
    }

    private void Capture(ControlContext context, ref Bind value)
    {
        context.StartKeyCapture(); // keeps Laniakea's own keys (menu, hotkeys) quiet while we listen
        if (context.IsKeyDown(Key.Escape))
        {
            Stop(context);
            return;
        }

        if (context.IsKeyDown(Key.Backspace) && !_held.Contains(Key.Backspace))
        {
            value = new Bind(Key.None, value.Mode);
            Stop(context);
            return;
        }

        foreach (var key in Candidates)
        {
            if (!context.IsKeyDown(key))
            {
                _held.Remove(key);
                continue;
            }

            if (_held.Contains(key) || context.IsReserved(key)) continue;
            value = new Bind(key, value.Mode);
            Stop(context);
            return;
        }
    }

    private void Stop(ControlContext context)
    {
        _capturing = false;
        context.StopKeyCapture();
    }

    private static string ModeWord(BindMode mode) => mode switch
    {
        BindMode.Hold => "HALTEN",
        BindMode.Toggle => "UMSCHALTEN",
        BindMode.Always => "IMMER",
        _ => "AUS",
    };
}
