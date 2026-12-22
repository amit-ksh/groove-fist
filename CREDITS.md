# Credits

Pulse Ronin is built with [Godot Engine](https://godotengine.org) 4.3 (MIT licence).

## Models

Every character in `assets/models/` is original work, built from primitives by `tools/models/build_models.py`
in [Blender](https://www.blender.org) 5.2 (run headless; Blender's GPL does not apply to its output).

| Files | Source | Licence |
|---|---|---|
| `assets/models/*.glb` (hero, gremlin, dasher, brute, splitter, ghost) | `tools/models/build_models.py` | Original, project-owned |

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
