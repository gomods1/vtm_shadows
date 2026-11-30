# Shadows of New York - Game API Documentation

> **Read this first.** Shadows of New York (game version 1.0.1, Unity 2019.4.2f1, Mono x64) is built
> on the SAME codebase as Coteries of New York. This file was inherited from CoteriesAccess; the
> sections below "Shadows deltas" describe Coteries and are valid for Shadows EXCEPT where a delta
> says otherwise. Line numbers below the deltas refer to the Coteries decompile.
>
> How the deltas were established (2026-11-30): both `Assembly-CSharp.dll` files were decompiled with
> ilspycmd and diffed file by file (`diff -w`). Shadows has 339 files, Coteries 341 (Shadows lacks
> `XboxLanguage`, `XboxSupportedLanguages`). Only 29 files differ; every other class, including
> `InputActionsSet`, `UIControlInputModule`, `SettingsMenu`, `PausePanel`, `QuestPopUp`,
> `QuestMarker`, `TimeController`, `TimeUI`, `CreditsController`, `DictionaryUI`,
> `DictionaryDescriptionPanel`, `DictionaryUpdatedUI`, `LogLineUI`, `ResponseButton`, `PanelBase`,
> is byte-identical in decompiled form. The mod compiles with 0 warnings against the Shadows DLLs.

## Shadows deltas (VERIFIED against `decompiled/Assembly-CSharp/`)

- **MelonGame:** `[assembly: MelonGame("DrawDistance", "VtM Shadows of New York")]` (from MelonLoader log).
- **Key bindings:** identical (`InputActionsSet.cs` unchanged). Same safe mod keys as §3.
- **Languages:** `TranslationManager.Languages` = English, French, Portuguese, Russian only
  (`TranslationManager.cs:79-89`). The `Language` enum still contains ES/DE/IT etc. and
  `GetTranslatedText` still switches on ES, but ES/DE/IT `LanguageSO` cannot be picked. The mod ships
  EN/FR/PT/RU (+ ES kept).
- **Translation types:** Shadows content uses `QuestsShadows`, `ActorNamesShadows`,
  `DictionaryDatabaseShadows` (`Quest.cs:225-235`). The mod never builds these ids itself; it reads
  already-rendered text, so nothing changes.
- **Log screen shows TRAITS, not the current quest:** `LogUI.Show` calls `SetTraits()` (Coteries:
  `SetQuest()`), which blanks `nameTXT`/`descriptionTXT` and calls `TraitsManager.CreateTraits()`
  (`LogUI.cs:40-48`, `:117-122`). `CreateTraits` sets `TraitsManager.nameTXT` to the localized header
  and instantiates one `TraitLineUI` (public `TextMeshProUGUI label`) per filled slot
  `TraitSlot_A..E` (`TraitsManager.cs:43-58`). Previous lines/traits are removed with
  `Object.Destroy` (deferred to end of frame), so `LogReaderHandler` snapshots one frame after the
  log becomes visible. Coteries' dormant `TraitsPanelPatch` was REMOVED (it would fire on every log
  open and be cut off by the log announcement).
- **Trait unlock toast is live:** `TraitUpdateUI` subscribes to `TraitsEvents.OnUnlockTrait` and
  shows a 3s toast via `OnItemUnlocked(int ID)` (`TraitUpdateUI.cs`). (Coteries destroyed it in
  Awake.) `Trait.ID` is a string matched as `t.ID == id.ToString()` (`TraitsManager.cs:50`).
  Mod: `TraitUnlockedPatch`.
- **No character selection on New Game:** `SlotsPanel` / `SlotsOverridePanel` call
  `SkipCharacterSelectAction.Action()` -> `ChangeCharacterAction` (fixed player name + clan from a
  serialized row id) -> `LoadSceneAction` (scene by index) (`SkipCharacterSelectAction.cs`,
  `ChangeCharacterAction.cs`). The `PlayerCharacter` scene is still in the build list, so the
  character-select/name patches are kept as harmless safety nets. UNVERIFIED at runtime whether
  any path reaches it.
- **No companions/Masquerade/Humanity:** `Team` has none of the Coteries companion/Masquerade code;
  `PlayerActor` drops Humanity tracking. `PlayerActor.maxHunger` + `GetCurrentHunger()` unchanged,
  so the H status readout is unchanged.
- **Game over:** `GameOverAnimation` reads `dlc_TextId` instead of `cotteries_TextId`; the mod reads
  the rendered `Text`, so unaffected. `GameOverController` plays a single Shadows video.
- **Main-menu store button:** `OpenUrlController.url_steam` is serialized; the code default points
  at Shadows itself, the scene value is UNKNOWN statically. The mod reads the live field and names
  the game from the URL slug.
- **Build scenes:** Initialization, MainMenu, PlayerCharacter, Gameplay, GameOver, Credits, End
  (from `globalgamemanagers`). `End` is new; nothing in code loads it by name (likely via
  `LoadSceneAction` index). Not yet analyzed.

---

# Inherited from CoteriesAccess (Coteries of New York)

## Overview

- **Game:** Vampire: The Masquerade - Coteries of New York
- **Engine:** Unity 2019.4.2f1 (Mono)
- **Runtime:** net35 (from MelonLoader log)
- **Architecture:** 64-bit
- **Developer:** DrawDistance (EXACT from MelonLoader log)
- **Decompiled source:** `decompiled/Assembly-CSharp/` (341 files) + `decompiled/Assembly-CSharp-firstpass/` (1459 files — PixelCrushers, decompiled during Tier 1.3).

> Every claim in this file MUST cite a decompiled file:line. No source → no claim.

---

## 0. Frameworks & Architecture (important!)

The game's own classes live in the **global namespace** (no `namespace` declaration). The only namespaces in the assembly are third-party libraries and samples.

Three key third-party systems drive the game:

- **PixelCrushers Dialogue System for Unity** — the narrative/conversation engine. Handles conversations, subtitles, response menus, quests/journal, Lua variables. Classes seen: `ResponseButton`, `DialogueSystemProvider`, `ConversationLineProvider`, `DictionaryUISubtitlePanel`, `LuaProvider`, `Quest`, `VariablesSave`. **Lives in `Assembly-CSharp-firstpass.dll`** — decompiled to `decompiled/Assembly-CSharp-firstpass/` (base classes in namespaces `PixelCrushers` and `PixelCrushers.DialogueSystem`). See §4.
- **InControl** — action-based input library (not raw `Input.GetKey`). All input goes through `InputManager.Instance.Actions` (an `InputActionsSet`). See §2.
- **TextMeshPro (TMPro)** — text rendering. UI text is `TMP_Text` / `TextMeshProUGUI`.

Implication: this is a dialogue-heavy, choice-driven, largely mouse/keyboard-menu game. Accessibility = reading conversation text, response options, journal/log, quests, character sheet — not real-time action.

