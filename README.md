# Groove Fist

An arcade booth brawler where your fingers do the fighting. Enemies swarm a neon disco floor, each carrying a key
combo: type it before it reaches you. The club keeps speeding up. Chase the high score.

**[Game page](https://amit-ksh.github.io/groove-fist/)** · **[Download for Windows](https://github.com/amit-ksh/groove-fist/releases/latest/download/GrooveFist-Setup.exe)** · [portable zip](https://github.com/amit-ksh/groove-fist/releases/latest/download/GrooveFist-Windows.zip)

Made for the Cloud9 x JetBrains Hackathon 2026 with Godot 4.3 .NET, C#, JetBrains Rider and Junie.

## Play (Windows)
Run `GrooveFist-Setup.exe` from the release: it installs for your user only, with a Start menu shortcut.
Or unzip `GrooveFist-Windows.zip` and run `GrooveFist.exe`, keeping the `data_GrooveFist_windows_x86_64` folder next to it.

| Action | Keyboard | Gamepad |
|---|---|---|
| Directions | W A S D or arrows | D-pad or left stick |
| Actions ○ △ □ ◇ | J K L ; | Face buttons |
| Next target | Tab | RB |
| Overdrive (when the bar is full) | Space | LB |
| Pause | Esc | Start |
| Retry on Game Over | R | A |

The target enemy shows its whole combo. The others show their first key by jacket colour: press it to switch to them.
A wrong key restarts the combo and resets your multiplier. You have three lives.

## Build from source
You need Git LFS, the .NET 8 SDK and Godot 4.3 (.NET build).

```powershell
git lfs install
git clone https://github.com/amit-ksh/groove-fist.git
```

Open `project.godot` in Godot (or `GrooveFist.sln` in JetBrains Rider) and run.

## Build the installer
Export the `Windows Desktop` preset, then compile with [Inno Setup](https://jrsoftware.org/isinfo.php) 6.3 or later:

```powershell
ISCC.exe tools\installer\GrooveFist.iss
```

## Test
```powershell
dotnet test tests/GrooveFist.Tests
tests\run-godot-tests.ps1 -Godot <path to the Godot console executable>
```

In headless runs, Godot 4.3 can sometimes crash while shutting down after a test has already printed `PASS`.

## Project layout
| Path | Contents |
|---|---|
| `scripts/`, `scenes/`, `data/` | Game code, scenes and difficulty tuning |
| `tests/` | xUnit tests for game rules, headless Godot scene tests, benchmarks |
| `tools/` | Scripts that build the models, textures, audio, logo and videos |
| `docs/` | Design documents, build plan and progress notes |
| `.junie/` | Rules and lessons for the Junie coding agent |

## Credits
All art and audio were made for this game. See [CREDITS.md](CREDITS.md) for the fonts, engine and runtime.

## Licence
[MIT](LICENSE). The two fonts in `assets/fonts/` are under the SIL Open Font License 1.1 instead
(see `tools/fonts/`).
