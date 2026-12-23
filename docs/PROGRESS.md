# Progress

| Step | Status | Commit | Notes |
|---|---|---|---|
| 1. Project structure, input map, greybox arena | Done | `fa3cc52` | Static placeholder hero; no movement script. |
| 2. Core combo model and matcher | Done | `9420f59` | Pure C# matcher, model, and xUnit coverage. |
| 3. InputBuffer to matcher bridge | Done | `7afd57b` | Pure frame buffer, Godot input bridge, and live debug label verified. |
| 4. Enemy, combo tag, contact | Done | `322de50` | Playable enemies, target selection, approach/contact lives, and input completion; visual cues now use colored attire and icon pips. |
| 5. ComboGenerator and DifficultyDirector | Done | `78c7f56` | Seeded generator, six configured waves, wave clock and banner, 8-way spawning, and a reusable 16-enemy pool. |
| 6. Score, streak, lives, game over | Done | `5c111bd` | Pure score/run-state/leaderboard rules, HUD, persistent top 10, game-over stats, score entry, and retry. |
| 7. Main menu, pause, settings | Done | `6972de6` | Keyboard/gamepad menus, persistent volume controls, local leaderboard view, and menu routes from pause and game over. |
| 8. Shaders and environment | Done | `c69dc01` | Toon bands and ink contours, tiled plaza, raised magenta trim, city backdrop and gameplay floor ripples. Checked at 1280×720 in Forward+ with up to eight enemy scenes. |
| 9. Juice | Done | `66616cf` | Slash arc and yellow starburst per kill, 40 ms real-time hit-stop (+4 ms per extra glyph, capped at 80 ms), bounded shake, placeholder slash sound on the SFX bus, correct-glyph pops, fumble stumble, 0.5 s edge warning before spawn, and life-lost vignette on accepted life loss only. |
| 10. Audio | Done | `d014fad` | Five-bus layout, pooled `SfxPlayer`, and `MusicDirector` with `AudioStreamSynchronized` stems: Drive fades in at wave 3, Peak at wave 5, crossfade to the harder track at wave 7, wave-up stinger with a −6 dB duck, heartbeat at one life, and an Overdrive low-pass hook. All audio is synthesized by `tools/audio/generate_audio.py`. |
| 11. Real models and animations | Done | `bf88ea1` | Rigged low-poly hero and five enemy models built by `tools/models/build_models.py` (Blender), toon-shaded by material name; hero AnimationTree (Idle, Dash→Slash, Spin, Hit, Death) facing the target; enemies walk with speed-matched cycles. 8 enemies: 98 FPS at 1152×648 and 83 FPS at 1280×720 native, 61 FPS at 1080p via the adaptive 3D render scale (Intel UHD). |
| 12. Advanced combos | Done | `f2ec889` | Reverse (wave 5) and Mirror/Decoy (wave 6) unlocked with ↺/⇄/✕ tag frames; decoys pass harmlessly for +250 and cost the streak if struck; Dasher pause-and-burst, two-phase Brute whose armour breaks off, Splitter bursting into two one-key Gremlins; Tab/RB lock-on cycles clockwise; per-wave weighted enemy types from `difficulty_config.tres`. |
| 13. Overdrive and crimson grade | Done | `e90cc82` | Meter (+8% per kill, +15% for 5+ glyphs) on a bottom-centre HUD bar that pulses with a SPACE prompt when full; 8 real seconds of 0.6× time, ×2 score, red hero rim, music low-pass and Peak layer, mastered-only tags; a wrong key or struck decoy ends it. Crimson lighting grade cross-fades in 0.4 s during Overdrive and at one life. |
| 14. Warden mini-boss | Done | `4aee98c` | Hooded Warden (1,232 tris) arrives on every 5th wave (`DifficultyConfig.WardenEveryWaves`) with a banner and stinger; 0.4× speed, 3–4 phase combo at 1.5× budget shown one row per phase; summons two one-key Gremlins every 5 s (Cast animation, capped at 8 on screen); kill triggers the full-circle red sweep and shockwave, 0.5 s of 0.3× slow motion and a heavy shake. |
| 15. Daily seed, practice mode, tutorial | Done | `8f63698` | Daily Seed from the UTC date (first attempt ranked on a separate daily board, later ones unranked); Practice at a held wave 1–15 with unranked Game Over; 30 s first-launch tutorial (○, ← ○, [○+△]) that hands over to Endless; 3-2-1-GO countdown from the menu (Retry stays instant); one-time lock-on hint; save gains daily board, tutorial flag, hint flag and run stats. |
| 16. Polish and ship | Done | `b7b3c7f` | Accessibility (shake 0–100%, reduce flashes, glyph size S/M/L, high-contrast tags, Assist mode +30% approach and dynamic easing, unranked), keyboard rebinding with swap-on-conflict, device glyph switching (keyboard or Xbox-style pad labels), F1 debug overlay and F3 god mode in debug builds only, GDD §6 tag layout pass (overlap avoidance, leader lines, compact tags beyond the 4 nearest), version label, game icon, Windows export preset and a verified release export, CREDITS check. |
| 17. Rename and waves | Done | `0918a46` | The game is Ronin Rumble (window, menu, export, `RoninRumble` namespace and projects, docs, v1.1.0) and difficulty levels are waves everywhere: UI, code (`WaveClock`, `WaveTable`, `DifficultyWaveData`…), `difficulty_config.tres`, `stinger_wave_up` and the docs. Floor ripples, which already said "wave", now say "ripple". |
| 18. Retro render pipeline | Done | `51ca793` | `RetroScreen` autoload: the 3D world renders at 1/n of the window (n whole, at least 240 lines: 3 px at 720p, 4 px at 1080p) and is drawn back as square pixels with a 12-level Bayer-dithered palette, below every UI layer. All UI text uses the bundled pixel font Ronin Pixel (Press Start 2P plus pad glyphs, OFL) at whole multiples of its 8 px grid. The adaptive render scaler is gone. 8 enemies: 195 FPS at 720p, 97 FPS at 1080p (Intel UHD). Also adds the arcade logo (`assets/ui/logo.png`). |
| 19. Street arena | Done | `5358ca1` | Sunset street intersection: pixel-snapped asphalt roads with zebra crossings, stop lines, yellow centre lines and manholes (`street_floor.gdshader`), concrete corners with kerbs, hazard barriers, storefront rows, palm and lamp sprites and a banded sunset sky, all generated pixel art (`tools/textures/build_textures.py`). Playfield 24 m (spawn radius 11), camera lowered to −32° and 30 m. The pixel pass is lighter after feedback: at least 360 lines (2 px at 720p, 3 px at 1080p), 16-level half-strength dither. 8 enemies: 179 FPS at 720p, 116 FPS at 1080p. |
| 20. Human characters | Done | `c9fe183` | Every character is now a low-poly person on one shared humanoid rig (two-bone limbs, rigid skinning, jacket split into two halves for chord colours): the ponytailed swordswoman hero in a white gi with a glowing katana, and a street gang of Punks (Gremlin), Runners (Dasher), a bald Bruiser with breakaway vest and helmet (Brute), capped Twins (Splitter), a translucent Phantom (Ghost) and the boss in a crimson coat with visor and cane (Warden). Same file names, animation names and material contract. 1,000–2,150 triangles each. |
| 21. Target-only combo tags | Done | `c802f1e` | Only the targeted enemy shows its combo tag; every other enemy is read by its attire colour. Compact tags and the overlap solver are gone: `TagLayout` now only keeps the one tag inside the screen margin, with a leader line when clamped. `AdvancedCombosTest` checks that exactly the target's tag shows with several enemies up. |
| 22. Painterly look | Done | `c5700ce` | No more pixel pass or dither: the world renders cleanly and the painted feel comes from code-painted textures (cobbles, flagstones, brass rail, three steampunk storefronts, patina roofs, crystal lamps, crates, golden-hour sky; `tools/textures/build_textures.py`), a brass-inlaid plaza floor shader, and brush-broken warm/cool toon shading on the characters. UI uses Groove Display (Cinzel Bold) for titles and Groove Sans (Alegreya Sans Bold plus bold pad glyphs) for text. The target's tag is 1.6×. 8 enemies: 87 FPS at 720p; about 55 FPS at 1080p (see notes). |
| 23. Rhythm combat | Reverted (Step 27) | `597a834` | Combo typing is replaced by original rhythm combat: `RhythmConductor` runs the game's own beat clock (128 BPM, 140 from wave 7, never derived from the music); a seeded `RhythmChart` schedules every enemy to reach the hero's ring on a beat or half-beat from one of 8 lanes; pressing that direction (two keys for a diagonal) is judged Perfect/Great/Good/Miss from the key-down time. Bruisers take two hits, Twins split into flanking Punks, Runners walk in fast, Phantoms must be let through, and the Warden steps round the ring between hits. Jacket colours name each lane's keys, and the brass ring pulses on the beat and lights the lane of an enemy within two beats. Combos, tags, targeting, lock-on, the action keys and the glyph-size/high-contrast options are gone. New `RhythmTest`; all 9 scene tests and 134 unit tests pass. |
| 24. Painted animation and effects | Done | `5a2c4b0` | Hero and enemy animation steps on twos (manual AnimationTree/AnimationPlayer advance in 1/12 s steps), with new actions starting on the frame they fire. The slash becomes a brush-broken painted smear in teal and gold, sparks turn gold, and Perfect kills get an 80 ms warm impact frame (off with Reduce flashes). 8 enemies: 86 FPS at 720p, 70 FPS at 1080p (Intel UHD). |
| 25. Title screen and UI | Done | `283d041` | An original logo (the brass beat ring with eight lane notches and a katana, RONIN RUMBLE in gold Cinzel-based serif, STRIKE ON THE BEAT) on a title screen with a vignette and a pulsing PRESS ANY KEY that reveals the menu. `UiStyle`, the HUD and Game Over move to parchment, gold and brass-framed deep teal, with the display serif for titles and the wave banner. Game Over lists Perfect/Great/Good counts. |
| 26. Redesign verification | Done | `016e44e` | `FullRunTest` plays a whole run with a perfect bot (waves 1–8, Warden on wave 5, 128 → 140 BPM on wave 7): every arrival stays on the beat grid and nothing reaches the hero. UI now scales with the window (`canvas_items` stretch, 1280×720 base), so 1080p menus and HUD keep their proportions; `RenderScaler` reads the window's real height. `EnemyContactTest` de-flaked. 10 scene tests and 134 unit tests pass; release export launches and quits cleanly 3/3. |
| 27. Combo combat restored, top-down camera | Done | `026d0d6` | `597a834` reverted: combo typing, targeting and tags are back, keeping Step 21's target-only tags and every visual step since (painted look, humans, on-twos animation, smears, title, UI scaling). Camera back to a high top-down view (−62°, 36.5 m, 45° FOV). The rhythm-only `FullRunTest` and the Game Over judgement line went with it. 191 unit tests and 9 scene tests pass. |
| 28. Environment polish | Done | `f027c17` | Box buildings replaced by a modelled street set (`tools/models/build_environment.py`): three bevelled building styles with shopfronts, awnings, balconies, signs, cornices, mansards, dormers, chimneys and pipes, plus railings, crystal lamps, crates and barrels, stalls, benches and trees, painted in world space by `StreetMaterials`. Floor adds corner rosettes, glossy puddles and lamp light pools; stone kerbs are real geometry. Eight-enemy benchmark: 73–84 FPS at 720p, 61 FPS at 1080p. 191 unit tests and 9 scene tests pass. |
| 29. Flow combat and endless speed ramp | Done | `beb526e` | Waves removed: a `DifficultyCurve` over run time rises to a 10:00 ceiling set at the edge of human typing speed (about 7–8 inputs/s). Spawning is kill-driven (population plus respawn delay); the Warden comes every 3 minutes. No hit-stop, no input batching (keys typed straight after a kill are no longer swallowed), a 0.15 s lunge. The spawn whoosh is gone. HUD shows run clock and speed bar; Game Over and boards show survival time; Practice picks a start minute. New `FlowTest`: 58 kills in 30 s by an instant bot, 79/79 keys read. 174 unit tests and 10 scene tests pass. |
| 30. Mistakes and enemy attacks | Done | `6726763` | A wrong key resets that combo; its tag blinks red twice and stays visible while it does, and the hero whiffs a slash into empty air and blinks red twice (the old sideways tilt was invisible from the top-down camera). Every phase still to come on the street, not just the first, now counts when keeping first keys unique, and targeting follows a multi-phase enemy into its next phase. Enemies that reach the hero stop and throw a hook: 0.2 s wind-up (still killable), then the blow costs the life and the hero recoils. 175 unit tests and 10 scene tests pass. |
| 31. Arcade disco soundtrack | Done | `069f1ef` | New original soundtrack in the style of the user's reference arcade track: chiptune leads, triangle bass, rippling arps and noise drums over a four-on-the-floor disco beat. Run A 140 BPM in F major, run B 150 BPM in G major (32nd arps, claps, hook an octave up), same Base/Drive/Peak stems; menu (112 BPM) and game-over (80 BPM, D minor) loops; the four stingers became chip jingles. Music bus compressor softened to -6 dB, 2:1 so the kick no longer pumps the layers down. 175 unit tests and 10 scene tests pass. |
| 32. Retro arcade disco arena | Done | `0499e17` | The street becomes a retro arcade disco club (`tools/models/build_club.py`, `ClubMaterials`): a light-up frosted-glass dance floor with mirror-ball flecks and a calm zone round the hero, a blacklight confetti carpet, neon-trimmed walls, a DJ stage with speaker stacks, a row of arcade cabinets with animated attract screens, a bar with glowing bottles and stools, curved lounge booths, a turning mirror ball, four sweeping coloured spots, and DISCO / ARCADE / BAR neon signs set into the carpet. The title screen shows it too. Street models, `StreetMaterials`, `plaza_floor.gdshader` and 12 street textures removed. Eight-enemy benchmark: 74 FPS at 720p, 62 FPS at 1080p. 175 unit tests and 10 scene tests pass. |
| 33. Groove Fist: name, logo, title and club UI | Done | `e9fabcc`, `04bc55c` | Renamed Groove Fist everywhere (project, export, `GrooveFist` assembly and namespace, fonts, docs) with a one-time save copy from the Ronin Rumble folder; new mirror-ball-and-glove logo and icon; Groove Display (Shrikhand) font; neon club UI for panels, buttons, switches, text boxes, title, Game Over and HUD (ART_STYLE section 13); the menu is Play, Settings, Leaderboard, Quit, and Daily Seed and Practice are deleted. |
| 34. Arcade player login and leaderboard | Done | `9a19982`, `849e52d` | Game Over asks for a player name, saved in save.json on this PC only, and the last name is pre-filled. Revised after the user's playtest: no passwords. A new name saves in one press and becomes a player (`PlayerRoster`); an existing name says so and asks to confirm (YES, SAVE) before the score is saved to it; this session's player is not asked again. |
| 35. Crowd around the dance floor | Done | `bc3b829` | 27 original clubbers (`dancera`, `dancerb`, `dancerc` from `build_models.py`, each with Bounce, Arms, Sway, Point and Play clips at the music's 140 BPM) fill the club from `Crowd`: gamers at the arcade cabinets, onlookers, a pair by the ARCADE sign, regulars at the bar and the booths, and rows north and south of the floor, all at least 15.5 m from the hero (outside the 14 m spawn circle). Seeded party-colour tops, starts on random beats. Eight-enemy benchmark on Intel UHD: 60-61 FPS at 1080p (64.6 without the crowd), 66 FPS at 720p under background load. 181 unit tests and 10 scene tests pass. |
| 36. Disco soundtrack pass | Done | `7e4e251` | The music becomes a real disco groove: fingered synth bass, electric piano sevenths, a string section with runs into each phrase, brass stabs, sixteenth funk guitar, tambourine and open hats, and the hook on a brassy synth lead doubled by strings; the Step 31 arcade arpeggio stays on top. Same tempos, keys, chords, hook, stems and chip stingers. Drive raises the in-game music level 1.17-1.20x (was 1.13x). 181 unit tests and 10 scene tests pass. |

## Visual direction decisions

- The user-selected Syncblade video is the palette and combat-effects target: charcoal tiles and dark grout, magenta city edges, a large pink-white hero ring, broad pink-white slashes, yellow impacts, and red/green shard accents.
- Enemy attire shows the next key's color. A row of arrow/geometric pips shows the full combo without keyboard letters; chord attire splits across two colors, and the HUD legend maps symbols to physical key labels.
- Step 8 keeps the -55° pitch, 40° FOV and 50 m camera distance: the full plaza and all approach lanes fit, unlike the approximate 18 m shot. The ring and open center follow still 02; the perspective grout and raised boundary follow 06 and the video.
- Only Game listens to `EnemySpawner.EnemySpawned` (key-colored ripple from the edge) and `EnemyDefeated` (pulse from the hero), not removal or contact. There is no global `EnemyKilled` event. The menu stays idle.
- Eight-lane review: separate rows read at play scale, but long billboard rows can overlap other actors as they converge. This is a tag-layout limitation, not shading.
- The Step 8 contact check exposed hidden pooled bodies blocking approaches at 1.12 m. Inactive enemies now clear both collision filters and restore their scene settings on spawn. With no input, contact inside the unchanged 0.95 m radius costs one life, not a kill pulse. After a Debug build, run Godot .NET with `--headless --path . --fixed-fps 60 tests/Godot/EnemyContactTest.tscn` to check contact and reuse.

## Step 9 decisions and known limits

- Kill feedback listens to `EnemyDefeated`, which fires before pool removal, so the position is captured synchronously. Contact and invulnerable contacts produce no slash, slow time or kill sound.
- The edge warning reserves one direction at 0.5 s before the existing spawn deadline (`EnemySpawner.WarningSeconds`). The spawn cadence is unchanged, and the warning clears on spawn or when spawning is disabled. A wave jump or long frame can shorten it. Because the direction is drawn earlier from the single seeded stream, historical seed sequences change; identical runs remain reproducible.
- Hit-stop uses a real-time deadline (`HitStopWindow`): 40 ms, plus 4 ms per extra glyph, capped at 80 ms. It saves the original time scale once and restores it on expiry, pause, Game Over, and scene exit.
- The vignette appears only when the integer life count drops (`HudController`), so invulnerable contacts cannot trigger it. On the final life it sits above the Game Over dimmer and keeps animating while paused.
- The kill sound is a short procedural placeholder on the SFX bus with no pooling. Step 10 replaces it with `SfxPlayer` and the real catalogue.
- Known limits: pre-existing tag overlap where long billboard rows converge at tight range is not fixed; it is a layout limitation, not a shading one. Eight-actor coverage came from a temporary probe, and the capture reported about 20.9 ms GPU time on Intel UHD. 60 FPS with eight enemies is not established and belongs to Step 11.
- Verification at this step: `dotnet build RoninRumble.sln` (0 warnings), `tests\run-tests.ps1` (118/118 passed), headless `CombatFeedbackTest` and `EnemyContactTest` passed, and Forward+ `CombatFeedbackTest` at 1280x720 passed with no shader errors.

## Step 10 decisions and known limits

- All audio is original and synthesized by `tools/audio/generate_audio.py` (numpy + ffmpeg/libvorbis), recorded in `CREDITS.md`. Run stems share exact sample counts (30.0 s at 128 BPM, 27.43 s at 140 BPM); the full run mix measures about −17 LUFS. Loop tails wrap onto the loop start, so loops are seamless.
- `SfxPlayer` is an autoload (not in TECH_DESIGN §3) because menus and gameplay both use it. `GameAudio` in `Game.tscn` maps gameplay events to sounds and music state; `CombatSounds` is gone.
- The Stingers bus follows the Music slider. Ducking uses an Amplify effect on the Music bus, so it never touches the user's volume. `GameAudio.SetOverdrive` is the Step 13 hook.
- Quitting goes through `GameState.Quit` (menu Quit, window close, scene tests): it pauses, stops every player and waits 150 ms. Quitting while audio plays leaks playback objects in Godot 4.3.
- `tests/run-godot-tests.ps1` builds and runs every `tests/Godot/*Test.tscn`. `AudioTest` measures real Music-bus energy, so it holds frames to real time.
- `sfx_countdown` exists, but the 3-2-1 countdown screen is not built yet.

## Step 11 decisions and known limits

- No `.glb` assets existed, so `tools/models/build_models.py` builds every character in headless Blender 5.2. Each part is rigidly bound to one bone and all parts are joined into one skinned mesh: one draw per material. Triangle counts: hero 1,256, Gremlin 832, Dasher 644, Brute 832, Splitter 896, Ghost 492. Dasher, Brute, Splitter and Ghost are ready for Step 12. Ownership is recorded in `CREDITS.md`.
- `ToonMaterials` maps material names to the ART_STYLE palette, so colours live in one place. Attire materials are per enemy instance; other materials are shared. Pooled enemies cache one model per definition (`EnemyDefinition.Model`).
- Models are scaled up in Godot (hero 1.7×, enemies 1.5×): at the Step 8 camera distance the authored sizes were 25–30 px tall. The blade trails back and down so it reads from above and stays above the floor.
- Performance on Intel UHD (weaker than TECH_DESIGN's Iris Xe target) was fill-rate bound, not geometry bound. Before this step: 39 FPS at 720p and 20 FPS at 1080p, 642k primitives. Changes:
  - The models cut primitives to 31k.
  - SSAO off: the toon shader ignores ambient light.
  - One orthogonal 2048 shadow map with crisp filtering, instead of four PCSS splits.
  - FXAA instead of MSAA 2× and linear glow upscale.
  - Per-vertex shading on the skyline, which casts no shadows.
  - The four corner omni lights are reproduced in `grid_floor.gdshader` with Godot's falloff.
- The `RenderScaler` autoload (`RenderScaleGovernor`, unit-tested) keeps native resolution when the GPU holds a 15.5 ms budget and lowers the 3D scale in 0.1 steps (FSR 1, minimum 0.6) when it does not. The UI always draws at native resolution.
- Windowed tools, outside the headless suite: `tests/Godot/benchmark/EightEnemyBenchmark.tscn -- 1920x1080 [off=glow,...] [scale=0.75]` and `tests/Godot/benchmark/Capture.tscn -- out=<prefix> size=1280x720`.
- Fixed along the way: the Game Over panel had no inner padding and a fixed 650 px height.
- Not built: dash afterimages and a victory pose (ART_STYLE §4 and §7).

## Step 12 decisions and known limits

- **ASSUMPTION:** GDD §6 describes Reverse as a "reversed pip row… enter the displayed marks in order", which would make it cosmetic. Reverse and Mirror tags therefore show the combo as written and the player reverses or mirrors it, like the Mirror row. Each pip tracks the input position it answers, so progress dims from the right on a Reverse.
- Attire follows the written pip, so a Mirror's colours never give the answer away. `FirstKey` (smart targeting) stays the key to press.
- Decoys (Ghost, wave 6) are never auto-targeted or cycled by lock-on. Pressing a decoy's first key can still select it, which is the trap. Striking one plays the slash and the buzzer, scores nothing and resets the streak (`RunState.RecordDecoyStruck`). Letting it reach the hero costs no life and pays +250.
- The targeted enemy now walks at 85% (GDD §5, previously unimplemented). `EnemyContactTest` allows for the longer wave-1 approach.
- Enemy types come from `DifficultyWaveData.EnemyTypes`, weighted by `EnemyDefinition.SpawnWeight` on the run's seeded stream. Each newly unlocked type arrives first as one slow (1.5×) teacher. A wave with one type draws nothing, so wave-1 seed sequences are unchanged.
- The Brute's armour is a separate mesh (`BruteArmor`) on the same rig, hidden when phase 1 clears, with a burst and medium shake. Splitter children appear either side of the corpse, at least 2.5 m from the hero, moving at Gremlin speed.
- The fallback font draws □ and ◇ smaller than ○ and △. `KeyAppearance.SymbolScale` evens them out on tags and in the legend.

## Step 13 decisions and known limits

- `OverdriveController` owns the base time scale. Hit-stop now returns to it, not to the scale it saved, so an Overdrive that ends during a hit-stop cannot leave the run stuck at 0.6×. Leaving the scene always restores 1.0, so slow motion never reaches the menu. `HitStopWindow` now only tracks the deadline.
- Duration is real time: the controller divides game delta by the current time scale. The crimson cross-fade is scaled by the time scale at its start, because Godot 4.3 tweens cannot ignore time scale.
- "Already-mastered types" (GDD 9.3) means the wave's unlocks minus its newest element type, with no Reverse or Mirror (`MasteredUnlocks`). Teaching combos wait until Overdrive ends. Decoys still spawn.
- **ASSUMPTION:** a struck decoy ends Overdrive, like a wrong key (both are `RunState.MistakeMade`). A life loss does not.
- The crimson grade recolours the directional light, ambient light, background and fog of a private copy of the arena Environment. The toon shader ignores light colour, so characters and tags keep their key colours, and the effect adds no GPU cost.
- Not built: "slow-mo streaks" (ART_STYLE §7) and the Overdrive full-circle finisher (§2.5).

## Step 14 decisions and known limits

- The Warden is queued on each Warden wave and takes the next free spawn slot. It never teaches, and its spawn weight is 0, so it appears only on boss waves unless a wave names it explicitly. The phase count rolls in [3, 4] on the seeded stream.
- Combos with three or more phases stack one row per phase, with the current phase on top (GDD §6: "a row of marks for every phase"). Modifier frames span all rows. Tags rise above tall models using the mesh bounds; `EnemyDefinition.ModelScale` sets the Warden to 1.4× and the Brute to 1.15×.
- The finisher's 0.5 s slow motion runs after the kill's hit-stop, then returns to the Overdrive base scale. `CombatFeedback.IsSlowingTime` covers both, so Overdrive never overrides either. The ribbon centres on the hero's spot at the moment of the kill, before the dash.
- Still open from Step 8: overlapping tags when enemies cluster. GDD §6 asks for a screen-space layout pass and compact tags beyond the four closest. Planned for Step 16.

## Step 15 decisions and known limits

- **ASSUMPTION:** the Daily day is the UTC date, so every timezone shares the seed. The attempt is used up when the run starts, so quitting the first attempt does not reset it. Only today's Daily board is kept and shown.
- `RunSetup`, held in `GameState`, carries mode, seed, start wave, countdown and ranked status from the menu to the run. Retry repeats it without the countdown, and a Daily retry is never ranked. An explicit `EnemySpawner.Seed` (tests, tools) still beats the setup seed.
- `save.json` stays version 1 and gains optional `daily`, `lastDailyAttempt`, `tutorialDone`, `targetHintShown` and `stats` sections. Each section is read separately, and older files load unchanged. `SaveSystem` accepts `save=<path>` after `--`. The scene-test runner gives each scene a fresh save, so tests never touch the player's file.
- The first PLAY of an install runs the tutorial: three slow lessons from the north edge, no lives lost, and a lesson that reaches the hero restarts. Practice → REPLAY TUTORIAL repeats it. Practice holds its wave and includes the Warden on Warden waves.
- The lock-on hint (GDD 13.2) fires once, when two non-decoy enemies come within 2.4 m. It is checked twice a second, not every frame.
- Sliders get a visible track and fill (`UiStyle.CreateSlider`), which also fixes the Settings sliders.
- Not built: Zen mode (GDD 10 stretch) and Practice combo-type toggles. The wave picker defines the types.

## Step 16 decisions and known limits

- `GameSettings` (still `user://settings.json`) gains shake scale, reduce flashes, glyph size, high contrast, Assist mode and keyboard rebinds, with value equality. Rebinding replaces each action's first keyboard key; the arrow-key alternates and gamepad buttons stay fixed. A key already in use swaps actions (`KeyBindingRules`). Changes apply live through `SettingsService.Changed`. High contrast applies from the next tag bound.
- Assist mode (GDD 8.3 and 14) applies to Endless and Practice, never Daily or the tutorial. It adds 30% approach time, eases the next three enemies after two lives are lost within 20 s (`AssistTracker`), and is never ranked.
- `DeviceGlyphService` follows the last device used. The legend, the Overdrive prompt, the lock-on hint, the Retry button, the tutorial and the Controls panel all name keys for the player's layout or use Xbox-style pad names.
- The tag layout (`TagLayout`, unit-tested; `TagLayoutDirector`) runs every frame on fixed arrays. The targeted tag never moves, sits on top and scales 1.2×. Other tags take the smallest vertical shift up to 48 px, displaced tags get a leader line, tags beyond the four nearest go compact, and everything stays 24 px inside the screen.
- Windows export: `export_presets.cfg` "Windows Desktop", PCK embedded, .NET runtime in `data_RoninRumble_windows_x86_64`. The output goes to `build/windows/` (ignored). Export templates are the official 4.3 .NET set in `%APPDATA%/Godot/export_templates/4.3.stable.mono`. Command: `Godot_v4.3-stable_mono_win64_console.exe --headless --path . --export-release "Windows Desktop" build/windows/RoninRumble.exe`.
- **Known engine issue, worked around:** the Godot 4.3 release template intermittently faults (0xC0000005, fixed offset) inside its own teardown once gameplay has run. Debug templates and release C# on the debug template exit cleanly.
  - Bisection: it first appears at Step 12. Model warm-up, glyph font sizes, render-time measurement and Godot collection wrappers were each ruled out.
  - Workaround: release builds end the process inside `GameState.Quit` after audio stops. All saves are synchronous, so nothing is lost. Verified 8/8 clean exits from menu and live runs.
- **Engine bug avoided:** a C#-scripted Resource with C#-scripted sub-resources (`DifficultyConfig` and its waves) crashed with `gchandle.is_released()` when the GC finalised the graph (Practice panel, then other menus: 4/4). `GameState` pins only that config, since pinning the enemy definitions too kept every model scene resident and made release exits crash 2/2. It is unpinned when the app exits. `ButtonGroup` was replaced by explicit toggling while bisecting; it was not the cause, but the replacement is simpler.
- Not built: ART_STYLE §8 fonts (Chakra Petch, Inter) and parallelogram panels, which need bundled font files. No exe icon is embedded, because `rcedit` is not installed; the window icon uses `icon.svg`.

## Step 17 decisions and known limits

- `config/name` names the `user://` folder, so the rename moves it. On start, `GameState` copies `save.json` and `settings.json` from the old `PulseRonin` folder when the new folder has none, and never overwrites.
- Leaderboard entries keep the on-disk key `tier` (`[JsonPropertyName]`), so old boards load and old builds can still read new saves.
- The Daily seed salt changed with the name, so today's daily seed differs from v1.0.

## Step 18 decisions and known limits

- The pixel pass is a canvas shader on a CanvasLayer at layer −1: above the 3D frame, below the root canvas and every UI layer. It samples the screen texture at each pixel's centre, and the 3D scale is set to exactly 1/n, so each pixel is one rendered texel. FXAA is off; the default canvas texture filter is nearest.
- The 3D render is already 1/9 (720p) or 1/16 (1080p) of the pixels, so `RenderScaler` and `RenderScaleGovernor` were deleted (`RetroResolution` replaces the governor's tests).
- The font is the project theme font (`gui/theme/custom_font`), imported without antialiasing, hinting or subpixel positioning. `RetroScreen` sets its fixed size to 8 with integer-only scaling at startup (not an import option), so every requested size snaps to 16, 24, 40… px with no call-site changes. Press Start 2P's 8 px cell has no leading, so the build script adds 1 px above and below.
- All combo symbols now come from one font at one size, so `KeyAppearance.SymbolScale` was removed.
- Wider text needed layout fixes: Controls labels no longer wrap (176 px column, 860 px panel), Settings is 1000 px wide, and the Assist toggle reads "Assist: slower, unranked". `CombatFeedbackTest` now finds the lost heart from the label's glyph bounds instead of fixed pixel coordinates.
- The current night plaza is mostly near-black, which dithers into visible grain; the Step 19 street arena uses mid-tones. Menu panels keep their rounded style until Step 21.
- The logo was requested during this step. It is generated pixel art, and Step 21 puts it on the title screen.
## Step 19 decisions and known limits

- **Feedback:** 240 lines (3 px at 720p) read as too pixelated next to the reference video. The pass now keeps at least 360 lines and dithers more lightly, so the 3D reads cleanly with a light retro grain. `RetroResolution.MinimumLines` is the one knob.
- The floor and the outer streets share `street_floor.gdshader`; only the playfield's copy is local to the scene and carries the spawn and kill ripples, now drawn as hard two-texel rings. The old neon grid and its corner light pools are gone, along with `CityBlock.tscn`.
- Buildings, barriers and roofs are one unit `BoxMesh` scaled per node, textured with world-space triplanar mapping, so texel density stays constant whatever the size. Buildings cast no shadows.
- The playfield shrank from 30 m to 24 m (spawn radius 14 → 11) so the camera can come closer for human-scale characters. Approach timing comes from approach time, not distance, so difficulty is unchanged; enemies walk proportionally slower.
- The sky is an unshaded backdrop quad, so `ColorGradeController` tints a private copy of its material for the crimson grade.
- The enemies are still the Step 11 creatures; Step 20 replaces them with people.
## Step 20 decisions and known limits

- `tools/models/build_models.py` now builds every body from `human()`: bones hips, chest, head, upper arm, forearm, thigh and shin per side (prefixed for the Twins), and a shared `walk()` cycle with knee fold and counter-swinging arms. Costumes add parts on top. `--preview <folder>` renders each character at rest and mid-action from the game's camera pitch for review.
- Enemy IDs, file names, animation names, `*Armor` and the attire material names are unchanged, so no game code changed besides new `ToonMaterials` palette entries (skin tones, hair, jeans, boots, shirt, track, sneaker). Street clothes stay muted so the key-coloured jackets carry the read.
- **Direction change (user):** after reviewing Steps 18–20, the user asked for a painterly steampunk look ("Arcane themed") instead of retro, and for combo tags only on the target because tags overlapped. BUILD_PLAN Phase 5 is re-planned: Step 21 target-only tags, Step 22 painterly look, Step 23 title and UI, Step 24 verification. The retro pixel pass and font from Step 18 will be replaced in Step 22.
## Step 21 decisions and known limits

- **User decision:** tags overlapped when enemies crowded together, so only the target shows one. `ComboTagView` is hidden unless targeted; targeting (nearest, first-key pick before a combo starts, Tab lock-on) is unchanged, so engaging an enemy reveals its combo immediately.
- Decoy Phantoms are never auto-targeted, so their ✕ frame now shows only if the player picks one by its colour. The translucent model is the warning.
- The Step 16 layout (compact "+N" tags, vertical shifts, per-frame arrays) was removed rather than left unused; its six unit tests became tests of the screen-margin clamp.
## Step 22 decisions and known limits

- **Why no screen filter:** combo tags are 3D labels, so any full-screen pass also filters them. The Step 18 pixel pass made the key combinations hard to read (user feedback), and a painterly blur (Kuwahara) would do the same. The look now comes from textures and shading only.
- `RetroScreen`, `RetroResolution`, the pixel font, the pixel textures, `street_floor.gdshader` and the unused retro logo are deleted. `RenderScaler` (back as an autoload) applies `RenderScale`: native up to 720 lines, bilinear upscale above that.
- Bloom is off: priced at 3 ms GPU on Intel UHD at 720p, and the painted windows and crystals read as glowing without it. Fog stays (about 1 ms) for aerial depth.
- **Known limit:** 1080p measures about 55 FPS with 8 enemies on Intel UHD (GPU about 11–14 ms, frame pacing noisy), below the 60 FPS goal; 720p holds 87 FPS. To be resolved in the verification step.
- **User references:** the user shared images and links for the painted animation style, including a fan-made model of a well-known series character. Those are style references only; no third-party characters, models or logos are used or recreated.
## Step 23 decisions and known limits

- **User decisions:** follow the reference video's rhythm gameplay instead of combo typing (as an original design), strike by direction on the beat, and drive incoming enemies from the game's own beat clock rather than a music track. The background music keeps playing at the clock's tempo, started on the same frame; it is not phase-locked, and output latency is not compensated.
- **Timing:** judging uses each frame's key-down timestamp mapped onto game time through per-frame (real, game) clock samples kept for half a second. A plain "now minus age" conversion misjudged presses whenever the two clocks drift (fixed frame rate, hitches). An enemy strikes only after the late limit plus `ContactGraceSeconds` (chord window plus a frame), so a valid late press processed after the chord window still finds it. Both were found by `RhythmTest`.
- **Bug found by the test:** a defeated Splitter returned to the pool before its split, so the first split Punk reused it and the second read the wrong lane. The split now takes the lane and beat by value.
- The countdown now also holds the beat clock, so the chart starts fresh at GO. The tutorial uses three scripted lanes (north, east, north-east) with a 12-beat approach.
- Removed with the combo loop: `scripts/combo/`, `ComboTagView`, `TagLayout`, `TargetSelector`, `ApproachPlan`, `AssistTracker`, `GlyphSize`, `tag_frame.gdshader`, the `act_a`–`act_d` and `lock_on` actions, and their tests. Settings files that still carry the removed options or bindings load; unknown keys are ignored.
- Kept for compatibility: the save flag `targetHintShown` now remembers the one-time diagonal hint.
- Not yet: Hold enemies (mentioned when the input scheme was chosen) are not built; heavies use repeated hits instead. `sfx_hold_charge.wav` is now unused.
## Step 24 decisions and known limits

- Stepping is done by switching the hero's AnimationTree and each enemy's AnimationPlayer to manual processing and advancing them in whole 1/12 s steps from `_Process`, so hit-stop and Overdrive slow the stepping too. `HeroAnimator.Begin` advances once on every state start, so a strike shows on the press rather than up to 83 ms later (`ModelsTest` caught the delay; its expected sequence now opens in Dash).
- The hero keeps processing through the Game Over pause so the death animation still plays.
- The impact frame is a CanvasLayer tint timed on real time, so hit-stop does not stretch it.
- 1080p is back above 60 FPS (70) with the Step 22 changes (no bloom, 720-line render cap).
## Step 25 decisions and known limits

- The user's style reference was a well-known series poster. Its logo, emblem and characters are not used or imitated; the logo is built from this game's own beat ring, an OFL serif and original drawing.
- The title shows once per launch (`MainMenuController._titleShown`); returning from a run lands on the menu. `ShowMenu()` is public so tools (`MenuCapture`) can reveal the menu without a key press.
- Settings toggles still use Godot's default switch icons; restyling them would need custom icon textures.
## Step 27 decisions and known limits

- **User decision:** after playing the rhythm loop, the user preferred the combo-typing fight; tags overlapping had been its only problem, already fixed by Step 21. Done as `git revert 597a834` with four conflicts resolved by hand: `CombatFeedback` (combo hooks plus Step 24's brush smear and impact frame, now on kills of 4+ glyphs or multi-phase enemies), `EnemyController` (combo movement plus on-twos stepping), `EnemyContactTest` (its stable pre-rhythm version), and the docs.
- **Incident:** the Step 26 export had been run through `Select-Object -First`; its Godot process outlived the export and spun at full CPU writing whitespace to `user://logs/godot.log` for almost an hour (about 14 GB), until the disk filled and test runs failed with write errors. The process was stopped and only those logs were deleted. `.junie/learnings.md` already warns against that pipeline.
## Step 28 decisions and known limits

- **User feedback:** "environment is not great, low poly feel and unpolished". The street is now modelled, not boxes: every building and prop is an original design built by script in Blender, so it can be regenerated and tweaked.
- Models carry only material names and are textured in world space (triplanar), which avoids UV unwrapping and keeps one texel density across floor, walls and props. Unknown names warn; scene-built meshes (the kerbs) keep their own material.
- Building and railing shadows are off: from the high camera they fell across the lanes and cost a second pass. Fog is off too (about 1 ms at 1080p for a barely visible effect). The rhythm-era logo tagline became TYPE. STRIKE. SURVIVE.
- Known limits: 1080p on Intel UHD sits at 61 FPS, close to the 60 FPS line, with 3D at 0.7 scale. The lamp pools are painted into the floor, not real lights, so characters walking through them are not lit teal.
## Step 29 decisions and known limits

- **User feedback:** "make the fighting system fluid ... the game should not be the stop factor", "remove the wave based system, with time slowly increase the speed ... a high bar where humans cannot go beyond", "as they kill new enemies will spawn after some time", and the "woosh" on every incoming enemy. Chose silence over a new small sound: the edge glow already tells where an enemy comes from.
- Three things stopped a fast player: hit-stop froze every kill for 40-80 ms; every key waited about 70 ms in case it began a chord; and a key typed within that window after a combo's finishing key was dropped with the rest of its frame. Each press is now its own frame, emitted at once; `ComboMatcher` already timed chords across frames.
- The ceiling (10:00) is tuned, not measured on players: 5 enemies of 4.5-6 budget arriving over 3.4 s. Playtests should confirm that experts last 1-3 minutes there.
- Old leaderboard entries stored waves (`tier`); they load with no survival time and show "-". Scores no longer include wave-clear bonuses, so new scores are not directly comparable with old ones.
- Removing `sfx_spawn_tell` from `tools/audio/generate_audio.py` shifts its shared random stream, so a full regeneration would give the later effects (`sfx_overdrive_on` onwards) slightly different noise; the committed files were not regenerated.
- `RunClock` formats times; `DifficultyDirector.BuildCurve` is shared with the Practice panel's description.

## Step 30 decisions and known limits

- **User feedback:** "when press wrong button just make it red blink and player animation", "if there is a combo like up + down, user press then other key reset the combo, other enemies don't same pattern combo", "when enemies reach the player it should attack".
- Reproduced in a windowed run before fixing: the wrong key was scored, but no red appeared. On a long frame (about 20 fps while the window warmed up) the blink's first step jumped past the red window, so no red frame was ever drawn; and when the target changed straight after a mistake its tag was hidden at once. The blink is now timed from the time already shown, so the first frame is always red, and a blinking tag stays up until it ends. The hero's sideways tilt was replaced with a `Whiff` clip, which may cut a finished slash short but never a hit.
- The wrong key already reset the combo to the start of its current phase (`ComboMatcher.Fail`); armour already broken stays broken.
- A 10-minute probe (84 spawns across every stage) found no two enemies on the street with the same pattern or first key. The real gap was multi-phase enemies: a Brute's or Warden's next phase could start with another enemy's first key. `ComboGenerator` now rejects a combo if any of its phases starts with a reserved key, and the spawner reserves every phase still to come. With all eight keys reserved, the fallback repeats one.
- **ASSUMPTION:** the wind-up is a last chance: finishing the combo during it still kills the enemy. A life lost knocks the others back and cancels their wind-ups. The Decoy Ghost never attacks. An attacker stays on the street (inactive) for its 0.25 s follow-through, which delays its replacement by that much.
- Rebuilt the character GLBs with Blender 5.2 (`Attack` on every enemy except the Ghost, `Whiff` on the hero). Ghost and Warden GLBs changed only by export noise or the new clip. Godot needs `--import` before a headless run sees new clips.

## Step 31 decisions and known limits

- **User decision:** "make the musics like [atlasaudio - arcade game]" - asked whether to use the file or compose; the user chose "Compose similar". The reference was measured, not copied: F major, a fast arcade tempo (the onset analysis reads 92/140/185 BPM), bright (centroid about 2.9 kHz), about -15 dB RMS. The new run A mix reads F major, 140 BPM, about -14 dB RMS. Chords (I-V-vi-IV, I-V-IV-V) and the hook are original.
- The four-on-the-floor beat ties the music to the disco arena (Step 32).
- Found while testing: the Music bus compressor (-12 dB, 3:1, 20 us attack, 250 ms release) reacted to every kick, so the mix with the Drive layer measured quieter than the Base layer alone (0.80x). An offline model of the compressor reproduced it. The compressor now catches peaks only (-6 dB, 2:1) and the run tracks are mastered at -2 dB peak, so each layer adds level (Drive about +13% RMS in game, Peak a further +6% offline).
- `AudioTest` now measures 4-bar phrases from a phrase boundary (single bars differ by up to 3 dB, which a 1-bar window turned into noise), takes the opening measurement on the cleared street, and counts the tick as played (`SfxPlayer.Played`) instead of racing a 0.07 s sound against a hitch.
- Music, stingers and effects now draw noise from separate seeded streams, so regenerating one never changes the others; a full regeneration is reproducible again (this replaces the Step 29 limit). All effects were regenerated once with their own stream; they differ from the previous files only in noise detail.
- Not heard by a person yet: tuned by measurement only. The ElevenLabs prompts in AUDIO.md 5.1 still describe the old synthwave direction; they are an optional sourcing path and were left as they were.
## Step 32 decisions and known limits

- **User decision:** "make the environment like a disco environment fight scene from a disco club or something"; the user chose "Retro arcade disco" over a 70s disco or a modern neon club.
- Readability first: the first pass lit most tiles at mid brightness and the fighters disappeared. Now about one tile in five is lit, idle tiles are near black, the hero's ring stays calm, and the carpet's confetti covers about a third of its cells.
- The high camera sees the north wall only up to about 3 m (the HUD covers the rest), so wall-mounted signs were invisible. The DISCO, ARCADE and BAR signs lie flat in the carpet instead.
- Mirror-ball flecks were first a projector texture on a spotlight; nothing showed from the camera, so the floor shader draws them (cheaper and always visible; they fall on the floor only, not on the fighters).
- No bloom: pricing with `EightEnemyBenchmark off=glow` showed it cost 3.2 ms at 1080p (51 to 62 FPS). Spot and fill lights cost under 1 ms together.
- Found while building: the east and west facing matrices copied from the old street were swapped (see .junie/learnings.md). The old street's side buildings must have faced outward too; that set is gone now.
- `tools/textures/build_textures.py` now builds only the wood and the characters' brush field, each from its own seed; both were regenerated once (stroke detail differs slightly). `RenderFeatures` swaps the `skyline` toggle for `walls`.
- Menus and panels keep section 11's teal-and-gold UI; restyling the UI for the disco was not asked for.
## Step 33 decisions and known limits

- **User decisions:** name **Groove Fist** (from four offered); Daily Seed and Practice deleted rather than hidden; build order name/logo/title first, then login (Step 34), crowd (Step 35), music (Step 36).
- The user:// folder follows `config/name`, so it moves to "Groove Fist". `GameState` copies save.json and settings.json once from "Ronin Rumble" (or "PulseRonin"), never overwriting. Old saves keep their top 10; their Daily block is dropped on the next save (unit-tested).
- `RunSetup` loses `Seed` and `StartSeconds` (only Daily and Practice set them); the difficulty clock always starts at 0. The version is 1.2.0.
- Shrikhand replaces Cinzel as the display face: an engraved serif read as steampunk, not disco. Its DSIG table is dropped when renaming (the signature no longer matches).
- Button focus uses the same lit stylebox as hover, drawn under the text, so keyboard and mouse selection look identical. Settings switches are drawn in code, replacing Godot's default icons (a known limit since Step 26).
- `MenuCapture` now also captures the pause menu and Game Over.
- The Game Over name box is restyled but still the old free-text entry; Step 34 replaces it with the login.
- **Review fixes (user playtest):** chord keys on a tag had no visible "+" (a 24 px connector under 72 px symbols only 0.9 m apart, drawn below the targeted layer), so a chord read as separate presses. Chord keys now sit 1.45 m apart with a full-size "+" on the symbols' layer that dims and blinks red with them, and separate elements are 0.55 m apart. The leaderboard's score label wrapped one character per line (a wrapping label in a row can shrink to nothing); rows are now fixed, non-wrapping columns: rank, name, score, time. Reproduced and checked with the new `TagCapture.tscn` and a seeded capture save.
- `Capture.tscn` no longer hangs waiting for six enemies at once (kills pace the spawns since Step 29); it takes what is on screen after 8 s.
## Step 34 decisions and known limits

- **User decision:** "record the username like a typical arcade game has for the leaderboard: user-pass if already taken, otherwise create a new password"; saved on this PC only (the user chose local over online).
- The login lives on the Game Over screen, where an arcade cabinet asks for initials, so playing never waits on a sign-in. One name and one password field; the password field appears only when needed and says whether to create or enter a password.
- PBKDF2-SHA256 with 100,000 iterations, a 16-byte random salt per player and a 32-byte hash, compared with `CryptographicOperations.FixedTimeEquals`. A save takes about 50 ms longer when a password is checked.
- Names compare case-insensitively ("Amit" = "AMIT"); the account keeps the casing it was created with, and saved scores use it.
- Scores saved before Step 34 keep their names without an account; whoever first creates that name claims it.
- Known limits: no password reset or account deletion in the game (a forgotten password means a new name, or deleting the player from save.json by hand); no lockout after wrong guesses. Anyone with access to the PC's files can edit save.json, so this protects names from other players at the cabinet, not from someone editing files.
- `MenuCapture` also captures the login form with a new name typed.
- **Revision (user decision after playtest):** "remove the password flow, keep the username; if the user exists, confirm that the score is saved to this username". `PlayerAccounts` (salts, PBKDF2 hashes) is replaced by `PlayerRoster`, a case-insensitive list of names; names on the top 10 count as players. The first SAVE on an existing name turns the button into YES, SAVE with a pink "already exists. Save this score to it?" line; the second press saves. `GameState.SignedInPlayer` became `SessionPlayer`. Step 34 saves keep their player names and drop the hashes on the next save (unit-tested). `MenuCapture` saves `gameover-name` and `gameover-confirm`.
- Known limit (by the user's choice): anyone at the PC can save a score under any existing name.

## Step 35 decisions and known limits

- **User decision:** "add people around the disco floor to make it more alive".
- Every spot is at least `Crowd.MinDistance` (15.5 m) from the hero, outside the 14 m spawn circle, so no clubber stands in an enemy's path or under a tag; `ModelsTest` checks this and that every clubber keeps dancing. The middle of the south edge stays empty because the spawn circle reaches the bottom of the screen there.
- Tops use softer, darker party colours (white, wine, teal, mustard, lilac, denim, coral, black) than the enemies' pure key colours, and clubbers have no shadow disc or tag, so none reads as a target. A first pass with muted greys looked lifeless at 720p.
- **Performance:** the first crowd cost about 11 FPS at 1080p on Intel UHD (850 extra draw calls). Fixes: clubbers cast no shadows and drop the outline pass (copies of the shared toon materials, so fighters keep theirs); dancers use one top material on both sides and the hair material for the eyes (5-7 materials instead of 8-9); the crowd's AnimationPlayers run in manual mode and `Crowd` advances half of them each frame (about 30 Hz each, saving about 3 FPS). Result: 160 extra draw calls, 60.0 and 61.2 FPS at 1080p against 64.6 without the crowd. Later runs were slowed by an unrelated GPU job on the machine (the control also fell to 53-57 FPS), so the margin over 60 FPS at 1080p on Intel UHD is thin; `EightEnemyBenchmark off=crowd` prices it.
- Found while recording the submission videos: the crowd sat under `Club`, so `ClubMaterials` walked every dancer and logged about 160 "no club material" warnings per arena load. `Crowd` is now a sibling of `Club` in `Arena.tscn`.
- Known limits: the crowd stays on its spots (no walking, no reaction to kills); clips loop and pick a random beat to start, but are not phase-locked to the music; the dancers carry no outline, so up close they look softer than the fighters.

## Step 36 decisions and known limits

- **User decision:** "music can be improved, give some disco vibes".
- Kept from Step 31: tempos (140/150/112/80 BPM), keys, the chord loop, the hook, the Base/Drive/Peak stems and the chip stingers, so the game keeps its identity and the mix rules (`MusicMix`, AudioTest) still hold. The chords gain disco sevenths and ninths (Fmaj7, Cadd9, Dm7, Bbmaj7, G7/C).
- New instruments, all synthesized: a polyBLEP saw that follows a per-sample frequency (for slides, vibrato and detuned ensembles), a cheap filter envelope (a crossfade between a bright and a dark copy), FM electric piano, a four-voice detuned string ensemble and its octave glissando run, scooped brass stabs, a brassy synth lead, strummed and muted funk guitar, tambourine, metallic hi-hats and a snare.
- Balance, measured offline on run A: Base -20.3 dB RMS, with Drive -17.9 dB (1.31x), with Peak -16.7 dB (a further 1.15x, was 1.06x). The mix is about 2 dB quieter than Step 31 and its brightness is close (spectral centroid 6.4 kHz against 5.9 kHz, measured the same way).
- Regenerating rewrote the stinger files with identical audio (only the Ogg stream serial differs), so they were restored to keep the commit to the music.
- Known limit: judged by measurement and the scene tests, not by ear; the user's playtest is the listening check.
## Verification of the finished build

- `dotnet build`: 0 warnings. `dotnet test tests/RoninRumble.Tests`: 134/134 unit tests pass.
- `tests\run-godot-tests.ps1` runs 10 headless scene tests, each from its own empty save and default settings: Audio, CombatFeedback, EnemyContact, FullRun, Models, Modes, Overdrive, Rhythm, Settings, Warden. All pass.
- Eight-enemy benchmark on Intel UHD (`tests/Godot/benchmark/EightEnemyBenchmark.tscn`): 92 FPS at 1280×720 (native 3D), 73 FPS at 1920×1080 (3D at 0.7, bilinear).
- Release export (`build/windows/RoninRumble.exe`) launched and closed from its window 3/3 with exit code 0.
- Visual reviews used `Capture.tscn` and `MenuCapture.tscn` (both take `size=`), at 720p and 1080p.

## Step 26 decisions and known limits

- **UI scaling:** the project had no stretch setting, so at 1080p every menu and HUD element drew at its 720p pixel size. `display/window/stretch/mode="canvas_items"` with a 1280×720 base and `expand` aspect scales all UI; 3D still renders at the window's pixels through `RenderScaler`, which now reads `GetWindow().Size` because the visible rect reports the base size under stretch.
- `EnemyContactTest` assumed one enemy every 2.5 s; with charted arrivals a second enemy can strike inside the first one's invulnerability second or spawn during the flash. The test now follows the first contact only (5/5 runs pass).
- Known limits: the music is tempo-matched to the beat clock but not phase-locked; Hold enemies and a Zen mode are not built; Settings toggles use Godot's default switch icons; no exe icon is embedded (no `rcedit`).
## Open design questions

- Should chord batching continue to delay a lone tap by the full 60 ms window? **ASSUMPTION for Step 3:** yes, so a subsequent key can join the same chord frame.
- Should input timing follow real time or game time during hit-stop and Overdrive? **ASSUMPTION for Step 3:** real time, using `Time.GetTicksUsec()`.
- Should release frames appear in the debug history? **ASSUMPTION for Step 3:** no; they remain available to the matcher and only press frames are listed.
- Is allocating a press array when a frame is emitted acceptable? **ASSUMPTION for Step 3:** yes; allocation occurs only when an input frame is flushed, not every frame.
- Should a repeated down event for a key that is still held flush the pending group? **ASSUMPTION for Step 3:** yes, without adding another press; key echo is filtered by the Godot node.
- Wave progress uses gameplay delta and therefore slows during time-scale effects. **ASSUMPTION for Step 5:** the 45 s wave timer follows the game clock; input-buffer timing remains real time.
- `TECH_DESIGN.md` describes an integer budget range while GDD waves 7+ add 0.75 per wave. **ASSUMPTION for Step 5:** configured waves use inclusive integer endpoints, and extrapolated waves retain fractional budget values.
- Reverse, Mirror, and Decoy remain locked in waves 1–6 until Step 12 adds their visual markers and gameplay behavior; modifier chances are configured but cannot apply while those flags are locked.
- The generator uses pure .NET types and one seeded `System.Random` stream for combo budgets, elements, and spawn directions. **ASSUMPTION for Step 5:** this keeps replay behavior independent of Godot resource types.
- **ASSUMPTION for Step 6:** the current kill's streak multiplier uses the number of clean kills before that kill, so the first kill scores at ×1.0; integer score points round to nearest with midpoint away from zero.
- **ASSUMPTION for Step 6:** speed bonuses include the 40% and 70% approach-time boundaries; accuracy is accepted input frames divided by all input frames, and an untouched run displays 100%.
- **ASSUMPTION for Step 6:** wave bonuses are awarded on wave advancement, with the 50% no-life-loss bonus based on the wave just completed; post-game events cannot change a finished run.
- **ASSUMPTION for Step 6:** leaderboard names are trimmed and must contain 3–10 characters; current runs are unassisted endless runs until mode and Assist settings arrive in later steps.
- **ASSUMPTION for Step 7:** Master/Music/SFX sliders use linear 0–1 values and save atomically when the settings panel closes; missing audio buses are ignored and actual playback arrives in Step 10.
- **ASSUMPTION for Step 7:** UI navigation uses keyboard WASD/arrows and Enter/Space/Escape, plus gamepad D-pad/left stick and A/B; cancel closes a subpanel before resuming a paused game.