---

## 1. Singleton Access Points

Real game singletons (samples/TMPro excluded). Pattern: `ClassName.Instance` (lazy `FindObjectOfType` or Awake-assigned).

- `GameplayManager.Instance` — main gameplay manager (`GameplayManager.cs:57-67`). Uses PixelCrushers. **Primary entry point — analyze next.**
- `InputManager.Instance` — input, wraps InControl `InputActionsSet` (`InputManager.cs:16-30`). See §2.
- `TranslationManager.Instance` — localization (`TranslationManager.cs:79-93`). See §10.
- `SaveManager.Instance` — save/load (`SaveManager.cs:15-49`).
- `Settings.Instance` — game settings (`Settings.cs:56-58`).
- `AudioManager.Instance` — audio (`AudioManager.cs:33-43`).
- `DialogueBackgroundUI.Instance` — dialogue background (`DialogueBackgroundUI.cs:35`).
- `QuestPopUp.Instance` — quest popups (`QuestPopUp.cs:31-35`).
- `FontManager.Instance` — fonts (`FontManager.cs:9-11`).
- `SteamManager.Instance` — Steam integration (`SteamManager.cs:17`).
- Video/platform: `VideoResourceManager`, `LogoRevealVideo`, `PlatformManager`, `XboxOneReengagementController`.

---

## 2. Game Key Bindings (DO NOT override in the mod!)

**CRITICAL: These keys are used by the game. The mod must NOT rebind them.**

The game does **not** use raw `Input.GetKey`. It uses **InControl** actions defined in `InputActionsSet.CreateWithDefaultBindings()` (`InputActionsSet.cs:83-131`). These are DEFAULT bindings — the player can rebind them (persisted via InControl), so treat them as "occupied by default".

Keyboard default bindings:

- **Submit / Fire**: `Return` (Enter), `PadEnter` (Numpad Enter), Left Mouse Button — `InputActionsSet.cs:86-87,111`
- **Cancel**: `Escape` — `:90`
- **Pause**: `Escape` — `:119`
- **Up**: `UpArrow`, `W` — `:99,103`
- **Down**: `DownArrow`, `S` — `:100,104`
- **Left**: `LeftArrow`, `A` — `:101,105`
- **Right**: `RightArrow`, `D` — `:102,106`
- **NextTab**: `RightArrow`, `D` — `:124-125`
- **PreviousTab**: `LeftArrow`, `A` — `:127-128`
- **Open Journal**: `J` — `:112`
- **Open Log**: `L` — `:114`
- **Skip**: `Left Ctrl` — `:130`
- Mouse position axes (MouseUp/Down/Left/Right) — `:107-110`

Gamepad: sticks, DPad, Action1/2/3, bumpers, triggers, Start/Options/Menu (`:88-131`). Not relevant for mod key selection.

**Keys occupied by default → avoid:** Enter, Numpad Enter, Escape, Arrow keys, W A S D, J, L, Left Ctrl, Left Mouse.

---

## 3. Safe Mod Keys

Keys the game does NOT bind by default — safe for mod functions:

- **F1–F12** — all free (game binds none). Use for mod hotkeys (F1 help, F12 debug per template).
- **Tab** — free (game uses arrows/A/D for tab switching, not the Tab key). Good for mod element navigation.
- **Space** — free (no binding).
- **Letters** free: Q E R T Y U I O P F G H K Z X C V B N M. (A/D/W/S/J/L are taken.)
- **Right Ctrl** — free (only Left Ctrl = Skip).

**Avoid:** Escape, Enter/Numpad Enter, arrows, W/A/S/D, J, L, Left Ctrl. Note bindings are user-rebindable — if the mod ever reads game actions directly, prefer `InputManager.Instance.Actions.*` over hardcoding.

---

## 4. UI System (Tier 1.3 — DONE)

`Assembly-CSharp-firstpass.dll` decompiled to `decompiled/Assembly-CSharp-firstpass/` (1459 files) — it holds PixelCrushers. The game's UI classes (global namespace) subclass PixelCrushers `Standard*` base classes.

### 4.1 Text access — Reflection is NOT needed for core dialogue/log/quest text

The core narrative text is exposed through **public** fields on the PixelCrushers base classes and on the game's own UI classes. This is the single most important 1.3 result: we read public fields, we do not fight private serialized fields for the pieces that matter.

**`UITextField`** (`PixelCrushers/UITextField.cs`) is the universal text wrapper PixelCrushers uses everywhere:
- It holds BOTH a uGUI `Text m_uiText` and a `TextMeshProUGUI m_textMeshProUGUI` (`:11-16`).
- `.text` getter returns TMP text if TMP is set, else uGUI text, else `""` (`:41-54`). So reading `.text` works no matter which renderer the prefab wired up — we never have to guess TMP vs uGUI.
- Also exposes `.color`, `.enabled`, `.gameObject`, `.activeInHierarchy` (`:95-160`).

### 4.2 Subtitles / conversation lines

- Game class `DictionaryUISubtitlePanel : StandardUISubtitlePanel` (`DictionaryUISubtitlePanel.cs:6`). Only overrides `SetFormattedText` to run text through a `DictionaryController` (glossary term processing) (`:15-36`).
- Base `StandardUISubtitlePanel` (`.../StandardUISubtitlePanel.cs`) public fields:
  - `UITextField subtitleText` — the line text (`:23`).
  - `UITextField portraitName` — the speaker's name (`:20`).
  - `Subtitle currentSubtitle` — public getter (`:84-94`); `currentSubtitle.speakerInfo.Name` = speaker.
- **Best patch point for announcing a line:** Harmony postfix on `StandardUISubtitlePanel.SetContent(Subtitle)` (`:349-379`) — it sets speaker (`portraitName.text`) then the line (via `SetFormattedText`). After it runs, read `subtitleText.text` + `portraitName.text`. This fires once per line for ALL subtitle panels (NPC + PC).
  - VERIFIED (2026-07-11, in-game probe): at `SetContent` postfix time `subtitleText.text` is the FULL final line (typewriter animates visible chars, not the string), carries NO rich-text markup, and equals `formattedText.text`. So a postfix reads the complete clean line immediately. Implemented in `SubtitlePatch`.
  - VERIFIED: `accumulateText` is FALSE in Coteries (probe) — subtitle text does NOT accumulate; read the whole `subtitleText.text`.
  - NOTE: the intro narrator's `portraitName.text` is "???" (unknown speaker, shown to sighted players too). `SubtitlePatch` prepends the speaker only when it contains letters, to avoid reading "???" as noise.

### 4.3 Response menu (dialogue choices)

