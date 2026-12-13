using Laniakea.Bridge;
using System.Collections.Generic;

namespace mod_menu
{
    /// <summary>
    /// The Codex's buttons are hand-drawn, so they can't send a [Button] press. Each one is an int setting
    /// that goes up by one per click instead: a rite runs when its number rises. A number that falls (undo,
    /// reset) does nothing, and the numbers the menu sends when it connects are only remembered.
    /// </summary>
    internal static class Triggers
    {
        private static readonly Dictionary<string, System.Action> Rites = new();
        private static readonly Dictionary<string, int> Seen = new();

        public static void Add(string name, System.Action rite) => Rites[name] = rite;

        public static IEnumerable<string> Names => Rites.Keys;

        public static void Remember(string name, string valueText)
        {
            if (Count(valueText) is { } value) Seen[name] = value;
        }

        /// <summary>A button's press count: the number itself, or the second part of an offering row ("99,3").</summary>
        private static int? Count(string valueText)
        {
            if (string.IsNullOrEmpty(valueText)) return null;
            var parts = valueText.Split(',');
            var text = parts.Length == 2 ? parts[1] : parts[0];
            return float.TryParse(text, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var v)
                ? (int)System.Math.Round(v)
                : null;
        }

        /// <summary>Called for every setting change: runs the rite when a trigger's number went up.</summary>
        public static void Changed(string name, string valueText)
        {
            if (!Rites.TryGetValue(name, out var rite)) return;
            if (Count(valueText) is not { } value) return;

            var rose = Seen.TryGetValue(name, out var before) && value > before;
            Seen[name] = value;
            if (rose) rite();
        }
    }

    public partial class ModMenuBehaviour
    {
        private void RegisterTriggers()
        {
            // Dashboard / Combat
            Triggers.Add("SetHealth", () => GameActions.Run(this, Heal));
            Triggers.Add("KillAll", () => GameActions.Run(this, KillAllEnemies));
            Triggers.Add("KillAllCombat", () => GameActions.Run(this, KillAllEnemies));

            // Player
            Triggers.Add("ApplyMaxHp", () => GameActions.Run(this, ApplyMaxHp));
            Triggers.Add("Heal", () => GameActions.Run(this, Heal));
            Triggers.Add("ApplyStats", () => GameActions.Run(this, ResampleStats));

            // Run
            Triggers.Add("ApplyLevel", () => GameActions.Run(this, ApplyLevel));
            Triggers.Add("AddLevel", () => GameActions.Run(this, AddOneLevel));
            Triggers.Add("CollectXp", () => GameActions.Run(this, CollectAllXp));
            Triggers.Add("ClearHorde", () => GameActions.Run(this, ClearHorde));

            // Economy: the save lives outside a run, so these work from the main menu too.
            Triggers.Add("AddGifts", () => GameActions.Run(this, AddGifts, needsRun: false));
            // Each offering row has its own give button.
            Triggers.Add("GiftRevives", () => GameActions.Run(this, () => Give(Offering.Revives), needsRun: false));
            Triggers.Add("GiftRerolls", () => GameActions.Run(this, () => Give(Offering.Rerolls), needsRun: false));
            Triggers.Add("GiftAways", () => GameActions.Run(this, () => Give(Offering.Aways), needsRun: false));
            Triggers.Add("GiftHolds", () => GameActions.Run(this, () => Give(Offering.Holds), needsRun: false));
            Triggers.Add("GiftTickets", () => GameActions.Run(this, () => Give(Offering.Tickets), needsRun: false));
            Triggers.Add("GiftSuperTickets", () => GameActions.Run(this, () => Give(Offering.SuperTickets), needsRun: false));
            Triggers.Add("GiftCoins", () => GameActions.Run(this, () => Give(Offering.Coins), needsRun: false));
            Triggers.Add("UnlockAll", () => GameActions.Run(this, UnlockAll, needsRun: false));
            Triggers.Add("SetAchievements", () => GameActions.Run(this, SetAllAchievement, needsRun: false));
            Triggers.Add("ForceSave", () => GameActions.Run(this, ForceSave, needsRun: false));
        }

        private void RememberTriggers()
        {
            foreach (var name in Triggers.Names)
                Triggers.Remember(name, _link.Get(name));
        }

        private void OnSettingChanged(string name, string valueText)
        {
            if (name == "CatalogAction") CatalogActionChanged(valueText);
            else Triggers.Changed(name, valueText);
        }

        /// <summary>A success notice in the Codex, in its language.</summary>
        private void Done(string english, string german) => _link.Note(Cfg.English ? english : german, LinkNotice.Success);
    }
}
