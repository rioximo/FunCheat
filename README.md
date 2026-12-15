# FunCheat

FunCheat is a BepInEx mod for Baldi's Basics Plus (0.14+) with an in-game menu, gameplay tweaks, floor tools, and a full built-in function guide.

## Install
- Install BepInEx 5 (5.4.23.6 or newer).
- Put FunCheat.dll into BepInEx/plugins/FunCheat/.
- Launch the game and press F3 to open the menu.

## What's new in 2.9.1
- Removed the self-update mechanism completely. FunCheat no longer checks for, downloads, installs or schedules anything over the network.
- Removed the remaining dormant 99 Style / Null Style code and the unreachable sixth-floor generator. The Floors tab is F1-F5 only.
- Removed the unused game-text translator. The language setting now affects only the FunCheat interface.
- Reduced the download from 54.2 MB to about 14 MB by dropping unused assets and re-encoding the two remaining audio tracks.
- Cleaned up the menu: no update section, no outdated entries, and the Settings tab no longer mentions updates.
- Fixed world markers: NPC/item/notebook markers no longer vanish off-screen — they clamp to the screen edge with a direction arrow, and NPCs missing from the game's own list are now picked up from the scene. Removed the NPC-on-map markers.
- Fixed item spawning: clicking an item card now also selects it, so "To world" no longer falsely reports "no active game"; crosshair spawn also falls back toward the player when the aim point lands outside a room.
- Fixed the elevator soft-lock with Infinite Lives enabled: lives are no longer forced to 99 before the game starts (the vanilla elevator lives display crashed on that), and a watchdog auto-starts the elevator screen if it ever gets stuck.
- Added Seed Control (Game tab): view/copy the current level seed, enter and apply a seed for the next floor, roll a random seed, or regenerate the current floor with a new seed.
- Credits still roll once after clearing all five floors (with a cheat enabled), then return to the main menu.

## Notes
- Requires Baldi's Basics Plus 0.14+ and BepInEx 5.
- FunCheat makes no network requests and has no auto-updater.
- Source code and builds: https://github.com/rioximo/FunCheat