- Base `StandardUIResponseButton` (`.../StandardUIResponseButton.cs`) public members:
  - `UITextField label` (`:12`) and `string text` property → `label.text` (`:20-31`).
  - `Response response` (`:54`), `bool isClickable` → `button.interactable` (`:33-50`), `Button button` (`:9`).
- Game class `ResponseButton : StandardUIResponseButton` (`ResponseButton.cs:6`) adds hunger-gating: `OnClick` blocks the choice when disabled by Hunger (`:184-190`); colors/icons show discipline/feeding/hunger state (`:63-100`). Hunger thresholds read from Dialogue System `Field`s `MinHunger`/`MaxHunger`/`FeedingOpportunity`/`DisciplineUse` on the destination entry (`:32-38,154-177`). **Accessibility relevance:** a sighted player sees a red/disabled choice + hunger icon. To reach parity, announce that state — `ResponseButton` exposes it via `IsDisabledByHunger()` (private) but the color (`disabledColor = red`) and `isClickable` are observable; icon type is derivable from the same fields. (Tier 2 detail — revisit when building choice announcements.)
- Menu container `StandardUIMenuPanel` (`.../StandardUIMenuPanel.cs`):
  - `ShowResponses(Subtitle, Response[], Transform)` (`:108-125`) → `SetResponseButtons` builds the buttons (design-time `buttons[]` or instantiated from `buttonTemplate`) (`:208-308`).
  - Public `List<GameObject> instantiatedButtons` (`:90`) and `StandardUIResponseButton[] buttons` (`:31`) — enumerate to list all current choices + their `.text` / `isClickable`.
  - **Best patch point for announcing the choice list:** postfix on `StandardUIMenuPanel.ShowResponses` (fires when the menu appears).
- `ResponsePanelSwitcher` (`ResponsePanelSwitcher.cs`) just swaps between standard/centered panel by the `DialogueOptionsPosition`/`TextSize` settings (`:65-92`) and reparents buttons — not a text source, ignore for reading.

### 4.4 Focus / selection = standard Unity EventSystem

Selection is plain Unity `EventSystem`, driven by `UIPanel` (PixelCrushers base of menus/panels):
- `UIPanel.firstSelected` (public GameObject, `UIPanel.cs:30`) — button focused when a panel opens.
- On focus/refresh, `UIPanel` calls `EventSystem.current.SetSelectedGameObject(...)` (`:206,329`) and reads `EventSystem.current.currentSelectedGameObject` (`:232,314`).
- `explicitNavigationForTemplateButtons` (default true) wires explicit up/down/left/right navigation between response buttons (`StandardUIMenuPanel.cs:303-306,364-383`).
- **To know which element is focused for TTS at any moment:** read `EventSystem.current.currentSelectedGameObject`, then `GetComponent<StandardUIResponseButton>()` (or the relevant component) and read `.text`. This is THE cross-cutting focus hook for menus, settings, pause, etc.
- `UIControlInputModule.focusOnMouseHover` toggled by menus (`PausePanel.cs:41`) — mouse hover can move focus; keep that in mind so hover-driven focus changes are also announced.
- **Cross-promo button (`OpenUrlController`, `OpenUrlController.cs`):** an image-only main-menu button
  below Exit that opens the store page for the companion game "Shadows of New York"
  (`url_steam` = store.steampowered.com/app/1279630; `OpenURL()` always uses the Steam URL). It has no
  text, so the generic ancestor climb grabbed a neighbour's "Nuevo juego". `ResolveSpecial` special-
  cases any focused GO with an `OpenUrlController` → reads `open_store_shadows`. The focused GameObject
  is literally named "Image".

### 4.5 Game UI classes — text access summary

- `LogUI : PanelBase` (`LogUI.cs`) — journal log. **Public** `Text nameTXT`, `Text descriptionTXT` (quest name/desc, `:22-24`). Log lines built from prefab `LogLineUI` via `GameplayManager.Instance.DialogueController.GetEntryData(convId, entry)` returning `string[]` (`[0]`=speaker, `[1]`=line) (`:79-84`). Current quest text via `QuestsMap.CurrentQuest.GetTranslatedTitle()/GetTranslatedDescription()` (`:105-106`).
- `DictionaryUI : PanelBase` (`DictionaryUI.cs`) — glossary. Tabs/buttons are `[SerializeField] private` (`:13-17`), but the announce point is public `OnClick(int)` → `dictionaryDescription.SetValues(item.GetTranslatedTitle(), item.GetTranslatedContent())` (`:145-149`). Tab nav via `InputManager.Instance.Actions.NextTab/PreviousTab` (`:151-163`).
- `QuestPopUp` (`QuestPopUp.cs`) — quest offer popup. **Public** `Text titleText`, `Text descriptionText`, `TextMeshProUGUI descriptionTextTMPro` (`:9-13`). Static `Instance` (`:35-45`). `Show(Quest)` sets them (`:72-88`); button state via `IsStartButtonInteractable()` (`:113-116`) + `acceptText`/`noTurnText`/`notInDemoText` GameObjects show WHY a quest is (un)startable — announce these for parity.
- `SettingsMenu` (`SettingsMenu.cs`) — 11 controls, all `[SerializeField] private`: 4 `OptionPicker` (dialogueTextSize/typingSpeed/resolution/language), 3 `Toggle` (dialogueOptionsInCenter/dynamicBackgrounds/fullScreenMode), 4 `Slider` (Master/Music/Sfx/AmbienceVolume) (`:9-46`). **IMPLEMENTED (`SettingsHandler`, 2026-07-11, VERIFIED):** postfix on private `SettingsMenu.Start` (`:52-98`) grabs the fields by reflection ONCE and attaches value-announcing listeners to their PUBLIC events (`Slider.onValueChanged`, `Toggle.onValueChanged`, `OptionPicker.onOptionPicked`) — no per-frame reflection, no patching the 11 private handlers. Value read: slider `normalizedValue`%, toggle `isOn`, picker's private `textLabel.text` (already-localized current option, read by reflection). Focus reader (`UINavigationHandler.ResolveSpecial`) calls `SettingsHandler.TryReadFocused` to append the value to the label on focus. Change announcements gated to "changed control == focused control" so `Settings.DiscardChanges()` on close (`OnClosed`, `:139-143`) stays silent. `OptionPicker` (`OptionPicker.cs`) is itself a `Selectable` (focus lands on it; left/right = `OnMove` → SelectPrev/NextOption). Cancel closes via `InputManager.Instance.Actions.Cancel` (`:126-132`).
- `PausePanel` (`PausePanel.cs`) — no text fields; pure panel/button toggling. Buttons are child GameObjects under `UIPanel mainButtons`; announce via EventSystem focus. Cancel handling at `:57-70`.
- `PanelBase` (`PanelBase.cs`) — shared base for `LogUI`/`DictionaryUI`: `Show()`/`Hide()`/`OnHideAnimationCompleted()` + `IsVisible` (`gameObject.activeInHierarchy`) (`:9-51`). Good visibility hook / patch points for "panel opened/closed" announcements.

