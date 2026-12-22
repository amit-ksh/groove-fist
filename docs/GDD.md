# Game Design Document - Ronin Rumble

## 1. Overview
- **Genre:** endless arena action / combo-typing / high-score chaser
- **Platform:** Windows PC first (keyboard, gamepad, arcade stick). Linux/Steam Deck later.
- **Engine:** Godot 4.3+ (.NET build, C#)
- **Session length:** 2–10 minutes per run
- **Setting:** a retro arcade disco club at night: the hero holds the light-up dance floor while the gang pours in past the DJ booth, the bar and the row of arcade cabinets (ART_STYLE section 12).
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
   ├─ wrong key           → that combo resets to its start (tag blinks red twice), hero whiffs and blinks red,
   │                         streak resets to x1, "fumble" SFX
   └─ enemy reaches hero  → it stops and swings (0.2 s wind-up, still killable), the blow lands: lose 1 life,
                             hero recoils, short invulnerability (1.0 s); the enemy leaves after its follow-through
Each kill → its replacement walks in moments later; as the run clock climbs → longer/new combos, faster enemies, more at once, up to a ceiling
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

- **The hero never walks.** The hero stands in the centre of the arena. Directions are combo inputs only (Direction tap, sequences), not movement. On a kill, the hero lunges up to 2.5 m toward the enemy, slashes, and snaps back to the centre within 0.15 s. Nothing in the kill holds the player up: no hit-stop, no input lock, the next key counts at once.
- **Keyboard bindings use physical key positions** (`physical_keycode` in Godot), not printed characters. The four action keys are always the four keys right of the home row (US `J K L ;`), whatever the layout: on AZERTY that is `J K L M`, and on German QWERTZ it is `J K L Ö`. The HUD legend maps each symbol and colour to the real key label for the user's layout via `DisplayServer.KeyboardGetLabelFromPhysical()`.
- All bindings are remappable in Settings (Godot InputMap, saved to `user://settings.json`).
- Enemy tags use stable symbols, not keyboard letters. The HUD legend shows keyboard labels or the active device's button labels.

### 4.2 Input rules
- **Chord window:** keys pressed within **60 ms** of each other count as one chord. Every key reaches the game the instant it is pressed (no batching delay); the combo matcher times the chord itself.
- **Sequence:** keys must come in order. Between keys there is no time limit, but the enemy keeps walking.
- **Hold:** the key's pip stretches to indicate a hold. Release early and it fails (counts as a wrong key).
- **Mash:** N presses of the same key. The `×N` badge ticks down with each press.
- **No input is lost:** a key typed right after a finishing key goes straight to the next enemy, however fast the player types.
- **Keyboard ghosting:** keyboard chords use at most **2 keys** (cheap keyboards drop 3+ keys). Gamepad and stick may use 3.

## 5. Targeting
- **Auto-target (default):** you type for the **closest** enemy. Its tag gets a bright outline and the others dim.
- When you press the first correct key of any visible enemy's combo, that enemy becomes the target (smart targeting) if the current target's first key doesn't match. Once you've started typing a combo, the target is locked until you finish or fail.
- **Lock-on (Tab):** cycles targets clockwise. Useful when two enemies share a first key.
- The targeted enemy slows down to 85% speed (a small mercy that rewards commitment).

## 6. Combo types
Each type has a **cost** used by the ComboGenerator (see section 8).

| Type | Example tag | How to clear | Cost | Unlocks at |
|---|---|---|---|---|
| Tap | `○` | press the mapped key | 1 | 0:00 |
| Direction tap | `←` | press Left | 1 | 0:00 |
| Sequence | `← ○ △` | press in order | 1 per key | 0:00 (2 keys), grows |
| Chord | `[○+△]` | press together (≤60 ms) | 2 | 0:40 |
| Hold | `□ ━` | hold the mapped key ~0.6 s | 2 | 1:30 |
| Mash | `◇ ×5` | press the mapped key five times | 2 | 2:30 |
| Reverse | reversed pip row + red border | enter the displayed marks in order | +2 | 3:40 |
| Mirror | pip row with ⇄ marker | left↔right, A↔D and B↔C swapped | +3 | 5:00 |
| Decoy | grey enemy, `✕` mark | do NOT attack. It walks through you harmlessly after 4 s | 2 | 5:00 |
| Mixed | `← ○ △` | combination of the above | sum | 5:00+ |

**Readability rules for tags**
- Directions use `↑ ↓ ← →`; actions A/B/C/D use `○ △ □ ◇`. The HUD legend maps every mark and colour to the current input labels.
- Show a row of marks for every phase, with no more than 6 key pips in any one phase. Separate phases with a larger gap.
- A chord shows both coloured pips joined by `+`; Hold stretches its pip, and Mash adds a `×N` count badge.
- Completed pips dim and shrink, the current pip brightens, and a wrong key flashes the row red and shakes it. Shape and colour both identify a key.
- Reverse tags have a red border and a ↺ icon, and mirror tags have a purple border and a ⇄ icon. Never rely on colour alone (colour-blind safety).

**Only the target shows a tag (up to 8 enemies on screen)**
- Only the **targeted** enemy shows its combo tag, at 1.6× scale above its head. Every other enemy shows no tag: its attire colour names its first key (a two-colour jacket is a chord), so the player picks the next victim by colour or with Tab. Tags therefore never overlap.
- Until the current target's combo is started (or locked with Tab), pressing the first key of another enemy switches the target to it, and its tag appears.
- The tag is clamped inside the screen with a 24 px margin, so an enemy entering from an edge is never unreadable; a clamped tag draws a thin leader line back to its enemy.

## 7. Enemies
| Enemy | Look | Speed | Behaviour | From |
|---|---|---|---|---|
| **Gremlin** (Punk) | street punk with a black mohawk, two-tone jacket in the key colours, jeans and boots | 1.0× | walks straight in | 0:00 |
| **Dasher** (Runner) | tall, lean sprinter in a two-tone tracksuit top, white headband and sneakers | 1.6× | pauses at 60% distance, then dashes | 0:40 |
| **Brute** (Bruiser) | huge bald biker in a key-coloured jacket under a riveted vest, shoulder guards and helmet (the armour) | 0.6× | two-phase combo (armour, then body) | 1:30 |
| **Splitter** (Twins) | two small siblings shoulder to shoulder, one in each key colour | 0.9× | on death splits into 2 Gremlins with 1-key tags | 2:30 |
| **Decoy Ghost** (Phantom) | translucent hooded ninja, only the eyes solid | 0.8× | must be ignored | 5:00 |
| **Warden** (mini-boss) | the gang boss: long crimson coat with gold trim, red visor, cane, key-coloured mantles | 0.4× | walks in every 3 minutes as an extra enemy, 3–4 phase combo, summons Gremlins | 3:00, 6:00, 9:00… |

- Enemies spawn at the arena edge from **8 directions** (N, NE, E…). No two enemies on the floor share a pattern: a new combo never starts any of its phases with a key that starts a phase still to come on another enemy (a Brute's or Warden's later phases count too), so a first key always picks exactly one target. Only when all eight keys are taken does a fallback repeat one.
- **Reaching the hero:** an enemy that gets within 0.95 m stops and swings. The 0.2 s wind-up is a last chance: finishing its combo then still kills it. A Splitter's twins swing together; the Decoy Ghost never attacks and walks through. Taking a life knocks the other enemies back, which also cancels their wind-ups.
- **Approach time** = time from spawn to contact: 6.0 s at the start, falling smoothly to 3.4 s at the ceiling.
- **Kill-driven spawning:** the dance floor holds a set **population**. Every enemy that falls (killed or reaching the hero) is replaced after the **respawn delay**, so the faster the player kills, the faster enemies come. Replacements are staggered at least 0.3 s apart and each gets a 0.5 s edge warning (visual only: no spawn sound).

## 8. Difficulty system

### 8.1 Difficulty curve (no waves)
- There are **no waves**. Difficulty rises smoothly with the run clock: budgets, respawn delay, approach time and modifier chance are interpolated between stages; population, combo kinds and enemy types step up when a stage is reached. A banner ("CHORDS INCOMING") and one slow "teacher" enemy introduce each new combo kind (teach, then test).
- The last stage is the **ceiling**, at 10:00. Past it nothing gets harder. It is set at the edge of human typing speed: surviving there takes about 5 enemies × ~5 inputs every 3.4 s, roughly 7–8 correct inputs a second while reading and switching targets. Experts can hold it for a while, nobody holds it forever.
- The HUD shows the run clock and a speed bar that fills toward the ceiling, reading MAX once it is reached.
- Stages live in `data/difficulty_config.tres` (not hard-coded):

| At | Budget/enemy | Population | Respawn delay | Approach | New |
|---|---|---|---|---|---|
| 0:00 | 1–2 | 2 | 1.0 s | 6.0 s | tap, direction, 2-key seq |
| 0:40 | 2–3 | 2 | 0.9 s | 5.6 s | chord, Dasher |
| 1:30 | 2.5–4 | 3 | 0.8 s | 5.2 s | hold, Brute |
| 2:30 | 3–4.5 | 3 | 0.7 s | 4.8 s | mash, Splitter |
| 3:40 | 3.5–5 | 4 | 0.6 s | 4.4 s | reverse (15%) |
| 5:00 | 4–5.5 | 4 | 0.5 s | 4.0 s | mirror, decoy, Ghost (20%) |
| 7:00 | 4–6 | 5 | 0.4 s | 3.7 s | modifiers 25% |
| 10:00 | 4.5–6 | 5 | 0.35 s | 3.4 s | **ceiling**, modifiers 30% |

### 8.2 ComboGenerator
1. Get `budget` from the current difficulty (random within range).
2. While budget > 0, pick an **unlocked** element weighted toward the newest unlocked type (40%) and the others (60%), and subtract its cost.
3. Apply a modifier (reverse/mirror) with probability `modifierChance` (15% from 3:40, rising to 30% at the ceiling).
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
- **Practice:** pick how far into a run to drill (0–10 minutes); the difficulty holds there, no score saved. Good for onboarding.
- **Zen (stretch):** no lives, the timer ends at 3 minutes, pure score attack.

## 11. Player progression (meta, light)
High score is the main goal, and meta progression is cosmetic only so leaderboard runs stay fair:
- **Blade trails** (colour/shape) unlock at score milestones: 25k, 100k, 250k, 500k.
- **Hero skins** unlock on surviving 5, 8 and 10 minutes.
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
- **Top-centre:** the run clock with a thin speed bar that fills toward the ceiling (MAX at 10:00).
- **Bottom-centre:** Overdrive bar (glows and pulses when full, with a "SPACE" glyph).
- **Over enemies:** coloured symbol-pip rows (world-space, billboarded, always on top, minimum 28 px tall marks).
- **Under the hero:** a target ring that points toward the current target.
- **Bottom edge:** a compact legend maps the eight coloured symbols to the current keyboard or gamepad labels.

### 12.2 Game Over screen
Shows final score (counts up), best streak, accuracy %, combos cleared by type, time survived, and "NEW HIGH SCORE!" if it applies. Name entry is 3–10 characters. Retry is instant with **R / A button** (under 1 s back into the game).

## 13. Onboarding (first run)
1. A 30-second interactive tutorial before the first run: one Gremlin with `J`, then `← J`, then `[J+K]`. Text explains each.
2. A hint for target switching appears the first time two enemies overlap.
3. Each new combo type is introduced by its banner, plus one slow "teacher" enemy.

## 14. Accessibility
- Remappable controls, glyph sizes S/M/L, high-contrast tags, colour-blind-safe markers (icons, not just colours).
- Screen shake slider (0–100%), flash reduction toggle.
- "Assist mode": approach time +30%, which marks scores as "Assisted" on the leaderboard.

## 15. Success metrics (for playtests)
- A new player survives 1:30 (holds and Brutes) within 3 runs.
- The median run lasts 3–5 minutes.
- More than 70% of players press Retry at least once after their first Game Over.
- Experienced players report that deaths feel "my fault", not "unfair".

## 16. Out of scope (for now)
Story campaign, online multiplayer, user-made music import, mobile.
