using HarmonyLib;

namespace ShadowsAccess.Patches
{
    /// <summary>
    /// Announces a glossary tab when it becomes visible. Postfix on <c>DictionaryTab.Show()</c>
    /// (the base method the three tabs — All / New / Unread — all inherit, game-api.md §4.5).
    /// It fires when the dictionary opens and on every tab switch (left/right arrows →
    /// <c>DictionaryUI.Show(int)</c> → <c>DictionaryTab.Show()</c>).
    ///
    /// Needed because an EMPTY tab leaves the EventSystem focus where it was (the game only moves
    /// focus onto the first entry when the tab has children), so the focus reader says nothing
    /// and the tab feels broken to a blind player. We announce the tab name plus entry count (or
    /// "empty"). On a non-empty tab we queue the following focused-entry read behind this so the
    /// tab name is not cut off.
    /// </summary>
    [HarmonyPatch(typeof(DictionaryTab), nameof(DictionaryTab.Show))]
    public static class DictionaryTabPatch
    {
        private static void Postfix(DictionaryTab __instance)
        {
            // childCount is the number of entry buttons CreateButtons() just built.
            int count = __instance.contentTransform != null ? __instance.contentTransform.childCount : 0;
            string name = TabName(__instance);

            string announcement = count > 0
                ? Loc.Get("dict_tab_count", name, count)
                : Loc.Get("dict_tab_empty", name);

            DebugLogger.Log(LogCategory.State, "DictionaryTab", $"{__instance.GetType().Name} -> {count} entries");
            ScreenReader.Say(announcement);

            // The game moves focus onto the first entry a frame later (DictionaryTab.OnSelect ->
            // DelayButtonSelection). Queue that read so it follows the tab name instead of cutting it.
            if (count > 0) ScreenReader.QueueNextAnnouncement = true;
        }

        private static string TabName(DictionaryTab tab)
        {
            switch (tab.GetType().Name)
            {
                case "AllTab": return Loc.Get("tab_all");
                case "NewTab": return Loc.Get("tab_new");
                case "UnreadTab": return Loc.Get("tab_unread");
                default: return tab.GetType().Name;
            }
        }
    }
}