### 4.5b Player status sources (Hunger + time) — for on-demand readouts

- **Hunger:** `GameplayManager.Instance.DialogueController.GetCurrentHunger()` (int, public;
  `DialogueSystemProvider.cs:131`, reads the "PlayerHunger" Lua var). Scale on `PlayerActor`:
  `public int maxHunger = 5`, `minHunger = 0` (`PlayerActor.cs:13-15`); `PlayerActor.CurrentHunger`
  wraps `GetCurrentHunger()` (`:19`). No PlayerActor singleton accessor found → `FindObjectOfType<PlayerActor>()`
  (cache the reference) if the scale is needed; the value alone needs only `DialogueController`.
- **Time / turn budget:** `GameplayManager.Instance.TimeController` (public, `GameplayManager.cs:83`).
  `AvailableQuests` (int) = quests still startable this night (drains via `ReduceAvaibleQuests`,
  resets on `NewNight`); `HasTime => AvailableQuests > 0`; `CurrentNight` (int); `nightsCount`
  (int, total, default 50) (`TimeController.cs:22-26,8`). **Shown on-screen** by `TimeUI`
  (`nightTXT = "Noc: " + CurrentNight`, `hoursTXT = "Quests: " + AvailableQuests`,
  `TimeUI.cs:40-41`) and the `MapClock` dial (`state = 2 - AvailableQuests`, `MapClock.cs:41`) →
  reading them is parity. Read the live `TimeController` values (not the `TimeUI` label text,
  which only refreshes on turn/quest-amount events and can lag).
- **Parity note:** Hunger has NO HUD number — only `HungerVignette` (screen redness, DISCRETE per
  level via `maxAnimationValuePerHungerLevel`) + the debug overlay. Reporting the 0..5 number is
  parity with the discrete visual tiers. `PlayerActor.CurrentHumanity` (PlayerHumanity var) and
  `Team.Masquerade` exist but have NO normal on-screen indicator → do NOT announce (over-informs).
- **Implemented:** `StatusHandler` (key H, gameplay-only), 2026-07-11, pending verify.

### 4.5c Story map (quest selection) — interaction model (VERIFIED via probe 2026-07-12)

- `QuestMarker` (`QuestMarker.cs`) = a side/loyalty quest node. It IS the focused GameObject
  (keyboard nav lands on it; its `ISelectHandler.OnSelect` fires with `pointer=False`). OnSelect
  → `ShowThisQuest()` → `QuestPopUp.Instance.Show(quest)`, so **navigating a marker opens that
  quest's popup**, which `QuestPopUpPatch` announces (title + description + start reason). Enter
  (`OnSubmit`) starts the quest. The marker GO also holds the quest DESCRIPTION as its own text,
  so the focus reader would read it a SECOND time — suppressed in `UINavigationHandler.Announce`
  when the focused GO has a `QuestMarker` AND context == QuestPopup.
