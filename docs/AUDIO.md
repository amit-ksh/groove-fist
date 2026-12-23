# Audio Design — Groove Fist

The game uses its **own fixed soundtrack**, like a normal game. Gameplay is **not** synced to or generated from music. The music only reacts to game state through intensity layers.

## 1. Music direction
- **Genre (Step 36, user decision "give some disco vibes"):** a real disco groove with an arcade sparkle, for the retro arcade disco arena. Four-on-the-floor kick, snare and clap on 2 and 4, open hats on the off-beats and tambourine sixteenths; an octave-bouncing fingered synth bass; electric piano comping seventh and ninth chords; a detuned string section that pads, doubles the hook and runs up into each phrase; brass stabs; sixteenth-note funk guitar (muted scratches and chord strums); a brassy synth lead for the hook, with the chiptune arpeggio from Step 31 kept quietly on top. All material is original and synthesized from code.
- **History (Step 31):** the first club soundtrack was arcade chiptune over a disco beat, after an upbeat major-key arcade track the user supplied ("atlasaudio - arcade game", not shipped and not copied). Step 36 keeps its tempo, keys, chords and hook and replaces the chip instruments in the music with disco ones; the stingers stay chiptune.
- **Tempo and key:** run A 140 BPM in F major; run B 150 BPM, a step up in G major. Menu 112 BPM, game over 80 BPM in D minor. 4/4. Tracks loop seamlessly.
- **Mood:** happy and driving, getting busier (louder claps and tambourine, sixteenth hats, extra guitar pushes, a faster arp, the hook an octave up) as the run speeds up.

## 2. Track list
| ID | Use | Length | Structure |
|---|---|---|---|
| `mus_menu` | main menu, leaderboard | 34 s loop | relaxed disco: bass, electric piano, strings with a run every 4 bars, light kick, hats and claps |
| `mus_run_a` | in-game, until speed 70% (7:00) | 27 s loop (16 bars) | 3 stems (see section 3) |
| `mus_run_b` | in-game, from speed 70% (crossfade) | 26 s loop (16 bars) | 3 stems, faster, busier, a step higher |
| `mus_gameover` | game-over screen | 24 s loop | slow, wistful electric-piano arpeggios over strings in the relative minor |
| `stinger_unlock` | a new combo kind joins the run | 1.9 s | quick chip up-run into a held chord and kick |
| `stinger_milestone` | streak 10/25/50/100 | 1.4 s | two chip stabs, a "level up" |
| `stinger_newhighscore` | new high score | 3 s | two-octave chip fanfare and sparkle arps |
| `stinger_warden` | Warden appears | 2.8 s | low descending chip siren over heavy kicks |

**MVP:** `mus_menu`, `mus_run_a` (at least 2 stems), and `stinger_unlock`.

## 3. Adaptive layering (no music analysis)
In-game tracks are made of **stems that share the exact same length and tempo**:
1. **Base:** octave-bouncing disco bass, syncopated electric piano, a soft string bed, light hats (always playing)
2. **Drive:** the disco kit, funk guitar and the arcade arpeggio (fade in at speed 15%, 1:30)
3. **Peak:** the hook on the synth lead doubled by strings, with a harmony on its second pass, brass stabs and string runs (fade in at speed 35%, about 3:30, or during Overdrive)

Implementation: Godot 4.3 `AudioStreamSynchronized` plays all stems in sync, and `MusicDirector.cs` changes per-stem volume with tweens (0.8 s fade). Overdrive adds a low-pass on the **Music** bus (cutoff to 900 Hz) plus pitch 0.95 for a slow-mo feel. At 1 life, the Peak layer drops and a heartbeat SFX loop fades in.

**Royalty-free packs without stems:** use two versions of the track (calm and intense) and crossfade between them instead.

## 4. Getting the music - Option A: royalty-free assets
Good sources (always read the licence page of the *specific* track):
- **Pixabay Music:** free for commercial use, no attribution required (check the current Content License).
- **incompetech (Kevin MacLeod):** CC-BY 4.0, attribution required.
- **OpenGameArt.org:** filter by CC0 or CC-BY. Many have loops.
- **itch.io game asset packs:** search "synthwave music pack" or "cyberpunk music loop". Many are cheap or free with commercial rights.
- **Sonniss GDC bundles** (SFX): free, royalty-free, commercial use allowed.
- **Kenney.nl audio packs** (UI/impact SFX): CC0.
- **Freesound.org** (SFX): per-file licence (CC0 / CC-BY / CC-BY-NC). Avoid NC for a commercial game.

