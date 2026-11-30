using System;
using UnityEngine;

namespace ShadowsAccess.Handlers
{
    /// <summary>
    /// On-demand status readout (mod key <b>H</b>): the player's Hunger and their remaining
    /// actions / current night. A sighted player perceives these from on-screen feedback — the
    /// Hunger vignette pulses at a discrete intensity per Hunger level
    /// (<c>HungerVignette.maxAnimationValuePerHungerLevel</c>, one value per level), and the turn
    /// budget / night are shown in the HUD — so surfacing the underlying values is parity, not
    /// extra information. Humanity and Masquerade are deliberately NOT read here: they have no
    /// normal on-screen indicator, so announcing them would over-inform.
    ///
    /// Gameplay-only: driven from <c>Main.UpdateHandlers</c>, which runs after the game-ready
    /// gate, so H is inert in menus.
    /// </summary>
    public class StatusHandler
    {
        // Cached reference (not a value) — used only for the Hunger scale (maxHunger). Re-found
        // when null so it survives scene changes.
        private PlayerActor _player;

        /// <summary>Per-frame poll for the status hotkey.</summary>
        public void Update()
        {
            if (!Input.GetKeyDown(KeyCode.H)) return;
            DebugLogger.LogInput("H", "Status");
            Announce();
        }

        /// <summary>Speaks the current Hunger + time status.</summary>
        public void Announce()
        {
            var gm = GameplayManager.Instance;
            if (gm == null)
            {
                ScreenReader.Say(Loc.Get("status_unavailable"));
                return;
            }

            string hunger = ReadHunger(gm);
            string time = ReadTime(gm);

            string msg = string.Join(" ", RemoveEmpty(hunger, time));
            if (string.IsNullOrEmpty(msg))
            {
                ScreenReader.Say(Loc.Get("status_unavailable"));
                return;
            }

            AccessStateManager.LastAnnounced = msg;
            ScreenReader.Say(msg);
        }

        private string ReadHunger(GameplayManager gm)
        {
            int level;
            try
            {
                // GetCurrentHunger reads the "PlayerHunger" Lua variable via the dialogue system.
                level = gm.DialogueController.GetCurrentHunger();
            }
            catch (Exception ex)
            {
                DebugLogger.Log(LogCategory.Handler, "Status", $"GetCurrentHunger failed: {ex.Message}");
                return null;
            }

            var player = GetPlayer();
            // maxHunger is the game's own Hunger scale (PlayerActor.maxHunger, default 5). If the
            // PlayerActor can't be found, still announce the level without the scale.
            return player != null
                ? Loc.Get("status_hunger", level, player.maxHunger)
                : Loc.Get("status_hunger_nomax", level);
        }

        private string ReadTime(GameplayManager gm)
        {
            var tc = gm.TimeController;
            if (tc == null) return null;

            // AvailableQuests = quests the player can still start this night (the turn budget the
            // quest popup's "no turn" reason keys off). CurrentNight / nightsCount = HUD night count.
            int quests = tc.AvailableQuests;
            string questsPart =
                quests <= 0 ? Loc.Get("status_quests_none")
                : quests == 1 ? Loc.Get("status_quests_one")
                : Loc.Get("status_quests_many", quests);

            string nightPart = Loc.Get("status_night", tc.CurrentNight, tc.nightsCount);
            return questsPart + " " + nightPart;
        }

        private PlayerActor GetPlayer()
        {
            if (_player == null)
                _player = UnityEngine.Object.FindObjectOfType<PlayerActor>();
            return _player;
        }

        private static string[] RemoveEmpty(params string[] parts)
        {
            int count = 0;
            foreach (var p in parts)
                if (!string.IsNullOrEmpty(p)) count++;

            var result = new string[count];
            int i = 0;
            foreach (var p in parts)
                if (!string.IsNullOrEmpty(p)) result[i++] = p;
            return result;
        }
    }
}
