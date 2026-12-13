using Il2CppInterop.Runtime.Attributes;
using com8com1.SCFPS;
using UnityEngine;

namespace mod_menu
{
    public partial class ModMenuBehaviour
    {
        private const float StatInterval = 0.25f;

        private readonly Scaled _moveSpeed = new();
        private readonly Scaled _jumpForce = new();
        private readonly Scaled _gravity = new();
        private readonly Scaled _dashCooldown = new();
        private readonly Scaled _might = new();
        private readonly Scaled _area = new();
        private readonly Scaled _cooldown = new();
        private readonly Scaled _luck = new();
        private readonly Scaled _attraction = new();
        private readonly Scaled _armor = new();

        private bool _bunnyhopEnabled;
        private bool _airJumpsOn;
        private bool _canAirJumpBefore;
        private bool _godmodeOn;
        private bool _invulnerableBefore;
        private float _statTimer;

        private void UpdatePlayer()
        {
            if (_controller != null) _controller.autoBunnyHop = _bunnyhopEnabled;

            UpdateGodmode();
            UpdateAirJumps();

            _statTimer -= Time.deltaTime;
            if (_statTimer > 0f) return;
            _statTimer = StatInterval;
            SettleMaxHp();
            UpdateMovement();
            UpdateStats();
        }

        // ── Life ──────────────────────────────────────────────────────────

        private void UpdateGodmode()
        {
            if (_health == null) return;

            if (Cfg.Godmode != _godmodeOn)
            {
                _godmodeOn = Cfg.Godmode;
                if (_godmodeOn) _invulnerableBefore = _health.invulnerable;
                _health.invulnerable = _godmodeOn || _invulnerableBefore;
            }

            // Belt and braces: whatever still gets through is healed straight back.
            if (_godmodeOn && _health.currentHealth < MaxLife()) _health.SetHealth(MaxLife(), _player);
        }

        /// <summary>The maximum life the game actually uses (its Health), else the stat.</summary>
        private float MaxLife()
        {
            if (_health != null && _health.maximumHealth > 0f) return _health.maximumHealth;
            return _stats != null && _stats.MaxHp > 0f ? _stats.MaxHp : 100f;
        }

        private void Heal()
        {
            if (_health == null) { Plugin.Log.LogWarning("Health component not found."); return; }
            var max = MaxLife();
            _health.SetHealth(max, _player);
            Done($"Healed: {max:0} HP", $"Geheilt: {max:0} HP");
        }

        // The game works its own modifiers (character, items) into the stat, so 180 can land as 172.
        // After setting, the result is checked a few times and the stat nudged until the real maximum matches.
        private float _maxHpTarget;
        private int _maxHpTries;

        private void ApplyMaxHp()
        {
            _maxHpTarget = Cfg.MaxHp;
            _maxHpTries = 0;
            if (_stats != null) _stats.MaxHp = _maxHpTarget;
            if (_health != null) _health.maximumHealth = _maxHpTarget;
        }

        private void SettleMaxHp()
        {
            if (_maxHpTarget <= 0f) return;
            var actual = MaxLife();
            if (Mathf.Abs(actual - _maxHpTarget) < 0.5f || _maxHpTries >= 8)
            {
                if (_health != null) _health.SetHealth(actual, _player);
                Done($"Max HP: {actual:0}", $"Max HP: {actual:0}");
                _maxHpTarget = 0f;
                return;
            }

            _maxHpTries++;
            if (_stats != null && actual > 0f) _stats.MaxHp *= _maxHpTarget / actual;
            if (_stats != null) _stats.RecalculateStats();
        }

        // ── Movement ──────────────────────────────────────────────────────

        private void UpdateMovement()
        {
            if (_controller == null) return;

            var speed = Cfg.MoveSpeed;
            if (_moveSpeed.Next(_controller.moveSpeedFactor, Factor(speed)) is { } s) _controller.moveSpeedFactor = s;
            var jump = Cfg.JumpForce;
            if (_jumpForce.Next(_controller.playerJumpForce, Factor(jump)) is { } j) _controller.playerJumpForce = j;
            var gravity = Cfg.Gravity;
            if (_gravity.Next(_controller.playerGravity, Factor(gravity)) is { } g) _controller.playerGravity = g;

            var dash = _controller.playerDash;
            if (dash != null && _dashCooldown.Next(dash.dashCooldown, Cfg.NoDashCooldown ? (System.Func<float, float>)(_ => 0f) : null) is { } d)
                dash.dashCooldown = d;
        }

