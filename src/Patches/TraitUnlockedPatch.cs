using HarmonyLib;
using UnityEngine;

namespace ShadowsAccess.Patches
{
    /// <summary>
    /// Announces when the player gains a trait. Shadows shows a ~3s "trait unlocked" toast
    /// (<c>TraitUpdateUI</c>, faded in by its <c>AlphaAnimator</c>) whenever dialogue fires
    /// <c>TraitsEvents.UnlockTrait(id)</c>. A sighted player sees the flash; like the glossary
    /// toast (<see cref="DictionaryUnlockedPatch"/>) we name what was gained, and the full trait
    /// list stays readable on demand in the log (L key, entry 0).
    ///
    /// Patch point: the private <c>TraitUpdateUI.OnItemUnlocked(int ID)</c>, the toast's handler
    /// for <c>TraitsEvents.OnUnlockTrait</c>. It carries the trait id, which
    /// <c>TraitsManager.CreateTraits</c> matches against <c>Trait.ID</c> (a string) via
    /// <c>t.ID == variable.ToString()</c>; we use the same comparison. The trait assets are the
    /// ones the game already loaded (<c>TraitsManager.Awake</c> -> <c>Resources.LoadAll&lt;Trait&gt;</c>),
    /// found with <c>Resources.FindObjectsOfTypeAll</c> so no asset path is duplicated here.
    /// Queued (interrupt=false) so it does not cut the dialogue line being read.
    /// </summary>
    [HarmonyPatch(typeof(TraitUpdateUI), "OnItemUnlocked")]
    public static class TraitUnlockedPatch
    {
        private static void Postfix(int ID)
        {
            string name = null;
            string id = ID.ToString();
            foreach (var trait in Resources.FindObjectsOfTypeAll<Trait>())
            {
                if (trait == null || trait.ID != id) continue;
                name = UIHeadingReader.Clean(trait.GetText());
                break;
            }

            string msg = string.IsNullOrEmpty(name)
                ? Loc.Get("trait_unlocked_unknown")
                : Loc.Get("trait_unlocked", name);

            DebugLogger.Log(LogCategory.Handler, "Traits", $"Unlocked id={ID} -> \"{msg}\"");
            ScreenReader.Say(msg, false);
        }
    }
}
