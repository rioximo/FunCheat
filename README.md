# FunCheat

FunCheat is a BepInEx mod for Baldi's Basics Plus (0.14+) with an in-game menu, gameplay tweaks, floor tools, a full built-in function guide, a live floor minimap (Radar), and the creepy School Radio lore archive.

## Install
- Install BepInEx 5 (5.4.23.6 or newer).
- Install **Baldi's Basics Plus Dev API (BaldiDevAPI / MTM101BaldAPI)** into the same game - FunCheat requires it.
- Put `FunCheat.dll` into `BepInEx/plugins/FunCheat/`. No extra resource files are needed.
- Launch the game and press F3 to open the menu.

## What's new in 2.9.5
- New **Radar tab** (tab 8): a live minimap of the current floor drawn over the game.
  - Shows rooms colored by room color, walls, doors (yellow - closed, green - open, red - locked), elevators, a rotated player arrow, NPCs, notebooks and items.
  - Settings: show/hide, size (140-420), opacity, screen corner (4 corners), and marker toggles for NPCs, notebooks, items and elevators. Includes a live preview in the tab and is saved between launches.
  - Hidden automatically while the FunCheat menu or the in-game map is open.
- New **School Radio** lore: 8 creepy PA announcements play while you play and use cheats. Each one plays a distorted synthesized chime with radio static, a low drone and a thud, darkens the screen with a red vignette and shows a shaking, glitching banner with typed-out text. Records are stored in Settings -> Radio Room Archive (`oc_lore_*` prefs). You can turn the radio off with the **School Radio** toggle or erase all found records with **Erase archive** (with confirmation). No audio files are needed: everything is synthesized in memory.
- Removed the fire alarm and the custom ending credits.
- Kept everything from 2.9.4: dependency on **BaldiDevAPI** and the lightweight single-file DLL (~1.8 MB).
- Kept everything from 2.9.3: the PineDebug-style fullscreen menu, the custom music player (WAV, OGG, MP3, M4A) with intro/elevator/Johnny's Store handling, the "Freeze player" save fix, and the 31 interface languages.

## Notes
- Requires Baldi's Basics Plus 0.14+, BepInEx 5 and BaldiDevAPI.
- FunCheat makes no network requests and has no auto-updater.
- Source code and builds: https://github.com/rioximo/FunCheat
