# FunCheat

FunCheat is a BepInEx mod for Baldi's Basics Plus (0.14+) with an in-game menu, gameplay tweaks, floor tools, a full built-in function guide, a live floor minimap (Radar), the creepy School Radio lore archive with the Baldi manhunt finale, a 2-player co-op multiplayer mode, and a Dev Mode overlay (F4) with scene inspection tools.

## Install
- Install BepInEx 5 (5.4.23.6 or newer).
- Install **Baldi's Basics Plus Dev API (BaldiDevAPI / MTM101BaldAPI)** into the same game - FunCheat requires it.
- Put `FunCheat.dll` into `BepInEx/plugins/FunCheat/`. No extra resource files are needed.
- Launch the game and press F3 to open the menu.

## What's new in 2.9.8
- New **Multiplayer tab**: 2-player co-op over the network.
  - One player creates a room and gets a 6-digit code, the second joins with that code - no accounts or setup.
  - Connection uses MQTT over WebSocket against a public broker (HiveMQ, with an EMQX fallback); the room code is the topic, so only people who know the code can join.
  - Both players see each other move in real time, share the floor, notebooks, lives and level progress, and can chat with quick messages.
- New **Dev Mode overlay (F4)** styled like the cheat menu itself:
  - Telemetry: grid cells, coordinates, per-NPC state, quick teleport to coordinates, copy position.
  - AI & sound: navmesh paths, noise sources, Baldi's target, colliders.
  - Scene inspector: full object hierarchy with search and category filters, component list, teleport to/from objects, enable/disable objects, hierarchy dump to a file.
  - Reflection browser: search any type in Assembly-CSharp (or all assemblies) and list its fields, properties and methods.
  - Generator: level seed view/apply, floor restart, scene loader.
  - Time: time scale, pause, frame step, collider view.
  - Patches: live Harmony patch monitor (prefixes/postfixes/transpilers per method), FPS, GC memory, Unity object count.
  - Log: in-game event journal (Hear, RandomEvent, UseItem, LoadNextLevel...) with copy/clear/save, plus a live tail of the BepInEx LogOutput.log.
  - Dev Mode costs nothing while closed, and is mutually exclusive with the F3 menu.
- Kept everything from 2.9.6: the Baldi manhunt finale, the Radar minimap, the School Radio archive, and the 31 interface languages.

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
- FunCheat has no auto-updater. It makes no network requests unless you open the Multiplayer tab and create or join a room; that connection goes to a public MQTT broker over WebSocket.
- Source code and builds: https://github.com/rioximo/FunCheat
