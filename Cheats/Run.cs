using com8com1.SCFPS;
using UnityEngine;

namespace mod_menu
{
    public partial class ModMenuBehaviour
    {
        private const float WorldInterval = 1f;
        private const int LevelUpChoices = 9;

        private float _worldTimer;
        private bool _spawnsOff;
        private bool _campingOff;
        private bool _timerFrozen;
        private bool _speedChanged;

        private void UpdateRun()
        {
            UpdateLevelUpChoices();
            UpdateLevelGoal();
            UpdateGameSpeed();

            _worldTimer -= Time.deltaTime;
            if (_worldTimer > 0f) return;
            _worldTimer = WorldInterval;
            UpdateSpawns();
            UpdateCamping();
            UpdateTimer();
        }

        // ── Experience ────────────────────────────────────────────────────

        private int _levelGoal;
        private float _levelStepAt;

        /// <summary>
        /// Up: queues one real level-up per level, so the game shows its upgrade choice each time (after the
        /// Codex closes). Down: sets the level directly, as the game has no level-down.
        /// </summary>
        private void ApplyLevel()
        {
            if (_stats == null) return;
            var target = Cfg.TargetLevel;
            if (target <= _stats.level)
            {
                _levelGoal = 0;
                _stats.SetLevel(target);
                Done($"Level {target}", $"Level {target}");
                return;
            }

            _levelGoal = target;
            var count = target - _stats.level;
            Done($"{count} level-ups queued: choose your upgrades in game", $"{count} Level-ups bereit: Upgrades im Spiel wählen");
        }

        /// <summary>One queued level at a time, only while plain gameplay runs (no open level-up screen).</summary>
        private void UpdateLevelGoal()
        {
            if (_levelGoal <= 0 || _stats == null) return;
            if (_stats.level >= _levelGoal) { _levelGoal = 0; return; }
            if (_menuOpen || !InPlainGameplay() || Time.unscaledTime < _levelStepAt) return;

            _levelStepAt = Time.unscaledTime + 0.6f;
            FillToNextLevel();
        }

        private void FillToNextLevel()
        {
            var missing = Mathf.Max(0.01f, _stats.experienceCap - _stats.experience + 0.01f);
            var multiplier = Patches.XpMultiplier;
            Patches.XpMultiplier = 1f;
            _stats.AddXp(missing);
            Patches.XpMultiplier = multiplier;
        }

        /// <summary>Fills the bar to the next level, so the game's own level-up (and its choice of upgrades) happens.</summary>
        private void AddOneLevel()
        {
            if (_stats == null) return;
            FillToNextLevel();
            Done("+1 level", "+1 Level");
        }

        private void CollectAllXp()
        {
            var items = Object.FindObjectOfType<ItemManager>();
            if (items == null) { Plugin.Log.LogWarning("ItemManager not found."); return; }
            items.AttractXpItemsInRange(100_000f);
            Done("XP magnet: all collected", "XP-Magnet: alles eingesammelt");
        }

        private void UpdateLevelUpChoices()
        {
            if (_stats == null) return;
            if (Cfg.InfiniteRerolls && _stats.LevelUpReRoll < LevelUpChoices) _stats.LevelUpReRoll = LevelUpChoices;
            if (Cfg.InfiniteHolds && _stats.LevelUpHold < LevelUpChoices) _stats.LevelUpHold = LevelUpChoices;
            if (Cfg.InfiniteAways && _stats.LevelUpAway < LevelUpChoices) _stats.LevelUpAway = LevelUpChoices;
        }

        // ── The horde ─────────────────────────────────────────────────────

        private void UpdateSpawns()
        {
            // Checked every second while on: a new mission brings new spawn directors.
            if (!Cfg.NoSpawns && !_spawnsOff) return;
            foreach (var director in Object.FindObjectsOfType<SpawnDirector>())
                director.disableSpawn = Cfg.NoSpawns;
            _spawnsOff = Cfg.NoSpawns;
        }

        private void UpdateCamping()
        {
            if (!Cfg.NoCamping && !_campingOff) return;
            foreach (var detector in Object.FindObjectsOfType<CampingDetector>())
            {
                if (Cfg.NoCamping) detector.DisableCampingCheck();
                else detector.EnableCampingCheck();
            }
            _campingOff = Cfg.NoCamping;
        }

        private void ClearHorde()
        {
            var removed = 0;
            foreach (var director in Object.FindObjectsOfType<SpawnDirector>())
            {
                removed += director.GetActiveEnemies();
                director.DespawnEnemies(false);
            }
            _foes.Clear();
            Done($"Horde removed ({removed})", $"Horde entfernt ({removed})");
        }

        // ── Time ──────────────────────────────────────────────────────────

        private void UpdateTimer()
        {
            if (Cfg.FreezeTimer == _timerFrozen) return;
            var timer = Object.FindObjectOfType<TimerManager>();
            if (timer == null) return;
            timer.SetTimerStatus(Cfg.FreezeTimer ? TimerManager.TimerStatus.Paused : TimerManager.TimerStatus.Running);
            _timerFrozen = Cfg.FreezeTimer;
        }

        /// <summary>
        /// The game sets the time scale to 0 for its own pauses (level-up screen, pause menu); those are left
        /// alone, and so is the menu's pause while the Codex is open.
        /// </summary>
        private void UpdateGameSpeed()
        {
            if (_menuOpen || Time.timeScale <= 0f || !InPlainGameplay()) return;
            var speed = Cfg.Speed(Cfg.GameSpeed);
            if (!Mathf.Approximately(speed, 1f))
            {
                if (!Mathf.Approximately(Time.timeScale, speed)) Time.timeScale = speed;
                _speedChanged = true;
            }
            else if (_speedChanged)
            {
                Time.timeScale = 1f;
                _speedChanged = false;
            }
        }

        private void RestoreRun()
        {
            if (_spawnsOff)
                foreach (var director in Object.FindObjectsOfType<SpawnDirector>()) director.disableSpawn = false;
            if (_campingOff)
                foreach (var detector in Object.FindObjectsOfType<CampingDetector>()) detector.EnableCampingCheck();
            if (_timerFrozen && Object.FindObjectOfType<TimerManager>() is { } timer)
                timer.SetTimerStatus(TimerManager.TimerStatus.Running);
            if (_speedChanged && Time.timeScale > 0f) Time.timeScale = 1f;
            _spawnsOff = _campingOff = _timerFrozen = _speedChanged = false;
        }
    }
}
