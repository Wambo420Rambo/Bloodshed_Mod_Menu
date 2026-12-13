using System.ComponentModel;
using System.Numerics;
using BloodshedMenu.Controls;
using BloodshedMenu.Look;
using Laniakea;

namespace BloodshedMenu;

public enum AimTarget
{
    [Description("Nächster")] Closest,
    [Description("Wenigste HP")] LowestHealth,
    [Description("Elite zuerst")] EliteFirst,
}

public enum AimSpot
{
    [Description("Kopf")] Head,
    [Description("Brust")] Chest,
    [Description("Körpermitte")] Body,
}

public enum GameSpeed
{
    [Description("0,25x")] Quarter,
    [Description("0,5x")] Half,
    [Description("1,0x")] Normal,
    [Description("1,5x")] Fast,
    [Description("2,0x")] Double,
    [Description("3,0x")] Triple,
}

public enum Language
{
    [Description("English")] English,
    [Description("Deutsch")] German,
}

public enum NoticeCorner
{
    [Description("Unten rechts")] BottomRight,
    [Description("Unten links")] BottomLeft,
    [Description("Oben rechts")] TopRight,
    [Description("Oben links")] TopLeft,
}

/// <summary>
/// The Codex: six chapters, each a [Page]. Column 0 is the left page of the book, Column 1 the right one.
/// The plugin reads these names over the bridge. Every [BloodButton] int is a trigger the plugin
/// watches (it acts when the number goes up), because a hand-drawn button can't send a [Button] press.
/// </summary>
public sealed class Settings
{
    // ── I · Dashboard ────────────────────────────────────────────────────────
    [Page("Dashboard", Icon = Icon.Monitor)]
    [Section("Lage")]
    [BloodStatus(Lamp = true, Label = "Bloodshed")]
    public string Connection => Live.Connected ? (Live.InRun ? "IM RUN" : "VERBUNDEN") : "!WARTET AUF DAS SPIEL";

    [BloodMeter(MeterKind.Health, Label = "Leben")]
    public float LifeShare => Live.Hp / Live.MaxHp;

    [BloodMeter(MeterKind.Experience, Label = "Erfahrung")]
    public float XpShare => Live.XpPercent / 100f;

    [BloodStatus(Label = "Kills / Zeit")]
    public string KillsAndTime => $"{Live.Kills} · {Live.Clock}";

    [BloodStatus(Label = "Gegner in der Nähe")]
    public string EnemiesAlive => Live.Enemies.ToString();

    [Section("Blutzoll")]
    [BloodGraph(Label = "Kills pro Minute")]
    public float[] KillRate => Live.KillsPerMinute.ToArray();

    [Section("Aktive Riten", Column = 1)]
    [BloodStatus(Label = "Godmode")] public string GodmodeState => On(Godmode);
    [BloodStatus(Label = "Aimbot")] public string AimbotState => On(Aimbot);
    [BloodStatus(Label = "ESP")] public string EspState => On(EspBoxes || EspHealth || EspNames);
    [BloodStatus(Label = "Unendlich Munition")] public string AmmoState => On(InfiniteAmmo);
    [BloodStatus(Label = "XP-Multiplikator")] public string XpState => XpLevel > 1 ? $"×{XpLevel}" : "AUS";

    [Section("Schnelle Riten", Column = 1)]
    [BloodButton("VOLL HEILEN", Plate = Plate.Success)] public int SetHealth;
    [BloodButton("ALLE GEGNER TÖTEN", Plate = Plate.Danger)] public int KillAll;

    // ── II · Combat ──────────────────────────────────────────────────────────
    [Page("Combat", Icon = Icon.Aim)]
    [Section("Aimbot")]
    [BloodSwitch(Label = "Aimbot")] public bool Aimbot;
    [BloodSlider(1, 99, Step = 1, Label = "Smoothing")] public float AimSmoothing = 10;
    [BloodSlider(50, 400, Step = 10, Label = "Radius", Suffix = " px")] public float AimRadius = 150;
    [BloodStepper(Label = "Zielpunkt")] public AimSpot AimSpot = AimSpot.Chest;
    [BloodStepper(Label = "Ziel")] public AimTarget AimTarget = AimTarget.Closest;
    [BloodBind(Label = "Ziel-Taste")] public Bind AimKey = new(Key.Mouse4, BindMode.Always);
    [BloodSwitch(Label = "Aim-Kreis zeigen")] public bool DrawCircle = true;

    [Section("Waffen")]
    [BloodSwitch(Label = "Unendlich Munition")] public bool InfiniteAmmo;
    [BloodSwitch(Label = "Kein Überhitzen")] public bool NoOverheat;
    [BloodSwitch(Label = "Kein Nachladen")] public bool NoReload;
    [BloodSwitch(Label = "Immer präzise")] public bool AlwaysPrecise;

