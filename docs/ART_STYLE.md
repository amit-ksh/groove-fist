# Art Style & Look-and-Feel — Groove Fist

## 1. Visual target in one sentence
> Phase 5 redesign: section 11 (painterly steampunk) is the current target and wins where it differs from sections 1–10. Section 10 records the retro pass it replaced.

**Stylized low-poly 3D characters fight across a charcoal tiled plaza framed by magenta city edges, with a bright ring under the hero and broad pink-white slash arcs, viewed from a high 3/4 top-down camera.**

## 2. Reference images
The user-provided Syncblade prototype gameplay video is the primary target for palette, camera, scale and combat feel. The still images below are supporting references only. **Don't copy characters, UI or branding.** Ignore any caption text burned into the frames.

### 2.1 City arena: overall mood and environment
![City arena](references/01_city_arena.jpg)
- **Take from it:** a night city backdrop around a plaza, bright saturated buildings (purple/magenta) with trees as edge dressing, dark tiled floor, a white circle under the hero, and many small enemies around them.
- **Our version:** a charcoal tiled plaza with heavy dark grout, a raised magenta edge, and pink-lit city shapes. Use the supplied video as the palette target, not the indigo/cyan colours in this earlier draft.

### 2.2 Top-down ring: camera and hero readability
![Timing ring top-down](references/02_timing_ring_topdown.jpg)
- **Take from it:** a high camera where the hero is small but always readable thanks to the ring under them, enemies approaching from the sides, mostly empty space so the action reads clearly.
- **Our version:** a clear pink-white ring under the hero; it remains the target indicator and points toward the enemy being typed for.

### 2.3 Impact burst: hit feedback
![Impact burst](references/03_impact_burst.jpg)
- **Take from it:** a bright starburst on contact, a curved slash streak, tiny debris particles.
- **Our version:** a broad pink-white slash arc, a yellow starburst, and shards with a red/green colour split; use camera shake (no hit-stop since Step 29: a kill never stops time).

### 2.4 Swarm around the ring: density
![Swarm ring](references/04_swarm_ring.jpg)
- **Take from it:** how many enemies can be on screen and still be readable. Small figures with dark drop shadows on a checker grid.
- **Our version:** max 8 enemies with dark bodies and strong ground shadows. Each enemy's attire takes the colour of the next key, while a row of coloured shape pips shows the sequence without keyboard letters.

### 2.5 Red mood: intensity state
![Red mood slash](references/05_red_mood_slash.jpg)
- **Take from it:** the whole scene tints red when things get intense, with giant sweeping slash ribbons.
- **Our version:** **Overdrive** and **low health (1 heart)** switch the arena lighting to a crimson grade. A full-circle sweep slash is used for the Warden kill and the Overdrive finisher.

### 2.6 Arena edge: boundaries and grid
![Arena edge grid](references/06_arena_edge_grid.jpg)
- **Take from it:** a raised magenta platform edge framing the playfield, a strong perspective grid.
- **Our version:** a raised magenta edge with dark trim. Its strips **pulse when an enemy spawns from that side** (gameplay telegraph).

## 3. Colour palette
| Role | Hex | Notes |
|---|---|---|
| Arena floor base | `#211B24` | dark charcoal tile surface |
| Tile grout | `#0B080D` | thick dark grid gaps, shader added in Step 8 |
| Arena edge / buildings | `#B83F88` / `#7A1D4B` | raised magenta plaza edge and city blocks |
| Accent lights | `#FF4FD8`, `#FFC14D` | pink signage and amber windows |
| Hero | `#F4F7FF` white, `#1FD1B2` teal scarf/blade | the hero is the brightest object |
| Enemy body | `#211920` | dark silhouette and drop shadow; enemy type is read by shape, not key colour |
| Direction keys | `#26E6FF`, `#FFE61A`, `#FF1AA6`, `#3366FF` | Up, Down, Left, Right, each paired with a distinct arrow mark |
| Action keys | `#FF0000`, `#1AFF1A`, `#A626FF`, `#FF8000` | A, B, C, D, each paired with a distinct geometric mark |
| Slash trail | `#FF83C8` → white core | broad pink arc with a bright white centre |
| Impact burst | `#FFCB6A` | warm yellow-white flash |
| Shards | `#FF1A4D` / `#4DFF88` | red and green split accent |
| Overdrive / danger grade | `#FF2A4D` tint | 40% screen grade |
| UI text | `#FFFFFF`, outline `#0A0814` | |
| Correct glyph | `#4DFF88` | |
| Wrong glyph | `#FF3B5C` | plus shake (not colour alone) |

