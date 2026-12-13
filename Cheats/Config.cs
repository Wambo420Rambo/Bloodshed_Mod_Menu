using Laniakea.Bridge;
using UnityEngine;

namespace mod_menu
{
    // Names and values match the menu's enums (Menu/Settings.cs): the bridge sends enums by name.
    internal enum AimTarget { Closest, LowestHealth, EliteFirst }
    internal enum AimSpot { Head, Chest, Body }
    internal enum GameSpeed { Quarter, Half, Normal, Fast, Double, Triple }

    /// <summary>Every setting the plugin reads from the Codex, refreshed once per frame.</summary>
    internal static class Cfg
    {
        // Combat
        public static bool Aimbot, DrawCircle = true;
        public static float AimSmoothing = 10f, AimRadius = 150f;
        public static AimSpot AimSpot = AimSpot.Chest;
        public static AimTarget AimTarget;
        public static LinkBind AimKey = new("None", LinkBindMode.Always);
        public static bool InfiniteAmmo, NoOverheat, NoReload;
        public static bool EspBoxes, EspHealth = true, EspNames, EspElite = true;
        public static Color EspColor = new(1f, 0.23f, 0.18f, 1f);
        public static int DamageLevel = 1;

        // Player
        public static bool Godmode, InfiniteAirJumps, Bunnyhop, NoDashCooldown;
        public static int MaxHp = 150;
        public static float MoveSpeed = 1f, JumpForce = 1f, Gravity = 1f;
        public static int Might, Area, Cooldown, Luck, Attraction, Armor;

        // Run
        public static int XpLevel = 1, TargetLevel = 20;
        public static bool InfiniteRerolls, InfiniteHolds, InfiniteAways, NoSpawns, NoCamping, FreezeTimer;
        public static GameSpeed GameSpeed = GameSpeed.Normal;

        // Economy
        public static int GiftRevives = 99, GiftRerolls = 99, GiftAways = 99, GiftHolds = 99, GiftTickets = 99, GiftSuperTickets = 10, GiftCoins = 100_000;
        public static bool ShowRadar = true;
        public static Vector2 RadarPos = new(0.9f, 0.18f);
        public static bool AlwaysPrecise, NoKnockback;
        public static bool English = true;
        public static float RadarSize = 180f;
        public static bool SaveAfterGift = true;

        /// <summary>The skull ratings' multipliers, as the menu words them: ×1 ×1 ×2 ×3 ×5 ×10.</summary>
        public static float Multiplier(int skulls) => skulls switch
        {
            <= 1 => 1f,
            2 => 2f,
            3 => 3f,
            4 => 5f,
            _ => 10f,
        };

        public static float Speed(GameSpeed speed) => speed switch
        {
            GameSpeed.Quarter => 0.25f,
            GameSpeed.Half => 0.5f,
            GameSpeed.Fast => 1.5f,
            GameSpeed.Double => 2f,
            GameSpeed.Triple => 3f,
            _ => 1f,
        };

