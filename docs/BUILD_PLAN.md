# Build Plan — Ronin Rumble

Each step is sized as **one Junie task** (paste the "Junie prompt" line). After every step: run the game in Rider, check the acceptance criteria, run the tests, and **commit**.

Legend: 🟢 MVP · 🟡 Stretch

---

## Phase 0 — Setup (you, about 30 min)
- Create the Godot 4.3+ .NET project at the repo root, named `RoninRumble`, and open it once in Godot so it generates the `.csproj`/`.sln`.
- `git init`, add a Godot `.gitignore` (`.godot/`, `*.import` is kept, `/android/`, `.mono/`), and set up Git LFS. ✅ Done: `git lfs install --local`, and `.gitattributes` tracks `*.glb *.fbx *.blend *.ogg *.wav *.mp3 *.mp4 *.psd *.ttf *.otf`.
- Open the `.sln` in Rider and confirm that "Play" launches the game.

## Phase 1 — Skeleton 🟢

### Step 1. Project structure, input map, greybox arena
**Junie prompt:** `Implement Step 1 of docs/BUILD_PLAN.md following docs/TECH_DESIGN.md and .junie/guidelines.md.`
- Create the folder structure from TECH_DESIGN section 2.
- Add the InputMap actions from GDD section 4.1 to `project.godot`: `dir_up/down/left/right`, `act_a/b/c/d`, `lock_on`, `overdrive`, `pause`, `retry`. Keyboard events must use `physical_keycode`.
- `Arena.tscn`: a 30×30 m floor plane, simple edge walls, a camera at 55° pitch, a directional light.
- Create `Player.tscn`: a placeholder capsule (teal/white) standing still at the arena centre. The hero does not walk, so there is no movement code.
- **Accept:** pressing Play shows the arena and hero from the right angle, and no errors appear.

### Step 2. Core combo model and matcher (pure C#) with tests
- `GameKey`, `ComboElement` types, `Combo`, `ComboMatcher`, `InputFrame`.
- xUnit test project with at least 20 tests (tap, sequence, chord in/out of the 60 ms window, hold success/early release, mash, wrong key, reverse, mirror).
- **Accept:** all tests pass in Rider's Unit Tests window.

### Step 3. InputBuffer to matcher bridge
- `InputBuffer.cs` turns Godot input into `InputFrame`s with chord grouping and a 100 ms buffer.
- A debug label shows live frames.
- **Accept:** pressing J+K together shows one chord frame, and pressing J then K shows two frames.

## Phase 2 — Playable loop 🟢

### Step 4. Enemy, combo tag, contact
- `EnemyDefinition` resource and the `Enemy.tscn` (sphere placeholder) moving toward the hero over `ApproachTime`.
- `ComboTagView`: billboard key caps, green on correct, red shake on wrong.
- `Targeting.cs`: closest enemy plus smart first-key targeting.
- Completing the combo kills the enemy (simple dash tween and disappear). Contact costs a life.
- **Accept:** a test scene spawns one enemy every 3 s with a random 2-key combo, and it's playable.

### Step 5. ComboGenerator and DifficultyDirector
- Implement GDD section 8 and TECH_DESIGN sections 6–7, and create `data/difficulty_config.tres` with waves 1–6.
- `EnemySpawner` with 8 spawn directions, max on-screen count, spawn interval, and a unique first key.
- Tests: same seed gives the same combos, and the budget is respected.
- **Accept:** surviving shows waves increasing every 45 s (use F2 to skip) and visibly harder combos.

### Step 6. Score, streak, lives, game over
- `ScoreCalculator` (tested), `ScoreManager`, `LivesManager`, HUD (hearts, score, streak, wave bar).
- `GameOver.tscn` with stats, name entry, local top-10 via `SaveSystem`, and instant retry with R.
- **Accept:** a full run → game over → the score appears in the leaderboard after a restart of the game.

### Step 7. Main menu, pause, settings (basic)
- Main menu (Play, Leaderboard, Settings, Quit), pause menu, and volume sliders with saving.
- **Accept:** you can navigate everything with keyboard only and with a gamepad only.

## Phase 3 — Look & feel 🟢

### Step 8. Shaders and environment
- `toon.gdshader`, `outline.gdshader`, `grid_floor.gdshader`, WorldEnvironment glow and tonemap, and the palette from ART_STYLE section 3.
- **Accept:** compare a screenshot with `docs/references/02_timing_ring_topdown.jpg` and `06_arena_edge_grid.jpg`. The mood and readability should match the checklist in ART_STYLE section 9.

