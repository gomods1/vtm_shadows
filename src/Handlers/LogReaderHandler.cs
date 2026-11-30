using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ShadowsAccess.Handlers
{
    /// <summary>
    /// Makes the conversation log (journal) readable. The game's <c>LogUI</c> (opened with the
    /// L key, <c>GameplayManager.Update</c> -> <c>logUI.ToggleVisibility()</c>) rebuilds its
    /// content on every <c>Show()</c>: one <c>LogLineUI</c> per past conversation line, plus, in
    /// Shadows, the player's unlocked traits (<c>LogUI.Show</c> -> <c>SetTraits</c> ->
    /// <c>TraitsManager.CreateTraits</c>, which renders a "Traits" header and one
    /// <c>TraitLineUI</c> per filled trait slot). None of these are Selectable, so the EventSystem
    /// focus reader (<see cref="UINavigationHandler"/>) can never reach them, and a sighted player
    /// scrolls them with the mouse wheel. A blind player needs an independent line cursor.
    ///
    /// This handler polls <c>LogUI.IsVisible</c> (no Harmony patch needed). On open it snapshots
    /// the built entries (read from the already-instantiated, already-localized prefabs: we read
    /// the final displayed text, never recompute it) and lets the player walk them:
    ///   I = previous line, K = next line, U = first, O = last.
    /// Entry 0 is the traits summary (what the screen shows at the top); the cursor starts there,
    /// and K moves on to the OLDEST conversation line, forward in time.
    ///
    /// Snapshot timing: <c>LogUI.Show</c> removes the previous lines/traits with
    /// <c>Object.Destroy</c>, which Unity defers to the end of the frame, and the game may call
    /// Show in the same frame our poll first sees <c>IsVisible</c>. Snapshotting immediately could
    /// read the stale children alongside the new ones (duplicates on every re-open), so the
    /// snapshot is taken on the first frame AFTER the log became visible.
    /// </summary>
    public class LogReaderHandler
    {
        private LogUI _logUI;

        private bool _active;
        private int _openedFrame = -1; // frame the log was first seen visible; snapshot waits one frame
        private readonly List<string> _lines = new List<string>();
        private int _dialogueLines; // _lines minus the leading traits entry
        private int _cursor;

        // LogLineUI stores its speaker/line in private serialized fields (LogLineUI.cs:17-24).
        // We reflect them once (field names verified against the decompiled source). Reading the
        // instantiated prefab gives the FINAL text — localized and with bracket variables already
        // substituted by LogUI.CreateLines — so we read, not recompute (CLAUDE.md).
        private static FieldInfo _headerField;
        private static FieldInfo _speechField;
        private static FieldInfo _speechTmpField;
        private static bool _reflected;

        /// <summary>
        /// Per-frame poll. Detects the log opening/closing and drives line navigation while open.
        /// Runs only once the game is ready (LogUI exists only during gameplay).
        /// </summary>
        public void Update()
        {
            LogUI log = ResolveLogUI();
            if (log == null)
            {
                // Log went away (scene change). Make sure we don't stay stuck "active".
                if (_active) Close();
                return;
            }

            bool visible = log.IsVisible;

            if (!visible)
            {
                _openedFrame = -1;
                if (_active) Close();
                return;
            }

            if (!_active)
            {
                // Wait one frame so the previous lines/traits destroyed by LogUI.Show are gone.
                if (_openedFrame < 0) { _openedFrame = Time.frameCount; return; }
                if (Time.frameCount <= _openedFrame) return;
                Open(log);
                return;
            }

            if (_active) ProcessNavigation();
        }

        private LogUI ResolveLogUI()
        {
            // Cache the LogUI once found. Reset() clears it on scene change so a destroyed
            // reference is not reused. While it is not yet found we re-search each frame — cheap,
            // and gameplay starts within a handful of frames of the game-ready gate.
            if (_logUI != null) return _logUI;

            _logUI = Object.FindObjectOfType<LogUI>();
            return _logUI;
        }

        /// <summary>Clears cached state on scene change so a stale LogUI is not reused.</summary>
        public void Reset()
        {
            if (_active) Close();
            _openedFrame = -1;
            _logUI = null;
        }

        private void Open(LogUI log)
        {
            _active = true;
            BuildSnapshot(log);
            AccessStateManager.Push(AccessStateManager.AccessContext.Log);

            // Header: conversation-line count + key hint, then the first entry (the traits
            // summary), which is the cursor's starting position.
            ScreenReader.Say(_dialogueLines > 0
                ? Loc.Get("log_open", _dialogueLines)
                : Loc.Get("log_empty"));

            _cursor = 0;
            if (_lines.Count > 0)
            {
                ScreenReader.SayQueued(_lines[_cursor]);
                AccessStateManager.LastAnnounced = _lines[_cursor];
            }

            DebugLogger.Log(LogCategory.Handler, "LogReader",
                $"Opened, {_dialogueLines} dialogue lines, {_lines.Count} entries");
        }

        private void Close()
        {
            _active = false;
            _lines.Clear();
            _dialogueLines = 0;
            _cursor = 0;
            AccessStateManager.Pop(AccessStateManager.AccessContext.Log);
            ScreenReader.Say(Loc.Get("log_closed"));
            DebugLogger.Log(LogCategory.Handler, "LogReader", "Closed");
        }

        private void ProcessNavigation()
        {
            // I = previous, K = next, U = first, O = last. Dedicated safe mod letters
            // (game-api.md §3) — the game binds none of them, and no text field is active while
            // the log is open, so they never conflict.
            if (Input.GetKeyDown(KeyCode.K)) Move(+1);
            else if (Input.GetKeyDown(KeyCode.I)) Move(-1);
            else if (Input.GetKeyDown(KeyCode.U)) Jump(0);
            else if (Input.GetKeyDown(KeyCode.O)) Jump(_lines.Count - 1);
        }

        private void Move(int delta)
        {
            if (_lines.Count == 0) return;

            int next = _cursor + delta;
            if (next < 0)
            {
                ScreenReader.Say(Loc.Get("log_start"));
                return;
            }
            if (next >= _lines.Count)
            {
                ScreenReader.Say(Loc.Get("log_end"));
                return;
            }

            _cursor = next;
            SpeakCurrent();
        }

        private void Jump(int index)
        {
            if (_lines.Count == 0) return;
            _cursor = Mathf.Clamp(index, 0, _lines.Count - 1);
            SpeakCurrent();
        }

        private void SpeakCurrent()
        {
            string line = _lines[_cursor];
            AccessStateManager.LastAnnounced = line;
            // Interrupt so rapid presses skim quickly.
            ScreenReader.Say(line);
            DebugLogger.Log(LogCategory.Handler, "LogReader", $"Line {_cursor + 1}/{_lines.Count}: \"{line}\"");
        }

        /// <summary>
        /// Snapshots the log's current content: the traits summary first (when the game rendered
        /// the traits section), then each conversation line read from its instantiated
        /// <c>LogLineUI</c> prefab (final, localized text).
        /// </summary>
        private void BuildSnapshot(LogUI log)
        {
            _lines.Clear();
            _dialogueLines = 0;

            string traits = BuildTraits(log.traitsManager);
            if (!string.IsNullOrEmpty(traits)) _lines.Add(traits);

            Transform parent = log.linesParent;
            if (parent == null)
            {
                DebugLogger.Log(LogCategory.Handler, "LogReader", "linesParent is null");
                return;
            }

            EnsureReflection();

            for (int i = 0; i < parent.childCount; i++)
            {
                var lineUI = parent.GetChild(i).GetComponent<LogLineUI>();
                if (lineUI == null) continue;

                string entry = ReadLine(lineUI);
                if (string.IsNullOrEmpty(entry)) continue;
                _lines.Add(entry);
                _dialogueLines++;
            }
        }

        /// <summary>
        /// Builds "Traits: A. B." from what <c>TraitsManager.CreateTraits</c> just rendered: the
        /// localized section header (<c>nameTXT</c>) and each <c>TraitLineUI.label</c> under
        /// <c>traitContainer</c>, in slot order. Returns null if there is no traits manager.
        /// </summary>
        private static string BuildTraits(TraitsManager tm)
        {
            if (tm == null) return null;

            string header = tm.nameTXT != null ? UIHeadingReader.Clean(tm.nameTXT.text) : null;
            if (string.IsNullOrEmpty(header)) header = Loc.Get("traits_header");

            var traits = new List<string>();
            Transform container = tm.traitContainer;
            if (container != null)
            {
                for (int i = 0; i < container.childCount; i++)
                {
                    var line = container.GetChild(i).GetComponent<TraitLineUI>();
                    if (line == null || line.label == null) continue;
                    string text = UIHeadingReader.Clean(line.label.text);
                    if (!string.IsNullOrEmpty(text)) traits.Add(text);
                }
            }

            return traits.Count == 0
                ? header + ". " + Loc.Get("traits_empty")
                : header + ": " + string.Join(". ", traits.ToArray()) + ".";
        }

        /// <summary>
        /// Reads one log line from its prefab: speaker (only when its header is shown — the game
        /// hides the header for narrator lines) followed by the line text (uGUI or TMP renderer,
        /// whichever the prefab wired).
        /// </summary>
        private string ReadLine(LogLineUI lineUI)
        {
            string speaker = null;
            string speech = null;

            try
            {
                var header = _headerField?.GetValue(lineUI) as Text;
                // LogLineUI hides the header GameObject for narrator/empty speakers
                // (LogLineUI.cs:29-30) — mirror that: no visible header => no speaker.
                if (header != null && header.gameObject.activeSelf)
                    speaker = UIHeadingReader.Clean(header.text);

                var speechText = _speechField?.GetValue(lineUI) as Text;
                if (speechText != null && !string.IsNullOrEmpty(speechText.text))
                {
                    speech = UIHeadingReader.Clean(speechText.text);
                }
                else
                {
                    var tmp = _speechTmpField?.GetValue(lineUI) as TMP_Text;
                    if (tmp != null && !string.IsNullOrEmpty(tmp.text))
                        speech = UIHeadingReader.Clean(tmp.text);
                }
            }
            catch (System.Exception ex)
            {
                DebugLogger.Log(LogCategory.Handler, "LogReader", $"ReadLine reflection failed: {ex.Message}");
                return null;
            }

            if (string.IsNullOrEmpty(speech)) return null;
            return HasLetter(speaker) ? speaker + ". " + speech : speech;
        }

        private static void EnsureReflection()
        {
            if (_reflected) return;
            _reflected = true;

            const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
            _headerField = typeof(LogLineUI).GetField("header", flags);
            _speechField = typeof(LogLineUI).GetField("speech", flags);
            _speechTmpField = typeof(LogLineUI).GetField("speechTextMeshPro", flags);

            if (_headerField == null || _speechField == null || _speechTmpField == null)
                DebugLogger.Log(LogCategory.Handler, "LogReader",
                    $"LogLineUI field lookup incomplete: header={_headerField != null}, " +
                    $"speech={_speechField != null}, tmp={_speechTmpField != null}");
        }

        private static bool HasLetter(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            foreach (char c in s)
                if (char.IsLetter(c)) return true;
            return false;
        }
    }
}
