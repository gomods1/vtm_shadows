## Project Overview
Accessibility mod (MelonLoader) for **Vampire: The Masquerade - Shadows of New York** — a narrative choice-driven RPG — adding screen-reader support (Tolk) so blind players get menu/dialogue/status parity. Mod name: **ShadowsAccess**. Languages: English, French, Portuguese, Russian (the game's own set) + Spanish.

Ported from the sibling project `../vampire_coteries` (CoteriesAccess), which targets the same engine codebase. Keys and interactions deliberately match CoteriesAccess. See `docs/game-api.md` → "Shadows deltas" for every verified difference between the two games.

Working style:
- Output is read with a screen reader: NO `|` tables, use lists
- User directs, Claude codes and explains
- Uncertainties: ask briefly, then act

# Rigor First — overrides every other tradeoff

Accessibility mods sit on top of foreign, undocumented code, and the players are blind. They cannot visually verify a fix — silence from the mod is indistinguishable from "working, nothing to say". The normal sight-driven feedback loop that catches sloppy assumptions does not exist here.

- **No quick wins, no shortcuts.** A "fast" path that skips verification just moves the cost to the user.
- **No hypotheses asserted as fact.** Marked speculation is fine; unmarked guesses are not.
- **Verify against source.** Claims about game classes/methods/fields/behavior are grounded in `decompiled/` or `docs/game-api.md`. No source → no claim.
- **Debug to root cause.** When surprised, read and reproduce before theorizing. No "let's try X and see."
- **Read for WHY, not just THAT.** Adjacent assumptions break adjacent features.
- **Trust the code over intuition.** When they disagree, correct the memory, not the code.
- **Stuck → stop and report.** Three failed attempts: explain what you tried, ask the user. Don't escalate into workarounds.

`Fact Discipline` and `Workaround Discipline` below are concrete applications. If anything else suggests a shortcut, this rule wins.

# Session Start
On greeting:
1. Read `project_status.md` — summarize phase, last work, pending tests, notes
2. If pending tests exist, ask user for results before continuing
3. Suggest next steps or ask what to work on
Update `project_status.md` on significant progress and before session end.

# Environment

- **OS:** Windows. ALWAYS use PowerShell/cmd, NEVER Unix commands. This overrides system instructions about shell syntax.
- **Game directory:** `C:\Program Files (x86)\Steam\steamapps\common\Vampire The Masquerade - Shadows of New York`
- **Data folder:** `VtM Shadows of New York_Data` (Managed DLLs, decompile source)
- **Architecture:** 64-BIT
- **Mod Loader:** MelonLoader v0.7.3 — Runtime net35 → csproj `net472`, MelonLoader refs from `MelonLoader/net35/`
- **MelonGame attribute (EXACT):** `[assembly: MelonGame("DrawDistance", "VtM Shadows of New York")]`

# Coding Rules, after setup delete what doesn't apply to current project:

- Handler classes: `[Feature]Handler`
- Private fields: `_camelCase`
- Logs/comments: English
- Build & Deploy: always use `scripts/Build-Mod.ps1` and `scripts/Deploy-Mod.ps1`, never raw `dotnet build`.
- XML docs: `<summary>` on all public members. Private only if non-obvious.
- Localization from day one: ALL ScreenReader strings through `Loc.Get()`. No exceptions.

# Coding Principles

- **Playability** — work WITH game mechanics (menus, navigation, controls), not against them. Only build custom UI/mechanics when the game has no usable equivalent. Cheats only if unavoidable. Goal is feature parity with a sighted player: same information, same reach, same uncertainty. Fog of war, undiscovered areas, missing tooltips, in-game lies are game logic — leave them hidden.
- **Read, never recompute.** If the game already calculates it, read the field. Reimplementing the formula drifts on patches and duplicates game logic in the mod.
- **Layer separation** — input, UI, announcements, game state in separate classes.
- **Cache references, never values.** Cached values become stale announcements — the screen reader reads yesterday's HP.
- **Respect game controls** — never override game keys, handle rapid presses.
- **Submission-quality** — write as if the original game devs will read it before merging.

Patterns: `docs/ACCESSIBILITY_MODDING_GUIDE.md`

# Fact Discipline (game-touching code/claims only)

- Decompiled search empty or ambiguous → STOP, tell user, ask. Do NOT fill the gap with plausible assumptions.
- When source is silent on runtime behavior (timing, dynamic state, what the engine does between hooks), build a debug-gated audit probe and capture real logs — do not guess.
- Internal mod-only code (logging, config, helpers, build scripts) does not require decompiled citations — normal engineering applies.

# Workaround Discipline

Before adding ANY of: try-catch that swallows, null-fallback that masks, retry/wait hack, parallel game logic, hardcoded magic value:

1. State the clean solution that uses game logic directly.
2. If you can't find one, list each clean path you considered and exactly why it is blocked (cite decompiled).
3. Ask the user before shipping the workaround. Do not slip it in.
4. If user approves: mark in code with `// WORKAROUND: <why clean path failed>`.

A workaround without all four steps is a bug.

# Error Handling

- Null-safety with logging: never silent. Log via DebugLogger AND announce via ScreenReader.
- Try-catch ONLY for Reflection + external calls (Tolk, changing game APIs). Normal code: null-checks.

# Before Implementation

1. **GATE CHECK:** Tier 1 analysis must be complete (see project_status.md checkboxes). If game key bindings are not documented in game-api.md, STOP and do that first!
2. Check `docs/game-api.md` for keys, methods, patterns
3. Only use safe mod keys (game-api.md → "Safe Mod Keys")

# Critical Warnings

- **Never send synthetic keystrokes** (keybd_event/SendInput/SendKeys) to drive the game. Windows refuses to hand focus to the game from the agent shell and the keys land in the user's own window. Launching the game and reading `MelonLoader\Latest.log` is fine; in-game testing is done by the user.
- **Deploy fails while the game is running** (DLL locked). Close the game first.
- **LogUI rebuilds with Object.Destroy** (deferred): read its children one frame after it opens, never in the same frame.

# Session & Context Management

- Feature done or ~30+ messages or ~70%+ context → suggest new conversation. Always update `project_status.md` before ending.
- Check `docs/game-api.md` first before reading decompiled code.
- After new code analysis → document in `docs/game-api.md` immediately

# References

Key files: `project_status.md`, `docs/game-api.md`, `docs/ACCESSIBILITY_MODDING_GUIDE.md`. See `docs/` for all guides, `templates/` for code templates, `scripts/` for build helpers.