    [Section("ESP", Column = 1)]
    [BloodSwitch(Label = "Boxen um Gegner")] public bool EspBoxes;
    [BloodSwitch(Label = "Lebensbalken")] public bool EspHealth = true;
    [BloodSwitch(Label = "Name und Distanz")] public bool EspNames;
    [BloodSwitch(Label = "Elite hervorheben")] public bool EspElite = true;
    [ColorVial(Label = "Farbe")] public Vector4 EspColor = ColorVialControl.Inks[0];

    [Section("Schaden", Column = 1)]
    [SkullRating(Label = "Multiplikator", Words = ["×1", "×1", "×2", "×3", "×5", "×10"])] public int DamageLevel = 1;

    [Section("Vorschau", Column = 1)]
    [SightPreview(Label = "Vorschau")]
    public Sight Preview => new(AimRadius, Aimbot || DrawCircle, AimSpot, EspBoxes, EspHealth, EspNames, EspElite, EspColor);

    // ── III · Player ─────────────────────────────────────────────────────────
    [Page("Player", Icon = Icon.User)]
    [Section("Leben")]
    [BloodSwitch(Label = "Godmode")] public bool Godmode;
    [BloodCounter(1, 9999, Digits = 0, Label = "Max HP")] public int MaxHp = 150;
    [BloodButton("MAX HP SETZEN")] public int ApplyMaxHp;
    [BloodButton("HEILEN", Plate = Plate.Success)] public int Heal;

    [Section("Bewegung")]
    [BloodSlider(0.5f, 3f, Step = 0.1f, Format = "0.0", Suffix = "x", Label = "Tempo")] public float MoveSpeed = 1f;
    [BloodSlider(0.5f, 3f, Step = 0.1f, Format = "0.0", Suffix = "x", Label = "Sprungkraft")] public float JumpForce = 1f;
    [BloodSlider(0.2f, 2f, Step = 0.1f, Format = "0.0", Suffix = "x", Label = "Schwerkraft")] public float Gravity = 1f;
    [BloodSwitch(Label = "Unendlich Luftsprünge")] public bool InfiniteAirJumps;
    [BloodSwitch(Label = "Bunnyhop")] public bool Bunnyhop;
    [BloodSwitch(Label = "Dash ohne Abklingzeit")] public bool NoDashCooldown;
    [BloodSwitch(Label = "Kein Rückstoß")] public bool NoKnockback;

    [Section("Attribute", Column = 1)]
    [SkullRating(Label = "Might", Words = ["±0", "+10%", "+20%", "+30%", "+40%", "+50%"])] public int Might;
    [SkullRating(Label = "Area", Words = ["±0", "+10%", "+20%", "+30%", "+40%", "+50%"])] public int Area;
    [SkullRating(Label = "Cooldown", Words = ["±0", "-10%", "-20%", "-30%", "-40%", "-50%"])] public int Cooldown;
    [SkullRating(Label = "Luck", Words = ["±0", "+10%", "+20%", "+30%", "+40%", "+50%"])] public int Luck;
    [SkullRating(Label = "Attraction", Words = ["±0", "+10%", "+20%", "+30%", "+40%", "+50%"])] public int Attraction;
    [SkullRating(Label = "Armor", Words = ["±0", "+1", "+2", "+3", "+4", "+5"])] public int Armor;
    [BloodButton("WERTE ÜBERNEHMEN", Plate = Plate.Danger)] public int ApplyStats;

    // ── IV · Run ─────────────────────────────────────────────────────────────
    [Page("Run", Icon = Icon.Radar)]
    [Section("Erfahrung")]
    [BloodStatus(Label = "Aktuelles Level")]
    public string CurrentLevel => Live.Connected && Live.InRun ? $"LVL {Live.Level} · {Live.XpPercent:0} %" : "-";
    [SkullRating(Label = "XP-Multiplikator", Words = ["×1", "×1", "×2", "×3", "×5", "×10"])] public int XpLevel = 1;
    [BloodCounter(1, 200, Digits = 0, Label = "Level setzen")] public int TargetLevel = 20;
    [BloodButton("LEVEL SETZEN")] public int ApplyLevel;
    [BloodButton("+1 LEVEL", Plate = Plate.Success)] public int AddLevel;
    [BloodButton("XP-MAGNET: ALLES EINSAMMELN")] public int CollectXp;

    [Section("Aufstieg")]
    [BloodSwitch(Label = "Unendlich Rerolls")] public bool InfiniteRerolls;
    [BloodSwitch(Label = "Unendlich Holds")] public bool InfiniteHolds;
    [BloodSwitch(Label = "Unendlich Aways")] public bool InfiniteAways;

