using HarmonyLib;

namespace ShadowsAccess.Patches
{
    /// <summary>
    /// Announces the pause menu when it opens, so the player knows the game paused and a menu took
    /// focus (rather than only hearing the first button with no context).
    ///
    /// <c>PausePanel</c> is a plain MonoBehaviour (NOT a <c>PanelBase</c>), so <c>PanelHeadingPatch</c>
    /// does not cover it. It has no on-screen title Text either — the pause menu is just buttons on a
    /// darkened background — so there is no game string to reuse; the heading is a mod state cue.
    ///
    /// <c>Show()</c> (PausePanel.cs:82-88) is the open point: it activates the background, opens the
    /// <c>mainButtons</c> <c>UIPanel</c>, and fires the show animation. It is invoked via the scene
    /// <c>onGameStateChanged</c> UnityEvent (no code caller), but Harmony patches the method itself.
    /// The <c>mainButtons</c> UIPanel manages keyboard focus (autoFocus), so the focus reader
    /// (<see cref="Handlers.UINavigationHandler"/>) announces each button (Resume/Settings/Exit) as
    /// the player arrows through — we only add the "you are in the pause menu" heading in front.
    ///
    /// Context is pushed on Show and popped on Hide so nested surfaces (the settings submenu opens
    /// over the pause menu) restore correctly; a scene change (Exit to menu) calls
    /// <c>AccessStateManager.Reset</c>, so a missed Hide cannot leak the context.
    /// </summary>
    public static class PausePanelPatch
    {
        [HarmonyPatch(typeof(PausePanel), nameof(PausePanel.Show))]
        public static class PauseShownPatch
        {
            private static void Postfix()
            {
                AccessStateManager.Push(AccessStateManager.AccessContext.Pause);

                string heading = Loc.Get("pause_menu");
                DebugLogger.Log(LogCategory.State, "Pause", $"opened -> \"{heading}\"");
                ScreenReader.Say(heading);
                // Let the first button's focus announcement queue behind the heading, not cut it.
                ScreenReader.QueueNextAnnouncement = true;
            }
        }

        [HarmonyPatch(typeof(PausePanel), nameof(PausePanel.Hide))]
        public static class PauseHiddenPatch
        {
            private static void Postfix()
            {
                AccessStateManager.Pop(AccessStateManager.AccessContext.Pause);
                DebugLogger.Log(LogCategory.State, "Pause", "closed");
            }
        }
    }
}