Rule: **the hero and combo symbols must have the highest contrast on screen.** Enemy attire carries the active-key colour; the environment stays darker than all gameplay marks. Key identity uses colour and shape together.

## 4. Characters
- **Proportions:** chunky and slightly chibi (head = 1/4 of height). Big hands/feet and weapon, readable silhouettes at 80 px tall.
- **Poly budget:** hero ≤ 6k tris, enemies ≤ 2.5k, Warden ≤ 8k.
- **Textures:** flat colour or a 256×256 gradient atlas. No realistic textures.
- **Hero, "Ronin":** a masked swordsman with a long teal scarf that trails during dashes, white gi, one oversized glowing blade. Animations: idle (breathing), dash-slash ×3 variants, chord slash (spin), hit, death, victory pose.
- **Enemies:** a rubbery cartoon-creature feel (not human), so slashing them reads as fun, not violent. They pop into confetti-like shards, with no blood.

### 4.1 Asset generation prompts (Tripo / Meshy / Blender reference)
- **Hero:** `stylized chibi masked samurai, long teal scarf, white gi, oversized glowing katana, low poly, flat colors, toon style, game-ready, T-pose`
- **Gremlin:** `small round cartoon gremlin creature, dark body, big eyes, stubby legs, bright removable attire panels, low poly toon game asset`
- **Dasher:** `thin cartoon creature with long legs, sprinter pose, dark body, bright removable attire panels, low poly toon game asset`
- **Brute:** `big armored cartoon beast, dark armour plates with bright removable attire panels, low poly toon game asset`
- **Warden:** `tall hooded cartoon sorcerer, red robe with gold trim, glowing eyes, low poly toon boss`
- Rig with Mixamo (humanoids) or Tripo auto-rig, then export **glTF 2.0 (.glb)** to `assets/models/`.
- Check the licence of every generator/marketplace and record it in `CREDITS.md`.

### 4.2 Placeholder plan (hackathon)
Until the models are ready, use capsules and spheres with the toon shader and the palette colours. Kenney's CC0 "Mini Characters" or "Blocky Characters" packs work as stand-ins.

## 5. Shading & rendering (Godot 4, Forward+)
- **Toon shader** (`assets/shaders/toon.gdshader`): 3-band ramp lighting (shadow 0.35, mid 0.7, lit 1.0), rim light in the arena accent colour, flat colour albedo.
- **Outline:** an inverted-hull second material pass (`outline.gdshader`, grow 0.02–0.035 world units, colour `#0A0814`), or a screen-space depth/normal outline post-process if performance allows.
- **Floor:** `grid_floor.gdshader`. Charcoal tiles with thick dark grout, plus a **radial pulse** from the hero on each kill and a coloured ripple from the spawn edge.
- **Environment:** WorldEnvironment with Glow ON (HDR threshold 1.0, intensity 0.8, bloom 0.1), Tonemap ACES or Filmic, a slight fog to fade the far buildings, an SSAO light touch.
- **Lighting:** one soft directional light with readable shadows, plus 3–4 pink and amber OmniLights at the arena corners.
- **Colour grading:** two LUT/adjustment presets: "Night" (default) and "Crimson" (Overdrive/low-health), cross-faded over 0.4 s.

## 6. Camera
- Perspective camera, **55° pitch**, FOV 40, distance about 18 m. The whole arena is visible from the start.
- It follows the hero loosely (lerp 0.08) and stays centred because the hero stays in the middle.
- **Shake:** on hit taken (strong, 0.25 s), Brute/Warden kill (medium), normal kill (tiny, 0.06 s). Scaled by the accessibility slider.

## 7. VFX list
| Effect | Trigger | Description |
|---|---|---|
| Slash arc | each kill | mesh ribbon or Trail3D (GPUParticles3D with trail), pink→white, 0.15 s |
| Impact starburst | each kill | additive yellow-white flash + shards with a red/green colour split |
| Dash afterimages | hero dash | 3 fading ghost copies of the hero mesh |
| Glyph pop | correct key | symbol pip scales 1.3→0, green particle puff |
| Fumble | wrong key | tag shakes and blinks red twice (staying up even if the target moves on), hero whiffs a slash into empty air and blinks red twice |
| Enemy attack | enemy reaches the hero | it rears back and lunges into a hook (0.45 s, the blow lands at 0.2 s); the hero recoils |
| Spawn telegraph | spawn | arena edge strip glows on that side 0.5 s before spawn |
| Overdrive aura | Overdrive active | hero emission ×3, red grade, slow-mo streaks |
| Warden finisher | Warden kill | full-circle red sweep ribbon, slow-mo 0.5 s, big shockwave |
| Life lost | contact | red vignette, chromatic aberration pulse, heart icon shatters |
| Milestone | streak 10/25/50/100 | text pop + radial burst behind the score |

