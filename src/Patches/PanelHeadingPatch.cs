using HarmonyLib;

namespace ShadowsAccess.Patches
{
    /// <summary>
    /// Announces a panel's heading when it opens. Postfix on <c>PanelBase.Show()</c>
    /// (subclasses call <c>base.Show()</c>, so this fires for every panel).
    ///
    /// Heading detection and localized reading live in <see cref="UIHeadingReader"/>.
    /// Panels without a header-named static label (e.g. the main menu) stay silent.
    /// After announcing, the following focused-element announcement is queued behind the
    /// heading so it is not cut off.
    /// </summary>
    [HarmonyPatch(typeof(PanelBase), nameof(PanelBase.Show))]
    public static class PanelHeadingPatch
    {
        private static void Postfix(PanelBase __instance)
        {
            string heading = UIHeadingReader.FindHeading(__instance.gameObject);

            // Confirmation dialogs (e.g. SlotsOverridePanel "¿Sobrescribir?") name their
            // question GameObject generically ("Text"), so the header/title rule misses it.
            // For those, fall back to the first static localized label. NOT applied to generic
            // panels (e.g. MainPanel), whose first static text is profile-info noise.
            if (string.IsNullOrEmpty(heading) && __instance is SlotsOverridePanel)
                heading = UIHeadingReader.FindFirstTranslatedStatic(__instance.gameObject);

            if (string.IsNullOrEmpty(heading))
            {
                UIHeadingReader.LogStatics(__instance.gameObject, "PanelHeading:" + __instance.GetType().Name);
                return;
            }

            DebugLogger.Log(LogCategory.State, "PanelHeading",
                $"'{__instance.GetType().Name}' -> \"{heading}\"");

            ScreenReader.Say(heading);
            ScreenReader.QueueNextAnnouncement = true;
        }
    }
}
