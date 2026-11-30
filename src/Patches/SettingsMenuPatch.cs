using ShadowsAccess.Handlers;
using HarmonyLib;

namespace ShadowsAccess.Patches
{
    /// <summary>
    /// Wires <see cref="SettingsHandler"/> into the settings menu. Postfix on the private
    /// <c>SettingsMenu.Start</c> — at which point every control has been assigned, filled with
    /// options, and had the game's own change listeners attached (<c>SettingsMenu.cs:52-98</c>).
    /// Registering here means our value-announcing listeners run AFTER the game's, so the new
    /// value is already applied when we read it, and they are not triggered by the option-picker
    /// initialization that happens during Start.
    /// </summary>
    [HarmonyPatch(typeof(SettingsMenu), "Start")]
    public static class SettingsMenuPatch
    {
        private static void Postfix(SettingsMenu __instance)
        {
            SettingsHandler.Register(__instance);
        }
    }
}
