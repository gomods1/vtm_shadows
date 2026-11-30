using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

namespace ShadowsAccess
{
    /// <summary>
    /// Shared helper for finding and reading a UI "heading" — a static label (not a button)
    /// that names a panel or screen, e.g. "Escoge ranura de guardado" / "Escoge tu clan".
    /// The focus reader never speaks these because they never receive EventSystem focus, so
    /// callers announce them on panel/screen open.
    ///
    /// A heading is identified by a GameObject named like "header"/"title" that is NOT under a
    /// Selectable. Its localized string is read from a <see cref="TranslateObject"/> id when
    /// present (correct even before the late Start-time translation applies), falling back to
    /// the displayed text.
    /// </summary>
    public static class UIHeadingReader
    {
        private static readonly Regex _richText = new Regex("<[^>]+>", RegexOptions.Compiled);

        /// <summary>
        /// Returns the localized heading text found under <paramref name="root"/>, or null.
        /// </summary>
        public static string FindHeading(GameObject root)
        {
            foreach (var t in root.GetComponentsInChildren<Text>(false))
            {
                if (string.IsNullOrEmpty(t.text)) continue;
                if (!IsHeadingName(t.gameObject.name)) continue;
                if (t.GetComponentInParent<Selectable>() != null) continue;
                return ResolveText(t.gameObject, t.text);
            }

            foreach (var t in root.GetComponentsInChildren<TMP_Text>(false))
            {
                if (string.IsNullOrEmpty(t.text)) continue;
                if (!IsHeadingName(t.gameObject.name)) continue;
                if (t.GetComponentInParent<Selectable>() != null) continue;
                return ResolveText(t.gameObject, t.text);
            }

            return null;
        }

        /// <summary>
        /// Returns the first ACTIVE, non-Selectable text under <paramref name="root"/> that
        /// carries a <see cref="TranslateObject"/> (a static localized label), read via its
        /// translation id. Use for screens whose heading GameObject is generically named
        /// (e.g. "Text") but is still a static localized label — this distinguishes it from
        /// fields set dynamically in code (which have no TranslateObject). Returns null if none.
        /// </summary>
        public static string FindFirstTranslatedStatic(GameObject root)
        {
            foreach (var t in root.GetComponentsInChildren<Text>(false))
            {
                if (string.IsNullOrEmpty(t.text)) continue;
                if (t.GetComponentInParent<Selectable>() != null) continue;
                if (t.GetComponent<TranslateObject>() == null) continue;
                string s = ResolveText(t.gameObject, t.text);
                if (!string.IsNullOrEmpty(s)) return s;
            }

            foreach (var t in root.GetComponentsInChildren<TMP_Text>(false))
            {
                if (string.IsNullOrEmpty(t.text)) continue;
                if (t.GetComponentInParent<Selectable>() != null) continue;
                if (t.GetComponent<TranslateObject>() == null) continue;
                string s = ResolveText(t.gameObject, t.text);
                if (!string.IsNullOrEmpty(s)) return s;
            }

            return null;
        }

        /// <summary>
        /// Debug-only: logs every non-empty text under <paramref name="root"/> and whether it
        /// sits under a Selectable. Used to discover heading naming when FindHeading returns null.
        /// </summary>
        public static void LogStatics(GameObject root, string label)
        {
            if (!Main.DebugMode) return;

            foreach (var t in root.GetComponentsInChildren<Text>(true))
            {
                if (string.IsNullOrEmpty(t.text)) continue;
                bool sel = t.GetComponentInParent<Selectable>() != null;
                DebugLogger.Log(LogCategory.State, label, $"Text '{t.gameObject.name}' sel={sel} \"{t.text}\"");
            }

            foreach (var t in root.GetComponentsInChildren<TMP_Text>(true))
            {
                if (string.IsNullOrEmpty(t.text)) continue;
                bool sel = t.GetComponentInParent<Selectable>() != null;
                DebugLogger.Log(LogCategory.State, label, $"TMP '{t.gameObject.name}' sel={sel} \"{t.text}\"");
            }
        }

        /// <summary>
        /// Reads the localized string for a text object: prefers its TranslateObject id
        /// (race-free vs. the late Start-time translation), falls back to the displayed text.
        /// </summary>
        private static string ResolveText(GameObject go, string displayed)
        {
            var to = go.GetComponent<TranslateObject>();
            if (to != null)
            {
                var tm = TranslationManager.Instance;
                if (tm != null)
                {
                    string translated = tm.GetTranslatedText(
                        (int)to.textID_menuUITranslation,
                        TranslationManager.TranslationTypes.MenuUI);
                    if (!string.IsNullOrEmpty(translated))
                        return Clean(translated);
                }
            }

            return Clean(displayed);
        }

        private static bool IsHeadingName(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            name = name.ToLowerInvariant();
            return name.Contains("header") || name.Contains("title");
        }

        /// <summary>Strips rich-text markup so TTS does not read tag noise.</summary>
        public static string Clean(string raw)
        {
            return _richText.Replace(raw, string.Empty).Trim();
        }
    }
}
