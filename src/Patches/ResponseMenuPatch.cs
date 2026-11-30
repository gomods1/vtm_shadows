using HarmonyLib;
using PixelCrushers.DialogueSystem;

namespace ShadowsAccess.Patches
{
    /// <summary>
    /// Announces that a response (choice) menu has appeared, so the player knows a choice is
    /// required. Postfix on <c>StandardUIMenuPanel.ShowResponses</c> (game-api.md §4.3).
    ///
    /// The individual choices are read by <c>UINavigationHandler</c> as the player navigates
    /// (the menu focuses the first response button); this patch only announces the cue + count,
    /// and queues the first focused choice behind it.
    /// </summary>
    [HarmonyPatch(typeof(StandardUIMenuPanel), nameof(StandardUIMenuPanel.ShowResponses))]
    public static class ResponseMenuPatch
    {
        private static void Postfix(Subtitle subtitle, Response[] responses)
        {
            int count = responses != null ? responses.Length : 0;
            if (count <= 0) return;

            DebugLogger.Log(LogCategory.State, "Responses", $"{count} responses shown");

            // Re-read the line being responded to — it stays on screen for a sighted player,
            // but the spoken line may have passed before the menu appeared. `subtitle` is the
            // prompt these responses belong to.
            string prompt = null;
            if (subtitle != null && subtitle.formattedText != null)
                prompt = UIHeadingReader.Clean(subtitle.formattedText.text);

            string cue = Loc.Get("choices_available", count);
            string announcement = HasLetter(prompt)
                ? Loc.Get("responding_to", prompt.Trim()) + " " + cue
                : cue;

            ScreenReader.Say(announcement);
            ScreenReader.QueueNextAnnouncement = true; // first focused choice follows the cue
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
