using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using TMPro;
using PixelCrushers.DialogueSystem;

namespace ShadowsAccess.Handlers
{
    /// <summary>
    /// Universal focus reader. Announces the currently selected UI element whenever it
    /// changes. This is the cross-cutting accessibility primitive (game-api.md §4.4):
    /// the game drives Unity's <c>EventSystem</c> selection through its custom
    /// <c>UIControlInputModule</c> (InControl Move -> moveHandler), so the game's own
    /// arrow/WASD navigation moves <c>currentSelectedGameObject</c>, and Enter/Submit
    /// activates it. We only read that selection and speak it — we never move focus
    /// ourselves, so we work WITH the game's controls.
    ///
    /// Works in every menu (main menu, settings, pause) and in-game, independent of the
    /// game-ready gate, because the title/menu screens exist before gameplay.
    /// </summary>
    public class UINavigationHandler
    {
        private GameObject _lastSelected;

        // Active text-field editing state (screen readers don't echo Unity InputField typing).
        private InputField _activeInput;
        private string _lastInputText;
        private bool _inputWasFocused;
        private int _lastCaret;

        private static readonly Regex _richText = new Regex("<[^>]+>", RegexOptions.Compiled);

        /// <summary>
        /// Per-frame poll. Announces the focused element when it changes.
        /// </summary>
        public void Update()
        {
            var es = EventSystem.current;
            if (es == null) return;

            GameObject selected = es.currentSelectedGameObject;

            // While a text field is active, echo its text changes every frame (even when the
            // selection itself hasn't changed) and detect when editing ends.
            if (_activeInput != null)
            {
                if (selected == _activeInput.gameObject)
                    UpdateInputMode();
                else
                    ExitInputMode();
            }

            // Only react to actual focus changes (dedupe repeats).
            if (selected == _lastSelected) return;
            _lastSelected = selected;

            if (selected == null) return; // Focus cleared (e.g. mouse moved off) — stay silent.

            // A text field needs special handling: a screen reader does not read typing into a
            // Unity InputField, so we activate editing and echo characters ourselves.
            var input = selected.GetComponent<InputField>();
            if (input != null)
            {
                EnterInputMode(input);
                return;
            }

            Announce(selected);
        }

        private void EnterInputMode(InputField input)
        {
            _activeInput = input;
            _lastInputText = input.text ?? string.Empty;
            _inputWasFocused = input.isFocused; // normally false: focused != editing
            _lastCaret = input.caretPosition;

            // Do NOT auto-activate editing — that would trap the arrow keys (caret movement)
            // and block returning to the Accept button. The field enters edit mode only when
            // the user presses Enter on it (Unity InputField.OnSubmit activates it).
            DebugLogger.Log(LogCategory.Handler, "UINav",
                $"Focus input field, editing={input.isFocused}, text=\"{_lastInputText}\"");

            // Empty field: read the placeholder (the default name the game shows greyed out, e.g.
            // "Eric") so the default is audible every time the field is focused — not just once in
            // the panel-open hint. Non-empty: read what has been typed.
            if (!string.IsNullOrEmpty(_lastInputText))
                ScreenReader.Say(Loc.Get("field_focused", _lastInputText));
            else
            {
                string placeholder = PlaceholderText(input);
                ScreenReader.Say(string.IsNullOrEmpty(placeholder)
                    ? Loc.Get("field_focused", Loc.Get("field_empty"))
                    : Loc.Get("field_focused_default", placeholder));
            }
        }

        private void UpdateInputMode()
        {
            bool focused = _activeInput.isFocused;

            // Editing just started (user pressed Enter on the field).
            if (focused && !_inputWasFocused)
            {
                ScreenReader.Say(Loc.Get("editing_start"));
                _lastCaret = _activeInput.caretPosition;
            }

            // Editing just ended (Enter/Escape) — tell the user they can navigate again.
            if (!focused && _inputWasFocused)
            {
                string content = string.IsNullOrEmpty(_lastInputText) ? Loc.Get("field_empty") : _lastInputText;
                ScreenReader.Say(Loc.Get("input_done", content), false);
            }

            // Echo typed characters, or the character crossed by caret movement, while editing.
            if (focused)
            {
                string now = _activeInput.text ?? string.Empty;
                int caret = _activeInput.caretPosition;

                if (now != _lastInputText)
                {
                    if (now.Length > _lastInputText.Length && now.StartsWith(_lastInputText))
                        ScreenReader.Say(Speakable(now.Substring(_lastInputText.Length)), false); // typed char(s)
                    else if (now.Length < _lastInputText.Length)
                        ScreenReader.Say(Loc.Get("deleted"), false);
                    else
                        ScreenReader.Say(Speakable(now), false);

                    DebugLogger.Log(LogCategory.Handler, "UINav", $"Input \"{_lastInputText}\" -> \"{now}\"");
                    _lastInputText = now;
                    _lastCaret = caret;
                }
                else if (caret != _lastCaret)
                {
                    // Pure caret movement (arrows/Home/End): read the character crossed so the player
                    // can review what they typed, as a screen reader does in any text field.
                    AnnounceCaretMove(now, _lastCaret, caret);
                    _lastCaret = caret;
                }
            }

            _inputWasFocused = focused;
        }