        public static void Read(LaniakeaLink link)
        {
            English = link.Get("Language") != "German";
            Aimbot = link.Get("Aimbot", false);
            AlwaysPrecise = link.Get("AlwaysPrecise", false);
            NoKnockback = link.Get("NoKnockback", false);
            RadarPos = Pair(link.Get("RadarPos"), RadarPos);
            DrawCircle = link.Get("DrawCircle", true);
            AimRadius = Mathf.Clamp(link.Get("AimRadius", 150f), 20f, 800f);
            AimSmoothing = Mathf.Clamp(link.Get("AimSmoothing", 10f), 1f, 99f);
            AimSpot = link.Get("AimSpot", AimSpot.Chest);
            AimTarget = link.Get("AimTarget", AimTarget.Closest);
            AimKey = link.GetBind("AimKey", new LinkBind("None", LinkBindMode.Always));
            InfiniteAmmo = link.Get("InfiniteAmmo", false);
            NoOverheat = link.Get("NoOverheat", false);
            NoReload = link.Get("NoReload", false);
            EspBoxes = link.Get("EspBoxes", false);
            EspHealth = link.Get("EspHealth", true);
            EspNames = link.Get("EspNames", false);
            EspElite = link.Get("EspElite", true);
            EspColor = ParseColour(link.Get("EspColor"), EspColor);
            DamageLevel = link.Get("DamageLevel", 1);

            Godmode = link.Get("Godmode", false);
            MaxHp = Mathf.Clamp(link.Get("MaxHp", 150), 1, 9999);
            MoveSpeed = Mathf.Clamp(link.Get("MoveSpeed", 1f), 0.5f, 3f);
            JumpForce = Mathf.Clamp(link.Get("JumpForce", 1f), 0.5f, 3f);
            Gravity = Mathf.Clamp(link.Get("Gravity", 1f), 0.2f, 2f);
            InfiniteAirJumps = link.Get("InfiniteAirJumps", false);
            Bunnyhop = link.Get("Bunnyhop", false);
            NoDashCooldown = link.Get("NoDashCooldown", false);
            Might = link.Get("Might", 0);
            Area = link.Get("Area", 0);
            Cooldown = link.Get("Cooldown", 0);
            Luck = link.Get("Luck", 0);
            Attraction = link.Get("Attraction", 0);
            Armor = link.Get("Armor", 0);

            XpLevel = link.Get("XpLevel", 1);
            TargetLevel = Mathf.Clamp(link.Get("TargetLevel", 20), 1, 200);
            InfiniteRerolls = link.Get("InfiniteRerolls", false);
            InfiniteHolds = link.Get("InfiniteHolds", false);
            InfiniteAways = link.Get("InfiniteAways", false);
            NoSpawns = link.Get("NoSpawns", false);
            NoCamping = link.Get("NoCamping", false);
            FreezeTimer = link.Get("FreezeTimer", false);
            GameSpeed = link.Get("GameSpeed", GameSpeed.Normal);

            GiftRevives = Amount(link, "GiftRevives", 99);
            GiftRerolls = Amount(link, "GiftRerolls", 99);
            GiftAways = Amount(link, "GiftAways", 99);
            GiftHolds = Amount(link, "GiftHolds", 99);
            GiftTickets = Amount(link, "GiftTickets", 99);
            GiftSuperTickets = Amount(link, "GiftSuperTickets", 10);
            GiftCoins = Amount(link, "GiftCoins", 100_000);
            ShowRadar = link.Get("ShowRadar", true);
            RadarSize = Mathf.Clamp(link.Get("RadarSize", 180f), 100f, 300f);
            SaveAfterGift = link.Get("SaveAfterGift", true);
        }

        /// <summary>An offering row is "amount,presses" (a Vector2): the amount part.</summary>
        private static int Amount(LaniakeaLink link, string name, int fallback)
        {
            var text = link.Get(name);
            if (string.IsNullOrEmpty(text)) return fallback;
            var first = text.Split(',')[0];
            return float.TryParse(first, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v)
                ? Mathf.Max(0, Mathf.RoundToInt(v))
                : fallback;
        }

        /// <summary>"x,y" as the bridge sends a Vector2, each part clamped to 0–1.</summary>
        private static Vector2 Pair(string text, Vector2 fallback)
        {
            if (string.IsNullOrEmpty(text)) return fallback;
            var parts = text.Split(',');
            if (parts.Length != 2) return fallback;
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            var any = System.Globalization.NumberStyles.Float;
            return float.TryParse(parts[0], any, inv, out var x) && float.TryParse(parts[1], any, inv, out var y)
                ? new Vector2(Mathf.Clamp01(x), Mathf.Clamp01(y))
                : fallback;
        }

        /// <summary>"r,g,b,a" with 0–1 parts, as the bridge sends a Vector4.</summary>
        private static Color ParseColour(string text, Color fallback)
        {
            if (string.IsNullOrEmpty(text)) return fallback;
            var parts = text.Split(',');
            if (parts.Length != 4) return fallback;
            var c = new float[4];
            for (var i = 0; i < 4; i++)
                if (!float.TryParse(parts[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out c[i]))
                    return fallback;
            return new Color(c[0], c[1], c[2], c[3]);
        }
    }

    public partial class ModMenuBehaviour
    {
        private void ReadSettings()
        {
            Cfg.Read(_link);
            _aimbotEnabled = Cfg.Aimbot;
            _drawCircle = Cfg.DrawCircle;
            _circleRadius = Cfg.AimRadius;
            _aimSmoothing = Cfg.AimSmoothing;
            _bunnyhopEnabled = Cfg.Bunnyhop;
            Patches.Godmode = Cfg.Godmode;
            Patches.AlwaysPrecise = Cfg.AlwaysPrecise;
            Patches.NoKnockback = Cfg.NoKnockback;
            Patches.DamageMultiplier = Cfg.Multiplier(Cfg.DamageLevel);
            Patches.XpMultiplier = Cfg.Multiplier(Cfg.XpLevel);
        }
    }
}
