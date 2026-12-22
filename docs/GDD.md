# Game Design Document — Ronin Rumble

## 1. Overview
- **Genre:** endless arena action / combo-typing / high-score chaser
- **Platform:** Windows PC first (keyboard, gamepad, arcade stick). Linux/Steam Deck later.
- **Engine:** Godot 4.3+ (.NET build, C#)
- **Session length:** 2–10 minutes per run
- **Player fantasy:** "I'm a blade master whose fingers move faster than the swarm."
- **Core promise:** easy to start (tap one key), very hard to master (chords, reversals, decoys at speed). Every run ends in a score you want to beat.

## 2. Pillars
1. **Readable chaos.** The screen gets busy, but every combo tag is always legible.
2. **Flex your fingers.** Difficulty comes from input complexity and speed, never from unfair hits.
3. **Every mistake costs, every clean streak pays.** Score rewards consistency far more than survival.
4. **Juice on every hit.** Each correct key gives feedback, and each kill feels like a slash.

## 3. Core loop
```
Spawn enemy with combo tag → enemy walks toward hero → player targets it and types combo
   ├─ correct & complete → hero dashes + slashes → enemy dies → score × streak → streak +1
   ├─ wrong key           → combo progress resets, streak resets to x1, "fumble" SFX
   └─ enemy reaches hero  → lose 1 life, enemy explodes, short invulnerability (1.0 s)
Every 45 s → Wave +1 → longer/new combo types, faster enemies, more at once
0 lives → Game Over → score, stats, leaderboard → "Retry" (one key, instant)
```

## 4. Controls

### 4.1 Default bindings
| Action | Keyboard | Gamepad | Arcade stick |
|---|---|---|---|
| Direction Up / Down / Left / Right | W A S D (or arrows) | D-pad / left stick | Stick |
| Action A / B / C / D | J / K / L / ; | X / A / B / Y (Square/Cross/Circle/Triangle) | 4 face buttons |
| Lock-on next target | Tab | RB | Button 5 |
| Overdrive | Space | LB | Button 6 |
| Pause | Esc | Start | Start |
| Retry (Game Over screen only) | R | A (Cross) | Button 1 |

- **The hero never walks.** The hero stands in the centre of the arena. Directions are combo inputs only (Direction tap, sequences), not movement. On a kill, the hero dashes to the enemy, slashes, and snaps back to the centre within 0.25 s.
- **Keyboard bindings use physical key positions** (`physical_keycode` in Godot), not printed characters. The four action keys are always the four keys right of the home row (US `J K L ;`), whatever the layout: on AZERTY that is `J K L M`, and on German QWERTZ it is `J K L Ö`. The HUD legend maps each symbol and colour to the real key label for the user's layout via `DisplayServer.KeyboardGetLabelFromPhysical()`.
- All bindings are remappable in Settings (Godot InputMap, saved to `user://settings.json`).
- Enemy tags use stable symbols, not keyboard letters. The HUD legend shows keyboard labels or the active device's button labels.

### 4.2 Input rules
- **Chord window:** keys pressed within **60 ms** of each other count as one chord.
- **Sequence:** keys must come in order. Between keys there is no time limit, but the enemy keeps walking.
- **Hold:** the key's pip stretches to indicate a hold. Release early and it fails (counts as a wrong key).
- **Mash:** N presses of the same key. The `×N` badge ticks down with each press.
- **Input buffer:** inputs are stored for 100 ms so a fast key press during a slash animation isn't lost.
- **Keyboard ghosting:** keyboard chords use at most **2 keys** (cheap keyboards drop 3+ keys). Gamepad and stick may use 3.

## 5. Targeting
- **Auto-target (default):** you type for the **closest** enemy. Its tag gets a bright outline and the others dim.
- When you press the first correct key of any visible enemy's combo, that enemy becomes the target (smart targeting) if the current target's first key doesn't match. Once you've started typing a combo, the target is locked until you finish or fail.
- **Lock-on (Tab):** cycles targets clockwise. Useful when two enemies share a first key.
- The targeted enemy slows down to 85% speed (a small mercy that rewards commitment).

## 6. Combo types
Each type has a **cost** used by the ComboGenerator (see section 8).

| Type | Example tag | How to clear | Cost | Unlocks at wave |
|---|---|---|---|---|
| Tap | `○` | press the mapped key | 1 | 1 |
| Direction tap | `←` | press Left | 1 | 1 |
| Sequence | `← ○ △` | press in order | 1 per key | 1 (2 keys), grows |
| Chord | `[○+△]` | press together (≤60 ms) | 2 | 2 |
| Hold | `□ ━` | hold the mapped key ~0.6 s | 2 | 3 |
| Mash | `◇ ×5` | press the mapped key five times | 2 | 4 |
| Reverse | reversed pip row + red border | enter the displayed marks in order | +2 | 5 |
| Mirror | pip row with ⇄ marker | left↔right, A↔D and B↔C swapped | +3 | 6 |
| Decoy | grey enemy, `✕` mark | do NOT attack. It walks through you harmlessly after 4 s | 2 | 6 |
| Mixed | `← ○ △` | combination of the above | sum | 7+ |

**Readability rules for tags**
- Directions use `↑ ↓ ← →`; actions A/B/C/D use `○ △ □ ◇`. The HUD legend maps every mark and colour to the current input labels.
- Show a row of marks for every phase, with no more than 6 key pips in any one phase. Separate phases with a larger gap.
- A chord shows both coloured pips joined by `+`; Hold stretches its pip, and Mash adds a `×N` count badge.
- Completed pips dim and shrink, the current pip brightens, and a wrong key flashes the row red and shakes it. Shape and colour both identify a key.
- Reverse tags have a red border and a ↺ icon, and mirror tags have a purple border and a ⇄ icon. Never rely on colour alone (colour-blind safety).

**Tag layout with many enemies (up to 8 on screen)**
- Tags are placed in screen space every frame. Each tag starts above its enemy's head; a small layout pass then pushes overlapping tags apart vertically (at most 48 px from their anchor) and draws a thin leader line back to the enemy.
- The **targeted** tag is always drawn on top, at 1.2× scale, and never moves; the other tags move around it.
- Only the **4 closest** enemies show their full tag. The others show a compact tag with just the first glyph and a "+N" count, and expand once they are among the 4 closest.
- Tags are clamped inside the screen with a 24 px margin, so an enemy entering from an edge is never unreadable.

## 7. Enemies
| Enemy | Look | Speed | Behaviour | Waves |
|---|---|---|---|---|
| **Gremlin** (Punk) | street punk with a black mohawk, two-tone jacket in the key colours, jeans and boots | 1.0× | walks straight in | 1+ |
| **Dasher** (Runner) | tall, lean sprinter in a two-tone tracksuit top, white headband and sneakers | 1.6× | pauses at 60% distance, then dashes | 2+ |
| **Brute** (Bruiser) | huge bald biker in a key-coloured jacket under a riveted vest, shoulder guards and helmet (the armour) | 0.6× | two-phase combo (armour, then body) | 3+ |
| **Splitter** (Twins) | two small siblings shoulder to shoulder, one in each key colour | 0.9× | on death splits into 2 Gremlins with 1-key tags | 4+ |
| **Decoy Ghost** (Phantom) | translucent hooded ninja, only the eyes solid | 0.8× | must be ignored | 6+ |
| **Warden** (mini-boss) | the gang boss: long crimson coat with gold trim, red visor, cane, key-coloured mantles | 0.4× | appears every 5th wave, 3–4 phase combo, summons Gremlins | 5, 10, 15… |

- Enemies spawn at the arena edge from **8 directions** (N, NE, E…). The spawner never spawns two enemies with an identical first key at the same time (unless wave ≥ 8).
- **Approach time** = time from spawn to contact. Wave 1: 6.0 s. Each wave: −0.35 s. Floor: 2.2 s.

## 8. Difficulty system

### 8.1 Waves
- A new wave every **45 s** of survival. A banner shows "WAVE 4 — CHORDS INCOMING" and introduces any new mechanic with a single slow enemy first (teach, then test).
- Wave parameters live in `data/difficulty_config.tres` (not hard-coded):

| Wave | Budget/enemy | Max on screen | Spawn interval | New |
|---|---|---|---|---|
| 1 | 1–2 | 1 | 2.5 s | tap, direction, 2-key seq |
| 2 | 2–3 | 2 | 2.2 s | chord, Dasher |
| 3 | 3–4 | 3 | 2.0 s | hold, Brute |
| 4 | 4–5 | 3 | 1.8 s | mash, Splitter |
| 5 | 5–6 | 4 | 1.6 s | reverse, Warden |
| 6 | 6–7 | 4 | 1.5 s | mirror, decoy |
| 7+ | +0.75/wave | +1 per 2 waves (max 8) | −0.08 s/wave (min 0.6 s) | mixed combos |

### 8.2 ComboGenerator
1. Get `budget` for the current wave (random within range).
2. While budget > 0, pick an **unlocked** element weighted toward the newest unlocked type (40%) and the others (60%), and subtract its cost.
3. Apply a modifier (reverse/mirror) with probability `modifierChance` (wave 5: 15%, rising 5% per wave, max 40%).
4. Validate: max 6 glyphs per phase, no keyboard chord > 2 keys, no impossible holds right after a mash on the same key.
5. Use a **seeded RNG** (`RandomNumberGenerator.Seed`) so runs can be replayed and the daily challenge works.

### 8.3 Dynamic assist (optional, off by default)
If the player loses 2 lives within 20 s, the next 3 enemies get budget −1. It is a Settings toggle ("Assist mode", default **off**). When it is on, the run is tagged "Assisted" on the Game Over screen and is **not** saved to the top-10 leaderboard. It is never available in Daily Seed.

## 9. Scoring

### 9.1 Formula
```
killScore = baseValue × glyphCount × streakMultiplier × speedBonus × overdriveMultiplier
baseValue = 100
streakMultiplier = min(1.0 + 0.1 × cleanKills, 5.0)    // resets to 1.0 on any wrong key or life lost
speedBonus = 1.5 if killed within first 40% of approach time, 1.25 within 70%, else 1.0
overdriveMultiplier = 2.0 during Overdrive, else 1.0
```
- **Wave clear bonus:** reaching a new wave gives `wave × 1,000`.
- **No-hit wave bonus:** a whole wave without losing a life gives +50% of the wave clear bonus.
- **Decoy restraint:** letting a decoy pass gives +250.

### 9.2 Streak and feedback
- The streak counter shows top right as **"×3.4"**, plus the number of kills.
- Milestones at 10 / 25 / 50 / 100 clean kills: a big text pop ("RAZOR!", "UNTOUCHABLE!", "BLADESTORM!", "GOD-HAND!"), a screen flash and a music sting.

### 9.3 Overdrive
- The meter fills +8% per clean kill, +15% for combos of 5+ glyphs.
- When full, press Space. For 8 s: time scales to 0.6×, the hero glows, all points ×2, and new tags only use already-mastered types.
- Overdrive does not stop the streak. A wrong key during Overdrive ends it immediately.

### 9.4 Lives
- 3 hearts at start, +1 every 50,000 points, max 5.
- When hit: 1.0 s of invulnerability, nearby enemies get knocked back 15%, and the screen flashes red with a chromatic aberration pulse.

## 10. Game modes
- **Endless (MVP):** the main mode described above. Local top-10 leaderboard.
- **Daily Seed (stretch):** everyone gets the same seed for the day. The first attempt of the day is the one that counts and is saved to the Daily leaderboard. Later attempts are allowed, but they are not saved.

> There is no separate "Ranked" mode. A run counts for the leaderboard when it is Endless or the first Daily Seed attempt, with Assist mode off.
- **Practice (stretch):** pick the wave and combo types, no score saved. Good for onboarding.
- **Zen (stretch):** no lives, the timer ends at 3 minutes, pure score attack.

## 11. Player progression (meta, light)
High score is the main goal, and meta progression is cosmetic only so leaderboard runs stay fair:
- **Blade trails** (colour/shape) unlock at score milestones: 25k, 100k, 250k, 500k.
- **Hero skins** unlock on reaching waves 8, 12 and 16.
- **Badges** for feats: "Never reversed wrong", "100 streak", "Killed a Warden with Overdrive".

## 12. Screen flow
```
Boot splash → Main Menu ─┬─ Play (Endless) → Countdown 3-2-1 → Run → Game Over → Retry / Menu
                         ├─ Daily Seed
                         ├─ Practice
                         ├─ Leaderboard
                         ├─ Settings (controls, audio, video, accessibility)
                         └─ Quit
Pause (Esc) → Resume / Restart / Settings / Quit to menu
```

### 12.1 HUD layout
- **Top-left:** hearts.
- **Top-right:** score (large), streak multiplier and kill count under it.
- **Top-centre:** wave number with a thin progress bar to the next wave.
- **Bottom-centre:** Overdrive bar (glows and pulses when full, with a "SPACE" glyph).
- **Over enemies:** coloured symbol-pip rows (world-space, billboarded, always on top, minimum 28 px tall marks).
- **Under the hero:** a target ring that points toward the current target.
- **Bottom edge:** a compact legend maps the eight coloured symbols to the current keyboard or gamepad labels.

### 12.2 Game Over screen
Shows final score (counts up), best streak, wave reached, accuracy %, combos cleared by type, time survived, and "NEW HIGH SCORE!" if it applies. Name entry is 3–10 characters. Retry is instant with **R / A button** (under 1 s back into the game).

## 13. Onboarding (first run)
1. A 30-second interactive tutorial at wave 0: one Gremlin with `J`, then `← J`, then `[J+K]`. Text explains each.
2. A hint for target switching appears the first time two enemies overlap.
3. Each new combo type is introduced by its banner, plus one slow "teacher" enemy.

## 14. Accessibility
- Remappable controls, glyph sizes S/M/L, high-contrast tags, colour-blind-safe markers (icons, not just colours).
- Screen shake slider (0–100%), flash reduction toggle.
- "Assist mode": approach time +30%, which marks scores as "Assisted" on the leaderboard.

## 15. Success metrics (for playtests)
- A new player reaches wave 3 within 3 runs.
- The median run lasts 3–5 minutes.
- More than 70% of players press Retry at least once after their first Game Over.
- Experienced players report that deaths feel "my fault", not "unfair".

## 16. Out of scope (for now)
Story campaign, online multiplayer, user-made music import, mobile.
