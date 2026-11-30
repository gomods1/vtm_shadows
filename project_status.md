# Project Status: ShadowsAccess

## Project Info

- **Game:** Vampire: The Masquerade - Shadows of New York, game version 1.0.1
- **Engine:** Unity 2019.4.2f1 (Mono), 64-bit
- **Mod Loader:** MelonLoader v0.7.3 (installed 2026-11-30 into the game folder)
- **Runtime:** net35 → csproj TargetFramework `net472`, references from `MelonLoader/net35/`
- **Game directory:** `C:\Program Files (x86)\Steam\steamapps\common\Vampire The Masquerade - Shadows of New York`
- **MelonGame attribute:** `[assembly: MelonGame("DrawDistance", "VtM Shadows of New York")]` (EXACT from log)
- **Speech:** Tolk + nvdaControllerClient64 (x64) in the game root; copies in `lib/` for packaging
- **Mod languages:** EN, FR, PT, RU (the game's selectable set) + ES; follows the game language
- **Basis:** port of `../vampire_coteries` (CoteriesAccess v1.1.0). Same keys and interactions.

## Setup Progress

- [x] Game decompiled → `decompiled/Assembly-CSharp/` (339 files) + `decompiled/firstpass/` (1459, PixelCrushers)
- [x] Diffed against Coteries decompile: 29 files differ, all reviewed (docs/game-api.md "Shadows deltas")
- [x] MelonLoader v0.7.3 + Tolk installed in game folder
- [x] First build: 0 warnings, 0 errors; deployed to Mods
- [x] Mod loads in game (2026-11-30 log): "ShadowsAccess v0.1.0", "Screen reader detected: NVDA",
      scenes Initialization → MainMenu, no Harmony errors
- [ ] "Mod loaded" speech heard by the user
- [ ] Every feature below verified in-game by the user

## Features (ported from CoteriesAccess unless marked NEW)

All are UNVERIFIED in Shadows until the user confirms in-game.

- Focus reader for every menu (UINavigationHandler), F2 repeat
- Panel headings (PanelHeadingPatch), pause heading (PausePanelPatch)
- Settings values on focus and on change (SettingsHandler + SettingsMenuPatch)
- Dialogue lines with speaker, "…" pause cue, F3 repeat (SubtitlePatch, DialogueMemory)
- Dialogue choices: "Responding to…, N options", hunger-blocked / unavailable flags (ResponseMenuPatch)
- Glossary (J): tab name + count, entry text, unlock toast (Dictionary*Patch)
- Story map: quest popup with start reason (QuestPopUpPatch), night transition (NightTransitionPatch)
- Status (H): Hunger X of Y, quests left this night, night X of Y (StatusHandler)
- Credits read line by line (CreditsReaderHandler), game-over text (GameOverTextPatch)
- CHANGED: Log (L) — entry 0 is now the traits list (Shadows shows traits on the log screen
  instead of the current quest); snapshot taken one frame after open. K/I/U/O as before.
- NEW: Trait unlocked announcement "New trait: X." (TraitUnlockedPatch on TraitUpdateUI.OnItemUnlocked)
- CHANGED: main-menu store button names the game from the live `url_steam` slug
- REMOVED: TraitsPanelPatch (Coteries' dormant reader; would double-fire in Shadows)
- KEPT as safety net: character-select + name-entry patches (Shadows skips character select on
  New Game, but the PlayerCharacter scene is still in the build)

## Key Bindings (Mod) — same as CoteriesAccess

- F1 help · F2 repeat focus · F3 repeat last dialogue line · F12 debug log toggle
- H status (gameplay only)
- Log (game key L): K next, I previous, U first, O last
- Glossary (game key J): game's own keys only

## Pending Tests (ask the user for results)

1. Startup: hear "ShadowsAccess loaded. F1 for help." F1 reads the help.
2. Main menu: arrows read each button; the store button names a game (which one?).
3. New Game → save slot heading + slot names → game starts without a character screen (or report
   what appears).
4. Dialogue: lines with speaker, choices with count, F3 repeat.
5. L log: "Log. N lines…", then "Traits: …" (or "No traits yet"), K/I/U/O. Close and reopen: line
   count must NOT double.
6. Trait unlock mid-dialogue: "New trait: X."
7. J glossary, H status, Escape pause + settings values, story map quest popup, night transition.
8. French/Portuguese/Russian: switch game language, check mod strings follow.

## Not Yet Analyzed

- The `End` scene (new in Shadows; nothing loads it by name).
- Whether any Shadows-only UI exists that Coteries lacked (the diff says no new UI classes, but
  scene prefabs may differ — e.g. labels with no TranslateObject).

## Notes for Next Session — START HERE

Build: `scripts/Build-Mod.ps1`, deploy: `scripts/Deploy-Mod.ps1` (close the game first).
Never send synthetic keys to the game (they hit the user's window). Ask the user for the Pending
Tests results, fix from F12 debug logs (`MelonLoader\Latest.log`).
