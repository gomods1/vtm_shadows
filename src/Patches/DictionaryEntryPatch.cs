using HarmonyLib;

namespace ShadowsAccess.Patches
{
    /// <summary>
    /// Reads a glossary/dictionary entry when its description is shown. Postfix on
    /// <c>DictionaryDescriptionPanel.SetValues(title, description)</c> — the single point where
    /// the game displays an entry's full text (game-api.md §4.5). It fires when the dictionary
    /// opens (the panel auto-shows the latest newly-unlocked entry) and whenever the player
    /// activates an entry button (Enter/Submit → <c>DictionaryTab.OnClick</c> →
    /// <c>DictionaryUI.OnClick</c> → here).
    ///
    /// The description panel is a static Text/TMP that never receives EventSystem focus, so the
    /// focus reader cannot reach it. This patch is how the tutorial text (e.g. "the Hunger")
    /// reaches the screen reader. The entry TITLES are plain button labels, already read by the
    /// focus reader as the player moves through the list — here we add the body.
    /// </summary>
    [HarmonyPatch(typeof(DictionaryDescriptionPanel), nameof(DictionaryDescriptionPanel.SetValues))]
    public static class DictionaryEntryPatch
    {
        private static void Postfix(string title, string description)
        {
            string t = UIHeadingReader.Clean(title);
            string d = UIHeadingReader.Clean(description);

            // ResetValues() clears the panel to empty strings — nothing to announce.
            if (string.IsNullOrEmpty(t) && string.IsNullOrEmpty(d)) return;

            string announcement =
                string.IsNullOrEmpty(t) ? d :
                string.IsNullOrEmpty(d) ? t :
                t + ". " + d;

            // Do NOT dedupe against LastAnnounced: re-activating the same entry (Enter again) is
            // an intentional request to re-hear it. We still record it so the focus reader skips
            // re-reading the identical title a frame later.
            AccessStateManager.LastAnnounced = announcement;
            DebugLogger.Log(LogCategory.Handler, "Dictionary", announcement);
            ScreenReader.Say(announcement);
        }
    }
}
