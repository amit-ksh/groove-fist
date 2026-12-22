# Ronin Rumble — Design Docs

> Working title. An endless, high-score, combo-typing arena brawler made in **Godot 4 (.NET / C#)** with **JetBrains Rider, Air and Junie**.

## One-line pitch
Enemies swarm you from every side, each carrying a key combo over its head. Type it before it reaches you to slash it apart. The combos get longer, stranger and faster until your fingers give out. Chase the high score.

## Doc index
Read in this order:

1. [GDD.md](GDD.md): game design. Gameplay loop, controls, combo types, difficulty, scoring, modes, UX flow.
2. [ART_STYLE.md](ART_STYLE.md): look and feel, with **reference images**, palette, shaders, VFX, UI, and asset prompts.
3. [AUDIO.md](AUDIO.md): music and SFX plan (royalty-free packs or ElevenLabs), adaptive layers, mixing.
4. [TECH_DESIGN.md](TECH_DESIGN.md): Godot architecture, scenes, C# classes, data files, algorithms.
5. [BUILD_PLAN.md](BUILD_PLAN.md): step-by-step tasks, each sized for one Junie task, with acceptance criteria.
6. [../.junie/guidelines.md](../.junie/guidelines.md): coding rules every AI agent must follow in this repo.

## Reference material
- `inspirtaions-references/game-inspritaion.mp4`: original inspiration video.
- `docs/references/*.jpg`: frames taken from it, used in ART_STYLE.md.

> The reference video (a rhythm game called Syncblade) is used **only for mood, camera and feel**. Our game has its own name, characters, enemies, palette, mechanics (combo typing, not music mapping) and UI. Do not copy its characters, logo, UI or assets.

## Hackathon scope at a glance
- **MVP (must ship):** one arena, one hero, 3 enemy types, tap/sequence/chord/hold combos, an endless run that speeds up to a human-limit ceiling, scoring with streak, 3 lives, game over with local top-10, 1 music track with 2 intensity layers, core SFX, toon shading.
- **Stretch:** reverse/mirror/decoy combos, Overdrive, lock-on, second arena, daily seed, online leaderboard, gamepad glyphs.
