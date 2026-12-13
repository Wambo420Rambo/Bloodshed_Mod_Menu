using com8com1.SCFPS;
using UnityEngine;

namespace mod_menu
{
    /// <summary>
    /// Keeps the game's clock honest around the Codex's pause and the game-speed setting.
    /// The game pauses itself when it loses focus and later puts back the time scale it saw then; if the
    /// Codex had the game paused (0) at that moment, the game would come back frozen. While a run is in
    /// plain gameplay (no pause menu, no level-up, no terminal) and the Codex is closed, a time scale of 0
    /// that lasts more than a moment can only be that leftover, so it is undone.
    /// </summary>
    public partial class ModMenuBehaviour
    {
        private const float FrozenGrace = 0.75f;
        private float _frozenSince = -1f;

        private static bool InPlainGameplay() =>
            GameplayManager.TryGetInstance(out var gm) && gm != null &&
            gm.sessionGameplayState == SessionGameplayState.Gameplay &&
            !gm.choosingUpgrade && !gm.choosingTrait;

        /// <summary>The time scale the run should have right now: the menu's game speed, else normal.</summary>
        private static float WantedTimeScale() => Cfg.Speed(Cfg.GameSpeed);

        private void GuardTimeScale()
        {
            if (_menuOpen || !Application.isFocused || Time.timeScale > 0f || !InPlainGameplay())
            {
                _frozenSince = -1f;
                return;
            }

            if (_frozenSince < 0f) { _frozenSince = Time.unscaledTime; return; }
            if (Time.unscaledTime - _frozenSince < FrozenGrace) return;

            Time.timeScale = WantedTimeScale();
            _frozenSince = -1f;
            Plugin.Log.LogWarning("The game stayed frozen after a pause; time scale restored.");
        }
    }
}
