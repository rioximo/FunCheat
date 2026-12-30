# FunCheat

FunCheat is a BepInEx mod for Baldi's Basics Plus (0.14+) with an in-game menu, gameplay tweaks, floor tools, a full built-in function guide, a live floor minimap (Radar), and the creepy School Radio lore archive with the Baldi manhunt finale.

## Install
- Install BepInEx 5 (5.4.23.6 or newer).
- Install **Baldi's Basics Plus Dev API (BaldiDevAPI / MTM101BaldAPI)** into the same game - FunCheat requires it.
- Put `FunCheat.dll` into `BepInEx/plugins/FunCheat/`. No extra resource files are needed.
- Launch the game and press F3 to open the menu.

## What's new in 2.9.6
- New **Baldi manhunt** event after all 8 School Radio records are found:
  - First an emergency broadcast warns you: a synthesized siren, a dark warning banner and a heartbeat. You have a few seconds to get ready.
  - Then the hunt begins: Baldi tracks your position, moves faster than you and cannot be frozen, blinded or distracted. Cheat protections are switched off and ignored - God mode, infinite lives, infinite stamina, invisibility, noclip, frozen NPCs and freeze player do not work during the hunt.
  - If Baldi catches you, all your lives are lost and you return to the main menu. The event happens once; erasing the archive in Settings -> Radio Room Archive resets it for a new hunt.
  - Turning the School Radio toggle off before the hunt starts cancels it and restores your protections. After the catch the protections stay off.
  - Everything is synthesized in memory and drawn by the mod UI, so no extra audio or image files are needed.
- Settings -> Radio Room Archive now shows the hunt status (warning, active, caught or "already heard his footsteps").
- Kept everything from 2.9.5: the Radar tab (tab 8) live minimap, the School Radio archive (8 records, toggle, Erase archive), the removal of the fire alarm and ending credits, the dependency on **BaldiDevAPI**, and the lightweight single-file DLL (~1.8 MB).
- Kept everything from 2.9.3: the PineDebug-style fullscreen menu, the custom music player (WAV, OGG, MP3, M4A) with intro/elevator/Johnny's Store handling, the "Freeze player" save fix, and the 31 interface languages.

## Notes
- Requires Baldi's Basics Plus 0.14+, BepInEx 5 and BaldiDevAPI.
- FunCheat makes no network requests and has no auto-updater.
- Source code and builds: https://github.com/rioximo/FunCheat
