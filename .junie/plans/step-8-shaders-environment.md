---
sessionId: session-261221-224652-15dm
---

# Requirements

**Closed at the user's request.** Pulse Ronin is playable through BUILD_PLAN Step 9 in this checkout. The completed items below describe implementation and verification, not release readiness.

- **Step 8:** Arena shaders and environment are in `c69dc01`. The commit still contains a co-author trailer contrary to the requested commit format.
- **Step 9 follow-up:** Combat feedback is implemented and tested locally. It remains unstaged and uncommitted, so checking out `c69dc01` alone will not include it. The supplied reference MP4 remains untracked.
- **Remaining outside this plan:** Steps 10-11 cover adaptive audio, models and animations. Steps 12-16 cover advanced combos and enemies, Overdrive, the Warden, additional modes, tutorial, accessibility and Windows export. Broader UI polish is also outstanding.

# Technical Design

**Original Step 8 design brief**
- `scenes\game\Arena.tscn` already has a shadowed directional light, glow and ACES. Its flat plane and four bright rails lack the heavy grout and depth outside the plaza visible in `inspirtaions-references\indiegame-musicgame-animegames-rhythmgame-gamedev-syncblade-prototype-is-our_zhGgkSP4.mp4`. In the swarm shot, dark shadows separate small figures from the grid; in the oblique shot, the bright edge leaves the center quiet. Ignore captions, watermark and transient slash/impact frames.
- **Later observations only:** `UiStyle.cs` uses nearly opaque rounded panels, unlike ART_STYLE §8's translucent angled panels and distinctive typography. `MainController` rotates camera and scenery together, not an independent orbit. Keep the existing controls intact; reserve original masked, teal-scarfed ronin and chunky creature silhouettes for the model pass. Do not reproduce reference UI, characters or assets.

**Decisions and integration**
- No existing shader analog. Use `assets\shaders\toon.gdshader` on visible `scenes\actors\Player.tscn` and `Enemy.tscn` meshes: flat palette albedo, 0.35/0.70/1.0 light bands, restrained pink rim. Choose `outline.gdshader` as an inverted-hull next pass (0.02-0.035 m, `#0A0814`), not screen-space edges that would also trace tiles and the ring. Preserve the pink-white ring, teal scarf and dark ground shadows separately.
- `scripts\gameplay\EnemyController.cs` overrides both large attire meshes at runtime, covering much of the body. Use independent cached toon tints per side and pooled enemy, not a shared mutable material or scene-only override. Keep `KeyPalette`, `ComboTagView` and `KeyLegend` aligned through progress, failure and reuse. Use Godot color-aware uniforms; avoid double conversion and additive light washout.
- In `Arena.tscn`, use `grid_floor.gdshader` with stable floor-local square tiles (`#211B24`) and thick antialiased grout (`#0B080D`). Keep the 30 m plaza free of props; add dark trim and subdued primitive city shapes beyond the raised `#B83F88` boundary, with `#7A1D4B` blocks and sparse pink/amber accents. Keep sightlines clear from all eight directions.
- Tune the existing environment, not a second one: ACES, HDR glow threshold 1.0, intensity 0.8, bloom 0.1, slight distant fog, light SSAO, soft directional shadows and 3-4 localized pink/amber corner lights. Avoid bleaching attire or obscuring far-side pips.
- Include ART_STYLE §5 floor pulses, not a static-only shader or a new FX system. Bind only in `scenes\game\Game.tscn` via a thin C# visual listener following `ScoreManager.cs` subscription/cleanup. Use `EnemySpawner.EnemySpawned` for a colored ripple at the corresponding edge and `EnemyDefeated` for a radial pulse from the hero, never generic removal/contact. Capture positions before pooling, use floor-local coordinates and pause-aware, instance-local state. `scenes\main\Main.tscn` shares Arena and Player but has no spawner; its floor must stay idle. No per-frame allocations.

**Implemented follow-up**
- `Game.tscn` keeps `FloorResponses` separate from the pre-spawn `SpawnWarning`. `EnemySpawner` reserves the approach direction 0.5 gameplay seconds before normal activation. A tier jump or long frame can shorten the warning.
- `CombatFeedback` handles strikes, shake, glyph pops and fumbles. `HitStopWindow` bounds real-time slowdown to 40-80 ms. `CombatSounds` supplies temporary slash and fumble sounds on the SFX bus. `HudController` triggers `DamageFlash` on a life decrement, including the last life.

```mermaid
graph LR
    Spawner[EnemySpawner] --> Warning[SpawnWarning]
    Spawner --> Floor[FloorResponses]
    Spawner --> FX[CombatFeedback]
    Tags[ComboTagView] --> FX
    FX --> Sounds[CombatSounds]
    FX --> Stop[HitStopWindow]
    HUD[HudController] --> Flash[DamageFlash]
```

# Testing

**Previously verified, not rerun during closeout:**
- `dotnet build PulseRonin.sln` passed with zero warnings. All 118 xUnit tests and both Godot regression scenes (`EnemyContactTest` and `CombatFeedbackTest`) passed. Forward+ at 1280×720 showed no shader errors.
- The arena review compared the full plaza, central ring and raised boundary against stills 02 and 06 and the supplied video. Local combat captures include `.godot/pr9-warning.png`, `.godot/pr9-chordkill.png`, `.godot/pr9-last.png` and `.godot/pr9-eight.png`.
- **Limits:** Long pip rows can overlap at close range. The eight-actor capture measured about 20.9 ms GPU time on Intel UHD, so 60 FPS with eight enemies is not established.

**Play check:** Start the project in Godot 4.3 .NET and press `Enter`. Watch for an edge warning, try a wrong key, then follow the legend to complete a combo. Let an enemy make contact to see the damage flash. `Esc` pauses or resumes; `R` retries after Game Over.

# Delivery Steps

### ✓ Step 1: Render the arena and actors with toon shading
The menu and gameplay share a charcoal plaza with magenta framing and distinct combat silhouettes.

- Applied the grid, toon and outline shaders to the arena and actor scenes while preserving independent attire colors for pooled enemies.
- Bound floor ripples to gameplay spawn and defeat events, keeping the menu backdrop idle.
- Verified Forward+ captures and added `EnemyContactTest` for inactive pooled bodies blocking contact.

### ✓ Step 2: Add and verify gameplay combat feedback
The local game now distinguishes impending spawns, correct inputs, fumbles, kills and life loss.

- Added pre-spawn warnings, slash impacts, temporary sounds, hit-stop and camera shake in `Game.tscn`.
- Added pip pops, stumble feedback and the life-loss vignette, including the final heart during Game Over.
- Verified effect timing and cleanup with `HitStopWindowTests`, `CombatFeedbackTest` and gameplay captures. Recorded the uncommitted state and known limits in `docs/PROGRESS.md`.