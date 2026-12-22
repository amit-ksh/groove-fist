# Progress

| Step | Status | Commit | Notes |
|---|---|---|---|
| 1. Project structure, input map, greybox arena | Done | `fa3cc52` | Static placeholder hero; no movement script. |
| 2. Core combo model and matcher | Done | `9420f59` | Pure C# matcher, model, and xUnit coverage. |
| 3. InputBuffer to matcher bridge | Done | `7afd57b` | Pure frame buffer, Godot input bridge, and live debug label verified. |
| 4. Enemy, combo tag, contact | Done | `322de50` | Playable enemies, target selection, approach/contact lives, and input completion; visual cues now use colored attire and icon pips. |
| 5. ComboGenerator and DifficultyDirector | Done | `78c7f56` | Seeded generator, six configured tiers, tier clock and banner, 8-way spawning, and a reusable 16-enemy pool. |
| 6. Score, streak, lives, game over | Done | `5c111bd` | Pure score/run-state/leaderboard rules, HUD, persistent top 10, game-over stats, score entry, and retry. |
| 7. Main menu, pause, settings | Done | `6972de6` | Keyboard/gamepad menus, persistent volume controls, local leaderboard view, and menu routes from pause and game over. |
| 8. Shaders and environment | Done | `c69dc01` | Toon bands and ink contours, tiled plaza, raised magenta trim, city backdrop and gameplay floor ripples. Checked at 1280×720 in Forward+ with up to eight enemy scenes. |
| 9. Juice | Done | `66616cf` | Slash arc and yellow starburst per kill, 40 ms real-time hit-stop (+4 ms per extra glyph, capped at 80 ms), bounded shake, placeholder slash sound on the SFX bus, correct-glyph pops, fumble stumble, 0.5 s edge warning before spawn, and life-lost vignette on accepted life loss only. |
| 10. Audio | Done | `d014fad` | Five-bus layout, pooled `SfxPlayer`, and `MusicDirector` with `AudioStreamSynchronized` stems: Drive fades in at tier 3, Peak at tier 5, crossfade to the harder track at tier 7, tier-up stinger with a −6 dB duck, heartbeat at one life, and an Overdrive low-pass hook. All audio is synthesized by `tools/audio/generate_audio.py`. |
| 11. Real models and animations | Done | `bf88ea1` | Rigged low-poly hero and five enemy models built by `tools/models/build_models.py` (Blender), toon-shaded by material name; hero AnimationTree (Idle, Dash→Slash, Spin, Hit, Death) facing the target; enemies walk with speed-matched cycles. 8 enemies: 98 FPS at 1152×648 and 83 FPS at 1280×720 native, 61 FPS at 1080p via the adaptive 3D render scale (Intel UHD). |
| 12. Advanced combos | Done | `f2ec889` | Reverse (tier 5) and Mirror/Decoy (tier 6) unlocked with ↺/⇄/✕ tag frames; decoys pass harmlessly for +250 and cost the streak if struck; Dasher pause-and-burst, two-phase Brute whose armour breaks off, Splitter bursting into two one-key Gremlins; Tab/RB lock-on cycles clockwise; per-tier weighted enemy types from `difficulty_config.tres`. |
| 13. Overdrive and crimson grade | Done | `e90cc82` | Meter (+8% per kill, +15% for 5+ glyphs) on a bottom-centre HUD bar that pulses with a SPACE prompt when full; 8 real seconds of 0.6× time, ×2 score, red hero rim, music low-pass and Peak layer, mastered-only tags; a wrong key or struck decoy ends it. Crimson lighting grade cross-fades in 0.4 s during Overdrive and at one life. |
| 14. Warden mini-boss | Done | `4aee98c` | Hooded Warden (1,232 tris) arrives on every 5th tier (`DifficultyConfig.WardenEveryTiers`) with a banner and stinger; 0.4× speed, 3–4 phase combo at 1.5× budget shown one row per phase; summons two one-key Gremlins every 5 s (Cast animation, capped at 8 on screen); kill triggers the full-circle red sweep and shockwave, 0.5 s of 0.3× slow motion and a heavy shake. |
| 15. Daily seed, practice mode, tutorial | Done | This commit | Daily Seed from the UTC date (first attempt ranked on a separate daily board, later ones unranked); Practice at a held tier 1–15 with unranked Game Over; 30 s first-launch tutorial (○, ← ○, [○+△]) that hands over to Endless; 3-2-1-GO countdown from the menu (Retry stays instant); one-time lock-on hint; save gains daily board, tutorial flag, hint flag and run stats. |

## Visual direction decisions

