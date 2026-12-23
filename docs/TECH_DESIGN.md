# Technical Design - Groove Fist

## 1. Stack
- **Godot 4.3+ .NET** (C# 12, .NET 8). The project lives at the repo root (`project.godot`).
- **IDE:** JetBrains Rider with Godot support (bundled in recent versions; otherwise install the "Godot Support" plugin).
- **Tests:** a separate **xUnit** project (`tests/GrooveFist.Tests`) for pure C# logic (combo matching, generation, scoring). It doesn't depend on Godot types, so the tests run fast in Rider's test runner.
- **VCS:** git with Git LFS (already set up). `.gitattributes` tracks `*.glb *.fbx *.blend *.ogg *.wav *.mp3 *.mp4 *.psd *.ttf *.otf`. PNG/JPG textures stay in normal git because they're small.

## 2. Folder structure
```
project.godot
GrooveFist.csproj / GrooveFist.sln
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
tests/GrooveFist.Tests/
```

## 3. Autoloads (singletons)
| Name | Script | Responsibility |
|---|---|---|
| `Events` | `core/Events.cs` | global signals (RunStateChanged, StreakMilestoneReached, GameOver) |
| `GameState` | `core/GameState.cs` | current run state, seed, pause |
| `SaveSystem` | `core/SaveSystem.cs` | high scores and unlocks (`user://save.json`) |
| `Settings` | `core/SettingsService.cs` | bindings, volumes, accessibility |
| `MusicDirector` | `audio/MusicDirector.cs` | music layers, stingers, bus effects |

## 4. Core data model (pure C#, no Godot dependency, so it's testable)
```csharp
public enum GameKey { Up, Down, Left, Right, A, B, C, D }

public abstract record ComboElement(int Cost);
public record Tap(GameKey Key) : ComboElement(1);
public record Chord(IReadOnlyList<GameKey> Keys) : ComboElement(2);
public record Hold(GameKey Key, float Seconds) : ComboElement(2);
public record Mash(GameKey Key, int Count) : ComboElement(2);

public enum ComboModifier { None, Reverse, Mirror }

public sealed record ComboPhase(IReadOnlyList<ComboElement> Elements);
public sealed record Combo(IReadOnlyList<ComboPhase> Phases, ComboModifier Modifier, bool IsDecoy);
```
- `Combo.ExpectedInputs()` returns the elements after applying the modifier (Reverse = reversed order, Mirror = Left↔Right and A↔D, B↔C).

## 5. Input pipeline
```
Godot _UnhandledInput → InputBuffer (timestamps in ms via Time.GetTicksMsec)
   → groups presses within 60 ms into chords
   → emits InputFrame {Pressed keys, Released keys, Timestamp}
   → Targeting picks the target enemy
   → ComboMatcher(target.Combo).Feed(frame) → Progress | Completed | Failed
```
- **ComboMatcher** is a small state machine per enemy:
  - `Tap`: completes on press of the key. Any other press fails it.
  - `Chord`: completes when all keys are pressed within the window. A wrong key fails it.
  - `Hold`: starts on press, completes when held ≥ Seconds (checked in `Tick(delta)`), fails on early release.
  - `Mash`: counts presses of the key. Another key fails it.
  - Releases are ignored except for Hold.
- The matcher API is `Feed(InputFrame)` plus `Tick(double now)` and returns a `MatchResult`, which keeps it fully unit-testable.

## 6. ComboGenerator
```csharp
public sealed class ComboGenerator {
    public ComboGenerator(System.Random random, bool keyboardMode);
    public Combo Next(in DifficultySettings settings, int phases, bool isDecoy, IReadOnlySet<GameKey>? activeFirstKeys);
}
```
- Uses its own `System.Random(seed)` (deterministic across platforms).
- Implements the algorithm in GDD section 8.2, with validation rules (max 6 glyphs per phase, keyboard chord ≤ 2 keys).
- Avoids starting any phase with a key in `activeFirstKeys`: the spawner fills it with the first key of every phase still to come on every live enemy (`EnemyController.AddLeadKeys`). `EnemyController.FirstKey` is the current phase's first key, so targeting follows a Brute or Warden into its next phase.

## 7. DifficultyConfig (Godot Resource)
```csharp
[GlobalClass] public partial class DifficultyStageData : Resource {
  [Export] public float AtSeconds; [Export] public float BudgetMin, BudgetMax; [Export] public int Population;
  [Export] public float RespawnDelay; [Export] public float ApproachTime;
  [Export] public Godot.Collections.Array<string> Unlocks; [Export] public float ModifierChance;
  [Export] public Godot.Collections.Array<string> EnemyTypes;
}
[GlobalClass] public partial class DifficultyConfig : Resource {
  [Export] public Godot.Collections.Array<DifficultyStageData> Stages;
  [Export] public float WardenEverySeconds = 180f;
}
```
- `DifficultyCurve` (pure C#) samples the stages at a run time: budgets, respawn delay, approach time and modifier chance are interpolated; population, unlocks and enemy types step at each stage; the last stage is the ceiling.
- The **DifficultyDirector** runs the curve on game time (held in the tutorial and the countdown), raises `StageReached` and `WardenDue`, and drives the HUD clock and speed bar. There are no waves.
- The **EnemySpawner** is kill-driven: whenever the floor holds fewer enemies than the population, it queues a replacement `RespawnDelay` later (staggered 0.3 s), with a 0.5 s edge warning.
- Input is never batched: `InputFrameBuffer` emits each press and release the instant it happens; `ComboMatcher` times chords across frames. Kills apply no hit-stop.
## 8. Enemies
- `EnemyDefinition` resource: Name, Model PackedScene, Speed multiplier, Phases count, IsDecoy, Splits, ScoreValue.
- `EnemyController : CharacterBody3D`: moves toward the hero using `ApproachTime` (speed = distance / approachTime × multiplier), owns a `ComboMatcher`, and has a `ComboTagView` child (a `Sprite3D` with a `SubViewport`, or a `Label3D` row of key caps, set to billboard and no depth test).
- **Object pooling:** pre-instantiate 16 enemies and reuse them (avoids GC spikes in C#).

## 9. Scoring
`ScoreManager` subscribes to `Events.EnemyKilled(EnemyKillInfo)` and applies the formula in GDD section 9.1. The formula lives in `ScoreCalculator` (pure static, unit-tested).

## 10. Save data
```json
{ "version": 1,
  "highScores": [{ "name": "AMI", "score": 123450, "survived": 312, "bestStreak": 77, "date": "2026-12-20", "seed": 12345, "assisted": false }],
  "players": [{ "name": "Amit", "salt": "<base64, 16 bytes>", "hash": "<base64 PBKDF2-SHA256, 32 bytes>", "iterations": 100000 }],
  "lastPlayer": "Amit",
  "unlocks": ["trail_cyan", "trail_gold"],
  "stats": { "runs": 42, "totalKills": 3100 } }
```
Written atomically: write `save.tmp`, then rename.

**Players (Step 34):** arcade-cabinet accounts on this PC only (`PlayerAccounts`). A name (3–10 characters, compared case-insensitively) is claimed by the first player who sets a 4–32 character password for it; passwords are kept only as a per-player random salt and a PBKDF2-SHA256 hash (100,000 iterations), compared in constant time. `GameState.SignedInPlayer` remembers who proved their password this session (never stored); `lastPlayer` only pre-fills the name. Damaged player records are dropped one by one, never costing the top 10.

## 11. Performance targets
- 60 FPS at 1080p on integrated graphics (Iris Xe class), with 8 enemies and full VFX.
- No per-frame allocations in the hot paths (input, matcher, movement). Use structs/pools.
- GPUParticles3D with fixed amounts, and glow at half resolution.

## 12. Testing strategy
- **Unit (xUnit):** ComboMatcher (every element type, wrong keys, chord window edges, hold early release, reverse/mirror), ComboGenerator (determinism with a seed, budget respected, validation), ScoreCalculator.
- **In-engine debug:** an F1 overlay shows the run time, seed, current target combo, input log and FPS. F2 jumps to the next difficulty stage and F3 toggles god mode (debug builds only).
- **Playtest log:** CSV of each run (`user://runs.csv`) for balancing.

## 13. Build & export
- Godot export preset "Windows Desktop", embed PCK, .NET self-contained.
- Version from `project.godot` `application/config/version`, shown in the menu corner.
