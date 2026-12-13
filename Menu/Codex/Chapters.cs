namespace BloodshedMenu.Codex;

/// <summary>One chapter of the Codex: the text around a [Page] that the page itself doesn't carry.</summary>
public sealed record Chapter(string Page, string Numeral, string Rune, string Quote, int FirstPageNumber);

/// <summary>The six chapters, in the order the ritual circle shows them (clockwise from the top).</summary>
public static class Chapters
{
    public static readonly Chapter[] Circle =
    [
        new("Combat", "II", "COMBAT", "„Wer zielt, wenn das Blut für ihn zielt?“", 13),
        new("Player", "III", "PLAYER", "„Das Fleisch ist schwach. Das Buch nicht.“", 21),
        new("Run", "IV", "RUN", "„Die Nacht dauert, solange du es willst.“", 29),
        new("Economy", "V", "ECONOMY", "„Gold vergießt sich leichter als Blut.“", 37),
        new("Look", "VI", "LOOK", "„Selbst der Kult wählt seine Farben.“", 45),
        new("Arsenal", "VII", "ARSENAL", "„Jede Klinge erinnert sich an ihre Hand.“", 53),
        new("Dashboard", "I", "DASHBOARD", "„Jede Nacht beginnt mit einem Blick ins Buch.“", 11),
    ];

    /// <summary>The chapter for a page name, or a plain one for pages the Codex doesn't know.</summary>
    public static Chapter Of(string page)
    {
        foreach (var chapter in Circle)
            if (string.Equals(chapter.Page, page, StringComparison.OrdinalIgnoreCase)) return chapter;
        return new Chapter(page, "", page.ToUpperInvariant(), "", 1);
    }

    /// <summary>The reading order (I to VI), used to tell whether a page turn goes forward or back.</summary>
    public static int Order(string page) => Of(page).Numeral switch
    {
        "I" => 1, "II" => 2, "III" => 3, "IV" => 4, "V" => 5, "VI" => 6, "VII" => 7, _ => 8,
    };
}
