namespace BloodshedMenu;

/// <summary>
/// The Codex is written in German; English (the default) comes from this table through
/// LaniakeaOptions.Translate. Text built at run time picks its words with <see cref="Pick"/>.
/// </summary>
public static class Lang
{
    public static Language Current { get; set; } = Language.English;

    public static bool English => Current == Language.English;

    public static string Pick(string german, string english) => English ? english : german;

    /// <summary>For LaniakeaOptions.Translate: the English words, or null to keep the text.</summary>
    /// Laniakea draws section and page headings in capitals ("LAGE"), so those are looked up in capitals too.
    public static string? Translate(string text)
    {
        if (!English) return null;
        if (ToEnglish.TryGetValue(text, out var english)) return english;
        return Upper.Value.TryGetValue(text, out var upper) ? upper : null;
    }

    private static readonly Dictionary<string, string> ToEnglish = new()
    {
        // Sections
        ["Lage"] = "Situation", ["Blutzoll"] = "Blood toll", ["Aktive Riten"] = "Active rites", ["Schnelle Riten"] = "Quick rites",
        ["Waffen"] = "Weapons", ["Schaden"] = "Damage", ["Vorschau"] = "Preview", ["Leben"] = "Life", ["Bewegung"] = "Movement",
        ["Attribute"] = "Attributes", ["Erfahrung"] = "Experience", ["Aufstieg"] = "Level-up", ["Die Horde"] = "The horde",
        ["Zeit"] = "Time", ["Opfergaben"] = "Offerings", ["Freischalten"] = "Unlocks", ["Speichern"] = "Saving",
        ["Merkmale der Waffe in der Hand"] = "Traits of the weapon in hand", ["Passive Fähigkeiten"] = "Passive abilities",
        ["Aktive Fähigkeiten"] = "Active abilities", ["Merkmale"] = "Traits", ["Passive"] = "Passives", ["Aktive"] = "Actives",
        ["Immer präzise"] = "Always precise", ["Kein Rückstoß"] = "No knockback", ["Radar-Position"] = "Radar position",
        ["„Jede Klinge erinnert sich an ihre Hand.“"] = "“Every blade remembers its hand.”",
        ["Tinte"] = "Ink", ["Sprache und Meldungen"] = "Language and notices", ["Siegel-Buch"] = "Sigil book",

        // Labels
        ["Gegner in der Nähe"] = "Enemies nearby", ["Kills / Zeit"] = "Kills / time", ["Kills pro Minute"] = "Kills per minute",
        ["Unendlich Munition"] = "Infinite ammo", ["XP-Multiplikator"] = "XP multiplier", ["Aim-Kreis zeigen"] = "Show aim circle",
        ["Ziel"] = "Target", ["Ziel-Taste"] = "Aim key", ["Zielpunkt"] = "Aim point", ["Kein Überhitzen"] = "No overheat",
        ["Kein Nachladen"] = "No reload", ["Boxen um Gegner"] = "Boxes around enemies", ["Lebensbalken"] = "Health bars",
        ["Name und Distanz"] = "Name and distance", ["Elite hervorheben"] = "Highlight elites", ["Farbe"] = "Colour",
        ["Multiplikator"] = "Multiplier", ["Tempo"] = "Speed", ["Sprungkraft"] = "Jump force", ["Schwerkraft"] = "Gravity",
        ["Unendlich Luftsprünge"] = "Infinite air jumps", ["Dash ohne Abklingzeit"] = "Dash without cooldown",
        ["Aktuelles Level"] = "Current level", ["Level setzen"] = "Set level", ["Unendlich Rerolls"] = "Infinite re-rolls",
        ["Unendlich Holds"] = "Infinite holds", ["Unendlich Aways"] = "Infinite aways", ["Spawns aus"] = "Spawns off",
        ["Camping-Strafe aus"] = "Camping penalty off", ["Timer anhalten"] = "Freeze timer", ["Spieltempo"] = "Game speed",
        ["Münzen"] = "Coins", ["Nach jeder Gabe speichern"] = "Save after every offering", ["Umblättern"] = "Page turn",
        ["Bewegung und Glimmen"] = "Motion and glow", ["Blutmond im Hintergrund"] = "Blood moon behind", ["Sprache"] = "Language",
        ["Meldungen"] = "Notices", ["Radar-Größe"] = "Radar size", ["Erfahrung "] = "Experience",

        // Buttons
        ["VOLL HEILEN"] = "FULL HEAL", ["ALLE GEGNER TÖTEN"] = "KILL ALL ENEMIES", ["MAX HP SETZEN"] = "SET MAX HP",
        ["HEILEN"] = "HEAL", ["WERTE ÜBERNEHMEN"] = "APPLY ATTRIBUTES", ["LEVEL SETZEN"] = "SET LEVEL",
        ["XP-MAGNET: ALLES EINSAMMELN"] = "XP MAGNET: COLLECT ALL", ["HORDE ENTFERNEN"] = "CLEAR THE HORDE",
        ["ALLE OPFERGABEN GEBEN"] = "GIVE ALL OFFERINGS", ["ALLES FREISCHALTEN"] = "UNLOCK EVERYTHING",
        ["ALLE ACHIEVEMENTS"] = "ALL ACHIEVEMENTS", ["KOPIEREN"] = "COPY", ["EINFÜGEN"] = "PASTE",
        ["SPEICHERN"] = "SAVE", ["LADEN"] = "LOAD",

        // Choices
        ["Nächster"] = "Closest", ["Wenigste HP"] = "Lowest HP", ["Elite zuerst"] = "Elites first",
        ["Kopf"] = "Head", ["Brust"] = "Chest", ["Körpermitte"] = "Body",
        ["Unten rechts"] = "Bottom right", ["Unten links"] = "Bottom left", ["Oben rechts"] = "Top right", ["Oben links"] = "Top left",
        ["HALTEN"] = "HOLD", ["UMSCHALTEN"] = "TOGGLE", ["IMMER"] = "ALWAYS", ["Taste drücken …"] = "Press a key …",
        ["AN"] = "ON", ["AUS"] = "OFF", ["VERBUNDEN"] = "CONNECTED", ["IM RUN"] = "IN A RUN",
        ["WARTET AUF DAS SPIEL"] = "WAITING FOR THE GAME", ["!WARTET AUF DAS SPIEL"] = "!WAITING FOR THE GAME",

        // The book around the pages
        ["Codex des Kults"] = "Codex of the Cult", ["DER JÄGER"] = "THE HUNTER", ["kein Spiel"] = "no game", ["leer"] = "empty",
        ["Kultist"] = "Cultist", ["Ghul"] = "Ghoul", ["Schlächter"] = "Butcher",
        ["„Wer zielt, wenn das Blut für ihn zielt?“"] = "“Who aims, when the blood aims for him?”",
        ["„Das Fleisch ist schwach. Das Buch nicht.“"] = "“The flesh is weak. The book is not.”",
        ["„Die Nacht dauert, solange du es willst.“"] = "“The night lasts as long as you want it to.”",
        ["„Gold vergießt sich leichter als Blut.“"] = "“Gold is spilled more easily than blood.”",
        ["„Selbst der Kult wählt seine Farben.“"] = "“Even the cult chooses its colours.”",
        ["„Jede Nacht beginnt mit einem Blick ins Buch.“"] = "“Every night begins with a look into the book.”",

        // Notices
        ["Bloodshed ist nicht verbunden. Starte zuerst das Spiel."] = "Bloodshed is not connected. Start the game first.",
        ["Code kopiert. Schick ihn einfach weiter."] = "Code copied. Just pass it on.",
        ["In der Zwischenablage ist kein Codex-Code."] = "There is no Codex code on the clipboard.",
        ["Der Code ist beschädigt."] = "The code is damaged.",
    };

    private static readonly Lazy<Dictionary<string, string>> Upper = new(() =>
    {
        var upper = new Dictionary<string, string>();
        foreach (var (german, english) in ToEnglish)
            upper.TryAdd(german.ToUpperInvariant(), english.ToUpperInvariant());
        return upper;
    });
}
