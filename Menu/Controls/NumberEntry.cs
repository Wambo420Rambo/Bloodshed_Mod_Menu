using System.Numerics;
using BloodshedMenu.Look;
using Laniakea;
using Laniakea.Rendering;

namespace BloodshedMenu.Controls;

/// <summary>
/// Typing a number into a tally: click it, type digits, Enter (or a click elsewhere) takes it,
/// Escape drops it, Backspace removes the last digit. Shared by the counters.
/// </summary>
public sealed class NumberEntry
{
    private static readonly Key[] Digits =
        [Key.D0, Key.D1, Key.D2, Key.D3, Key.D4, Key.D5, Key.D6, Key.D7, Key.D8, Key.D9];
    private static readonly Key[] Pad =
        [Key.NumPad0, Key.NumPad1, Key.NumPad2, Key.NumPad3, Key.NumPad4, Key.NumPad5, Key.NumPad6, Key.NumPad7, Key.NumPad8, Key.NumPad9];
    private static readonly Key[] Watched = [.. Digits, .. Pad, Key.Backspace, Key.Enter, Key.Escape, Key.Mouse1];

    private readonly HashSet<Key> _held = [];
    private string _typed = "";

    public bool Editing { get; private set; }

    /// <summary>What to show in the tally while typing: the digits and a blinking cursor.</summary>
    public string Shown => _typed + (Environment.TickCount64 / 450 % 2 == 0 ? "_" : " ");

    /// <summary>Call every frame with the tally's box. Returns the typed number once it is taken.</summary>
    public int? Update(ControlContext context, Rect tally, string part, int maxDigits)
    {
        var clicked = context.Clicked(tally, out _, part);
        if (!Editing)
        {
            if (!clicked) return null;
            Editing = true;
            _typed = "";
            _held.Clear();
            foreach (var key in Watched) if (context.IsKeyDown(key)) _held.Add(key);
            context.StartKeyCapture();
            return null;
        }

        context.StartKeyCapture(); // keeps the menu key quiet while typing
        foreach (var key in Watched)
        {
            if (!context.IsKeyDown(key)) { _held.Remove(key); continue; }
            if (!_held.Add(key)) continue; // still held from before

            if (key == Key.Escape) { Stop(context); return null; }
            if (key == Key.Enter) return Take(context);
            if (key == Key.Mouse1 && !tally.Contains(context.Mouse)) return Take(context);
            if (key == Key.Backspace) { if (_typed.Length > 0) _typed = _typed[..^1]; continue; }

            var digit = Array.IndexOf(Digits, key);
            if (digit < 0) digit = Array.IndexOf(Pad, key);
            if (digit >= 0 && _typed.Length < maxDigits && !(_typed.Length == 0 && digit == 0)) _typed += (char)('0' + digit);
        }
        return null;
    }

    private int? Take(ControlContext context)
    {
        var typed = _typed;
        Stop(context);
        return int.TryParse(typed, out var number) ? number : null;
    }

    private void Stop(ControlContext context)
    {
        Editing = false;
        _typed = "";
        context.StopKeyCapture();
    }

    /// <summary>The tally box itself: dark well, a red frame that lights up while typing.</summary>
    public static void PaintTally(Painter painter, Theme theme, Rect tally, string text, bool editing, bool hovered)
    {
        painter.Fill(tally, Blood.Night);
        painter.Border(tally, editing ? theme.Accent2 : hovered ? theme.AccentLine : Blood.Rim, 2f);
        var style = Painter.Measure(TextStyle.Title, text).X <= tally.W - 6f ? TextStyle.Title : TextStyle.Caption;
        painter.Text(style, tally, text, editing ? Blood.Bone : theme.Accent2, Align.Center);
    }

    /// <summary>A minus or plus drawn as bars, crisp at any size and in any font.</summary>
    public static void Sign(Painter painter, Theme theme, Rect box, bool plus, bool hovered)
    {
        painter.Fill(box, hovered ? theme.Surface3 : Blood.Well);
        painter.Border(box, hovered ? theme.AccentLine : Blood.Rim, 2f);
        var c = box.Center;
        var ink = hovered ? theme.Accent2 : Blood.Bone;
        painter.Fill(new Rect(c.X - 6f, c.Y - 1.5f, 12f, 3f), ink);
        if (plus) painter.Fill(new Rect(c.X - 1.5f, c.Y - 6f, 3f, 12f), ink);
    }

    /// <summary>"950", "12K", "100K", "1,5M".</summary>
    public static string Short(int v) => v switch
    {
        >= 1_000_000 => (v / 1_000_000f).ToString(v % 1_000_000 == 0 ? "0" : "0.#", System.Globalization.CultureInfo.InvariantCulture) + "M",
        >= 10_000 => (v / 1000) + "K",
        _ => v.ToString(),
    };
}
