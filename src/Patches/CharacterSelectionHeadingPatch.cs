using HarmonyLib;

namespace ShadowsAccess.Patches
{
    /// <summary>
    /// Announces the heading of the character/clan selection screen. That screen is driven by
    /// <c>CharacterSelectionController</c> (a plain MonoBehaviour in the "PlayerCharacter"
    /// scene), NOT a <c>PanelBase</c>, so <see cref="PanelHeadingPatch"/> never fires for it.
    ///
    /// Postfix on <c>CharacterSelectionController.Start</c>: by then the screen exists and the
    /// controller has set focus to the first clan button (SetFirstAndSelectedObject). We read
    /// the header-named static label from the screen root and announce it, queuing the clan
    /// announcement behind it.
    /// </summary>
    [HarmonyPatch(typeof(CharacterSelectionController), "Start")]
    public static class CharacterSelectionHeadingPatch
    {
        private static void Postfix(CharacterSelectionController __instance)
        {
            var root = __instance.transform.root.gameObject;
            // The clan-screen heading GameObject is generically named ("Text"), so the
            // header/title name rule misses it. Fall back to the first active static localized
            // label (has a TranslateObject) — that is "Choose your clan"; the ClanName/
            // ClanDescription fields are set in code and have no TranslateObject, so they skip.
            string heading = UIHeadingReader.FindHeading(root)
                             ?? UIHeadingReader.FindFirstTranslatedStatic(root);

            if (string.IsNullOrEmpty(heading))
            {
                UIHeadingReader.LogStatics(root, "CharSelectHeading");
                return;
            }

            DebugLogger.Log(LogCategory.State, "CharSelectHeading", $"-> \"{heading}\"");

            ScreenReader.Say(heading);
            ScreenReader.QueueNextAnnouncement = true;
        }
    }
}
