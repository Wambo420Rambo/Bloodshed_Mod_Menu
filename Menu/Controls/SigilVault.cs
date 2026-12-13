using System.Numerics;
using System.Runtime.CompilerServices;
using BloodshedMenu.Look;
using Laniakea;
using Laniakea.Rendering;

namespace BloodshedMenu.Controls;

/// <summary>
/// The sigil book on the Look page: the share code of your settings right on the page (copy it, paste a
/// friend's), and four slots to keep configs in. <c>[SigilVault] [NotShared] public int Vault</c>; the int
/// is unused, the book works through <see cref="BloodshedMenu.Vault"/>.
/// </summary>
public sealed class SigilVaultAttribute([CallerLineNumber] int line = 0, [CallerFilePath] string file = "")
    : ControlAttribute<SigilVaultControl>(line, file);

public sealed class SigilVaultControl : Control<int>
{
    private const float CodeHeight = 64f;
    private const float ButtonHeight = 30f;
    private const float SlotHeight = 42f;
    private const float Gap = 8f;

    public override bool Wide => true;
    public override bool Saved => false;

    public override float Height(Theme theme) => CodeHeight + Gap + ButtonHeight + Gap + Vault.Slots * SlotHeight;

    public override void Draw(ControlContext context, ref int value)
    {
        var (theme, painter, b) = (context.Theme, context.Painter, context.Bounds);

        // The code itself, as an inscription: three lines of it, the rest faded out.
        var code = new Rect(b.X, b.Y, b.W, CodeHeight);
        var copyHit = context.Clicked(code, out var hoverCode, "code");
        painter.Fill(code, Blood.Night);
        painter.Border(code, hoverCode ? theme.AccentLine : Blood.Rim, 2f);
        painter.PushClip(code.Inset(6f));
        var text = Vault.Code;
        var perLine = Math.Max(10, (int)((code.W - 12f) / 7.6f));
        for (var line = 0; line < 3 && line * perLine < text.Length; line++)
        {
            var part = text.Substring(line * perLine, Math.Min(perLine, text.Length - line * perLine));
            var ink = line == 2 ? Painter.WithAlpha(theme.Accent2, 0.45f) : theme.Accent2;
            painter.TextAt(new System.Numerics.Vector2(code.X + 8f, code.Y + 6f + line * 17f), part, ink, 13f, Align.Left, outline: false);
        }
        painter.PopClip();
        if (copyHit) Vault.Copy();

        // Copy and paste.
        var row = new Rect(b.X, code.Bottom + Gap, b.W, ButtonHeight);
        var half = (row.W - Gap) / 2f;
        Button(context, new Rect(row.X, row.Y, half, row.H), Lang.Pick("KOPIEREN", "COPY"), "copy", Vault.Copy);
        Button(context, new Rect(row.X + half + Gap, row.Y, half, row.H), Lang.Pick("EINFÜGEN", "PASTE"), "paste", Vault.Paste);

        // The four slots: the one in use is lit; click a name to rename it.
        var y = row.Bottom + Gap;
        var active = Vault.Active;
        for (var slot = 0; slot < Vault.Slots; slot++, y += SlotHeight)
        {
            var line = new Rect(b.X, y, b.W, SlotHeight);
            var saved = Vault.SlotInfo(slot);
            var isActive = slot == active && saved is not null;
            if (isActive)
            {
                painter.Fill(new Rect(line.X, line.Y + 2f, line.W, line.H - 4f), Painter.WithAlpha(theme.Accent, 0.16f));
                painter.Fill(new Rect(line.X, line.Y + 2f, 3f, line.H - 4f), theme.Accent2);
            }
            painter.Line(new Vector2(line.X, line.Bottom - 1f), new Vector2(line.Right, line.Bottom - 1f), Painter.WithAlpha(Blood.Rim, 0.6f), 1f);
            Blood.Rune(painter, new Vector2(line.X + 13f, line.Center.Y), 6f,
                isActive ? theme.Accent2 : saved is null ? Blood.Well : theme.Accent, saved is null ? Blood.Rim : theme.Accent2);

            var load = new Rect(line.Right - 68f, line.Y + 7f, 68f, line.H - 14f);
            var save = new Rect(load.X - 6f - 88f, load.Y, 88f, load.H);
            var nameBox = new Rect(line.X + 28f, line.Y + 3f, save.X - line.X - 36f, 22f);

            var part = "name" + slot;
            if (context.Typing(part))
            {
                if (context.TypeBox(nameBox, out var typed, part, 24)) Vault.Rename(slot, typed);
            }
            else
            {
                var renameHit = context.Clicked(nameBox, out var hoverName, part + "hit");
                var name = Vault.Name(slot);
                painter.Text(TextStyle.Caption, nameBox, name, isActive ? Blood.Bone : hoverName ? theme.Accent2 : Blood.Bone);
                if (hoverName)
                {
                    var w = MathF.Min(Painter.Measure(TextStyle.Caption, name).X, nameBox.W);
                    painter.Fill(new Rect(nameBox.X, nameBox.Bottom - 3f, w, 1f), Painter.WithAlpha(theme.Accent2, 0.7f));
                }
                if (renameHit) context.StartTyping(name, part);
            }

            // Second line: when it was saved, and whether it is the one in use.
            var info = saved ?? Lang.Pick("leer", "empty");
            if (isActive) info += Vault.ActiveChanged ? Lang.Pick("  · AKTIV, GEÄNDERT", "  · ACTIVE, CHANGED") : Lang.Pick("  · AKTIV", "  · ACTIVE");
            painter.TextAt(new Vector2(nameBox.X, line.Y + 25f), info, isActive ? theme.Accent2 : saved is null ? Blood.Ash : Blood.Parchment, 12f, Align.Left, outline: false);

            var s = slot;
            Button(context, save, Lang.Pick("SPEICHERN", "SAVE"), "save" + slot, () => Vault.Save(s));
            Button(context, load, Lang.Pick("LADEN", "LOAD"), "load" + slot, () => Vault.Load(s), enabled: saved is not null);
        }
    }

    private static void Button(ControlContext context, Rect box, string caption, string part, Action press, bool enabled = true)
    {
        var (theme, painter) = (context.Theme, context.Painter);
        var clicked = context.Clicked(box, out var hovered, part);
        hovered &= enabled;
        painter.Fill(box, hovered ? Painter.WithAlpha(theme.Accent, 0.55f) : Blood.Well);
        painter.Border(box, hovered ? theme.Accent2 : Blood.Rim, 1.5f);
        painter.Fill(new Rect(box.X, box.Bottom - 2f, box.W, 2f), enabled ? theme.Accent : Blood.Rail);
        painter.Text(TextStyle.Caption, box, caption, enabled ? Blood.Bone : Blood.Ash, Align.Center);
        if (clicked && enabled) press();
    }
}
