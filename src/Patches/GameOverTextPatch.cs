using HarmonyLib;
using UnityEngine.UI;

namespace ShadowsAccess.Patches
{
    /// <summary>
    /// Reads the game-over ending message aloud — the narrative end text a sighted player sees on the
    /// death path before the credits.
    ///
    /// <c>GameOverAnimation</c> (GameOverAnimation.cs) sets its <c>Text</c> in <c>Awake</c> from the
    /// game's own translation (<c>cotteries_TextId</c> via <c>TranslationManager</c>), then
    /// <c>StartAnimation()</c> (:48) fades/scales it in — that is the moment the message becomes
    /// visible. The <c>Text</c> lives on the same GameObject, so we read it straight off the instance.
    /// It is game content already localized by the game, so it is announced directly (like subtitles),
    /// not wrapped in a mod Loc string. Only fires on the death ending; the completion ending goes
    /// straight to the credits with no game-over text.
    /// </summary>
    [HarmonyPatch(typeof(GameOverAnimation), nameof(GameOverAnimation.StartAnimation))]
    public static class GameOverTextPatch
    {
        private static void Postfix(GameOverAnimation __instance)
        {
            var text = __instance.GetComponent<Text>();
            string msg = text != null ? UIHeadingReader.Clean(text.text) : null;
            if (string.IsNullOrEmpty(msg)) return;

            DebugLogger.Log(LogCategory.State, "GameOver", $"end text -> \"{msg}\"");
            AccessStateManager.LastAnnounced = msg;
            ScreenReader.Say(msg);
        }
    }
}