## 8. UI style
- **Fonts:** `Chakra Petch` (headings, numbers) and `Inter` (small text). Both are SIL OFL, free to ship.
- **Shapes:** slanted parallelogram panels (8° skew), thin magenta borders, dark translucent backplates (`#0A0814` at 75%).
- **Combo tag:** a row of coloured shape pips, never keyboard letters. Directions use arrows and actions use four geometric marks; chord pips are joined, Hold stretches its pip, and Mash shows a count badge. The HUD legend maps each symbol and colour to the active input labels. Completed pips dim and shrink away.
- **Gamepad glyphs:** use a CC0 input prompt pack (e.g. Kenney "Input Prompts") and switch automatically by device.
- **Motion:** UI elements slide in with an overshoot ease (`Tween.TRANS_BACK`) and the score counter rolls digits.
- **Main menu:** the arena in the background with the camera slowly orbiting, the hero in idle, the title logo with a restrained pink glow.

## 9. Look-and-feel checklist (use when reviewing a build)
- [ ] Can I read every combo tag at max enemy count?
- [ ] Is the hero always the brightest, clearest object?
- [ ] Does each kill have a flash, a shake and a sound?
- [ ] Does a wrong key feel bad but not confusing?
- [ ] Does the red Overdrive grade look intense and still readable?
- [ ] Does it hold 60 FPS on a mid-range laptop with 8 enemies and full VFX?

## 10. Retro direction (Phase 5, supersedes sections 1–8 where they differ)
**Target:** an early-90s arcade brawler. Think street-brawl racers and run-and-gun shooters of the 16-bit era, played through the same combo-typing loop. Use the era's techniques, never another game's characters, logos or art.

- **Pixels:** the 3D world renders at 1/n of the window, with n whole and at least 360 lines (720p → 2 px, 1080p → 3 px). 240 lines was tried and read as too coarse next to the reference video: the pixel pass is a light grain, not chunky blocks. It is drawn back as square pixels (`assets/shaders/retro_screen.gdshader`, `RetroScreen` autoload). No anti-aliasing; jaggies are part of the look.
- **Colour:** quantised per channel with a 4×4 Bayer dither (16 levels, 0.5 strength), a 16-bit console palette feel. Large flat areas should be mid-tones, not near-black: dark gradients dither into noise.
- **Textures:** small (16–64 px) hand-placed pixel textures, nearest-filtered, no mipmaps. Prefer a few clear colours per texture over noise.
- **Fonts (retired in Step 22):** one pixel font everywhere, Press Start 2P (SIL OFL) plus pad glyphs ○△□◇✕↺⇄ drawn on the same 8 px grid (`tools/fonts/build_font.py`), with 1 px of leading above and below. Every size renders as a whole multiple of 8 px.
- **Logo (retired in Step 22):** slanted chrome block capitals with a crimson extrusion, speed lines and a katana slash.
- **Arena:** a sunset street intersection. Asphalt roads cross at the hero's ring with zebra crossings, stop lines, a double yellow centre line and manholes (`street_floor.gdshader`, snapped to 8 texels per metre). Concrete-slab corners with kerbs, red and white hazard barriers on the 24 m playfield, storefront rows (brick, teal, sand), palm and street-lamp sprites, and a banded sunset sky with a striped sun above the rooftops. The roads run on past the barriers. Warm low sunlight from behind the camera keeps faces lit.
- **Camera:** pitch −32°, 30 m from a pivot 1.5 m south of centre, 50° FOV. The whole playfield, every spawn lane and the sky strip fit, with the south barrier clear of the bottom HUD.
- **UI:** stays at native resolution above the pixel pass, so text and tags stay sharp. Panels are flat with hard 2 px borders and no rounded corners or soft shadows.

## 11. Painterly steampunk (from Step 22; the arena is superseded by section 12)
**Target:** a hand-painted steampunk city in the spirit of modern painterly animation: warm golden light against cool teal shadow, brass and patina copper, glowing arcane crystals, and clean, elegant UI. All designs are original; never use another work's characters, logos, symbols or likenesses, even when a reference image shows them.

