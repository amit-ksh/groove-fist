# Ronin Rumble — Design Docs

> An endless, high-score rhythm brawler made in **Godot 4 (.NET / C#)** with **JetBrains Rider, Air and Junie**.

## One-line pitch
A street gang closes in from eight directions, each member timed to reach the brass ring around you exactly on the beat. Strike the direction they come from as they touch the ring (two keys for a diagonal) and you are judged Perfect, Great or Good. The bars get denser, the walks shorter and the gang stranger until your timing slips. Chase the high score.

## Doc index
Read in this order:

1. [GDD.md](GDD.md): game design. Gameplay loop, controls, the beat and the chart, enemies, difficulty, scoring, modes, UX flow.
2. [ART_STYLE.md](ART_STYLE.md): look and feel, with **reference images**, palette, shaders, VFX, UI, and asset prompts.
3. [AUDIO.md](AUDIO.md): music and SFX plan (royalty-free packs or ElevenLabs), adaptive layers, mixing.
4. [TECH_DESIGN.md](TECH_DESIGN.md): Godot architecture, scenes, C# classes, data files, algorithms.
5. [BUILD_PLAN.md](BUILD_PLAN.md): step-by-step tasks, each sized for one Junie task, with acceptance criteria.
6. [../.junie/guidelines.md](../.junie/guidelines.md): coding rules every AI agent must follow in this repo.

## Reference material
- `inspirtaions-references/game-inspritaion.mp4`: original inspiration video.
- `docs/references/*.jpg`: frames taken from it, used in ART_STYLE.md.

> The user's reference video shows another rhythm game. It informed the genre (striking incoming enemies on the beat), the mood, camera and feel only. Ronin Rumble has its own name, characters, enemies, chart system (its own beat clock, never mapped from music), art, music, logo and UI. Do not copy any other game's characters, logo, UI or assets.

## Hackathon scope at a glance
- **MVP (must ship):** one arena, one hero, 3 enemy types, on-beat strikes in 8 directions, endless waves, scoring with streak, 3 lives, game over with local top-10, 1 music track with 2 intensity layers, core SFX, painted shading.
- **Stretch:** off-beats, doubles, heavies, splitters and decoys, Overdrive, a boss, second arena, daily seed, online leaderboard, gamepad glyphs.
