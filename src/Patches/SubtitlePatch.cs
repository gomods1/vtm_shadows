using HarmonyLib;
using PixelCrushers.DialogueSystem;

namespace ShadowsAccess.Patches
{
    /// <summary>
    /// Announces dialogue/subtitle lines. Postfix on
    /// <c>StandardUISubtitlePanel.SetContent(Subtitle)</c> — fires once per line for every
    /// subtitle panel (NPC + PC). Verified via probe: at this point <c>subtitleText.text</c>
    /// already holds the FULL final line (the typewriter animates visible characters, not the
    /// string) and carries no rich-text markup, and <c>accumulateText</c> is false — so we read
    /// the whole line directly (game-api.md §4.2).
    /// </summary>
    [HarmonyPatch(typeof(StandardUISubtitlePanel), nameof(StandardUISubtitlePanel.SetContent))]
    public static class SubtitlePatch
    {
        private static void Postfix(StandardUISubtitlePanel __instance, Subtitle subtitle)
        {
            var field = __instance.subtitleText;
            if (field == null) return;

            string line = UIHeadingReader.Clean(field.text);
            if (string.IsNullOrEmpty(line)) return;

            // A line with no letters is a dramatic "…" pause — NVDA won't voice it, leaving the
            // player with no feedback and unsure whether to advance. Speak a cue instead (a
            // sighted player sees the dots). Also skip the speaker in that case.
            string speaker = __instance.portraitName != null ? __instance.portraitName.text : null;
            string announcement;
            if (!HasLetter(line))
            {
                announcement = Loc.Get("line_pause");
            }
            else
            {
                announcement = HasLetter(speaker) ? speaker.Trim() + ". " + line : line;
                // Remember real lines only (not "…" pauses) for the repeat hotkey (F3).
                DialogueMemory.Set(speaker, line);
            }

            // Dedupe: SetContent can fire more than once for the same line.
            if (announcement == AccessStateManager.LastAnnounced) return;
            AccessStateManager.LastAnnounced = announcement;
            AccessStateManager.Set(AccessStateManager.AccessContext.Dialogue);

            DebugLogger.Log(LogCategory.Handler, "Subtitle", announcement);
            ScreenReader.Say(announcement);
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