- End-of-night: markers repurpose to a "Descansar" (Rest) label (no popup; context stays
  Dialogue, so they still read). A separate `NextButton` (`NextButton.cs`, `ShouldBeActive` =
  AvailableQuests==0 OR no selectable side quest) is the advance/rest control. **It DOES have its
  own child `Text 'Text'`** holding the localized `MAP_REST` string ("Descansar" / "Rest"),
  confirmed via `QuestMapProbe` one-shot dump (2026-07-12): `Next < QuestPanel < QuestsCanvas < UI`,
  own subtree `Text 'Text' = "Descansar"`. So the generic subtree reader announces it correctly —
  NO special case needed. (An earlier `ResolveSpecial` override that announced an invented
  "Continuar…" was WRONG and has been removed.) Note: there are two instances — base `QuestsCanvas`
  ("Descansar") and `QuestsCanvasDLC` (dumped as "Rest", i.e. the DLC canvas label may be
  untranslated in-game; that is the game's own text → parity, not ours to fix). Game strings:
  `MAP_REST` = "Descansar", `MAP_REST_WARNING` = "Necesitas descansar." (MenuUITranslations:188-189).
- `QuestDeselector` (`QuestDeselector.cs`) — background pointer-click catcher that hides the
  popup; not keyboard-relevant.

### 4.6 Reflection verdict

- **Core narrative (subtitles, choices, log, quests): NO Reflection.** All text is public via PixelCrushers `UITextField`/`Text`/TMP fields and public game-class fields.
- **Settings/glossary internals:** private serialized refs exist, but every one has a public/event/EventSystem path (§4.4/§4.5) — prefer those. Only consider `ReflectionHelper` if a needed value has NO public path; none found in 1.3.
- Conclusion for framework design: build a small `EventSystem`-focus reader + Harmony postfixes on `SetContent` / `ShowResponses` / `PanelBase.Show`. No reflection layer required for Phase 2.

### 4.7 Menu/UI reading — implemented patterns & class findings (Phase 3)

Verified in-game through the main menu → new game → save slots → clan selection flow.

**Focus reader (`UINavigationHandler`).** Reads `EventSystem.current.currentSelectedGameObject`
each frame; announces on change. Works because the game's custom EventSystem input module
`UIControlInputModule : PointerInputModule` (`UIControlInputModule.cs`) maps the InControl
`Move` action to uGUI `moveHandler` (`:274-294`) and sets selection in `ActivateModule` (`:189-200`)
— so the game's own arrows/WASD move selection and Enter/Submit activates (`:252-272`). We only
read; we never move focus. Text extraction: first non-empty `TMP_Text`/`Text` in the focused
object's subtree, climbing up to 4 ancestors (some controls store the label as a SIBLING).
Rich-text `<...>` stripped. F2 repeats current focus.

**Menu button label locations (verified):**
- `MainMenuButton : Button` (`MainMenuButton.cs`) — standard `OnSelect/OnDeselect`; label is a
  child text (focus reader depth 0).
- `SlotButton : MonoBehaviour` (`SlotButton.cs:6-14`) — public `Button button` + `Text buttonText`
  as SEPARATE fields; the label is a SIBLING of the selected Button GO → needs the ancestor climb.
  Slot text set in `SlotsPanel.Show` via `TranslationManager.GetTranslatedText` (`SlotsPanel.cs:42-49`).
- `MainPanel : PanelBase` (`MainPanel.cs`) — root menu (`newGame`/`loadGame`/settings buttons).
- `SlotsPanel : PanelBase` (`SlotsPanel.cs`) — `SlotButton[] slots`; `OnSlotClick` (`:54-76`):
  NEW + occupied → `overridePanel.Show()`; NEW + empty → loads "PlayerCharacter" scene; LOAD →
  "Gameplay".

**Clan selection (verified):**
- `CharacterSelectionButton` (`CharacterSelectionButton.cs`) — carries only images + a
  `[SerializeField] private Clan clan` (public getter `Clan`, `:38`). `OnSelect` defers 0.1s via
  `Invoke("OnSelectDelayed", 0.1f)` (`:87-98`) → the shared description panel updates AFTER
  selection (race). Read the button's OWN `Clan` instead.
- `Clan : ScriptableObject` (`Clan.cs`) — public `clanName`/`description` + translation ids
  `clanName_TextId`/`description_TextId` (`MenuUITranslations.rowIds`). Announce via
  `TranslationManager.GetTranslatedText((int)id, MenuUI)` (race-free, localized).
- `CharacterSelectionController : MonoBehaviour` (`CharacterSelectionController.cs`) — NOT a
  PanelBase (scene "PlayerCharacter"). `Start` (`:80-84`) inits + sets first selection.
  `Show(Clan)` sets shared `clanNameField`/`clanDescriptionField`/`defaultNameField` (`:149-155`).
  Name popup: `ShowCharacterNamePanel` → `characterNamePanel.SetActive(true)` + focus `acceptButton`
  (`:157-161`) — opens via SetActive, NOT PanelBase.Show. Fields: `InputField characterName`,
  Accept/Back, title GO `CharacterSelectionTitle`, `NameLabel`, `WrongCharactersWarning`.

**Panel/screen headings (`UIHeadingReader` + `PanelHeadingPatch` / `CharacterSelectionHeadingPatch`).**
Static labels that never get focus. Two rules:
- Generic panels: postfix `PanelBase.Show`; announce a text whose GO name contains "header"/"title"
  and is NOT under a `Selectable` (SlotsPanel `HeaderText`; MainPanel has none → stays silent).
- Character screen: GO is generically named "Text" → fall back to first ACTIVE non-Selectable text
  that has a `TranslateObject` (the code-set ClanName/ClanDescription have none → skipped).

**`TranslateObject` (`TranslateObject.cs`)** — auto-translation component on static UI text; holds
public `MenuUITranslations.rowIds textID_menuUITranslation` (`:37`), applies translation in `Start`
(`:41-47`, `SetTranslation` `:63-96`). **Timing trap:** heading GameObjects are inactive until their
panel opens, so `TranslateObject.Start` runs AFTER a `PanelBase.Show` postfix → reading `Text.text`
there yields the untranslated scene default. Read the translation via `textID_menuUITranslation`
instead (fall back to `Text.text`).

**`ScreenReader.QueueNextAnnouncement`** — one-shot flag so a heading announced on open is not cut
by the focus announcement that lands a frame later (forces the next `Say` to queue).

### 4.8 Conversation reading — implemented (Phase 3, verified)

- **Lines (`SubtitlePatch`)** — postfix `StandardUISubtitlePanel.SetContent`; reads
  `subtitleText.text` (full clean line). Speaker (`portraitName.text`) prepended only when it
  contains letters (narrator shows "???"). Letter-less "…" lines speak a cue (NVDA won't voice
  ellipsis).
- **Choices (`ResponseMenuPatch`)** — postfix `StandardUIMenuPanel.ShowResponses(Subtitle,
  Response[], Transform)` (`StandardUIMenuPanel.cs:108`). Re-reads the `subtitle` prompt (what
  the player answers, still on screen) + count, then the focus reader reads each choice.
- **Choice buttons** — `StandardUIResponseButton` (`:12,20,33,54`): `text` (=`label.text`),
  `isClickable` (= `button.interactable`), `response`. TWO independent disable paths, marked
  differently (both flagged by the focus reader):
  1. **Lua conditions** → `StandardUIMenuPanel.SetResponseButton` (`:318`) sets
     `isClickable = response.enabled`. Reader appends "no disponible".
  2. **Hunger** → the game's `ResponseButton` (`ResponseButton.cs`, Assembly-CSharp, subclass of
     `StandardUIResponseButton`): each choice's `DialogueEntry` fields `MinHunger`/`MaxHunger`
     drive it. `IsDisabledByHunger()` = `MaxHunger>0 && GetCurrentHunger() > MaxHunger` → paints
     red (`disabledColor`), sets `hungerIcon`, and `OnClick()` no-ops (`:184-190`) — but leaves
     `isClickable`/`interactable` TRUE, so path 1 is blind to it. Reader invokes the game's private
     `IsDisabledByHunger()` (reflection, cached MethodInfo — no re-derived formula) and appends
     "no disponible, demasiada hambre". `MinHunger>0` choices are `SetActive(false)` (hidden
     entirely) until Hunger exceeds MinHunger, so they never appear disabled. Icons also encode
     `FeedingOpportunity` / `DisciplineUse` fields (not yet surfaced — informational only).
- **De-dup** — the dialogue "Continue Button" carries the subtitle as its label; the focus
  reader skips any text equal to `AccessStateManager.LastAnnounced` to avoid re-reading it.

### 4.9 Conversation log / journal — implemented (Phase 3, VERIFIED in-game)

- **`LogReaderHandler`** (handler, no Harmony patch). Polls `LogUI.IsVisible` each frame (in
  `UpdateHandlers`, after the game-ready gate — `LogUI` is a gameplay scene object). On the
  false→true edge it snapshots the log and drives a line cursor; true→false announces closed.
- **`LogUI` open/close** (`LogUI.cs`, game-api §4.5): game key **L** →
  `GameplayManager.HandleOpenLogAction` → `logUI.ToggleVisibility()` (blocked while the dictionary
  is open); **Escape** (Cancel) → `logUI.Hide()`. Mouse wheel scrolls (`HandleScrollInput` →
  `logUI.OnScroll`). Inside the log the game handles only scroll/close/skip — arrows/WASD are the
  Move action but there is nothing focusable to navigate, so letters are free.
- **`LogUI.Show()` rebuild order** (`:40-48`): `DeleteLines(); CreateLines(); SetQuest();
  base.Show()`. `base.Show()` sets `activeInHierarchy` → `IsVisible` true only AFTER the lines
  exist, so snapshotting on the IsVisible edge is race-free.
- **Content sources (public):** `LogUI.linesParent` (Transform, one `LogLineUI` child per line,
  oldest→newest), `LogUI.nameTXT` / `descriptionTXT` (current quest, localized via
  `QuestsMap.CurrentQuest.GetTranslatedTitle/Description`).
- **`LogLineUI`** (`LogLineUI.cs:17-24`): speaker/line held in **private** serialized fields
  `header` (Text), `speech` (Text), `speechTextMeshPro` (TMP) — reflected once
  (`BindingFlags.Instance|NonPublic`). Read the instantiated prefab (final text: localized +
  bracket variables already substituted by `LogUI.CreateLines`), never recompute. `Initialize`
  hides `header` for narrator/empty speakers (`:28-30`) → we read the speaker only when
  `header.gameObject.activeSelf`, so narrator lines read text-only, matching the display.