### Step 9. Juice
- Slash arc, impact starburst, hit-stop, camera shake, spawn telegraph on the arena edge, glyph pop, fumble feedback, life-lost vignette.
- **Accept:** each kill has a flash, a shake and a sound, and each mistake is clearly felt.

### Step 10. Audio
- AudioBusLayout, `SfxPlayer` (pooling, pitch randomisation), and `MusicDirector` with `AudioStreamSynchronized` layers and wave-based fades (AUDIO.md section 3).
- **Accept:** the music intensifies at waves 3 and 5, and a stinger plays on wave up.

### Step 11. Real models and animations
- Import the `.glb` hero and enemies, AnimationTree (idle/dash/slash/hit/death), and swap out the placeholders.
- **Accept:** stays at 60 FPS with 8 enemies.

## Phase 4 — Depth 🟡

### Step 12. Advanced combos
- Hold, mash, reverse, mirror, decoy, Brute two-phase, Splitter, lock-on (Tab).

### Step 13. Overdrive and crimson grade
- Meter, slow-mo, ×2 score, red grade cross-fade, music low-pass.

### Step 14. Warden mini-boss
- Every 5th wave, a multi-phase combo, summons, and the finisher VFX.

### Step 15. Daily seed, practice mode, tutorial
- Seed from the date, a practice wave picker, and a 30 s tutorial on first launch.

### Step 16. Polish and ship
- Accessibility options, device glyph switching, debug overlay hidden in release, Windows export, and a `CREDITS.md` check.

## Phase 5 — Retro redesign 🟡

The game becomes **Ronin Rumble**: a 16-bit arcade look in the spirit of the street-brawl racers and run-and-gun games of the early 90s, with human characters. ART_STYLE §10 is the target.

### Step 17. Rename and waves
- The game is called Ronin Rumble everywhere (window, menu, export, code namespace, docs). Difficulty levels are called **waves** in the UI, the code, the data and the docs.
- **Accept:** no "tier" or "Pulse Ronin" in the game or the docs; existing saves and settings still load.

### Step 18. Retro render pipeline
- A low-resolution pixel pass (about 240 lines, integer-sized pixels), a 16-bit palette with ordered dithering, nearest-filtered textures, and bundled OFL pixel fonts for every UI text.
- **Accept:** a screenshot reads as pixel art at 720p and 1080p; UI text stays sharp and legible; 60 FPS with 8 enemies.

### Step 19. Street arena
- Pixel-textured asphalt plaza with painted lane markings, curbs and manholes, pixel building facades with lit windows and signs, and a sunset sky with a distant skyline. The camera comes lower and closer so people read as people.
- **Accept:** every spawn lane and tag stays on screen; the arena reads at a glance; 60 FPS with 8 enemies.

### Step 20. Human characters
- The hero and every enemy rebuilt in Blender as low-poly humans (PS1-era proportions, flat colours, pixel faces) with the existing animation set: a ponytailed swordswoman hero and a street gang of punks, runners, bruisers, twins, phantoms and the Warden boss. Attire colours keep their key-colour role.
- **Accept:** each type is recognisable at play scale; ModelsTest and the combat tests pass.

### Step 21. Title screen and arcade UI
- A first screen like an early-90s arcade title: chrome logo, pixel backdrop, blinking PRESS START, credit line; then the main menu with an arcade cursor. Menus, HUD, Game Over and pause reskinned to match.
- **Accept:** keyboard-only and gamepad-only navigation still work; nothing overlaps at 720p and 1080p.

### Step 22. Retro verification
- Gameplay review of full runs, perf on the benchmark, release export, and the docs brought up to date.
- **Accept:** all tests pass, 60 FPS with 8 enemies, release build launches, plays and quits cleanly.

---

## Hackathon timeline (example 48 h)
| Time | Goal |
|---|---|
| 0–2 h | Phase 0 and Step 1 |
| 2–8 h | Steps 2–4 (playable single enemy) |
| 8–14 h | Steps 5–6 (full loop with score) **→ first playable build** |
| 14–18 h | Step 7 and Step 8 |
| 18–26 h | Steps 9–10 (juice and audio) |
| 26–34 h | Step 11 or placeholders polished, plus Step 12 subset (hold/reverse) |
| 34–42 h | Step 13, balance pass, playtests |
| 42–48 h | Bug fixing, export, trailer capture, submission page |

**Freeze rule:** no new features in the last 6 hours. Only fixes and polish.
