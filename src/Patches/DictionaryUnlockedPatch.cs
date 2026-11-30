using System.Collections.Generic;
using HarmonyLib;
using UnityEngine;

namespace ShadowsAccess.Patches
{
    /// <summary>
    /// Announces when a new glossary term unlocks mid-dialogue. Postfix on
    /// <c>DictionaryUpdatedUI.Show()</c> — the game's ~3s "dictionary updated" toast, which
    /// carries no text of its own (game-api.md §4.5). A sighted player sees the flash; we name
    /// the entry that unlocked so a blind player knows a term is now explained in the glossary
    /// (opened with J). The full explanation is read on demand there (<see cref="DictionaryEntryPatch"/>).
    ///
    /// The toast has no argument, so we read the most recently unlocked id from
    /// <c>DictionaryController.GetNewItems()</c> — <c>ProcessText</c> appends the id and then
    /// invokes the event that triggers this Show(), so the last entry is the one just unlocked.
    /// Queued (interrupt=false) so it does not cut the dialogue line being read.
    /// </summary>
    [HarmonyPatch(typeof(DictionaryUpdatedUI), nameof(DictionaryUpdatedUI.Show))]
    public static class DictionaryUnlockedPatch
    {
        private static void Postfix()
        {
            var controller = Object.FindObjectOfType<DictionaryController>();
            if (controller == null) return;

            List<int> newItems = controller.GetNewItems();
            if (newItems == null || newItems.Count == 0) return;

            int index = newItems[newItems.Count - 1];
            var items = controller.dictionaryDatabase != null ? controller.dictionaryDatabase.items : null;
            if (items == null || index < 0 || index >= items.Length) return;

            string title = UIHeadingReader.Clean(items[index].GetTranslatedTitle());
            if (string.IsNullOrEmpty(title)) return;

            string msg = Loc.Get("dict_updated", title);
            DebugLogger.Log(LogCategory.Handler, "Dictionary", "Unlocked: " + title);
            ScreenReader.Say(msg, false); // queue behind the current dialogue line
        }
    }
}