- **No screen filters.** The world renders cleanly (native up to 720 lines, bilinear upscale above that). The painted feel comes from textures and shading, so combo glyphs and UI never blur or pixelate.
- **Textures** (`tools/textures/build_textures.py`): painted from code with tileable colour fields and soft directional brush strokes. Cobbled roads, sandstone flagstones, plain painted walls (limestone, brick, teal plaster), wood planks, striped red and teal canvas, foliage, patina, slate and terracotta roof tiles, and a golden-hour sky with spires and airships. (The painted storefront, rail, lamp and crate sprites of Steps 22–27 were retired in Step 28 for real models.) Linear filtering with mipmaps.
- **Floor** (`plaza_floor.gdshader`): cobbled crossroads, flagstone corners behind stone kerbs, and brass inlays (a double ring around the hero, lines down each road, round grates) that catch the light. Each corner block carries a brass-ringed stone rosette; glossy rain puddles sit in the cobbles (value noise, no texture), and each crystal lamp throws a soft teal pool (`lamp_pools`). Ripples glow soft teal (spawn) and gold (kill).
- **Street set** (`tools/models/build_environment.py`, from Step 28): modelled, bevelled buildings in three styles (limestone with a balcony, brick with a hanging sign, teal plaster with a water tank), each with a recessed shopfront and glowing window, striped awning, sills and lintels, string course and cornice, a slate, terracotta or patina mansard with dormers, roof lights, ridge and chimneys, and a copper downpipe. Street furniture: iron railings with brass caps, crystal lamp posts, crates and barrels, market stalls, benches and trees. Models carry material names only; `StreetMaterials` paints them with world-space triplanar textures (plain painted walls, wood, striped canvas, foliage, three roof tiles), so they need no UVs and match the floor's texel density. Buildings and railings cast no shadows, so nothing darkens the play area.
- **Characters** (`toon.gdshader`): three light levels whose edges are broken by object-space brush strokes, warm light against blue-violet shadow, a faint stroke variation in the colour, and a dark ink outline. Light colour is still ignored, so key colours stay true.
- **Light:** a warm low key light from behind the camera, cool teal ambient. No fog (it barely shows from the top-down camera and cost about 1 ms at 1080p) and no bloom: bright windows and crystals carry the glow at a third of the GPU cost.
- **Fonts:** Groove Display (Cinzel Bold, engraved capitals, gold) for titles of 28 px and up, and Groove Sans (Alegreya Sans Bold with bold vector pad glyphs ↑↓←→○△□◇✕↺⇄♥▶ and tabular lining figures) for everything else (`tools/fonts/build_font.py`).
- **Animation:** every character's animation steps "on twos" (poses held for 1/12 s), the stepped motion of painted feature animation; a new action (a strike, a hit) still starts on the frame it is triggered. Gameplay motion (walking in, the lunge) stays smooth.
- **Effects:** the slash is a painted smear: a teal ribbon with a warm core whose edges are broken by brush strokes, a gold burst at the impact and gold and teal shards. A kill of 4 or more glyphs or a multi-phase enemy adds an 80 ms warm impact frame, which Reduce flashes turns off.
- **Logo** (`tools/logo/build_logo.py`, original): the hero's brass beat ring with its eight lane notches around a teal crystal, crossed by a katana, above RONIN RUMBLE in the gold display serif with a dark outline and soft shadow, and the tagline TYPE. STRIKE. SURVIVE. between brass rules (it read STRIKE ON THE BEAT during the reverted rhythm step). It borrows no other title's lettering or emblem.
- **Title screen:** the painted crossroads behind a soft vignette, the logo large and centred, and a pulsing PRESS ANY KEY. Any key, pad button or click eases the logo up and reveals the menu; returning from a run skips the title.
- **UI:** parchment text, a gold accent and focus, deep-teal panels with brass borders and small corner radii (`UiStyle`); the HUD and Game Over use the same palette, with the display serif for titles, the run clock and banners.

## 12. Retro arcade disco (current arena, from Step 32)
**Target (user decision):** a disco club mixed with an arcade, at night: a light-up dance floor, a mirror ball, sweeping coloured spots, neon, a DJ booth, a bar and a row of arcade cabinets. Original designs only. Characters and effects keep section 11's painted style; the branding, fonts and UI follow section 13 from Step 33.