        private void UpdateAirJumps()
        {
            if (_controller == null) return;

            if (Cfg.InfiniteAirJumps != _airJumpsOn)
            {
                _airJumpsOn = Cfg.InfiniteAirJumps;
                if (_airJumpsOn) _canAirJumpBefore = _controller.canAirJump;
                else _controller.canAirJump = _canAirJumpBefore;
            }

            if (!_airJumpsOn) return;
            _controller.canAirJump = true;
            if (_controller.airJumpsLeft < 2) _controller.airJumpsLeft = 2;
        }

        // ── Attributes ────────────────────────────────────────────────────

        private void UpdateStats()
        {
            if (_stats == null) return;

            if (_might.Next(_stats.Might, Percent(Cfg.Might)) is { } might) _stats.Might = might;
            if (_area.Next(_stats.Area, Percent(Cfg.Area)) is { } area) _stats.Area = area;
            if (_cooldown.Next(_stats.Cooldown, Percent(-Cfg.Cooldown)) is { } cooldown) _stats.Cooldown = cooldown;
            if (_luck.Next(_stats.Luck, Percent(Cfg.Luck)) is { } luck) _stats.Luck = luck;
            if (_attraction.Next(_stats.Attraction, Percent(Cfg.Attraction)) is { } attraction) _stats.Attraction = attraction;
            var armor = Cfg.Armor;
            if (_armor.Next(_stats.Armor, armor > 0 ? (System.Func<float, float>)(game => game + armor) : null) is { } a) _stats.Armor = a;
        }

        /// <summary>"Werte übernehmen": the attributes follow the skulls all the time; this applies them right now.</summary>
        private void ResampleStats()
        {
            UpdateStats();
            Done("Attributes applied", "Attribute übernommen");
        }

        /// <summary>Each skull is ±10 %; none leaves the game's value alone.</summary>
        [HideFromIl2Cpp]
        private static System.Func<float, float> Percent(int skulls) =>
            skulls == 0 ? null : game => game * (1f + skulls * 0.1f);

        [HideFromIl2Cpp]
        private static System.Func<float, float> Factor(float factor) =>
            Mathf.Approximately(factor, 1f) ? null : game => game * factor;

        // ── Restore ───────────────────────────────────────────────────────

        private void RestorePlayer()
        {
            if (_controller != null)
            {
                if (_moveSpeed.Restore() is { } s) _controller.moveSpeedFactor = s;
                if (_jumpForce.Restore() is { } j) _controller.playerJumpForce = j;
                if (_gravity.Restore() is { } g) _controller.playerGravity = g;
                if (_controller.playerDash != null && _dashCooldown.Restore() is { } d) _controller.playerDash.dashCooldown = d;
                if (_airJumpsOn) _controller.canAirJump = _canAirJumpBefore;
            }
            _airJumpsOn = false;

            if (_health != null && _godmodeOn) _health.invulnerable = _invulnerableBefore;
            _godmodeOn = false;

            if (_stats != null)
            {
                if (_might.Restore() is { } might) _stats.Might = might;
                if (_area.Restore() is { } area) _stats.Area = area;
                if (_cooldown.Restore() is { } cooldown) _stats.Cooldown = cooldown;
                if (_luck.Restore() is { } luck) _stats.Luck = luck;
                if (_attraction.Restore() is { } attraction) _stats.Attraction = attraction;
                if (_armor.Restore() is { } armor) _stats.Armor = armor;
            }
            ForgetPlayerOriginals();
        }

        /// <summary>A new scene brings a new player: what was remembered about the old one no longer applies.</summary>
        private void ForgetPlayerOriginals()
        {
            _moveSpeed.Forget(); _jumpForce.Forget(); _gravity.Forget(); _dashCooldown.Forget();
            _might.Forget(); _area.Forget(); _cooldown.Forget(); _luck.Forget(); _attraction.Forget(); _armor.Forget();
            _airJumpsOn = false;
            _godmodeOn = false;
        }
    }
}
