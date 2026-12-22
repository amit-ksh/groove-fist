# Progress

| Step | Status | Commit | Notes |
|---|---|---|---|
| 1. Project structure, input map, greybox arena | Done | `fa3cc52` | Static placeholder hero; no movement script. |
| 2. Core combo model and matcher | Done | `9420f59` | Pure C# matcher, model, and xUnit coverage. |
| 3. InputBuffer to matcher bridge | Done | `7afd57b` | Pure frame buffer, Godot input bridge, and live debug label verified. |
| 4. Enemy, combo tag, contact | Done | `322de50` | Playable enemies, target selection, approach/contact lives, and input completion; visual cues now use colored attire and icon pips. |
| 5. ComboGenerator and DifficultyDirector | Done | `78c7f56` | Seeded generator, six configured tiers, tier clock and banner, 8-way spawning, and a reusable 16-enemy pool. |
| 6. Score, streak, lives, game over | Done | `5c111bd` | Pure score/run-state/leaderboard rules, HUD, persistent top 10, game-over stats, score entry, and retry. |
| 7. Main menu, pause, settings | Done | This commit | Keyboard/gamepad menus, persistent volume controls, local leaderboard view, and menu routes from pause and game over. |

## Visual direction decisions

- The user-selected Syncblade video is the palette and combat-effects target: charcoal tiles and dark grout, magenta city edges, a large pink-white hero ring, broad pink-white slashes, yellow impacts, and red/green shard accents.
- Enemy attire shows the next key's color. A row of arrow/geometric pips shows the full combo without keyboard letters; chord attire splits across two colors, and the HUD legend maps symbols to physical key labels.
- The current arena uses a flat charcoal floor placeholder. The tile shader is still Step 8, and slash, impact, shards, and manga-style hit lettering remain Step 9 work.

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