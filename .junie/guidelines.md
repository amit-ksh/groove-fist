# Project guidelines for AI agents (Junie, Air, AI Assistant)

## Context
- Game: **Ronin Rumble**, an endless high-score combo-typing arena brawler. Read `docs/README.md` first, then the doc relevant to your task.
- Engine: **Godot 4.3+ .NET, C# only**. Never use GDScript or Godot 3 APIs (`KinematicBody`, `yield`, `onready var`, `connect("signal", obj, "method")` are wrong).
- Tasks come from `docs/BUILD_PLAN.md`. Do **only** the step you're asked for. Don't start the next step.

## Code rules
- One public class per file, file name = class name, `namespace RoninRumble.<Folder>`, but a namespace must never share a name with a type in this project or in Godot (Input, Node, Time, OS, ...). Use the plural form: Combos, Inputs.
- Godot node classes are `public partial class X : Node3D` (partial is required).
- Pure game logic (combo, generator, score) must **not** reference Godot types, so the xUnit tests can run without the engine.
- Use C# events or Godot `[Signal]` delegates. Don't poll other nodes every frame.
- No magic numbers. Tuning values go in `DifficultyConfig`/`EnemyDefinition` resources or `const`s with clear names.
- Use `GetNode<T>("%UniqueName")` (scene unique names). No long `../../` paths.
- No per-frame allocations in `_Process`/`_PhysicsProcess` (no LINQ, no `new List` in hot paths).
- Use `[Export]` for anything a designer would tune in the inspector.
- Nullable reference types enabled, and warnings treated seriously.

## Scenes
- Create/modify `.tscn` files carefully. Keep node names matching the docs. When adding a node that needs manual setup in the editor, write the steps in your summary.
- Placeholder art: primitive meshes with materials using the palette in `docs/ART_STYLE.md`.

## Tests
- Add or update xUnit tests in `tests/RoninRumble.Tests` for every change to pure logic. All tests must pass before you finish.
- Run `dotnet build` and `dotnet test`, and report the results.

## When finishing a task
- Summarise the files changed, how to verify the step in-game (keys to press), and any manual editor steps.
- Don't modify `docs/` unless asked. If you find a design gap, list it as a question instead.
