using com8com1.SCFPS;
using Laniakea.Bridge;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace mod_menu
{
    /// <summary>
    /// The game half of the Codex menu: reads the settings the menu sends, runs the rites when their
    /// buttons are pressed, publishes live values for the menu's dashboard and keeps the game's cursor
    /// and clock usable while the separate menu process is open.
    /// </summary>
    public partial class ModMenuBehaviour(System.IntPtr ptr) : MonoBehaviour(ptr)
    {
        private const float ScanInterval = 0.15f;
        private const float WeaponScanInterval = 0.5f;

        private static readonly string[] NonGameplayScenes =
        {
            "00_Startup",
            "00_MainMenu",
            "00_LoadingScreenDefault",
            "MetaGame"
        };

        // ── Bridge ────────────────────────────────────────────────────────
        private LaniakeaLink _link;

        // ── Cached game references ────────────────────────────────────────
        private GameObject _player;
        private Camera _cam;
        private Q3PlayerController _controller;
        private PlayerStats _stats;
        private Health _health;

        // ── Menu state ────────────────────────────────────────────────────
        private bool _menuOpen;
        private bool _menuStateSaved;
        private float _timeScaleBefore = 1f;
        private CursorLockMode _cursorLockBefore;
        private bool _cursorVisibleBefore;

        // ── Enemy scan ────────────────────────────────────────────────────
        private float _scanTimer;
        private float _weaponScanTimer;

        private void Start()
        {
            _link = LaniakeaLink.Connect("Bloodshed");
            _link.Log += line => Plugin.Log.LogInfo("[Laniakea] " + line);
            _link.CallbackFailed += error => Plugin.Log.LogError($"A Laniakea callback failed: {error}");
            _link.MenuConnected += OnMenuConnected;
            _link.MenuLost += OnMenuLost;
            _link.MenuToggled += OnMenuToggled;
            _link.Changed += OnSettingChanged;

            RegisterTriggers();
        }

        private void Update()
        {
            if (_link == null) return;

            // Callbacks (settings, triggers, menu open/close) run here, on the game thread.
            _link.Poll();
            ReadSettings();

            if (!EnsureReferences())
            {
                PublishIdle();
                return;
            }

            _scanTimer -= Time.deltaTime;
            if (_scanTimer <= 0f)
            {
                _scanTimer = ScanInterval;
                ScanEnemies();
                PublishLive();
            }

            _weaponScanTimer -= Time.deltaTime;
            if (_weaponScanTimer <= 0f)
            {
                _weaponScanTimer = WeaponScanInterval;
                CacheWeapons();
            }

            GuardTimeScale();
            UpdateAimbot();
            UpdatePlayer();
            UpdateWeapons();
            UpdateRun();
            UpdateCatalog();
        }

        private void LateUpdate()
        {
            // The game may unpause itself under the open Codex (focus back, pause menu closed): remember
            // what it wanted, so closing the Codex puts that back, and keep the game paused meanwhile.
            if (_menuOpen && _menuStateSaved && Time.timeScale > 0f)
            {
                _timeScaleBefore = Time.timeScale;
                Time.timeScale = 0f;
            }

            // Some first-person games lock the cursor again every frame. While the
            // external menu is open, free it after the game's own LateUpdate.
            if (_menuOpen)
            {
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        private void OnGUI()
        {
            if (_player == null) return;
            DrawEsp();
            if (_aimbotEnabled && _drawCircle) DrawAimbotCircle();
            if (Cfg.ShowRadar && !_menuOpen) DrawRadar();
        }

        private void OnDestroy()
        {
            TurnEverythingOff();
            _link?.Dispose();
        }

        private void OnMenuConnected()
        {
            Plugin.Log.LogInfo("Laniakea menu connected.");
            // The trigger counters arrive with the settings: remember them so nothing fires on connect.
            RememberTriggers();
            RememberCatalogAction();
            _catalogSent = null;   // send the Arsenal again to the new menu
        }

        private void OnMenuToggled(bool open)
        {
            if (open == _menuOpen) return;
            _menuOpen = open;

            if (open)
            {
                if (!_menuStateSaved)
                {
                    _timeScaleBefore = Time.timeScale;
                    _cursorLockBefore = Cursor.lockState;
                    _cursorVisibleBefore = Cursor.visible;
                    _menuStateSaved = true;
                }

                Time.timeScale = 0f;
                if (_controller != null) _controller.enabled = false;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
                return;
            }

            RestoreMenuState();
        }

        private void OnMenuLost()
        {
            if (_menuOpen) _menuOpen = false;
            RestoreMenuState();
            TurnEverythingOff();
            Plugin.Log.LogInfo("Laniakea menu left; every feature is off.");
        }

        /// <summary>Puts the game back the way it was: every switch off, every changed value restored.</summary>
        private void TurnEverythingOff()
        {
            _aimbotEnabled = false;
            _currentTarget = null;
            _bunnyhopEnabled = false;
            if (_controller != null) _controller.autoBunnyHop = false;
            Patches.Reset();
            RestorePlayer();
            RestoreWeapons();
            RestoreRun();
        }

        private void RestoreMenuState()
        {
            if (!_menuStateSaved) return;
            // A 0 saved during plain gameplay is a leftover pause, not something the game wants.
            Time.timeScale = _timeScaleBefore <= 0f && InPlainGameplay() ? WantedTimeScale() : _timeScaleBefore;
            if (_controller != null) _controller.enabled = true;
            Cursor.lockState = _cursorLockBefore;
            Cursor.visible = _cursorVisibleBefore;
            _menuStateSaved = false;
        }

        private static bool IsIngame() =>
            System.Array.IndexOf(NonGameplayScenes, SceneManager.GetActiveScene().name) == -1;

        internal bool EnsureReferences()
        {
            if (!IsIngame())
            {
                ClearPlayerReferences();
                return false;
            }

            if (_player != null && _cam != null && _controller != null) return true;
            CachePlayerComponents();
            return _player != null && _cam != null && _controller != null;
        }

        private void CachePlayerComponents()
        {
            _player = GameObject.Find("PLAYER");
            if (_player == null)
            {
                Plugin.Log.LogWarning("PLAYER not found!");
                return;
            }

            _controller = _player.GetComponentInChildren<Q3PlayerController>();
            if (_controller == null)
                Plugin.Log.LogWarning("Q3PlayerController not found under PLAYER!");

            _stats = _controller != null && _controller.playerStats != null
                ? _controller.playerStats
                : _player.GetComponentInChildren<PlayerStats>();
            _health = _stats != null && _stats.health != null ? _stats.health : _player.GetComponentInChildren<Health>();

            foreach (var cam in _player.GetComponentsInChildren<Camera>())
            {
                if (cam.name != "Main Camera") continue;
                _cam = cam;
                Plugin.Log.LogInfo($"Camera found: {cam.name}");
                break;
            }

            if (_cam == null)
                Plugin.Log.LogWarning("Main Camera not found under PLAYER!");
        }

        private void ClearPlayerReferences()
        {
            if (_player == null) return;
            _player = null;
            _cam = null;
            _controller = null;
            _stats = null;
            _health = null;
            ForgetPlayerOriginals();
            ForgetWeapons();
            ForgetCatalog();
        }
    }

    /// <summary>
    /// Runs a rite only while a playable scene is loaded. It lives outside <see cref="ModMenuBehaviour"/>
    /// because Il2CppInterop scans the registered type and warns about <see cref="System.Action"/> parameters.
    /// </summary>
    internal static class GameActions
    {
        public static void Run(ModMenuBehaviour behaviour, System.Action action, bool needsRun = true)
        {
            if (needsRun && !behaviour.EnsureReferences())
            {
                Plugin.Log.LogWarning("The game is not in a playable scene yet.");
                return;
            }

            action();
        }
    }
}
