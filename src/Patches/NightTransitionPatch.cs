using HarmonyLib;

namespace ShadowsAccess.Patches
{
    /// <summary>
    /// Announces the start of a new night when the game advances the turn.
    ///
    /// A sighted player perceives this transition from the HUD: <c>TimeUI.OnTurnStarted</c>
    /// (TimeUI.cs) updates the night / quest-budget text and pulses a glow tween the moment a
    /// new night begins — so surfacing "new night, night X of Y, N quests" is parity, not extra
    /// information.
    ///
    /// Patch point = <c>TimeController.NewNight()</c> (TimeController.cs:41). It runs
    /// <c>SetNight(night + 1)</c> then <c>SetAvaibleQuests(GetQuestAmount())</c>, so by the postfix
    /// both <c>CurrentNight</c> and <c>AvailableQuests</c> are already the new-night values. It is
    /// the only caller path that increments the night: <c>GameplayManager.StartNewTurn()</c>
    /// (GameplayManager.cs:277) calls it, fired when the player rests ("Descansar") at end of night.
    /// The initial load uses <c>TimeController.Initialize</c> → <c>SetNight</c> directly (not
    /// <c>NewNight</c>), so this never fires on game start — only on a genuine transition.
    ///
    /// No AccessContext push: this is a transient notification, not a focusable surface. After it
    /// the story map re-appears and the focus reader (<see cref="Handlers.UINavigationHandler"/>)
    /// handles the quest markers. <c>QueueNextAnnouncement</c> is set so the first marker's focus
    /// read queues behind the notification instead of cutting it.
    /// </summary>
    public static class NightTransitionPatch
    {
        [HarmonyPatch(typeof(TimeController), nameof(TimeController.NewNight))]
        public static class NewNightPatch
        {
            private static void Postfix(TimeController __instance)
            {
                int night = __instance.CurrentNight;
                int total = __instance.nightsCount;
                int quests = __instance.AvailableQuests;

                string questsPart =
                    quests <= 0 ? Loc.Get("status_quests_none")
                    : quests == 1 ? Loc.Get("night_quests_one")
                    : Loc.Get("night_quests_many", quests);

                string msg = Loc.Get("night_new") + " "
                    + Loc.Get("status_night", night, total) + " "
                    + questsPart;

                DebugLogger.Log(LogCategory.State, "Night", $"new night -> \"{msg}\"");
                AccessStateManager.LastAnnounced = msg;
                ScreenReader.Say(msg);
                // Let the first quest marker's focus read queue behind this, not cut it.
                ScreenReader.QueueNextAnnouncement = true;
            }
        }
    }
}
