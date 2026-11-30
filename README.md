# ShadowsAccess

**Screen-reader accessibility mod for _Vampire: The Masquerade – Shadows of New York_.**

ShadowsAccess speaks menus, dialogue, choices, the log and your traits, the glossary, quests,
status, night transitions and the ending through your screen reader. It uses the same keys and
behaviour as CoteriesAccess, the mod for _Coteries of New York_.

- **Languages:** English, French, Portuguese, Russian (follows the game's language), plus Spanish.
- **Screen readers:** NVDA, JAWS and any other supported by [Tolk](https://github.com/dkager/tolk).

## Installation

1. Install [MelonLoader](https://github.com/LavaGang/MelonLoader) v0.7.3 or newer into the game folder,
   then run the game once.
2. Copy `ShadowsAccess.dll` into the game's `Mods` folder.
3. Copy `Tolk.dll` and `nvdaControllerClient64.dll` into the game's root folder (next to the `.exe`).
4. Start your screen reader, then the game. You should hear "ShadowsAccess loaded".

## Key bindings

The mod works with the game's own controls: arrows to navigate, Enter to confirm, Escape to cancel.
It adds:

- **F1**: help
- **F2**: repeat the focused element (or what you typed in a text field)
- **F3**: repeat the last dialogue line, with the speaker
- **F12**: toggle debug logging
- **H**: status (Hunger, quests left tonight, current night)
- **L**: open the log. Your traits are read first, then **K** next line, **I** previous, **U** first, **O** last
- **J**: open the glossary. Left/right switch tabs, up/down move through entries, Enter reads an entry

## Credits

- Based on [CoteriesAccess](https://github.com/jpavonabian/Vampire-The-Masquerade---Coteries-of-New-York-Access-Mod) by Jesús Pavón Abián (CC BY 4.0), itself based on
  the Accessibility mod template by Happy Starfish.
- Tolk by Davy Kager (LGPL 3.0). nvdaControllerClient by NV Access (LGPL 2.1).
