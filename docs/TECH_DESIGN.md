# Technical Design — Ronin Rumble

## 1. Stack
- **Godot 4.3+ .NET** (C# 12, .NET 8). The project lives at the repo root (`project.godot`).
- **IDE:** JetBrains Rider with Godot support (bundled in recent versions; otherwise install the "Godot Support" plugin).
- **Tests:** a separate **xUnit** project (`tests/RoninRumble.Tests`) for pure C# logic (combo matching, generation, scoring). It doesn't depend on Godot types, so the tests run fast in Rider's test runner.
- **VCS:** git with Git LFS (already set up). `.gitattributes` tracks `*.glb *.fbx *.blend *.ogg *.wav *.mp3 *.mp4 *.psd *.ttf *.otf`. PNG/JPG textures stay in normal git because they're small.

## 2. Folder structure
```
project.godot
RoninRumble.csproj / RoninRumble.sln
.junie/guidelines.md
docs/
assets/
  models/  shaders/  textures/  audio/{music,sfx,stingers}/  fonts/  ui/
data/
  difficulty_config.tres      # DifficultyConfig resource (all tuning numbers)
  enemies/*.tres              # EnemyDefinition resources
scenes/
  main/Main.tscn              # root: loads menu / game
  game/Game.tscn              # arena + systems
  game/Arena.tscn
  actors/Player.tscn
  actors/Enemy.tscn           # one scene; EnemyDefinition decides look/speed
  ui/ComboTag.tscn  ui/Hud.tscn  ui/MainMenu.tscn  ui/GameOver.tscn  ui/Settings.tscn  ui/Pause.tscn
scripts/
  core/      GameState.cs, Events.cs (autoload signal bus), SaveSystem.cs, SettingsService.cs
  input/     InputBuffer.cs, InputEvent model, DeviceGlyphService.cs
  combo/     ComboElement.cs, Combo.cs, ComboMatcher.cs, ComboGenerator.cs
  gameplay/  DifficultyDirector.cs, EnemySpawner.cs, EnemyController.cs, PlayerController.cs, Targeting.cs, ScoreManager.cs, OverdriveController.cs, LivesManager.cs
  fx/        HitStop.cs, CameraShake.cs, ColorGradeController.cs
  audio/     MusicDirector.cs, SfxPlayer.cs
  ui/        HudController.cs, ComboTagView.cs, GameOverController.cs, MenuController.cs
tests/RoninRumble.Tests/
```

## 3. Autoloads (singletons)
| Name | Script | Responsibility |
|---|---|---|
| `Events` | `core/Events.cs` | global signals (EnemyKilled, LifeLost, WaveChanged, StreakChanged, OverdriveChanged, GameOver) |
| `GameState` | `core/GameState.cs` | current run state, seed, pause |
| `SaveSystem` | `core/SaveSystem.cs` | high scores and unlocks (`user://save.json`) |
| `Settings` | `core/SettingsService.cs` | bindings, volumes, accessibility |
| `MusicDirector` | `audio/MusicDirector.cs` | music layers, stingers, bus effects |

## 4. Core data model (pure C#, no Godot dependency, so it's testable)
Phase 5 replaced combo typing with rhythm combat (GDD 3–7). The pure core lives in `scripts/gameplay/core/`:
```csharp
public enum GameKey { Up, Down, Left, Right }                    // scripts/input
public static class Lanes { FromKeys(keys) → int?; Keys(lane); Direction(lane); IsDiagonal(lane) } // 8 lanes, 0 = north
public sealed class BeatClock { Advance(dt); Beat; TimeOf(beat); ChangeTempo(bpm, atBeat) }       // game-time beat grid
public enum Judgment { Perfect, Great, Good, Miss }  public static class Judge { Of(offset, scale); LateLimit(scale) }
public readonly record struct RhythmWave(Wave, Bpm, ApproachBeats, NotesPerBar, OffbeatChance, DoubleChance, DiagonalChance, MaxOnScreen);
public sealed class RhythmChart { NextBar(barStart, wave, typeWeights, output); Reserve(lane, beat) }  // seeded chart
```
- A tempo change is scheduled on a future bar past every enemy in flight, so `TimeOf` stays consistent for anything already walking in.
- `RhythmChart` writes notes a bar at a time: downbeats first, half-beats by `OffbeatChance`, lanes flowing 1–3 steps, no lane reused within a beat, diagonals and doubles by chance.

## 5. Input pipeline
```
Godot _UnhandledInput → InputBuffer (real-time timestamps, Time.GetTicksUsec)
   → groups presses within 60 ms into one frame (two directions = a diagonal)
   → emits InputFrame {Pressed, Released, Timestamp of the first key-down}
   → GameController: lane = Lanes.FromKeys(Pressed); pressTime = RhythmConductor.GameTimeAt(Timestamp)
   → the enemy in that lane arriving nearest pressTime is judged by Judge.Of(pressTime − arrival)
```
- `RhythmConductor` samples (real, game) time every frame and maps a key-down onto game time between frames, so judging is right through hitches, hit-stop, Overdrive slow motion and a fixed frame rate.
- An enemy strikes the hero only after `LateLimit + ContactGraceSeconds` (the chord window plus a frame), so a key-down inside the window always finds it even though the frame is processed later.

## 6. Chart and spawning
- `EnemySpawner` keeps the chart written `LookaheadBeats` (16) ahead of the beat and spawns each note's enemy exactly its approach beats before arrival (`wave.ApproachBeats / definition.SpeedMultiplier`, +2 under Assist). The first bar starts after a full approach, so the opening enemies walk the whole street.
- A note is dropped rather than exceed `MaxOnScreen` or double-book a lane within a beat. Newly unlocked types and the Warden arrive alone in their own bar first.
- Non-lethal hits send an enemy back to return `ReturnBeats` (2) later (Bruiser in its lane, Warden two lanes round); Twins split into Punks in the lanes either side. Lanes are reserved in the chart for each return.

## 7. DifficultyConfig (Godot Resource)
```csharp
[GlobalClass] public partial class DifficultyWaveData : Resource {
  [Export] int Wave; [Export] float Bpm, ApproachBeats, NotesPerBar, OffbeatChance, DoubleChance, DiagonalChance;
  [Export] int MaxOnScreen; [Export] Godot.Collections.Array<string> EnemyTypes;
}
[GlobalClass] public partial class DifficultyConfig : Resource { Waves; WardenEveryWaves = 5; }
```
- The **DifficultyDirector** advances waves on a 45 s timer, extrapolates past the last configured wave (`WaveTable`), and raises `WaveChanged(RhythmWave)`.

## 8. Enemies
- `EnemyDefinition` resource: name, model, `SpeedMultiplier` (approach divisor), `Phases` (hits, optionally rolled up to `MaxPhases`), `IsDecoy`, `Splits`, `SpawnWeight`, summons, `ModelScale`, `IsBoss`.
- `EnemyController` places itself from the conductor's clock each frame (a straight line from its start to the ring, reached exactly on its arrival time), wears its lane's key colours, and raises Defeated, Staggered, Passed (decoys) or Contacted.
- **Object pooling:** 16 enemies are pre-instantiated and reused; each caches one model per definition.

## 9. Scoring
`GameController` judges a strike and calls `ScoreManager.RecordHit(judgment)`, which applies GDD 9.1 through `ScoreCalculator.HitScore` (pure static, unit-tested) and `RunState.RecordHit`. Misses go to `RunState.RecordMiss`; Overdrive charges from `RunState.HitRecorded`.
## 10. Save data
```json
{ "version": 1,
  "highScores": [{ "name": "AMI", "score": 123450, "wave": 9, "streak": 77, "date": "2026-12-20", "seed": 12345, "assisted": false }],
  "unlocks": ["trail_cyan", "trail_gold"],
  "stats": { "runs": 42, "totalKills": 3100 } }
```
Written atomically: write `save.tmp`, then rename.

## 11. Performance targets
- 60 FPS at 1080p on integrated graphics (Iris Xe class), with 8 enemies and full VFX.
- No per-frame allocations in the hot paths (input, matcher, movement). Use structs/pools.
- GPUParticles3D with fixed amounts, and glow at half resolution.

## 12. Testing strategy
- **Unit (xUnit):** ComboMatcher (every element type, wrong keys, chord window edges, hold early release, reverse/mirror), ComboGenerator (determinism with a seed, budget respected, validation), ScoreCalculator.
- **In-engine debug:** an F1 overlay shows the wave, seed, current target combo, input log and FPS. F2 skips a wave and F3 toggles god mode (debug builds only).
- **Playtest log:** CSV of each run (`user://runs.csv`) for balancing.

## 13. Build & export
- Godot export preset "Windows Desktop", embed PCK, .NET self-contained.
- Version from `project.godot` `application/config/version`, shown in the menu corner.