    [Section("Die Horde", Column = 1)]
    [BloodSwitch(Label = "Spawns aus")] public bool NoSpawns;
    [BloodSwitch(Label = "Camping-Strafe aus")] public bool NoCamping;
    [BloodButton("HORDE ENTFERNEN", Plate = Plate.Danger)] public int ClearHorde;

    [Section("Zeit", Column = 1)]
    [BloodSwitch(Label = "Timer anhalten")] public bool FreezeTimer;
    [BloodStepper(Label = "Spieltempo")] public GameSpeed GameSpeed = GameSpeed.Normal;

    // ── V · Economy ──────────────────────────────────────────────────────────
    [Page("Economy", Icon = Icon.Layers)]
    [Section("Opfergaben")]
    [GiftRow(1, 99_999, Label = "Revives")] public Vector2 GiftRevives = new(99, 0);
    [GiftRow(1, 99_999, Label = "Re-Rolls")] public Vector2 GiftRerolls = new(99, 0);
    [GiftRow(1, 99_999, Label = "Aways")] public Vector2 GiftAways = new(99, 0);
    [GiftRow(1, 99_999, Label = "Holds")] public Vector2 GiftHolds = new(99, 0);
    [GiftRow(1, 99_999, Label = "Tickets")] public Vector2 GiftTickets = new(99, 0);
    [GiftRow(1, 99_999, Label = "Super Tickets")] public Vector2 GiftSuperTickets = new(10, 0);
    [GiftRow(1, 9_999_999, Label = "Münzen")] public Vector2 GiftCoins = new(100_000, 0);
    [BloodButton("ALLE OPFERGABEN GEBEN", Plate = Plate.Success)] public int AddGifts;

    [Section("Freischalten", Column = 1)]
    [BloodButton("ALLES FREISCHALTEN", Plate = Plate.Danger)] public int UnlockAll;
    [BloodButton("ALLE ACHIEVEMENTS")] public int SetAchievements;

    [Section("Speichern", Column = 1)]
    [BloodSwitch(Label = "Nach jeder Gabe speichern")] public bool SaveAfterGift = true;
    [BloodButton("FORCE SAVE", Plate = Plate.Success)] public int ForceSave;

    // ── VI · Look ────────────────────────────────────────────────────────────
    [Page("Look", Icon = Icon.Palette)]
    [Section("Tinte")]
    [BloodStepper(Label = "Theme")] [NotShared] public Ink Ink = Ink.FreshBlood;
    [BloodSwitch(Label = "Umblättern")] [NotShared] public bool PageTurn = true;
    [BloodSwitch(Label = "Bewegung und Glimmen")] [NotShared] public bool Motion = true;
    [BloodSwitch(Label = "Blutmond im Hintergrund")] [NotShared] public bool BloodMoon = true;

    [Section("Sprache und Meldungen")]
    [BloodStepper(Label = "Sprache")] [Personal] public Language Language = Language.English;
    [BloodStepper(Label = "Meldungen")] [NotShared] public NoticeCorner Notices = NoticeCorner.BottomRight;

    [Section("Overlay")]
    [BloodSwitch(Label = "Radar")] public bool ShowRadar = true;
    [BloodSlider(100, 300, Step = 10, Label = "Radar-Größe", Suffix = " px")] public float RadarSize = 180;
    [RadarPlacer(Label = "Radar-Position")] public Vector2 RadarPos = new(0.9f, 0.18f);

    [Section("Siegel-Buch", Column = 1)]
    [SigilVault] [NotShared] public int Vault;

    // ── VII · Arsenal ────────────────────────────────────────────────────────
    [Page("Arsenal", Icon = Icon.Shield)]
    [Section("Waffen")]
    [ArsenalList(9, Label = "Waffen")] public ArsenalView WeaponList => new('W');

    [Section("Merkmale der Waffe in der Hand")]
    [ArsenalList(5, Label = "Merkmale")] public ArsenalView TraitList => new('T');

    [Section("Passive Fähigkeiten", Column = 1)]
    [ArsenalList(7, Label = "Passive")] public ArsenalView PassiveList => new('P');

    [Section("Aktive Fähigkeiten", Column = 1)]
    [ArsenalList(6, Label = "Aktive")] public ArsenalView ActiveList => new('A');

    /// <summary>The Arsenal's last click for the plugin ("n:verb:kind:id"); never shown, never in share codes.
    /// Not [NotShared]: Laniakea only sends shared settings over the bridge.</summary>
    [Saved] public string CatalogAction = "";

    private static string On(bool on) => on ? "AN" : "AUS";
}
