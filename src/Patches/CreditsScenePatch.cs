using HarmonyLib;

namespace ShadowsAccess.Patches
{
    /// <summary>
    /// Announces that the credits scene opened, plus how to leave — parity with the visible scene and
    /// the on-screen "hold to skip" prompt a sighted player sees.
    ///
    /// The "Credits" scene is reached THREE ways, so the cue stays neutral (no "game over" claim):
    /// the main menu (<c>MainPanel.GoToCredits</c> → <c>LoadScene("Credits")</c>), the completion
    /// ending (<c>GameplayManager.EndGame()</c>), and the death path (<c>GameOverController</c>, after
    /// the game-over video/text). The end-of-run narrative is already conveyed elsewhere (the ending
    /// dialogue, and <see cref="GameOverTextPatch"/> on death) — claiming the game ended here would be
    /// false when the player just opened credits from the menu.
    ///
    /// <c>CreditsController.Start()</c> (CreditsController.cs:27) is the scene entry point (starts the
    /// credits music). Holding Cancel/Escape for <c>holdToSkipTime</c> (3s) skips to the main menu
    /// (<c>UpdateIsPressd</c> → <c>Skip</c>), which we surface in the cue. The scrolling names
    /// themselves are read line-by-line by <see cref="Handlers.CreditsReaderHandler"/>; this only adds
    /// the spoken heading in front (the reader queues behind it).
    /// </summary>
    [HarmonyPatch(typeof(CreditsController), "Start")]
    public static class CreditsScenePatch
    {
        private static void Postfix()
        {
            string cue = Loc.Get("credits_opened");
            DebugLogger.Log(LogCategory.State, "Credits", $"opened -> \"{cue}\"");
            ScreenReader.Say(cue);
            // The credit lines (CreditsReaderHandler) queue behind this cue rather than cutting it.
        }
    }
}