- **Keys (mod, log-context only):** K next, I previous, U first, O last (safe letters, §3).
  Cursor starts on the OLDEST line and advances forward in time. Loc keys `log_open`,
  `log_empty`, `log_closed`, `log_quest`(_name), `log_start`, `log_end`.
- **Context:** `AccessStateManager.Push/Pop(AccessContext.Log)` on open/close.

### 4.10 Glossary / dictionary — implemented (Phase 3, VERIFIED in-game)

Fully navigable with the game's OWN keys — no mod keys added, only announcements.

- **Open/close:** game key **J** (`OpenJournal`) → `GameplayManager.HandleOpenJournalAction` →
  `dictionaryUi.ToggleVisibility()` (blocked while the log is open); **Escape** closes. Tabs:
  Left/Right arrows (or A/D) = `PreviousTab`/`NextTab` (`InputActionsSet.cs:124-129`). Entries
  within a tab: Up/Down (Unity explicit button navigation). Mouse wheel scrolls.
- **Structure:** `DictionaryUI : PanelBase` holds `tabs` (3 filter tabs) + `dictionaryController`
  + `dictionaryDescription`. Three tabs, all subclass `DictionaryTab : Selectable`:
  `AllTab` (all unlocked), `NewTab` (unlocked this session — cleared on close/quest start),
  `UnreadTab` (unlocked minus read). Each tab's `Show()` (`DictionaryTab.cs:28-34`) instantiates
  one Button per entry under `contentTransform` (label = `DictionaryItem.GetTranslatedTitle()`),
  wired with up/down navigation; selecting a tab moves focus to its first entry (empty tab →
  focus does NOT move).
- **Data:** `DictionaryController.dictionaryDatabase.items[]` (`DictionaryDatabase.DictionaryItem`):
  `GetTranslatedTitle()` / `GetTranslatedContent()` via `TranslationManager` type
  `DictionaryDatabase`. Persistence in `SaveManager.DictionaryData` (`unlockedIDs` + `readIDs`) —
  the game SAVES the glossary. Terms unlock from dialogue: `DictionaryController.ProcessText`
  (`:57-73`) parses `[id;term]` brackets, adds to `unlockedIDs`, fires `onItemUnlocked`.
- **Entry read (`DictionaryEntryPatch`):** postfix `DictionaryDescriptionPanel.SetValues(title,
  description)` — the one point the game shows an entry's full text. Fires on open (auto-shows the
  latest new entry) and on entry activation (Enter). The description panel is not focusable, so
  this is the only way its body reaches TTS. No dedupe (re-pressing Enter re-reads intentionally).
- **Unlock toast (`DictionaryUnlockedPatch`):** postfix `DictionaryUpdatedUI.Show()` (the game's
  ~3s textless "updated" flash). Reads the most recent `GetNewItems()` id → announces
  "Diccionario actualizado: {title}", queued so it doesn't cut the dialogue line.
- **Tab announce (`DictionaryTabPatch`):** postfix `DictionaryTab.Show()` →
  "{tabName}. N entradas." or "{tabName}. Vacía." (fixes empty tabs reading as silence). Queues
  the following focused-entry read behind the tab name when the tab is non-empty. Tab name mapped
  from subclass type (`AllTab`/`NewTab`/`UnreadTab`) → Loc `tab_all`/`tab_new`/`tab_unread`.

### 4.11 Character sheet / traits — NO REACHABLE UI in 1.0.12; dormant reader in place (2026-07-12)

**No path in the shipped build displays a character sheet.** The traits *system* exists (assets +
unlock events) but its *view* has no trigger, so there is nothing on screen to expose. A
`TraitsPanelPatch` postfix on `CreateTraits` is shipped as a **dormant safety net** (never fires
now; auto-reads the list with exact parity if any future story point / patch shows it).

Ground-truth verification (F12 probes, now removed):
- **`LogUI` (`LogUI.cs`, game key L)** can show EITHER a current-quest header (`SetQuest`) OR a
  traits list (`SetTraits` → `traitsManager.CreateTraits()`). `Show()` calls `SetQuest()` directly
  (`:44`) → `HideTraits()`, so every open hides the traits.
- **`SetTraits` has ZERO callers**: none in code (grep of BOTH assemblies — `traitsManager`/
  `SetTraits`/`CreateTraits` appear only in `LogUI.cs` + `TraitsManager.cs`), and runtime scans
  found none: all 90 Buttons' `onClick` (incl. Button subclasses `MainMenuButton`/
  `MainMenuTabButton`) = 0 hits; all loaded `Toggle.onValueChanged` + `EventTrigger` callbacks =
  0 hits. `SetQuest`'s only caller is `Show()`. No `DiaryController` exists.
- **Decisive architectural closure:** traits render only inside `LogUI` (the loaded Gameplay-scene
  instance). A serialized UnityEvent cannot hold a cross-scene reference to that instance, so any
  `SetTraits` wiring MUST live in the Gameplay scene → which was fully scanned → 0. Thus the view
  is unreachable regardless of story progress (short of a build that dynamically creates a trigger
  on first trait unlock — re-scan then to be 100% sure).
