using HarmonyLib;

namespace ShadowsAccess.Patches
{
    /// <summary>
    /// Announces the character-name panel's heading when it opens. The panel is shown via
    /// <c>CharacterSelectionController.ShowCharacterNamePanel</c> → <c>SetActive(true)</c>
    /// (NOT PanelBase.Show), which then focuses the Accept button — so without this the user
    /// only hears "Accept" with no idea what the screen is asking.
    ///
    /// Postfix reads the now-active heading (GameObject `CharacterSelectionTitle`, matched by
    /// the "title" name rule) via <see cref="UIHeadingReader"/> and queues the focus
    /// announcement behind it.
    /// </summary>
    [HarmonyPatch(typeof(CharacterSelectionController), "ShowCharacterNamePanel")]
    public static class NamePanelHeadingPatch
    {
        private static void Postfix(CharacterSelectionController __instance)
        {
            var root = __instance.transform.root.gameObject;
            string heading = UIHeadingReader.FindHeading(root);

            if (string.IsNullOrEmpty(heading))
            {
                UIHeadingReader.LogStatics(root, "NamePanelHeading");
                return;
            }

            DebugLogger.Log(LogCategory.State, "NamePanelHeading", $"-> \"{heading}\"");

            // Tell the user the default-name path exists AND what the default is.
            // ActorName returns the translated clan default while the field is empty
            // (CharacterSelectionController.cs:55-65).
            string defaultName = null;
            try { defaultName = __instance.ActorName; } catch { }

            string hint = string.IsNullOrEmpty(defaultName)
                ? Loc.Get("name_default_hint_plain")
                : Loc.Get("name_default_hint", defaultName);

            ScreenReader.Say(heading + " " + hint);
            ScreenReader.QueueNextAnnouncement = true;
        }
    }
}