        private void ExitInputMode()
        {
            DebugLogger.Log(LogCategory.Handler, "UINav", "Exit input mode");
            _activeInput = null;
            _lastInputText = null;
            _inputWasFocused = false;
            _lastCaret = 0;
        }

        /// <summary>
        /// Announces the single character the caret just crossed: the one to the left of the caret
        /// when moving right (the char passed), the one at the caret when moving left (the char
        /// landed on). Silent at the string boundaries.
        /// </summary>
        private void AnnounceCaretMove(string text, int oldCaret, int newCaret)
        {
            int index = newCaret > oldCaret ? newCaret - 1 : newCaret;
            if (index < 0 || index >= text.Length) return;
            ScreenReader.Say(Speakable(text[index].ToString()), false);
        }

        /// <summary>Makes a character/fragment speakable — voices a lone space as a word.</summary>
        private static string Speakable(string s)
        {
            return s == " " ? Loc.Get("space") : s;
        }

        /// <summary>
        /// Reads an InputField's placeholder text (the greyed default the game shows when empty,
        /// e.g. the clan default name "Eric"). Handles uGUI Text and TMP placeholders; null if none.
        /// </summary>
        private static string PlaceholderText(InputField input)
        {
            var g = input != null ? input.placeholder : null;
            if (g is Text t) return UIHeadingReader.Clean(t.text);
            if (g is TMP_Text tmp) return UIHeadingReader.Clean(tmp.text);
            return null;
        }

        /// <summary>
        /// Re-announces the currently focused element (F2). Useful to repeat a label.
        /// </summary>
        public void RepeatCurrent()
        {
            var es = EventSystem.current;
            GameObject selected = es != null ? es.currentSelectedGameObject : null;

            // If a text field is active, F2 reviews its full current content (the player can't see
            // what they have typed so far). Empty field falls back to the placeholder default name.
            if (_activeInput != null && selected == _activeInput.gameObject)
            {
                string content = _activeInput.text ?? string.Empty;
                if (!string.IsNullOrEmpty(content))
                    ScreenReader.Say(Loc.Get("field_content", content));
                else
                {
                    string placeholder = PlaceholderText(_activeInput);
                    ScreenReader.Say(string.IsNullOrEmpty(placeholder)
                        ? Loc.Get("field_empty")
                        : Loc.Get("field_focused_default", placeholder));
                }
                return;
            }

            if (selected == null)
            {
                ScreenReader.Say(Loc.Get("focus_none"));
                return;
            }

            Announce(selected, dedupe: false); // explicit repeat always speaks
        }

        private void Announce(GameObject go, bool dedupe = true)
        {
            // A story-map quest marker carries its quest description as its own text. Selecting a
            // marker (QuestMarker.OnSelect) opens the quest popup, which QuestPopUpPatch already
            // announces in full (title + description + start reason) and which sets the context to
            // QuestPopup. Re-reading the bare description on the focus change that follows is
            // redundant, so skip it while the popup owns the announcement. The end-of-night "Rest"
            // markers do NOT open a popup (context stays Dialogue) and still read normally, and F2
            // (dedupe=false) still forces a read.
            if (dedupe
                && AccessStateManager.Current == AccessStateManager.AccessContext.QuestPopup
                && go.GetComponent<QuestMarker>() != null)
            {
                DebugLogger.Log(LogCategory.Handler, "UINav", $"Skip quest marker '{go.name}' (popup owns it)");
                return;
            }

            string text = GetReadableText(go);

            if (string.IsNullOrEmpty(text))
            {
                DebugLogger.Log(LogCategory.Handler, "UINav", $"No readable text on '{go.name}'");
                DumpHierarchy(go); // debug-gated: structure of image-only controls (map markers, etc.)
                return;
            }

            // Skip if this exact text was just announced — e.g. the dialogue "Continue Button"
            // carries the subtitle text as its label, which SubtitlePatch already read.
            if (dedupe && text == AccessStateManager.LastAnnounced)
            {
                DebugLogger.Log(LogCategory.Handler, "UINav", $"Skip duplicate on '{go.name}'");
                return;
            }

            DebugLogger.Log(LogCategory.Handler, "UINav", $"Focus '{go.name}' -> \"{text}\"");
            AccessStateManager.LastAnnounced = text;
            ScreenReader.Say(text);
        }