- **Save state:** this save's `TraitSlot_A..E` dialogue variables read **null** (Lua nil) via
  `DialogueController.GetVariable` → the vars are not even created yet = **0 traits unlocked**
  (they're first created by `TraitsManager.UnlockTrait` → `SetVariable`). So even if the view
  opened, it would be empty here.
- **The L screen is mouse-driven:** `LogUI.Show()` opens `dummyFocusHoder` (a PixelCrushers
  `UIPanel` = the `FocusKeeper` GameObject) which parks EventSystem focus. Its Selectables are only
  3 Scrollbars + `BackButton` (→ `LogUI.Hide`) + `FocusKeeper`; keyboard focus cycles only between
  `BackButton` ("Atrás") and `FocusKeeper`. (Log lines are read by `LogReaderHandler`'s K/I/U/O
  cursor, not by focus.)

Model (for the dormant reader / a future build that wires it up):
- `TraitsManager.cs`: 5 slots `TraitSlot_A..E` (dialogue vars, trait IDs). `CreateTraits()` sets
  `nameTXT` (public `Text`, localized header) + instantiates one `TraitLineUI` per unlocked slot
  under `traitContainer` (public `Transform`). `Trait` (ScriptableObject): `string ID` +
  `trait_TextId`; `GetText()` via `TranslationManager` type `Other`. `TraitLineUI.label` (TMP) =
  `trait.GetText()`. Unlock: `TraitsEvents.OnUnlockTrait(int id)` (`id` → `Trait.ID`); toast
  `TraitUpdateUI` is a **textless** alpha flash (no label) → a nameless "changed" cue only.
- `TraitsPanelPatch` (postfix on `CreateTraits`) reads `nameTXT` + each `traitContainer` child's
  `TraitLineUI.label.text` → "{header}. {t1}. {t2}…" or "{header}. Aún no tienes rasgos." Exact
  parity: fires only when the game itself renders the list.

Also observed (parity, leave as-is): the log's stored lines can include a **placeholder line**
("Character Name. Lorem ipsum…") — a game data leftover shown to every player. Not a mod bug; the
log reader reads it verbatim like any other line.

### 4.12 Pause menu — implemented (Phase 3, VERIFIED in-game 2026-07-12)

- **Open/close:** Escape in gameplay → `GameplayManager.TogglePauseGame` (`:364`) toggles
  `Time.timeScale`/`isInPause` and fires `onGameStateChanged` (a `PauseEvent` UnityEvent). The
  scene wires that event to `PausePanel.Show()`/`Hide()` (no code caller). `PausePanel`
  (`PausePanel.cs`) is a plain MonoBehaviour, NOT a `PanelBase`.
- **Structure:** `mainButtons` (`UIPanel`) holds the buttons wired to `Resume()` /`ShowSettings()`
  /`Exit()`; `settingsMenu` (`UIPanel`) is the settings submenu (opened over the pause menu by
  `ShowSettings`, `:37-43`; handled by `SettingsHandler`/`SettingsMenuPatch`, §4.5). Unlike the log
  screen, `mainButtons` is a real focus-managing `UIPanel` (autoFocus) — the buttons ARE
  keyboard-navigable, so `UINavigationHandler` reads each on focus. No on-screen title Text exists.
- **Reader (`PausePanelPatch`):** postfix on `PausePanel.Show` announces the mod heading
  `pause_menu` ("Pausa."/"Paused.") + `Push(Pause)`, with `QueueNextAnnouncement` so the first
  button's focus read queues behind the heading; postfix on `Hide` `Pop(Pause)`. Exit-to-menu goes
  through a scene change → `AccessStateManager.Reset`, so a missed Hide cannot leak the context.
  VERIFIED: "Pausa" announces, all buttons read, settings submenu reads, no stuck/dup announcements.

### 4.13 Night transition — implemented (Phase 3, VERIFIED in-game 2026-07-12)

- **Trigger:** `GameplayManager.StartNewTurn` (`:277`) runs `Autosave()` → `TimeController.NewNight()`
  → `onTurnStarted.Invoke()`; fired when the player rests ("Descansar", the `MAP_REST` NextButton) at
  end of night. `TimeController.NewNight()` (`TimeController.cs:41`) does `SetNight(night+1)` then
  `SetAvaibleQuests(GetQuestAmount())`, so both `CurrentNight` and `AvailableQuests` are the new-night
  values by any postfix. Initial load uses `Initialize` → `SetNight` directly (NOT `NewNight`), so a
  new-night hook never fires on game start — only on a genuine transition.
- **Sighted parity:** `TimeUI.OnTurnStarted` (`TimeUI.cs:38`) updates `nightTXT` ("Noc: X") + `hoursTXT`
  ("Quests: N") and pulses a glow tween the moment the turn starts — the on-screen cue that a night
  began. Announcing "new night, night X of Y, N quests" mirrors that; the values are on the HUD (same
  TimeUI the H status readout reads).
- **Reader (`NightTransitionPatch`):** postfix on `TimeController.NewNight()` speaks
  `night_new` + `status_night` (reused) + a night-budget quest line (`night_quests_one`/`_many`, or
  `status_quests_none` for 0), with `QueueNextAnnouncement` so the first quest marker's focus read
  queues behind it. No AccessContext push (transient notification, not a focusable surface).
- **Dead end noted:** `UiEffectsController.ShowQuestEndNotification()` is an EMPTY method with no
  callers; its `onShowQuetsEndNotificationRequested` event is only wired to `DebugQuestCompletedInfo`
  (a Debug component). Not a real player-facing notification — not exposed. `TimeJumpInfo` shows a
  scene GameObject only on night 2 (`IsTheNight() => CurrentNight == 2`); no code caller (inspector
  UnityEvent), content is scene children (unknown from code). CONFIRMED DEAD 2026-07-12: with F12 on
  and night 2 reached in a fresh run, a debug probe on `TimeJumpInfo.Show` never fired (Show is never
  called — its `OnNightStarted` has no code caller and the inspector UnityEvent is unwired / the GO
  inactive), and the player perceived nothing shown. Not exposed; probe removed.

### 4.14 End of run — credits + game-over text — implemented (Phase 3, VERIFIED in-game 2026-07-12)

- **Scenes:** the "Credits" scene is reached THREE ways — the main menu (`MainPanel.GoToCredits` →
  `SceneManager.LoadScene("Credits")`), the completion ending (`GameplayManager.EndGame()`), and the
  death path (`GameOverController`, which loads a clan-specific game-over video + `GameOverAnimation`
  text, then `LoadScene("Credits")`). Both endings delete the save slot (`EndGameAndLoadNextScene` →
  `DeleteCurrentSlot`).
- **Open cue (`CreditsScenePatch`):** postfix on `CreditsController.Start` (`CreditsController.cs:27`)
  announces `credits_opened` ("Créditos. Mantén Escape 3 segundos para volver al menú."). NEUTRAL by
  design — the scene is also a menu option, so no "game over" claim here. Holding Cancel/Escape for
  `holdToSkipTime` (3s) skips to the menu.
- **Credit reader (`CreditsReaderHandler`):** the credits are ONE scrolling uGUI `Text` (~6000 chars,
  rich-text colour headers), NOT one object per line. `CreditsController` has no per-line event (only
  music, the hold-to-skip, and an end-of-scroll animation event). So the reader splits that single
  Text into VISUAL lines via `Text.cachedTextGenerator`:
  - `UILineInfo.startCharIdx` gives each wrapped line's start; **it indexes the ORIGINAL source string
    INCLUDING markup**, so slice the raw `Text.text` at those boundaries and strip tags per line —
    slicing a pre-stripped string drifts (each `<color>` header shifts later indices, fragmenting the
    names further down; e.g. `Borszowski`→"szowski"). ("Karol Stola" is the game's own source text,
    confirmed against the raw slice boundaries, not a truncation.)
  - `UILineInfo.topY / Text.pixelsPerUnit` is the line's local top-Y; `RectTransform.TransformPoint`
    + `RectTransformUtility.WorldToScreenPoint` gives its live screen Y as the block scrolls. A line
    is announced (queued, top-to-bottom, once each via an id set) when its screen Y enters
    `[0, Screen.height]`. Because the block scrolls up, lines enter in document order.
  - Runs in `Main`'s GLOBAL update path (the Credits scene has no `GameplayManager`); armed by scene
    name "Credits" via `OnSceneLoaded`, inert elsewhere. Blank spacer lines skipped; `skipPrompt`
    subtree excluded. Root found by reflecting `CreditsController.canvasGroup`.
- **Game-over text (`GameOverTextPatch`):** postfix on `GameOverAnimation.StartAnimation`
  (`GameOverAnimation.cs:48`) reads the `Text` on the same GameObject, whose content is set in `Awake`
  from the game's own translation (`cotteries_TextId`). Announced directly (game content). Death path
  only. Verified: reads "Game Over".
- **Build refs:** the credit reader needs `UnityEngine.UIModule` (Canvas/CanvasGroup/
  RectTransformUtility) and `UnityEngine.TextRenderingModule` (TextGenerator/UILineInfo) — both added
  to the csproj.

---

## 5. Game Mechanics — Feature Catalogue

_(Tier 2 — analyze just-in-time per feature.)_

---

## 6. Status & Notifications

_(Tier 2.)_

---

## 7. Audio System

_(Candidate: `AudioManager` class seen in decompiled listing. Not yet analyzed.)_

---

## 8. Save / Load

_(Not yet analyzed.)_

---

## 9. Event Hooks for Harmony Patches

_(Tier 2 — best patch points for announcements.)_

---

## 10. Localization (Tier 1.5 — DONE)

Handled by `TranslationManager` (`TranslationManager.cs`), built on PixelCrushers Dialogue System + Google2u spreadsheet-generated translation tables.

- **Languages supported by the game** (`Language` enum, `:10-23`): DE, EN, **ES**, FR, PL, PT, RU, CN, JP, TR, IT. Spanish is native — good, mod ES matches game ES.
- **Read current language:** `TranslationManager.Instance.GetCurrentLanguage()` returns the `Language` enum (`:474-478`).
- **Where stored:** `SaveManager.Instance.SettingsData.LanguageIndex` — index into `Languages` list. List order (`:87`): english(0), french(1), portuguese(2), russian(3), chinese(4), italian(5), spanish(6), german(7). Index ≠ enum order — always go through `GetCurrentLanguage()`, not raw index.
- **Default/system language:** `GetDefaultLanguage()` (`:141-175`). NOTE: decompiled `GetSystemLanguage()` shows `switch("".ToLower())` — the system-language string was lost in decompilation (originally `Application.systemLanguage`). Irrelevant for the mod: we read the *selected* language via `GetCurrentLanguage()`.
- **Change event:** `TranslationManager.Instance.onLanguageChanged` (Action) — subscribe to call `Loc.RefreshLanguage()` when the player switches language in-game.

**For the mod's `Loc.cs` `GetGameLanguage()`:**
```csharp
var tm = TranslationManager.Instance;
if (tm == null) return "en";
return tm.GetCurrentLanguage() == TranslationManager.Language.ES ? "es" : "en";
```

**Reading the game's own translated UI strings** (to announce menu labels in the player's language, instead of re-translating):
`TranslationManager.Instance.GetTranslatedText(int textId, TranslationTypes type)` (`:177-193`). `TranslationTypes`: MenuUI, Quests, DictionaryDatabase, ActorNames, Other (+ Shadows variants). textIds come from Google2u `*Translations.rowIds` enums.

