# Build Plan — Groove Fist

Each step is sized as **one Junie task** (paste the "Junie prompt" line). After every step: run the game in Rider, check the acceptance criteria, run the tests, and **commit**.

Legend: 🟢 MVP · 🟡 Stretch

---

## Phase 0 — Setup (you, about 30 min)
- Create the Godot 4.3+ .NET project at the repo root, named `GrooveFist`, and open it once in Godot so it generates the `.csproj`/`.sln`.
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

## Phase 5 — Redesign 🟢

The game becomes **Ronin Rumble** (renamed Groove Fist in Step 33), with human characters. Steps 17–20 started from a 16-bit arcade direction. After review the user chose a **painterly steampunk** look instead, in the spirit of the Arcane animated series with original designs only, and target-only combo tags. ART_STYLE §11 is the target from Step 22 on; §10 records the retro pass it replaces.

### Step 17. Rename and waves ✅
- The game is called Ronin Rumble everywhere (window, menu, export, code namespace, docs). Difficulty levels are called **waves** in the UI, the code, the data and the docs.
- **Accept:** no "tier" or "Pulse Ronin" in the game or the docs; existing saves and settings still load.

### Step 18. Retro render pipeline ✅ (superseded by Step 22)
- A low-resolution pixel pass, a dithered palette, nearest-filtered textures and a bundled pixel font.

### Step 19. Street arena ✅ (re-textured in Step 22)
- Street-intersection plaza with crossings, kerbs, barriers, storefronts, props and a sky backdrop. The camera comes lower and closer so people read as people.
- **Accept:** every spawn lane and tag stays on screen; 60 FPS with 8 enemies.

### Step 20. Human characters
- The hero and every enemy rebuilt in Blender as low-poly humans with the existing animation set: a ponytailed swordswoman hero and a street gang of punks, runners, bruisers, twins, phantoms and the Warden boss. Attire colours keep their key-colour role.
- **Accept:** each type is recognisable at play scale; ModelsTest and the combat tests pass.

### Step 21. Target-only combo tags
- Only the targeted enemy (the nearest, or the one chosen with Tab) shows its combo tag. The others show no tag, and their attire colour still names their first key. No tags overlap.
- **Accept:** never more than one tag on screen; targeting, lock-on, decoys, the Warden's stacked rows and the tutorial still work.

### Step 22. Painterly look
- No pixel pass or dither. Hand-painted, brush-stroke textures for the plaza and buildings (stone, brass, wood, smog), a painterly post filter, warm-against-cool lighting with glowing blue arcane lamps, characters shaded like painted figures, and OFL serif/sans fonts with the pad glyphs.
- **Accept:** a screenshot reads as a painting at 720p and 1080p; UI text is sharp; 60 FPS with 8 enemies.

### Step 23. Rhythm combat ↩ (reverted in Step 27)
- Tried a rhythm loop (strike the lane on the beat) in place of combo typing. After playing it the user preferred combo typing.

### Step 24. Painted animation and effects ✅
- Animation stepped on twos, brush-broken slash smears in teal and gold, gold sparks, and an impact frame on big kills (off with Reduce flashes).

### Step 25. Title screen and UI ✅
- A painted title screen with an original logo, then the main menu; menus, HUD, Game Over and pause in brass, deep teal and gold with the display serif.

### Step 26. Redesign verification ✅
- UI scales with the window; perf and release export verified.

