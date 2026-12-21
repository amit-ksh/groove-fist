# Art Style & Look-and-Feel — Pulse Ronin

## 1. Visual target in one sentence
**Stylized low-poly 3D characters with toon shading and bold outlines, fighting on a dark night-time grid arena, lit by neon city colours, with big glowing slash arcs and punchy hit effects. Shown from a high 3/4 top-down camera.**

## 2. Reference images
Frames from the inspiration video (`inspirtaions-references/game-inspritaion.mp4`). **Use them for mood, camera, scale and feel only. Don't copy characters, UI or branding.** Ignore the caption text burned into the frames.

### 2.1 City arena: overall mood and environment
![City arena](references/01_city_arena.jpg)
- **Take from it:** a night city backdrop around a plaza, bright saturated buildings (purple/magenta) with trees as edge dressing, dark tiled floor, a white circle under the hero, and many small enemies around them.
- **Our version:** the "Neon Dojo Plaza": indigo/teal buildings with lit windows, cyan grid lines, paper lanterns as accents.

### 2.2 Top-down ring: camera and hero readability
![Timing ring top-down](references/02_timing_ring_topdown.jpg)
- **Take from it:** a high camera where the hero is small but always readable thanks to the ring under them, enemies approaching from the sides, mostly empty space so the action reads clearly.
- **Our version:** the ring under the hero is our **target ring**, with a pointer toward the enemy you're typing for.

### 2.3 Impact burst: hit feedback
![Impact burst](references/03_impact_burst.jpg)
- **Take from it:** a bright starburst on contact, a curved slash streak, tiny debris particles.
- **Our version:** a yellow-white starburst plus cyan slash arc, 2–3 frame hit-stop, short camera shake.

### 2.4 Swarm around the ring: density
![Swarm ring](references/04_swarm_ring.jpg)
- **Take from it:** how many enemies can be on screen and still be readable. Small figures with dark drop shadows on a checker grid.
- **Our version:** max 8 enemies, and each one carries a combo tag that must stay readable. Tags have dark backplates.

### 2.5 Red mood: intensity state
![Red mood slash](references/05_red_mood_slash.jpg)
- **Take from it:** the whole scene tints red when things get intense, with giant sweeping slash ribbons.
- **Our version:** **Overdrive** and **low health (1 heart)** switch the arena lighting to a crimson grade. A full-circle sweep slash is used for the Warden kill and the Overdrive finisher.

### 2.6 Arena edge: boundaries and grid
![Arena edge grid](references/06_arena_edge_grid.jpg)
- **Take from it:** a raised magenta platform edge framing the playfield, a strong perspective grid.
- **Our version:** a raised teal edge with glowing strips that **pulse when an enemy spawns from that side** (gameplay telegraph).

## 3. Colour palette
| Role | Hex | Notes |
|---|---|---|
| Arena floor base | `#14102A` | deep indigo, never pure black |
| Grid lines | `#2EE6F0` | cyan, 30–50% emission |
| Arena edge / buildings | `#3B2A7A` / `#5E3FD3` | violet range |
| Accent lights | `#FF4FD8` (sparingly), `#FFC14D` | magenta and amber window lights |
| Hero | `#F4F7FF` white, `#1FD1B2` teal scarf/blade | the hero is the brightest object |
| Gremlin | `#A6F23A` lime | |
| Dasher | `#FF8A2B` orange | |
| Brute | `#8C4DFF` purple + `#2A2A3A` armour | |
| Decoy Ghost | `#9AA0B5` grey, 60% alpha | never colourful |
| Warden | `#E0213B` red + gold trim `#F5C542` | |
| Slash trail | `#7CF9FF` → white core | |
| Overdrive / danger grade | `#FF2A4D` tint | 40% screen grade |
| UI text | `#FFFFFF`, outline `#0A0814` | |
| Correct glyph | `#4DFF88` | |
| Wrong glyph | `#FF3B5C` | plus shake (not colour alone) |

Rule: **the hero and combo tags must have the highest contrast on screen.** The environment stays darker and less saturated than the characters.

## 4. Characters
- **Proportions:** chunky and slightly chibi (head = 1/4 of height). Big hands/feet and weapon, readable silhouettes at 80 px tall.
- **Poly budget:** hero ≤ 6k tris, enemies ≤ 2.5k, Warden ≤ 8k.
- **Textures:** flat colour or a 256×256 gradient atlas. No realistic textures.
- **Hero, "Ronin":** a masked swordsman with a long teal scarf that trails during dashes, white gi, one oversized glowing blade. Animations: idle (breathing), dash-slash ×3 variants, chord slash (spin), hit, death, victory pose.
- **Enemies:** a rubbery cartoon-creature feel (not human), so slashing them reads as fun, not violent. They pop into confetti-like shards, with no blood.