- Gendered localization exists (`[Male]`/`[Female]`/`[Other]` tags, `:250-269`) — player character gender affects some strings.

---

## 11. Not Yet Analyzed

- [x] 1.1 Structure / singletons — DONE (§1)
- [x] 1.2 Input / key bindings — DONE (§2, §3)
- [x] 1.3 UI system — DONE (§4). Text is public via PixelCrushers `UITextField`; no Reflection needed for core. Focus = Unity EventSystem. Patch points: `SetContent`, `ShowResponses`, `PanelBase.Show`.
- [ ] 1.4 State management decision (after 1.3) — NEXT
- [x] 1.5 Localization system — DONE (§10)
- [ ] Tier 2 systems (conversation flow, character sheet, story map, hunger/stats, journal) — just-in-time per feature.

---

## Change Log

- 2026-07-11: File created during setup. Header from MelonLoader log + directory scan.
- 2026-07-11: Tier 1.1 (singletons), 1.2 (input/keys — full InControl binding map), 1.5 (localization via TranslationManager) analyzed and documented. Identified frameworks: PixelCrushers Dialogue System, InControl, TMPro.
- 2026-07-11: Tier 1.3 (UI system) — DONE (§4). Decompiled `Assembly-CSharp-firstpass.dll` (PixelCrushers, 1459 files). Result: core text is public (no Reflection); `UITextField` wraps uGUI+TMP; focus via Unity EventSystem; primary Harmony patch points identified.
- 2026-07-11: Phase 3 §4.7 added — menu/UI reading implemented & verified in-game (focus reader, save slots, clan selection, panel/screen headings). New class findings: `UIControlInputModule`, `SlotButton`, `MainPanel`, `SlotsPanel`, `CharacterSelectionButton`, `Clan`, `CharacterSelectionController`, `TranslateObject` (+ translation timing trap).
- 2026-07-11: Phase 3 §4.8 added — conversation reading verified end-to-end: dialogue lines (`SubtitlePatch`), "…" pause cue, response menu + prompt re-read + hunger-disabled state (`ResponseMenuPatch`), name entry with typing/default. Confirmed §4.2 verify items (subtitleText.text full/clean, accumulateText=false).
- 2026-07-11: Phase 3 §4.9 added — conversation log reader (`LogReaderHandler`, built+deployed, awaiting in-game test). Polls `LogUI.IsVisible`; snapshots `linesParent` (`LogLineUI` via reflected private fields) + quest; line cursor with K/I/U/O. New class findings: `LogUI`, `LogLineUI`, `Log`, `LogLine`, `GameplayManager` log/scroll input handlers.
- 2026-07-11: Phase 3 §4.10 added — glossary/dictionary reader (**J** key, game-native navigation). Entry read (`DictionaryEntryPatch` on `DictionaryDescriptionPanel.SetValues`) + unlock toast (`DictionaryUnlockedPatch` on `DictionaryUpdatedUI.Show`) VERIFIED in-game; tab-name/empty announce (`DictionaryTabPatch` on `DictionaryTab.Show`) awaiting test. New class findings: `DictionaryUI`, `DictionaryController`, `DictionaryDatabase`(`.DictionaryItem`), `DictionaryDescriptionPanel`, `DictionaryTab`/`AllTab`/`NewTab`/`UnreadTab`, `DictionaryUpdatedUI`. Persistence: `SaveManager.DictionaryData`.