        /// <summary>
        /// Extracts screen-reader text from a focused UI element.
        ///
        /// The label is usually on the focused control or its children, but some controls
        /// keep the label as a SIBLING under a shared parent (e.g. <c>SlotButton</c>, whose
        /// <c>Button</c> and <c>Text</c> are separate fields). So we search the focused
        /// object's subtree first, then climb a few parents and search each ancestor's
        /// subtree, stopping at the first non-empty text to avoid grabbing a neighbouring
        /// control's label. Rich-text markup is stripped so TTS does not read tag noise.
        /// </summary>
        private string GetReadableText(GameObject go)
        {
            // Specialized readers for controls whose label is NOT plain child text
            // (must run before the generic climb, which would otherwise grab shared text).
            string special = ResolveSpecial(go);
            if (special != null) return special;

            Transform t = go.transform;
            for (int depth = 0; depth < 4 && t != null; depth++)
            {
                string text = FindTextInSubtree(t.gameObject);
                if (!string.IsNullOrEmpty(text)) return text;
                t = t.parent;
            }
            return null;
        }

        /// <summary>
        /// Reads controls that hold their label off-object. Returns null if none applies,
        /// so the caller falls back to the generic text search.
        /// </summary>
        private string ResolveSpecial(GameObject go)
        {
            // Settings control: the focus reader would only read the control's label; append its
            // live value (slider %, toggle on/off, picker option) so the player hears the current
            // setting on focus (SettingsHandler owns the value reading).
            if (SettingsHandler.TryReadFocused(go, out string settingText))
                return settingText;

            // Cross-promo button on the main menu: an image-only button that opens a Steam store page
            // (OpenUrlController.OpenURL -> Application.OpenURL(url_steam)). It has no label of its
            // own, so the generic ancestor climb would grab a neighbour's text. Which game it promotes
            // is a serialized scene value (the code default is NOT authoritative), so read the real
            // url_steam and name the game from its store slug.
            var urlController = go.GetComponent<OpenUrlController>();
            if (urlController != null)
                return ReadStoreButton(urlController);

            // NOTE: the story-map NextButton needs NO special case — its own child Text holds the
            // game's localized label ("Descansar" / "Rest", the MAP_REST string), which the generic
            // subtree search reads directly (verified via QuestMapProbe hierarchy dump 2026-07-12).
            // An earlier override announcing an invented "Continuar…" was WRONG and was removed.

            // Character/clan selection: the button carries only images; the game shows the
            // clan name + description in a SHARED panel that updates 0.1s AFTER selection
            // (CharacterSelectionButton.OnSelect -> Invoke delayed). Reading that shared text
            // races and yields the previously-selected clan. Instead read this button's own
            // Clan data directly — correct, race-free, and in the game's language.
            var clanButton = go.GetComponent<CharacterSelectionButton>();
            if (clanButton != null)
                return ReadClan(clanButton);

            // Dialogue choice: read the label and, for parity with the disabled look a sighted
            // player sees, flag unavailable choices. A choice can be blocked two independent ways,
            // marked differently by the game — both must be caught:
            //  1. Hunger: the game's ResponseButton keeps the button interactable but paints it red
            //     and no-ops OnClick when current Hunger exceeds the choice's MaxHunger
            //     (ResponseButton.IsDisabledByHunger / OnClick). isClickable stays TRUE, so the
            //     isClickable check below is blind to it — pressing Enter silently does nothing.
            //  2. Lua conditions failed: the menu panel sets the button non-interactable
            //     (StandardUIMenuPanel.SetResponseButton: isClickable = response.enabled).
            var response = go.GetComponent<StandardUIResponseButton>();
            if (response != null)
            {
                string label = Clean(response.text);
                if (string.IsNullOrEmpty(label)) return null;
                if (IsDisabledByHunger(response))
                    return label + ". " + Loc.Get("choice_disabled_hunger");
                if (!response.isClickable)
                    return label + ". " + Loc.Get("choice_disabled");
                return label;
            }

            return null;
        }

        // Cached lookup of the game's private ResponseButton.IsDisabledByHunger(). Invoking the
        // game's own method (rather than re-deriving the MinHunger/MaxHunger comparison here) reads
        // game logic directly, so we stay correct if the rule changes across patches.
        private static System.Reflection.MethodInfo _isDisabledByHunger;
        private static bool _hungerLookupDone;