- The user-selected Syncblade video is the palette and combat-effects target: charcoal tiles and dark grout, magenta city edges, a large pink-white hero ring, broad pink-white slashes, yellow impacts, and red/green shard accents.
- Enemy attire shows the next key's color. A row of arrow/geometric pips shows the full combo without keyboard letters; chord attire splits across two colors, and the HUD legend maps symbols to physical key labels.
- Step 8 keeps the -55° pitch, 40° FOV and 50 m camera distance: the full plaza and all approach lanes fit, unlike the approximate 18 m shot. The ring and open center follow still 02; the perspective grout and raised boundary follow 06 and the video.
- Only Game listens to `EnemySpawner.EnemySpawned` (key-colored ripple from the edge) and `EnemyDefeated` (pulse from the hero), not removal or contact. There is no global `EnemyKilled` event. The menu stays idle.
- Eight-lane review: separate rows read at play scale, but long billboard rows can overlap other actors as they converge. This is a tag-layout limitation, not shading.
- The Step 8 contact check exposed hidden pooled bodies blocking approaches at 1.12 m. Inactive enemies now clear both collision filters and restore their scene settings on spawn. With no input, contact inside the unchanged 0.95 m radius costs one life, not a kill pulse. After a Debug build, run Godot .NET with `--headless --path . --fixed-fps 60 tests/Godot/EnemyContactTest.tscn` to check contact and reuse.

## Step 9 decisions and known limits

- Kill feedback listens to `EnemyDefeated`, which fires before pool removal, so the position is captured synchronously. Contact and invulnerable contacts produce no slash, slow time or kill sound.
- The edge warning reserves one direction at 0.5 s before the existing spawn deadline (`EnemySpawner.WarningSeconds`). The spawn cadence is unchanged, and the warning clears on spawn or when spawning is disabled. A tier jump or long frame can shorten it. Because the direction is drawn earlier from the single seeded stream, historical seed sequences change; identical runs remain reproducible.
- Hit-stop uses a real-time deadline (`HitStopWindow`): 40 ms, plus 4 ms per extra glyph, capped at 80 ms. It saves the original time scale once and restores it on expiry, pause, Game Over, and scene exit.
- The vignette appears only when the integer life count drops (`HudController`), so invulnerable contacts cannot trigger it. On the final life it sits above the Game Over dimmer and keeps animating while paused.
- The kill sound is a short procedural placeholder on the SFX bus with no pooling. Step 10 replaces it with `SfxPlayer` and the real catalogue.
- Known limits: pre-existing tag overlap where long billboard rows converge at tight range is not fixed; it is a layout limitation, not a shading one. Eight-actor coverage came from a temporary probe, and the capture reported about 20.9 ms GPU time on Intel UHD. 60 FPS with eight enemies is not established and belongs to Step 11.
- Verification at this step: `dotnet build PulseRonin.sln` (0 warnings), `tests\run-tests.ps1` (118/118 passed), headless `CombatFeedbackTest` and `EnemyContactTest` passed, and Forward+ `CombatFeedbackTest` at 1280x720 passed with no shader errors.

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
- Decoys (Ghost, tier 6) are never auto-targeted or cycled by lock-on. Pressing a decoy's first key can still select it, which is the trap. Striking one plays the slash and the buzzer, scores nothing and resets the streak (`RunState.RecordDecoyStruck`). Letting it reach the hero costs no life and pays +250.
- The targeted enemy now walks at 85% (GDD §5, previously unimplemented). `EnemyContactTest` allows for the longer tier-1 approach.
- Enemy types come from `DifficultyTierData.EnemyTypes`, weighted by `EnemyDefinition.SpawnWeight` on the run's seeded stream. Each newly unlocked type arrives first as one slow (1.5×) teacher. A tier with one type draws nothing, so tier-1 seed sequences are unchanged.
- The Brute's armour is a separate mesh (`BruteArmor`) on the same rig, hidden when phase 1 clears, with a burst and medium shake. Splitter children appear either side of the corpse, at least 2.5 m from the hero, moving at Gremlin speed.
- The fallback font draws □ and ◇ smaller than ○ and △. `KeyAppearance.SymbolScale` evens them out on tags and in the legend.

## Step 13 decisions and known limits

- `OverdriveController` owns the base time scale. Hit-stop now returns to it, not to the scale it saved, so an Overdrive that ends during a hit-stop cannot leave the run stuck at 0.6×. Leaving the scene always restores 1.0, so slow motion never reaches the menu. `HitStopWindow` now only tracks the deadline.
- Duration is real time: the controller divides game delta by the current time scale. The crimson cross-fade is scaled by the time scale at its start, because Godot 4.3 tweens cannot ignore time scale.
- "Already-mastered types" (GDD 9.3) means the tier's unlocks minus its newest element type, with no Reverse or Mirror (`MasteredUnlocks`). Teaching combos wait until Overdrive ends. Decoys still spawn.
- **ASSUMPTION:** a struck decoy ends Overdrive, like a wrong key (both are `RunState.MistakeMade`). A life loss does not.
- The crimson grade recolours the directional light, ambient light, background and fog of a private copy of the arena Environment. The toon shader ignores light colour, so characters and tags keep their key colours, and the effect adds no GPU cost.
- Not built: "slow-mo streaks" (ART_STYLE §7) and the Overdrive full-circle finisher (§2.5).

## Step 14 decisions and known limits