### Step 27. Combo combat restored, top-down camera
- **User decision:** the combo-typing gameplay comes back (with Step 21's target-only tags, which fixed the overlap), keeping every visual step since. The camera returns to a high top-down view.
- **Accept:** all unit and scene tests pass; the whole playfield fits under the camera at 720p and 1080p.

### Step 28. Environment polish
- The arena loses its low-poly, unfinished feel: shaped building silhouettes (bays, cornices, chimneys, pipes, signs, balconies), bevelled kerbs and barriers, street dressing, lamp light pools and richer materials.
- **Accept:** a top-down screenshot reads as a finished, detailed painted street at 720p and 1080p; 60 FPS with 8 enemies.

### Step 29. Flow combat and endless speed ramp
- **User decision:** the fight must be fluid, and the game must never be what limits a fast player. Waves go: difficulty rises with run time up to a ceiling at the limit of human speed, each kill brings its replacement after a short delay, and the repeating spawn whoosh is removed.
- No hit-stop on kills; every key reaches the game the instant it is pressed (no chord batching), so no key is swallowed; a shorter lunge.
- `DifficultyCurve` stages over run time (GDD 8.1), kill-driven spawning with a respawn delay, the Warden every 3 minutes, HUD run clock and speed bar, survival time on Game Over and the leaderboards, Practice by start minute, music layers by speed.
- **Accept:** a bot typing every combo instantly loses no key, never sees time stop and never waits longer than the respawn delay for a new enemy (`FlowTest`); all unit and scene tests pass; no WAVE text anywhere in the game.

### Step 30. Mistakes and enemy attacks
- **User decision:** a wrong key resets that combo with a red blink and a hero animation; no two enemies share a combo pattern; an enemy that reaches the hero attacks.
- Tag blinks red twice and stays up while it does; the hero whiffs (new `Whiff` clip) and blinks red twice. Every phase still to come counts when the spawner keeps first keys unique. Enemies get an `Attack` clip: a 0.2 s wind-up (still killable), the blow costs the life, then the follow-through.
- **Accept:** the first frame after a wrong key is red on the tag and the hero, even on a long frame; `EnemyContactTest` sees the wind-up, the blow at 0.2 s, the follow-through and a wind-up kill; all unit and scene tests pass.

### Step 31. Arcade disco soundtrack
- **User decision:** music in the style of a bright, upbeat arcade track the user supplied, composed fresh (not the file itself).
- All music and stingers regenerated as original chiptune over a four-on-the-floor disco beat: run A 140 BPM F major, run B 150 BPM G major, same three stems; menu and game over loops; chip jingles for the stingers.
- **Accept:** key and brightness close to the reference; each added layer makes the music louder through the Music bus compressor (`AudioTest`); all scene tests pass.

### Step 32. Retro arcade disco arena
- **User decision:** the arena becomes a disco club fight scene; asked which look, the user chose a retro arcade disco (a disco floor mixed with arcade cabinets and neon).
- Light-up dance floor, blacklight carpet, club walls with neon, DJ stage and speakers, arcade row with animated screens, bar with bottles and stools, lounge booths, mirror ball and flecks, sweeping coloured spots, neon floor signs. The street set and its textures are retired.
- **Accept:** a top-down screenshot reads as a disco club at 720p and 1080p with the fighters readable over the floor; 60 FPS with 8 enemies at 1080p; all tests pass.

### Step 33. Groove Fist: name, logo, title and club UI
- **User decision:** rename the game (the user chose **Groove Fist**), new logo, and a first screen, menus and HUD designed for the disco club instead of a generic look; the menu shows only Play, Settings, Leaderboard and Quit, so Daily Seed and Practice are deleted (user choice: delete, not hide).
- Rename everywhere (window, export, assembly, namespace, fonts, docs); copy saves from the Ronin Rumble folder once. New logo and icon; Groove Display font; neon panels, buttons, switches, fields and HUD (ART_STYLE section 13).
- **Accept:** captures of the title, menu, settings, controls, leaderboard, HUD, pause and Game Over at 720p and 1080p read as one club style with nothing clipped; all tests pass.

### Step 34. Arcade player login and leaderboard
- **User decision:** record players like an arcade cabinet: enter a name; if it is taken, enter its password, otherwise create one. Saved on this PC only (the user chose local over online).
- Passwords stored as salted hashes, never in plain text. Scores belong to the signed-in player.
- **Revised (user decision after playtest):** "remove the password flow, keep the username; if the user exists, confirm 'user already exists, your score is saved to this username'". Names only; an existing name asks for confirmation before the score is saved to it.
- **Accept (revised):** a new name saves in one press and becomes a player; an existing name shows that it exists, and the first SAVE asks to confirm (YES, SAVE) before saving to it; this session's player is not asked again; the save holds names only; all tests pass.

### Step 35. Crowd around the dance floor
- **User decision:** people around the disco floor to make the club feel alive. Original low-poly dancers that never block the fight or the tags.
- Three original clubbers with beat-timed dance clips and a cabinet-playing clip; a seeded crowd placed outside the enemies' spawn circle (round the floor, at the cabinets, by the bar), in softer party colours than the enemies' key colours.
- **Accept:** the crowd shows on the title screen and in runs at 720p and 1080p without covering a tag, a fighter or the HUD; no clubber stands within the fight area and every one keeps dancing (ModelsTest); the eight-enemy benchmark stays at 60 FPS at 1080p; all tests pass.

### Step 36. Disco soundtrack pass
- **User decision:** "music can be improved, give some disco vibes". Rework the tracks toward a real disco groove (four-on-the-floor with open hats, octave bass, strings and brass stabs) while keeping the layers and loudness rules.
- New synthesized instruments in `tools/audio/generate_audio.py` (fingered synth bass, electric piano, string section and runs, brass, funk guitar, tambourine, hats, snare, synth lead); run A/B, menu and game over regenerated; tempo, keys, chords, hook, stems and stingers kept.
- **Accept:** every stem of a track has the same length and loops without a click; the Drive layer makes the run music louder in game (AudioTest, at least 1.1x) and Peak adds level again offline; all tests pass.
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
