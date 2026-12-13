using System.Numerics;
using Laniakea;
using static Laniakea.Theme;

namespace BloodshedMenu.Look;

/// <summary>The three inks of the Codex.</summary>
public enum Ink
{
    FreshBlood,
    Clotted,
    Venom,
}

/// <summary>
/// The Codex palette as a Laniakea theme. The window is see-through: <see cref="Codex.CodexLayout"/>
/// paints the night, the circle and the book itself, so Base and the cards stay clear.
/// </summary>
public static class BloodTheme
{
    private const float InstantAnimation = 10_000f;

    /// <summary>The book's inner size: two pages of <see cref="PageWidth"/> around the spine.</summary>
    public const float PageWidth = 358f;
    public const float SpineGap = 76f;

    private static readonly Theme Base = Themes.Dark with
    {
        Base = Rgb(0x0A0606, 0f),
        Sidebar = Rgb(0x0E0707), SidebarTop = Rgb(0x120808), SidebarBottom = Rgb(0x0A0505),
        // Sections sit straight on the book's page: no card boxes.
        Surface = Rgb(0x160B0A, 0f), Surface2 = Rgb(0x1E0E0E), Surface3 = Rgb(0x2A1414), Popup = Rgb(0x1A0C0B),
        Ink = Rgb(0xEDE3D1), Ink2 = Rgb(0xC9B79C), Ink3 = Rgb(0xA8957C),
        Mint = Rgb(0x7FB03A), Danger = Rgb(0xFF6A00),
        Line = Rgb(0x5A2A24, 0.45f), Line2 = Rgb(0x5A2A24, 0.35f),
        Hover = Rgb(0xB51D1D, 0.10f), HoverStrong = Rgb(0xB51D1D, 0.18f),
        Rail = Rgb(0x2A1414), RailHover = Rgb(0x3A1A16),
        CardHighlight = Rgb(0x000000, 0f), FrameHighlight = Rgb(0x000000, 0f),
        Scrim = Rgb(0x050202, 0.7f),

        WindowRadius = 2, CardRadius = 2, FrameRadius = 2, BadgeRadius = 2,
        WindowWidth = 1240, WindowHeight = 720, SidebarWidth = 344,
        WorkspacePaddingX = 0, WorkspacePaddingTop = 0, WorkspacePaddingBottom = 0,
        LeftColumnWidth = PageWidth, ColumnGap = SpineGap, SectionGap = 6,
        CardPaddingX = 12, CardHeaderHeight = 34, CardPaddingBottom = 4,
        RowHeight = 34, RowGap = 4, ControlWidth = 196, ButtonHeight = 36,
        TitleFontSize = 30, BodyFontSize = 15, CaptionFontSize = 15,
    };

    /// <summary>The theme for the Look chapter's choices. Every part reads it, so one new theme recolours the whole book.</summary>
    public static Theme For(Ink ink, bool motion)
    {
        var accent = ink switch
        {
            Ink.Clotted => Rgb(0x8E1A1A),
            Ink.Venom => Rgb(0x7FB03A),
            _ => Rgb(0xB51D1D),
        };
        var theme = Base.WithAccent(accent);
        return theme with
        {
            Accent2 = ink == Ink.Venom ? Rgb(0xA8D45A) : Rgb(0xFF3B2F),
            AccentLine = accent with { W = 0.6f },
            AnimationSpeed = motion ? Base.AnimationSpeed : InstantAnimation,
        };
    }

    /// <summary>The accent's bright partner: glows, drops and the lit rune.</summary>
    public static Vector4 Glow(Theme theme) => theme.Accent2;
}