- The Warden is queued on each Warden tier and takes the next free spawn slot. It never teaches, and its spawn weight is 0, so it appears only on boss tiers unless a tier names it explicitly. The phase count rolls in [3, 4] on the seeded stream.
- Combos with three or more phases stack one row per phase, with the current phase on top (GDD §6: "a row of marks for every phase"). Modifier frames span all rows. Tags rise above tall models using the mesh bounds; `EnemyDefinition.ModelScale` sets the Warden to 1.4× and the Brute to 1.15×.
- The finisher's 0.5 s slow motion runs after the kill's hit-stop, then returns to the Overdrive base scale. `CombatFeedback.IsSlowingTime` covers both, so Overdrive never overrides either. The ribbon centres on the hero's spot at the moment of the kill, before the dash.
- Still open from Step 8: overlapping tags when enemies cluster. GDD §6 asks for a screen-space layout pass and compact tags beyond the four closest. Planned for Step 16.

## Step 15 decisions and known limits

- **ASSUMPTION:** the Daily day is the UTC date, so every timezone shares the seed. The attempt is used up when the run starts, so quitting the first attempt does not reset it. Only today's Daily board is kept and shown.
- `RunSetup`, held in `GameState`, carries mode, seed, start tier, countdown and ranked status from the menu to the run. Retry repeats it without the countdown, and a Daily retry is never ranked. An explicit `EnemySpawner.Seed` (tests, tools) still beats the setup seed.
- `save.json` stays version 1 and gains optional `daily`, `lastDailyAttempt`, `tutorialDone`, `targetHintShown` and `stats` sections. Each section is read separately, and older files load unchanged. `SaveSystem` accepts `save=<path>` after `--`. The scene-test runner gives each scene a fresh save, so tests never touch the player's file.
- The first PLAY of an install runs the tutorial: three slow lessons from the north edge, no lives lost, and a lesson that reaches the hero restarts. Practice → REPLAY TUTORIAL repeats it. Practice holds its tier and includes the Warden on Warden tiers.
- The lock-on hint (GDD 13.2) fires once, when two non-decoy enemies come within 2.4 m. It is checked twice a second, not every frame.
- Sliders get a visible track and fill (`UiStyle.CreateSlider`), which also fixes the Settings sliders.
- Not built: Zen mode (GDD 10 stretch) and Practice combo-type toggles. The tier picker defines the types.

## Open design questions

- Should chord batching continue to delay a lone tap by the full 60 ms window? **ASSUMPTION for Step 3:** yes, so a subsequent key can join the same chord frame.
- Should input timing follow real time or game time during hit-stop and Overdrive? **ASSUMPTION for Step 3:** real time, using `Time.GetTicksUsec()`.
- Should release frames appear in the debug history? **ASSUMPTION for Step 3:** no; they remain available to the matcher and only press frames are listed.
- Is allocating a press array when a frame is emitted acceptable? **ASSUMPTION for Step 3:** yes; allocation occurs only when an input frame is flushed, not every frame.
- Should a repeated down event for a key that is still held flush the pending group? **ASSUMPTION for Step 3:** yes, without adding another press; key echo is filtered by the Godot node.
- Tier progress uses gameplay delta and therefore slows during time-scale effects. **ASSUMPTION for Step 5:** the 45 s tier timer follows the game clock; input-buffer timing remains real time.
- `TECH_DESIGN.md` describes an integer budget range while GDD tiers 7+ add 0.75 per tier. **ASSUMPTION for Step 5:** configured tiers use inclusive integer endpoints, and extrapolated tiers retain fractional budget values.
- Reverse, Mirror, and Decoy remain locked in tiers 1–6 until Step 12 adds their visual markers and gameplay behavior; modifier chances are configured but cannot apply while those flags are locked.
- The generator uses pure .NET types and one seeded `System.Random` stream for combo budgets, elements, and spawn directions. **ASSUMPTION for Step 5:** this keeps replay behavior independent of Godot resource types.
- **ASSUMPTION for Step 6:** the current kill's streak multiplier uses the number of clean kills before that kill, so the first kill scores at ×1.0; integer score points round to nearest with midpoint away from zero.
- **ASSUMPTION for Step 6:** speed bonuses include the 40% and 70% approach-time boundaries; accuracy is accepted input frames divided by all input frames, and an untouched run displays 100%.
- **ASSUMPTION for Step 6:** tier bonuses are awarded on tier advancement, with the 50% no-life-loss bonus based on the tier just completed; post-game events cannot change a finished run.
- **ASSUMPTION for Step 6:** leaderboard names are trimmed and must contain 3–10 characters; current runs are unassisted endless runs until mode and Assist settings arrive in later steps.
- **ASSUMPTION for Step 7:** Master/Music/SFX sliders use linear 0–1 values and save atomically when the settings panel closes; missing audio buses are ignored and actual playback arrives in Step 10.
- **ASSUMPTION for Step 7:** UI navigation uses keyboard WASD/arrows and Enter/Space/Escape, plus gamepad D-pad/left stick and A/B; cancel closes a subpanel before resuming a paused game.