- **Floor** (`disco_floor.gdshader`): 1.5 m frosted-glass tiles in chrome grout. About one tile in five lights per deal (pink, cyan, purple or gold, re-dealt 2.33 times a second, the run music's 140 BPM, not synced to the audio), plus a slow diagonal wave; each lit tile glows brightest at its centre. Tiles stay dim inside the hero's gold double ring, so the fighters always read first. Mirror-ball flecks (soft white dots in polar cells) wheel slowly round the floor. Spawn and kill ripples still glow across it.
- **Carpet** (`club_carpet.gdshader`): deep navy round the floor with sparse neon confetti (rings, triangles, squiggles) glowing faintly, like an arcade carpet under blacklight. It ends at the club walls; beyond is the dark background.
- **Club set** (`tools/models/build_club.py`): bevelled, material-named models painted by `ClubMaterials`. Walls of dark lacquered panels between chrome pilasters with neon diamonds, skirting and cornice strips (pink and cyan); a DJ stage with two decks, a mixer and a lit grid front, flanked by speaker stacks; arcade cabinets in vinyl with glowing marquees and animated screens (`arcade_screen.gdshader`: an original attract loop, offset per cabinet); a bar with a wood top, chrome ribs, a neon kick strip and glowing bottles on mirrored shelves, with red vinyl stools; curved red lounge booths round glowing tables; a faceted mirror ball; a chrome-and-neon lip round the floor. The DISCO, ARCADE and BAR signs are set flat into the carpet in neon, because the high camera sees the north wall only up to about 3 m.
- **Light:** dim violet key light (shadows for the fighters only; walls cast none), violet ambient, four coloured spotlights sweeping the floor on Lissajous paths, and coloured fill lights at the stage, the arcade and the bar. The toon shader ignores light colour, so key colours stay true under the spots. No bloom: it cost 3.2 ms at 1080p (51 to 62 FPS with 8 enemies); bright unshaded neon reads without it.
- **Crimson grade** (Overdrive, one life) recolours the club's key light, ambient and background as before.
- **Crowd** (Step 35, `Crowd`): 27 clubbers built like the fighters but without outlines or shadows: an afro with hoop earrings, slicked hair with an open collar and a gold chain, a backwards cap with track pants. They dance on the beat (bounce, arms up, sway, the disco point) or play the cabinets, always outside the fight area. Tops are softer party colours (white, wine, teal, mustard, lilac, denim, coral, black), never the enemies' pure key colours.

## 13. Groove Fist branding and club UI (from Step 33)
**Target (user decision):** the game is renamed **Groove Fist**; the logo, the first screen, the menus and the HUD must look like they belong in the disco club instead of a generic panel set. Original designs only.

- **Logo** (`tools/logo/build_logo.py`, original): a faceted mirror ball with a red boxing glove punching out of its right side, trailing speed lines, with four sparkles; GROOVE FIST in Groove Display with a sunset-chrome fill (yellow to orange, a white horizon line, then hot pink to violet), a white top rim, a deep violet 3D extrude, a dark outline and a cyan neon glow; the tagline TYPE. PUNCH. GROOVE. spaced out in Groove Sans between pink rules with sparkles. `icon.svg` repeats the ball and glove.
- **Fonts:** Groove Display (Shrikhand, a fat 70s italic, SIL OFL) for the logo, titles, buttons, the score, the clock and banners; Groove Sans (Alegreya Sans Bold with the pad glyphs) for body text, key names, the legend and the tags.
- **Palette** (`UiStyle`): white-pink text, lavender muted text, sunset gold titles and score, hot pink for selection and lives, cyan for tubing, the clock and Overdrive, on deep violet.
- **Panels:** deep violet glass framed by a cyan neon tube (3 px border with a soft cyan glow), rounded 18 px.
- **Buttons:** neon-sign pills in Groove Display. At rest a dim violet tube with lavender text; hovered or keyboard-focused the sign lights hot pink with white text and a pink glow. Key names in the Controls panel stay upright in Groove Sans.
- **Text glow:** titles and HUD figures carry a soft halo in their own colour (a translucent outline), like neon bleeding into the dark.
- **Switches and fields:** drawn pill switches (pink with the knob right when on, violet when off); text boxes are dark wells with a violet tube that lights pink while typing.
- **Title screen:** the logo over the live club, PRESS ANY KEY in cyan pulsing below; the menu offers only PLAY, SETTINGS, LEADERBOARD and QUIT.
- **HUD:** a soft dark fade behind the top edge; lives as pink hearts top left; the score large in gold Groove Display top right with the streak in cyan under it; the clock in cyan over a pink speed bar; Overdrive charges cyan, pulses gold when full and drains pink while active.
- **Chords on tags:** the keys of one chord are joined by a full-size white "+" and spaced wider than separate presses, so "press together" reads at a glance.
