# Credits

Ronin Rumble is built with [Godot Engine](https://godotengine.org) 4.3 (MIT licence) and ships the
[.NET 8 runtime](https://dotnet.microsoft.com) (MIT licence) in its `data_RoninRumble_windows_x86_64` folder.
No third-party art, audio or fonts are bundled.

## Fonts

All text uses Godot's built-in default font, which ships inside the engine under its own open licence. Symbols
that font lacks (for example ↺ ⇄ ✕ □ ◇) come from the player's operating-system fonts at run time and are not
distributed with the game.

## Icon

`icon.svg` is original work for this project.

## Models

Every character in `assets/models/` is original work, built from primitives by `tools/models/build_models.py`
in [Blender](https://www.blender.org) 5.2 (run headless; Blender's GPL does not apply to its output).

| Files | Source | Licence |
|---|---|---|
| `assets/models/*.glb` (hero, gremlin, dasher, brute, splitter, ghost, warden) | `tools/models/build_models.py` | Original, project-owned |

## Audio

Every music stem, stinger and sound effect in `assets/audio/` is original work, synthesized from code by
`tools/audio/generate_audio.py` (numpy oscillators, filters and noise; no samples or third-party recordings).
Rerun the script to regenerate the files; it is deterministic.

| Files | Source | Licence |
|---|---|---|
| `assets/audio/music/*.ogg` (menu, run A/B stems, game over) | `tools/audio/generate_audio.py` | Original, project-owned |
| `assets/audio/stingers/*.ogg` | `tools/audio/generate_audio.py` | Original, project-owned |
| `assets/audio/sfx/*.wav` | `tools/audio/generate_audio.py` | Original, project-owned |

Encoding uses ffmpeg with libvorbis (not shipped with the game).
