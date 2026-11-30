using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace ShadowsAccess.Handlers
{
    /// <summary>
    /// Reads the VALUES of the settings-menu controls, which the generic focus reader cannot
    /// surface on its own: the focus reader speaks a control's label, but a slider's percentage,
    /// a toggle's on/off state, and an option-picker's current choice live in the live Unity
    /// component, and left/right adjustments do not move EventSystem focus so no focus event
    /// fires to re-read them (game-api.md §4.4, <c>SettingsMenu.cs:9-97</c>).
    ///
    /// All 11 controls are <c>[SerializeField] private</c> on <see cref="SettingsMenu"/>. We
    /// obtain them once by reflection (sanctioned for private serialized fields) on
    /// <c>SettingsMenu.Start</c> and then work only through their PUBLIC change events
    /// (<c>Slider.onValueChanged</c>, <c>Toggle.onValueChanged</c>,
    /// <c>OptionPicker.onOptionPicked</c>) — no per-frame reflection, no patching of the 11
    /// private handler methods.
    ///
    /// Two announcement paths:
    /// - <b>On focus</b> (landing on a control): <see cref="TryReadFocused"/> is called by
    ///   <c>UINavigationHandler</c> to append the current value to the label — "Master volume, 80%".
    /// - <b>On change</b> (left/right/space while focused): our listeners speak just the new value.
    ///   Change announcements are gated to the currently-focused control, so a programmatic reset
    ///   (e.g. <c>Settings.DiscardChanges()</c> when the menu closes) does not speak.
    /// </summary>
    public static class SettingsHandler
    {
        private enum ControlType { Picker, Slider, Toggle }

        private sealed class ControlInfo
        {
            public Component Comp;
            public ControlType Type;
            public string NameKey;
        }

        private static readonly Dictionary<GameObject, ControlInfo> _controls =
            new Dictionary<GameObject, ControlInfo>();

        // Cached FieldInfo for OptionPicker's private display label (read each value lookup).
        private static FieldInfo _pickerLabelField;

        /// <summary>
        /// Registers every settings control and attaches value-announcing listeners. Called from
        /// a postfix on <c>SettingsMenu.Start</c>. Rebuilds the registry each time (cheap; a
        /// freshly-instantiated menu object gets fresh controls).
        /// </summary>
        public static void Register(SettingsMenu menu)
        {
            if (menu == null) return;
            _controls.Clear();

            AddPicker(menu, "dialogueTextSizePicker", "set_text_size");
            AddPicker(menu, "typingSpeedPicker", "set_typing_speed");
            AddPicker(menu, "resolutionPicker", "set_resolution");
            AddPicker(menu, "languagePicker", "set_language");

            AddToggle(menu, "dialogueOptionsInCenterToggle", "set_options_center");
            AddToggle(menu, "dynamicBackgrounds", "set_dynamic_bg");
            AddToggle(menu, "fullScreenMode", "set_fullscreen");

            AddSlider(menu, "MasterVolumeSlider", "set_master_vol");
            AddSlider(menu, "MusicVolumeSlider", "set_music_vol");
            AddSlider(menu, "SfxVolumeSlider", "set_sfx_vol");
            AddSlider(menu, "AmbienceVolumeSlider", "set_ambience_vol");

            DebugLogger.Log(LogCategory.Handler, "Settings", $"Registered {_controls.Count} controls");
        }

        /// <summary>
        /// If <paramref name="go"/> is a known settings control, outputs "label, value" and
        /// returns true. Used by the focus reader to enrich the announcement on focus.
        /// </summary>
        public static bool TryReadFocused(GameObject go, out string text)
        {
            text = null;
            if (go == null || !_controls.TryGetValue(go, out ControlInfo info)) return false;

            string name = Loc.Get(info.NameKey);
            string value = ReadValue(info);
            text = string.IsNullOrEmpty(value) ? name : name + ", " + value;
            return true;
        }

        #region Registration helpers

        private static void AddPicker(SettingsMenu menu, string field, string nameKey)
        {
            var p = GetField<OptionPicker>(menu, field);
            if (p == null) return;
            _controls[p.gameObject] = new ControlInfo { Comp = p, Type = ControlType.Picker, NameKey = nameKey };
            // onOptionPicked is a UnityEvent (no args); read the picker's new value when it fires.
            p.onOptionPicked.AddListener(() => AnnounceIfFocused(p.gameObject, ReadPickerLabel(p)));
        }

        private static void AddToggle(SettingsMenu menu, string field, string nameKey)
        {
            var t = GetField<Toggle>(menu, field);
            if (t == null) return;
            _controls[t.gameObject] = new ControlInfo { Comp = t, Type = ControlType.Toggle, NameKey = nameKey };
            t.onValueChanged.AddListener(v => AnnounceIfFocused(t.gameObject, ReadToggle(t)));
        }

        private static void AddSlider(SettingsMenu menu, string field, string nameKey)
        {
            var s = GetField<Slider>(menu, field);
            if (s == null) return;
            _controls[s.gameObject] = new ControlInfo { Comp = s, Type = ControlType.Slider, NameKey = nameKey };
            s.onValueChanged.AddListener(v => AnnounceIfFocused(s.gameObject, ReadSlider(s)));
        }

        private static T GetField<T>(SettingsMenu menu, string name) where T : Component
        {
            try
            {
                var fi = typeof(SettingsMenu).GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
                if (fi == null)
                {
                    DebugLogger.Log(LogCategory.Handler, "Settings", $"Field '{name}' not found");
                    return null;
                }
                return fi.GetValue(menu) as T;
            }
            catch (Exception ex)
            {
                DebugLogger.Log(LogCategory.Handler, "Settings", $"GetField '{name}' failed: {ex.Message}");
                return null;
            }
        }

        #endregion

        #region Value reading

        private static string ReadValue(ControlInfo info)
        {
            switch (info.Type)
            {
                case ControlType.Slider: return ReadSlider((Slider)info.Comp);
                case ControlType.Toggle: return ReadToggle((Toggle)info.Comp);
                case ControlType.Picker: return ReadPickerLabel((OptionPicker)info.Comp);
                default: return null;
            }
        }

        private static string ReadSlider(Slider s)
        {
            // normalizedValue maps the slider's own min/max to 0..1 regardless of the raw range.
            return Mathf.RoundToInt(s.normalizedValue * 100f) + "%";
        }

        private static string ReadToggle(Toggle t)
        {
            return Loc.Get(t.isOn ? "value_on" : "value_off");
        }

        /// <summary>
        /// Reads an OptionPicker's currently displayed option from its private <c>textLabel</c>
        /// (already localized — RefreshView writes the localized option string into it).
        /// </summary>
        private static string ReadPickerLabel(OptionPicker p)
        {
            try
            {
                if (_pickerLabelField == null)
                    _pickerLabelField = typeof(OptionPicker).GetField(
                        "textLabel", BindingFlags.NonPublic | BindingFlags.Instance);

                var label = _pickerLabelField?.GetValue(p) as Text;
                return label != null ? UIHeadingReader.Clean(label.text) : null;
            }
            catch (Exception ex)
            {
                DebugLogger.Log(LogCategory.Handler, "Settings", $"ReadPickerLabel failed: {ex.Message}");
                return null;
            }
        }

        #endregion

        /// <summary>
        /// Speaks a change only when the changed control is the one currently focused — this is
        /// the user actively adjusting it. Programmatic value changes (e.g. reset-on-close) leave
        /// focus elsewhere and stay silent.
        /// </summary>
        private static void AnnounceIfFocused(GameObject go, string value)
        {
            if (string.IsNullOrEmpty(value)) return;

            var es = EventSystem.current;
            if (es == null || es.currentSelectedGameObject != go) return;

            DebugLogger.Log(LogCategory.Handler, "Settings", $"Change '{go.name}' -> {value}");
            AccessStateManager.LastAnnounced = value;
            ScreenReader.Say(value);
        }
    }
}
