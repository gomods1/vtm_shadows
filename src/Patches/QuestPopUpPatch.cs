using HarmonyLib;

namespace ShadowsAccess.Patches
{
    /// <summary>
    /// Announces a quest-offer popup. Postfix on <c>QuestPopUp.Show(Quest)</c> — the game shows
    /// this modal when a quest becomes available, and a sighted player reads its title,
    /// description, and the reason line explaining whether the quest can be started
    /// (<c>QuestPopUp.cs:72-88</c>).
    ///
    /// <para><b>Guard:</b> <c>Show</c> early-returns and touches nothing when
    /// <c>QuestsMap.IsInQuest</c> is already true (<c>:74</c>); the postfix re-checks the same
    /// condition and stays silent in that case.</para>
    ///
    /// <para><b>Text:</b> <c>Show</c> sets <c>titleText.text</c>/<c>descriptionText.text</c>
    /// synchronously from <c>quest.GetTranslatedTitle()/GetTranslatedDescription()</c>
    /// (<c>:77-78</c>), so the displayed text is already localized here — no late-translation
    /// trap like <see cref="PanelHeadingPatch"/>. We read the Text components directly.</para>
    ///
    /// <para><b>Reason:</b> the start button's state is derived deterministically from
    /// <c>confirmButton.interactable</c> + <c>quest.disabledForDemo</c> (<c>:81-84</c>), the same
    /// booleans that toggle the game's <c>acceptText</c>/<c>noTurnText</c>/<c>notInDemoText</c>
    /// reason GameObjects. We announce a mod string for the active reason instead of reading those
    /// GameObjects' text: they are activated via <c>SetActive</c> inside <c>Show</c>, so their
    /// <c>TranslateObject</c> may not have applied the localized string yet at this point (the
    /// same timing trap that bit the panel headings). The booleans carry the same information.</para>
    /// </summary>
    [HarmonyPatch(typeof(QuestPopUp), nameof(QuestPopUp.Show))]
    public static class QuestPopUpPatch
    {
        private static void Postfix(QuestPopUp __instance, Quest quest)
        {
            if (quest == null) return;

            // Show is a no-op while already in a quest — mirror its guard so we don't announce a
            // popup that never appeared.
            var gm = GameplayManager.Instance;
            if (gm != null && gm.QuestsMap != null && gm.QuestsMap.IsInQuest) return;

            string title = __instance.titleText != null
                ? UIHeadingReader.Clean(__instance.titleText.text) : string.Empty;
            string description = __instance.descriptionText != null
                ? UIHeadingReader.Clean(__instance.descriptionText.text) : string.Empty;

            if (string.IsNullOrEmpty(title) && string.IsNullOrEmpty(description)) return;

            string reason;
            if (__instance.confirmButton != null && __instance.confirmButton.interactable)
                reason = Loc.Get("quest_can_start");
            else if (quest.disabledForDemo)
                reason = Loc.Get("quest_demo");
            else
                reason = Loc.Get("quest_no_turn");

            string announcement = Loc.Get("quest_offer", title, description) + " " + reason;

            if (announcement == AccessStateManager.LastAnnounced) return;
            AccessStateManager.LastAnnounced = announcement;
            AccessStateManager.Set(AccessStateManager.AccessContext.QuestPopup);

            DebugLogger.Log(LogCategory.Handler, "QuestPopUp", announcement);
            ScreenReader.Say(announcement);
        }
    }
}