### 4.1 Asset generation prompts (Tripo / Meshy / Blender reference)
- **Hero:** `stylized chibi masked samurai, long teal scarf, white gi, oversized glowing katana, low poly, flat colors, toon style, game-ready, T-pose`
- **Gremlin:** `small round cartoon gremlin creature, lime green, big eyes, stubby legs, low poly toon game asset`
- **Dasher:** `thin cartoon creature with long legs, orange, sprinter pose, low poly toon game asset`
- **Brute:** `big armored cartoon beast, purple skin, dark metal plates, low poly toon game asset`
- **Warden:** `tall hooded cartoon sorcerer, red robe with gold trim, glowing eyes, low poly toon boss`
- Rig with Mixamo (humanoids) or Tripo auto-rig, then export **glTF 2.0 (.glb)** to `assets/models/`.
- Check the licence of every generator/marketplace and record it in `CREDITS.md`.

### 4.2 Placeholder plan (hackathon)
Until the models are ready, use capsules and spheres with the toon shader and the palette colours. Kenney's CC0 "Mini Characters" or "Blocky Characters" packs work as stand-ins.

## 5. Shading & rendering (Godot 4, Forward+)
- **Toon shader** (`assets/shaders/toon.gdshader`): 3-band ramp lighting (shadow 0.35, mid 0.7, lit 1.0), rim light in the arena accent colour, flat colour albedo.
- **Outline:** an inverted-hull second material pass (`outline.gdshader`, grow 0.02–0.035 world units, colour `#0A0814`), or a screen-space depth/normal outline post-process if performance allows.
- **Floor:** `grid_floor.gdshader`. Procedural grid lines with emission, plus a **radial pulse** from the hero on each kill and a coloured ripple from the spawn edge.
- **Environment:** WorldEnvironment with Glow ON (HDR threshold 1.0, intensity 0.8, bloom 0.1), Tonemap ACES or Filmic, a slight fog to fade the far buildings, an SSAO light touch.
- **Lighting:** one directional moon light (cool blue) with soft shadows, plus 3–4 coloured OmniLights at the arena corners.
- **Colour grading:** two LUT/adjustment presets: "Night" (default) and "Crimson" (Overdrive/low-health), cross-faded over 0.4 s.

## 6. Camera
- Perspective camera, **55° pitch**, FOV 40, distance about 18 m. The whole arena is visible at tier 1.
- It follows the hero loosely (lerp 0.08) and stays centred because the hero stays in the middle.
- **Zoom drift:** zooms out 3% per tier to fit more enemies (max −20%).
- **Shake:** on hit taken (strong, 0.25 s), Brute/Warden kill (medium), normal kill (tiny, 0.06 s). Scaled by the accessibility slider.

## 7. VFX list
| Effect | Trigger | Description |
|---|---|---|
| Slash arc | each kill | mesh ribbon or Trail3D (GPUParticles3D with trail), cyan→white, 0.15 s |
| Impact starburst | each kill | additive sprite flash + 12 shard particles in the enemy colour |
| Hit-stop | each kill | `Engine.time_scale = 0.05` for 40 ms (scaled for combo length) |
| Dash afterimages | hero dash | 3 fading ghost copies of the hero mesh |
| Glyph pop | correct key | glyph scales 1.3→0, green particle puff |
| Fumble | wrong key | tag shakes, red flash, hero stumbles |
| Spawn telegraph | spawn | arena edge strip glows on that side 0.5 s before spawn |
| Overdrive aura | Overdrive active | hero emission ×3, red grade, slow-mo streaks |
| Warden finisher | Warden kill | full-circle red sweep ribbon, slow-mo 0.5 s, big shockwave |
| Life lost | contact | red vignette, chromatic aberration pulse, heart icon shatters |
| Milestone | streak 10/25/50/100 | text pop + radial burst behind the score |

## 8. UI style
- **Fonts:** `Chakra Petch` (headings, numbers) and `Inter` (small text). Both are SIL OFL, free to ship.
- **Shapes:** slanted parallelogram panels (8° skew), thin cyan borders, dark translucent backplates (`#0A0814` at 75%).
- **Combo tag:** a rounded dark pill with key-cap glyphs inside. Key caps are white with a dark letter, the active cap glows cyan, done caps turn green and shrink away.
- **Gamepad glyphs:** use a CC0 input prompt pack (e.g. Kenney "Input Prompts") and switch automatically by device.
- **Motion:** UI elements slide in with an overshoot ease (`Tween.TRANS_BACK`) and the score counter rolls digits.
- **Main menu:** the arena in the background with the camera slowly orbiting, the hero in idle, the title logo with a cyan glow.

## 9. Look-and-feel checklist (use when reviewing a build)
- [ ] Can I read every combo tag at max enemy count?
- [ ] Is the hero always the brightest, clearest object?
- [ ] Does each kill have a flash, a shake and a sound?
- [ ] Does a wrong key feel bad but not confusing?
- [ ] Does the red Overdrive grade look intense and still readable?
- [ ] Does it hold 60 FPS on a mid-range laptop with 8 enemies and full VFX?