        private static bool IsDisabledByHunger(StandardUIResponseButton response)
        {
            try
            {
                if (!_hungerLookupDone)
                {
                    _isDisabledByHunger = response.GetType().GetMethod(
                        "IsDisabledByHunger",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                    _hungerLookupDone = true;
                }
                // Null when the button isn't the game's ResponseButton subclass (e.g. menus).
                if (_isDisabledByHunger == null) return false;
                return (bool)_isDisabledByHunger.Invoke(response, null);
            }
            catch (System.Exception ex)
            {
                DebugLogger.Log(LogCategory.Handler, "Choice", $"IsDisabledByHunger failed: {ex.Message}");
                return false;
            }
        }

        private static System.Reflection.FieldInfo _urlSteamField;

        /// <summary>
        /// Names the store button from its private serialized <c>url_steam</c>: the last path
        /// segment of a Steam store URL is the game's slug
        /// (".../app/1096410/Vampire_The_Masquerade__Coteries_of_New_York/"), which reads naturally
        /// once underscores become spaces. Falls back to a generic "store page" label.
        /// </summary>
        private static string ReadStoreButton(OpenUrlController controller)
        {
            string url = null;
            try
            {
                if (_urlSteamField == null)
                    _urlSteamField = typeof(OpenUrlController).GetField(
                        "url_steam",
                        System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
                url = _urlSteamField?.GetValue(controller) as string;
            }
            catch (System.Exception ex)
            {
                DebugLogger.Log(LogCategory.Handler, "UINav", $"url_steam read failed: {ex.Message}");
            }

            DebugLogger.Log(LogCategory.Handler, "UINav", $"Store button url=\"{url}\"");

            string title = null;
            if (!string.IsNullOrEmpty(url))
            {
                string[] parts = url.TrimEnd('/').Split('/');
                string slug = parts[parts.Length - 1];
                // A bare app id (no slug) is not a readable name.
                if (!string.IsNullOrEmpty(slug) && !int.TryParse(slug, out _))
                    title = Regex.Replace(slug.Replace('_', ' '), @"\s+", " ").Trim();
            }

            return string.IsNullOrEmpty(title)
                ? Loc.Get("open_store_generic")
                : Loc.Get("open_store_game", title);
        }

        private string ReadClan(CharacterSelectionButton button)
        {
            Clan clan = button.Clan;
            if (clan == null) return null;

            var tm = TranslationManager.Instance;
            string name = clan.clanName;
            string desc = clan.description;

            if (tm != null)
            {
                string tName = tm.GetTranslatedText((int)clan.clanName_TextId, TranslationManager.TranslationTypes.MenuUI);
                string tDesc = tm.GetTranslatedText((int)clan.description_TextId, TranslationManager.TranslationTypes.MenuUI);
                if (!string.IsNullOrEmpty(tName)) name = tName;
                if (!string.IsNullOrEmpty(tDesc)) desc = tDesc;
            }

            if (string.IsNullOrEmpty(name)) return null;
            // Clan name first (key info), then the flavor description a sighted player sees.
            return string.IsNullOrEmpty(desc) ? Clean(name) : Clean(name + ". " + desc);
        }

        private string FindTextInSubtree(GameObject go)
        {
            // TextMeshPro first (this game renders UI text with TMP).
            var tmp = go.GetComponentInChildren<TMP_Text>();
            if (tmp != null && !string.IsNullOrEmpty(tmp.text))
                return Clean(tmp.text);

            // Fallback: legacy uGUI Text (used by e.g. SlotButton.buttonText).
            var uiText = go.GetComponentInChildren<Text>();
            if (uiText != null && !string.IsNullOrEmpty(uiText.text))
                return Clean(uiText.text);

            return null;
        }

        private string Clean(string raw)
        {
            return _richText.Replace(raw, string.Empty).Trim();
        }

        /// <summary>
        /// DEBUG-ONLY (F12): logs the focused object's ancestor chain and the components on it,
        /// so image-only controls with no readable text can be identified and their focus target
        /// confirmed. General-purpose audit for any control the generic reader can't voice — use
        /// it to ground a new panel's handler design in real runtime structure before coding.
        /// </summary>
        private void DumpHierarchy(GameObject go)
        {
            if (!Main.DebugMode) return;

            var chain = new System.Text.StringBuilder();
            Transform t = go.transform;
            for (int d = 0; d < 6 && t != null; d++)
            {
                if (d > 0) chain.Append(" < ");
                chain.Append(t.gameObject.name);
                t = t.parent;
            }
            DebugLogger.Log(LogCategory.State, "UINav", $"Focus hierarchy: {chain}");

            var comps = new System.Text.StringBuilder();
            foreach (var c in go.GetComponents<Component>())
            {
                if (c == null) continue;
                if (comps.Length > 0) comps.Append(", ");
                comps.Append(c.GetType().Name);
            }
            DebugLogger.Log(LogCategory.State, "UINav", $"Focus components: {comps}");
        }
    }
}
