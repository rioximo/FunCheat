# FunCheat

FunCheat is a BepInEx mod for Baldi's Basics Plus (0.14+) with an in-game menu, gameplay tweaks, floor tools, a full built-in function guide, and an AI player mode that can play the game by itself.

## Install
- Install BepInEx 5 (5.4.23.6 or newer).
- Install **Baldi's Basics Plus Dev API (BaldiDevAPI / MTM101BaldAPI)** into the same game — FunCheat requires it.
- Put `FunCheat.dll`, `ai_api.txt` and the resource files (`CreditsBackground.png`, `CreditsMusic.wav`, `FireAlarm.wav`, `FireTexture.png`) into `BepInEx/plugins/FunCheat/`.
- Launch the game and press F3 to open the menu.

## What's new in 2.9.4
- New **AI player mode**: press "Insert AI into game" and the AI plays the floor by itself.
  - The AI brain uses any OpenAI-compatible API (OpenAI, OpenRouter, a local server, etc.). Configure `url`, `key` and `model` in `BepInEx/plugins/FunCheat/ai_api.txt`.
  - Navigation, doors, notebook collecting and the elevator are deterministic, so the AI keeps playing even when the model is slow or offline.
  - Watch the AI from AI POV, a camera above the AI, or a free-fly camera.
  - A local `llama-server` + GGUF model in `BepInEx/plugins/FunCheat/ai/` is still supported as a fallback: leave `url` empty in `ai_api.txt` to use it.
- FunCheat now depends on **BaldiDevAPI** (`mtm101.rulerp.bbplus.baldidevapi`).
- The plugin DLL is now lightweight (~1.8 MB): music, textures and AI runtime files are loaded from the plugin folder instead of being embedded in the DLL.
- Kept everything from 2.9.3: the PineDebug-style fullscreen menu, the custom music player (WAV, OGG, MP3, M4A) with intro/elevator/Johnny's Store handling, the "Freeze player" save fix, and the 31 interface languages.

## Notes
- Requires Baldi's Basics Plus 0.14+, BepInEx 5 and BaldiDevAPI.
- When an API URL is configured in `ai_api.txt`, the AI mode sends game state to that endpoint. Without it, FunCheat runs locally with the bundled llama-server fallback.
- Source code and builds: https://github.com/rioximo/FunCheat
