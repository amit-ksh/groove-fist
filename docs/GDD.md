# Game Design Document — Ronin Rumble

## 1. Overview
- **Genre:** endless arena rhythm brawler / high-score chaser
- **Platform:** Windows PC first (keyboard, gamepad, arcade stick). Linux/Steam Deck later.
- **Engine:** Godot 4.3+ (.NET build, C#)
- **Session length:** 2–10 minutes per run
- **Player fantasy:** "I'm a blade master standing in the eye of the storm, cutting down a whole gang in time with the beat."
- **Core promise:** easy to start (press the direction an enemy comes from, on the beat), hard to master (diagonals, off-beats, doubles, heavies and decoys at speed). Every run ends in a score you want to beat.

> **Redesign (Phase 5, Step 23):** combo typing is gone. Combat is rhythm-based: the game's own beat clock schedules every enemy's arrival. Nothing is derived from analysing a music track; the background music only runs at the clock's tempo.

## 2. Pillars
1. **Feel the beat.** Every enemy arrives exactly on a beat (or half-beat), and the ring around the hero pulses with it, so timing is always readable.
2. **Read the street.** Where an enemy comes from is the key you press. Its jacket colours say the same thing for anyone who reads colour faster than position.
3. **Every mistake costs, every clean streak pays.** Score rewards consistency far more than survival.
4. **Juice on every hit.** Each strike feels like a slash, and a Perfect feels better than a Good.

## 3. Core loop
```
Beat clock ticks → the chart schedules enemies to reach the ring on future beats → each walks in from one of 8 directions
   ├─ press its direction within the window → judged PERFECT / GREAT / GOOD → hero slashes → score × streak → streak +1
   ├─ press with nothing arriving there      → MISS: streak resets, "fumble" SFX
   └─ enemy passes the ring unstruck         → it strikes: lose 1 life, short invulnerability (1.0 s)
Every 45 s → Wave +1 → denser bars, shorter approaches, off-beats and doubles, new enemy types
0 lives → Game Over → score, stats, leaderboard → "Retry" (one key, instant)
```

## 4. Controls

### 4.1 Default bindings
| Action | Keyboard | Gamepad | Arcade stick |
|---|---|---|---|
| Strike north / south / west / east | W S A D (or arrows) | D-pad / left stick | Stick |
| Strike a diagonal | two directions together (W+D = north-east) | two D-pad directions / stick diagonal | stick diagonal |
| Overdrive | Space | LB | Button 6 |
| Pause | Esc | Start | Start |
| Retry (Game Over screen only) | R | A (Cross) | Button 1 |

- **The hero never walks.** The hero stands in the centre ring. On a hit the hero lunges to the ring edge, slashes, and returns within 0.25 s.
- Keyboard bindings use physical key positions (`physical_keycode`), so they work on any layout. The four directions and Overdrive are remappable in Settings.

### 4.2 Input rules
- **Diagonals:** two direction keys pressed within **60 ms** of each other count as one diagonal strike. Opposite keys together (up + down) are not a direction and count as a miss.
- **Timing:** each press is timed from when the key went down, not when the chord window closed, so the 60 ms chord window never makes a strike late.
- **Judgement windows** (game time, centred on the arrival beat): **Perfect** ±45 ms, **Great** ±90 ms, **Good** ±135 ms. Assist widens them by 35%.
- A press judges the enemy in that direction whose arrival is closest to the press. Nothing within the Good window means a **Miss**.

## 5. The beat and the ring
- The **beat clock** runs on game time, so Overdrive's slow motion slows the beat, the enemies and the windows together. It starts with the run and runs at the wave's tempo (128 BPM; 140 BPM from wave 7). Tempo changes are scheduled past every enemy already walking in, so nothing in flight leaves the grid.
- The brass **ring** around the hero pulses on every beat. Each of its 8 lanes glows in the lane's key colours as an enemy in that lane comes within 2 beats of arriving, brightest on the beat itself.
- An enemy walks a straight line from the arena edge to the ring at constant speed and touches the ring exactly on its arrival beat.

## 6. The chart
- The chart is generated a bar (4 beats) at a time from the run's seed. It places notes on beats and, from wave 3, on half-beats (`offbeatChance`); from wave 5 some beats carry two notes in different lanes (`doubleChance`).
- Lanes flow: the next lane is usually 1–3 steps round the circle from the last. A lane is never reused within one beat, and never by two enemies in flight at once.
- Diagonal lanes (two keys) appear from wave 2. A newly unlocked enemy type arrives alone in its own bar the first time (teach, then test).

## 7. Enemies
| Enemy | Look | Approach | Behaviour | Waves |
|---|---|---|---|---|
| **Gremlin** (Punk) | street punk with a black mohawk, two-tone jacket in the lane's key colours, jeans and boots | 1.0× | one hit | 1+ |
| **Dasher** (Runner) | tall, lean sprinter in a two-tone tracksuit top, white headband and sneakers | 1.6× faster | one hit; covers the street in a fraction of the beats, so it appears late | 2+ |
| **Brute** (Bruiser) | huge bald biker in a jacket under a riveted vest, shoulder guards and helmet | 0.6× | two hits: the first breaks the armour and knocks him back, and he returns 2 beats later in the same lane | 3+ |
| **Splitter** (Twins) | two small siblings shoulder to shoulder | 0.9× | when struck, splits into two Punks that arrive 2 beats later in the lanes either side | 4+ |
| **Decoy Ghost** (Phantom) | translucent hooded ninja, only the eyes solid | 0.8× | must NOT be struck; it passes through the ring harmlessly for +250. Striking it is a miss | 6+ |
| **Warden** (mini-boss) | the gang boss: long crimson coat with gold trim, red visor, cane | 0.4× | every 5th wave; 3–4 hits, stepping two lanes round the ring after each; summons Punks while walking | 5, 10, 15… |

- Enemies come from **8 directions** (N, NE, E, SE, S, SW, W, NW). A direction's jacket colours are its keys: north wears the ↑ colour, north-east wears ↑ and → halves.
- **Approach** is measured in beats: wave 1 walks in over 8 beats, shortening to 4 by wave 6 and 3 at the floor. Each type divides it by its approach multiplier.

## 8. Difficulty system

### 8.1 Waves
- A new wave every **45 s** of survival. A banner shows "WAVE 4 — TWINS" and names any new enemy type.
- Wave parameters live in `data/difficulty_config.tres` (not hard-coded):

| Wave | Tempo | Approach (beats) | Notes per bar | Off-beats | Doubles | New |
|---|---|---|---|---|---|---|
| 1 | 128 | 8 | 1.5 | 0% | 0% | Punk, straight lanes |
| 2 | 128 | 7 | 2 | 0% | 0% | diagonals, Runner |
| 3 | 128 | 6 | 2.5 | 15% | 0% | Bruiser |
| 4 | 128 | 5.5 | 3 | 20% | 0% | Twins |
| 5 | 128 | 5 | 3 | 25% | 10% | Warden |
| 6 | 128 | 4 | 3.5 | 30% | 15% | Phantom |
| 7+ | 140 | −0.25/wave (min 3) | +0.25/wave (max 6) | +5%/wave (max 50%) | +5%/wave (max 35%) | everything |

### 8.2 Assist (optional, off by default)
A Settings toggle ("Assist mode", default **off**): judgement windows +35% and two extra approach beats. When on, the run is tagged "Assisted" on the Game Over screen and is **not** saved to the leaderboard. It is never available in Daily Seed.

## 9. Scoring

### 9.1 Formula
```
hitScore = judgementValue × streakMultiplier × overdriveMultiplier
judgementValue = 300 Perfect, 200 Great, 100 Good
streakMultiplier = min(1.0 + 0.05 × streak, 4.0)     // streak resets on any miss, struck decoy or life lost
overdriveMultiplier = 2.0 during Overdrive, else 1.0
```
- Every hit scores, including the first hit on a Bruiser or Warden. A kill adds nothing extra.
- **Wave clear bonus:** reaching a new wave gives `wave × 1,000`, +50% if no life was lost that wave.
- **Decoy restraint:** letting a Phantom pass gives +250.

### 9.2 Streak and feedback
- The judgement pops above the hero (PERFECT gold, GREAT teal, GOOD white, MISS red). The streak shows top right as **"×2.3"** with the hit count.
- Milestones at 10 / 25 / 50 / 100 hits in a row: a big text pop, a screen flash and a music sting.

### 9.3 Overdrive
- The meter fills +6% per Perfect and +4% per Great or Good.
- When full, press Space. For 8 s: time scales to 0.6× (so does the beat), the hero glows, and all points ×2.
- A miss or a struck decoy ends Overdrive immediately. A life loss does not.

### 9.4 Lives
- 3 hearts at start, +1 every 50,000 points, max 5.
- When hit: 1.0 s of invulnerability and the screen flashes red.
## 10. Game modes
- **Endless (MVP):** the main mode described above. Local top-10 leaderboard.
- **Daily Seed (stretch):** everyone gets the same seed for the day. The first attempt of the day is the one that counts and is saved to the Daily leaderboard. Later attempts are allowed, but they are not saved.

> There is no separate "Ranked" mode. A run counts for the leaderboard when it is Endless or the first Daily Seed attempt, with Assist mode off.
- **Practice (stretch):** pick a wave and drill its tempo, density and enemy types; the wave never advances and no score is saved. Good for onboarding.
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
- **Under the hero:** the brass ring that pulses on every beat, with each lane lighting in its key colours as an enemy closes in (section 5).
- **Above the hero:** the judgement of the last strike (PERFECT, GREAT, GOOD or MISS).
- **Bottom edge:** a compact legend maps the eight coloured symbols to the current keyboard or gamepad labels.

### 12.2 Game Over screen
Shows final score (counts up), best streak, wave reached, accuracy %, Perfect / Great / Good counts, time survived, and "NEW HIGH SCORE!" if it applies. Name entry is 3–10 characters. Retry is instant with **R / A button** (under 1 s back into the game).

## 13. Onboarding (first run)
1. A short interactive tutorial at wave 0: one slow Punk from the north (press ↑ as it touches the ring, on the beat), one from the east (→), then one from the north-east (↑ and → together). A missed lesson repeats; no lives are lost.
2. The first time a diagonal enemy walks in, a hint names the two keys to press together.
3. Each new enemy type is introduced by its banner and arrives alone in its own bar first.

## 14. Accessibility
- Remappable controls; direction is always readable from position as well as jacket colour, so colour is never the only cue.
- Screen shake slider (0–100%), flash reduction toggle.
- "Assist mode": approach time +30%, which marks scores as "Assisted" on the leaderboard.

## 15. Success metrics (for playtests)
- A new player reaches wave 3 within 3 runs.
- The median run lasts 3–5 minutes.
- More than 70% of players press Retry at least once after their first Game Over.
- Experienced players report that deaths feel "my fault", not "unfair".

## 16. Out of scope (for now)
Story campaign, online multiplayer, user-made music import, mobile.
