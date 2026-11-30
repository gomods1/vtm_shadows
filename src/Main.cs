using MelonLoader;
using UnityEngine;
using System.Collections;
using ShadowsAccess.Handlers;

// ============================================================================
// CRITICAL: Accessing game code
// ============================================================================
// Touching game classes BEFORE the game has fully loaded crashes or silently
// fails. FORBIDDEN in OnInitializeMelon() or earlier:
//   - Game manager singletons (GameplayManager.Instance, etc.)
//   - typeof(GameClass) inside Harmony attributes
// ALLOWED only from OnSceneWasLoaded() onward / once CheckGameReady() is true.
// Note: GameplayManager.Instance / TranslationManager.Instance getters use
// FindObjectOfType and return null safely when the object does not exist yet,
// so early NULL checks are fine — but do not dereference the result.
// ============================================================================

[assembly: MelonInfo(typeof(ShadowsAccess.Main), "ShadowsAccess", "0.1.0", "ShadowsAccess contributors")]
[assembly: MelonGame("DrawDistance", "VtM Shadows of New York")]

namespace ShadowsAccess
{
    /// <summary>
    /// Main mod entry point. Owns the mod lifecycle and dispatches global hotkeys.
    /// Feature logic lives in separate Handler classes — keep this class small.
    /// </summary>
    public class Main : MelonMod
    {
        #region Fields

        private bool _gameReady = false;
        private bool _languageReady = false;

        /// <summary>
        /// Debug mode — when true, logs all screen-reader output and detailed game state.
        /// Toggle with F12.
        /// </summary>
        public static bool DebugMode = false;

        // Handlers — one per feature/screen.
        private UINavigationHandler _uiNav;
        private LogReaderHandler _logReader;
        private StatusHandler _status;
        private CreditsReaderHandler _creditsReader;

        #endregion

        #region Lifecycle

        public override void OnInitializeMelon()
        {
            ScreenReader.Initialize();
            Loc.Initialize();
            InitializeHandlers();
            MelonCoroutines.Start(AnnounceStartupDelayed());
        }

        private void InitializeHandlers()
        {
            _uiNav = new UINavigationHandler();
            _logReader = new LogReaderHandler();
            _status = new StatusHandler();
            _creditsReader = new CreditsReaderHandler();
        }

        private IEnumerator AnnounceStartupDelayed()
        {
            // Short delay so the screen reader is ready.
            yield return new WaitForSeconds(1f);
            ScreenReader.Say(Loc.Get("mod_loaded"));
        }

        public override void OnUpdate()
        {
            // Align mod language as soon as the game's translation system exists (menu time),
            // independent of gameplay readiness.
            EnsureLanguage();

            // Global hotkeys that never touch game state (help, debug) are always
            // available — even on the title/init screens before the game is ready.
            if (ProcessGlobalHotkeys()) return;

            // Focus reader works everywhere (menus + in-game), independent of the
            // game-ready gate — the menu/title screens exist before gameplay.
            _uiNav.Update();

            // Credits reader: reads the end-credit lines as they scroll into view. The credits
            // scene has no GameplayManager, so it must run in the global path (before the gate).
            _creditsReader.Update();

            // Everything below needs live game state.
            if (!CheckGameReady()) return;

            UpdateHandlers();
        }

        private bool CheckGameReady()
        {
            if (_gameReady) return true;

            // GameplayManager is the game's main gameplay singleton (game-api.md §1).
            // Its Instance getter is a null-safe FindObjectOfType.
            if (GameplayManager.Instance != null)
            {
                _gameReady = true;
                MelonLogger.Msg("Game ready");
            }

            return _gameReady;
        }

        /// <summary>
        /// Refreshes the mod language from the game's <c>TranslationManager</c> as soon as it
        /// exists (available in menus, before gameplay), and subscribes to language changes.
        /// Runs once.
        /// </summary>
        private void EnsureLanguage()
        {
            if (_languageReady) return;

            var tm = TranslationManager.Instance;
            if (tm == null) return;

            Loc.RefreshLanguage();
            tm.onLanguageChanged += Loc.RefreshLanguage; // follow in-game language switches
            _languageReady = true;
            DebugLogger.Log(LogCategory.State, "Loc", "Language refreshed from TranslationManager");
        }

        public override void OnSceneWasLoaded(int buildIndex, string sceneName)
        {
            MelonLogger.Msg($"Scene loaded: {sceneName}");
            DebugLogger.LogState($"Scene changed to: {sceneName}");
            _gameReady = false; // Re-detect readiness on every scene change.
            _logReader.Reset(); // Drop the cached (now destroyed) LogUI so it is re-found.
            _creditsReader.OnSceneLoaded(sceneName); // Arm the credit reader only in the Credits scene.
        }

        public override void OnApplicationQuit()
        {
            ScreenReader.Shutdown();
        }

        #endregion

        #region Hotkeys

        /// <summary>
        /// Processes global hotkeys that are safe to handle at any time (they never
        /// touch game state). Returns true if a key was handled.
        /// Only dispatch here — no feature logic in Main.
        /// </summary>
        private bool ProcessGlobalHotkeys()
        {
            // F12 = toggle debug mode.
            if (Input.GetKeyDown(KeyCode.F12))
            {
                DebugMode = !DebugMode;
                var status = DebugMode ? "enabled" : "disabled";
                MelonLogger.Msg($"Debug mode {status}");
                ScreenReader.Say(Loc.Get(DebugMode ? "debug_on" : "debug_off"));
                return true;
            }

            // F1 = help.
            if (Input.GetKeyDown(KeyCode.F1))
            {
                DebugLogger.LogInput("F1", "Help");
                AnnounceHelp();
                return true;
            }

            // F2 = repeat the currently focused UI element.
            if (Input.GetKeyDown(KeyCode.F2))
            {
                DebugLogger.LogInput("F2", "RepeatFocus");
                _uiNav.RepeatCurrent();
                return true;
            }

            // F3 = repeat the last dialogue line (with speaker).
            if (Input.GetKeyDown(KeyCode.F3))
            {
                DebugLogger.LogInput("F3", "RepeatDialogue");
                ScreenReader.Say(DialogueMemory.Repeat());
                return true;
            }

            return false;
        }

        #endregion

        #region Handler Updates

        private void UpdateHandlers()
        {
            // Conversation log (L key). Reads the journal's lines with its own cursor since the
            // log lines are not EventSystem-focusable. Gameplay-only (LogUI exists in-game).
            _logReader.Update();

            // Status readout (H key): Hunger + remaining actions / night. Gameplay-only.
            _status.Update();
        }

        #endregion

        #region Help

        private void AnnounceHelp()
        {
            // Grows as features/keys are added.
            ScreenReader.Say(Loc.Get("help_keys"));
        }

        #endregion
    }
}
