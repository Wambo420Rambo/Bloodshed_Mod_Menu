using com8com1.SCFPS;
using HarmonyLib;

namespace mod_menu
{
    /// <summary>
    /// Hooks into the game's own damage and experience code, so godmode, the damage multiplier and the
    /// XP multiplier work for every source (bullets, explosions, buffs, pickups) without chasing each one.
    /// </summary>
    [HarmonyPatch]
    internal static class Patches
    {
        public static bool Godmode;
        public static bool AlwaysPrecise;
        public static bool NoKnockback;
        public static float DamageMultiplier = 1f;
        public static float XpMultiplier = 1f;

        public static void Reset()
        {
            Godmode = false;
            AlwaysPrecise = false;
            NoKnockback = false;
            DamageMultiplier = 1f;
            XpMultiplier = 1f;
        }

        [HarmonyPatch(typeof(Health), nameof(Health.Damage))]
        [HarmonyPrefix]
        private static bool BeforeDamage(Health __instance, ref float damage)
        {
            if (__instance == null) return true;
            if (__instance.isPlayer) return !Godmode;   // false skips the game's Damage: no hit at all
            if (DamageMultiplier > 1f) damage *= DamageMultiplier;
            return true;
        }

        // The player's own hit path, in case a hit reaches the stats without going through Health.Damage.
        [HarmonyPatch(typeof(PlayerStats), nameof(PlayerStats.TakeDamage))]
        [HarmonyPrefix]
        private static bool BeforePlayerTakesDamage() => !Godmode;

        [HarmonyPatch(typeof(PlayerStats), nameof(PlayerStats.AddXp))]
        [HarmonyPrefix]
        private static void BeforeAddXp(ref float amount)
        {
            if (XpMultiplier > 1f && amount > 0f) amount *= XpMultiplier;
        }

        // ── Always precise: shooting and walking no longer cost aim precision ──
        [HarmonyPatch(typeof(AimPrecisionHandler), nameof(AimPrecisionHandler.ReducePrecision))]
        [HarmonyPrefix]
        private static bool BeforeReducePrecision() => !AlwaysPrecise;

        [HarmonyPatch(typeof(AimPrecisionHandler), nameof(AimPrecisionHandler.ReducePrecisionByWalking))]
        [HarmonyPrefix]
        private static bool BeforeReducePrecisionByWalking() => !AlwaysPrecise;

        // ── No knockback: hits no longer push the player ──
        [HarmonyPatch(typeof(Q3PlayerController), nameof(Q3PlayerController.SetKnockbackForce))]
        [HarmonyPrefix]
        private static bool BeforePlayerKnockback() => !NoKnockback;

        [HarmonyPatch(typeof(KnockbackHandler), nameof(KnockbackHandler.AddImpact))]
        [HarmonyPrefix]
        private static bool BeforeAddImpact(KnockbackHandler __instance)
        {
            if (!NoKnockback || __instance == null) return true;
            return __instance.GetComponent<Q3PlayerController>() == null;   // enemies still fly
        }
    }
}