Rules:
- Record every file in `CREDITS.md`: title, author, source URL, licence, and any changes.
- Prefer tracks sold with stems or loop points, and edit loops in Audacity (free) if needed.

## 5. Getting the music - Option B: ElevenLabs generation
ElevenLabs provides **music generation (Eleven Music)** and **sound-effect generation**. Before shipping, confirm on the ElevenLabs site that your plan allows commercial use of generated output, and save a screenshot of the terms with the date in `docs/licenses/`.

### 5.1 Music prompts
Generate each stem idea as a full track first, then ask for stems or variations at the same BPM and key (or generate the "calm" and "intense" versions for crossfading).

- **mus_menu:** `Calm dark synthwave with Japanese koto plucks and soft taiko, 120 BPM, D minor, atmospheric pads, night city mood, seamless loop, instrumental, no vocals`
- **mus_run_a (base):** `Driving electro synthwave, 128 BPM, D minor, pulsing bassline, light hi-hats, Japanese flute motif hints, focused energy for an arcade action game, instrumental, seamless loop`
- **mus_run_a (intense):** `Same theme as before, 128 BPM, D minor, full taiko drums, aggressive arpeggios, distorted bass, shakuhachi-style lead melody, high-energy arcade battle, instrumental, seamless loop`
- **mus_run_b:** `Hard electro-trap battle music, 140 BPM, F minor, heavy 808s, taiko hits, fast synth arps, intense final-stage arcade energy, instrumental, seamless loop`
- **mus_gameover:** `Slow melancholic synth pad and koto, 70 BPM, D minor, reflective, short loop, instrumental`
- **stingers:** `Short 2-second arcade level-up sting, rising synth riser into a taiko hit, D minor`

### 5.2 Post-processing for loops
1. Trim to whole bars: `bars × 4 × 60 / BPM` seconds (e.g. 32 bars at 128 BPM = 60.0 s).
2. Add a 5–10 ms crossfade at the loop point in Audacity to avoid clicks.
3. Normalize the music to about −16 LUFS integrated and the SFX peaks to −3 dBFS.
4. Export **OGG Vorbis q6** (`.ogg`). In the Godot import settings, enable **Loop** for music.

## 6. Sound effects
| ID | Trigger | Description / ElevenLabs SFX prompt |
|---|---|---|
| `sfx_key_correct` | each correct glyph | `short crisp digital tick, bright, UI` (pitch rises +1 semitone per glyph in the combo) |
| `sfx_key_wrong` | wrong key | `short dull buzzer thud, error, UI` |
| `sfx_slash_light` | kill (1–2 glyphs) | `fast katana swish, whoosh, clean` |
| `sfx_slash_heavy` | kill (5+ glyphs) | `heavy sword slash with metallic ring and air whoosh` |
| `sfx_enemy_pop` | enemy dies | `rubbery cartoon pop with sparkle shatter` |
| `sfx_chord_spin` | chord kill | `spinning blade whoosh, double swish` |
| `sfx_hold_charge` | while holding | `rising energy charge hum, loopable` |
| `sfx_hit_taken` | life lost | `deep impact thump with glass crack` |
| `sfx_overdrive_on` | Overdrive start | `powerful bass drop with time-slowing reverse whoosh` |
| `sfx_heartbeat_loop` | 1 life | `slow heavy heartbeat loop` |
| `sfx_ui_move/select/back` | menus | from the Kenney UI Audio pack (CC0) |
| `sfx_countdown` | 3-2-1-GO | `arcade countdown beeps then gong hit` |

- Add a random pitch of ±5% to slashes and pops to avoid repetition.
- Limit polyphony to max 4 simultaneous `sfx_enemy_pop` voices.
- **Spawns are silent.** The old `sfx_spawn_tell` whoosh played on every incoming enemy and became a repetitive drone once enemies arrived every second; it was removed in Step 29. The 0.5 s edge glow is the only spawn tell, and Warden summons and decoys walking past are silent too.

## 7. Audio buses (Godot AudioBusLayout)
```
Master
 ├── Music   (LowPassFilter, bypassed by default; Compressor -6 dB, 2:1: peaks only, so the kick never pumps the layers)
 ├── SFX     (Limiter)
 │    └── UI
 └── Stingers (ducks Music by −6 dB via sidechain-style tween)
```
- The Settings screen has Master / Music / SFX sliders saved in `user://settings.json`.

## 8. File layout
```
assets/audio/music/mus_menu.ogg
assets/audio/music/mus_run_a_base.ogg, mus_run_a_drive.ogg, mus_run_a_peak.ogg
assets/audio/stingers/*.ogg
assets/audio/sfx/*.ogg  (short SFX may be .wav for zero decode latency)
```
