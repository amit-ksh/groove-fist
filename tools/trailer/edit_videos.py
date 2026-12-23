"""Cuts the hackathon submission videos from the Movie Maker takes (see TrailerTake.cs). No voiceover.

    python tools/trailer/edit_videos.py

Reads submission/raw/{trailer,gameplay}-take.avi and their .log files (the pilot's "MARK label seconds" lines) and
writes submission/GrooveFist-Trailer.mp4 and submission/GrooveFist-Gameplay.mp4. Requires ffmpeg on PATH.

Trailer: cuts land on bar lines of the run A soundtrack (140 BPM), which plays underneath, building Base, then Drive,
then Peak; the take's own sound effects (recorded with the music muted) sit under it.
"""

import os
import re
import subprocess
import sys

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
RAW = os.path.join(ROOT, "submission", "raw")
OUT = os.path.join(ROOT, "submission")
MUSIC = "assets/audio/music"
DISPLAY = "assets/fonts/GrooveDisplay.ttf"
SANS = "assets/fonts/GrooveSans.ttf"
BAR = 4 * 60 / 140
GOLD, CYAN, INK = "0xFFD152", "0x3DF0FF", "0x22062E"
# Movie Maker records the window's client area, which a 1080-line screen clips to 1055 lines under the title bar and
# taskbar: scale to 1080 lines and trim the sides, keeping the aspect ratio.
FIT = "scale=-2:1080:flags=lanczos,crop=1920:1080"
# Gameplay shots in the trailer push in 1.2x on the hero (the camera sits high and the fighters are small).
ZOOM = "crop=1600:900:160:70,scale=1920:1080:flags=lanczos"


def marks(take):
    found = {}
    with open(os.path.join(RAW, f"{take}-take.log"), encoding="utf-8", errors="replace") as log:
        for line in log:
            match = re.match(r"MARK (\S+) ([\d.]+)", line)
            if match:
                found.setdefault(match[1], float(match[2]))
    return found


def run(arguments):
    print(" ".join(arguments[:6]), "...")
    subprocess.run(["ffmpeg", "-y", "-hide_banner", "-loglevel", "error", *arguments], check=True, cwd=ROOT)


def caption(text, start, end, size=88, color=GOLD, y="h*0.79", font=DISPLAY):
    """Centred caption that fades in and out over 0.15 s."""
    fade = f"if(lt(t,{start}+0.15),(t-{start})/0.15,if(gt(t,{end}-0.15),({end}-t)/0.15,1))"
    text = text.replace(":", r"\:").replace("'", r"\'")
    return (f"drawtext=fontfile={font}:text='{text}':fontsize={size}:fontcolor={color}:borderw=7:bordercolor={INK}"
            f":shadowcolor=0x000000AA:shadowx=0:shadowy=8:x=(w-text_w)/2:y={y}-text_h/2"
            f":alpha='{fade}':enable='between(t,{start},{end})'")


def trailer():
    m = marks("trailer")
    # (source second, bars, zoomed). Hard cuts on the bar lines; the sum is the trailer's length before the end card.
    clips = [
        (0.7, 4, False),                            # The title screen: logo over the live club and its crowd.
        (m["title-end"] + 0.1, 1, False),           # The menu.
        # The opening stage reads empty on video (the pilot fells each enemy at the edge), so the combo shots come
        # from the busy late stretch that the "faster" shot does not use.
        (m["jump-ghosts"] + 7.2, 3, True),          # Tags on every enemy.
        (m["jump-ghosts"] + 12.4, 3, True),
        (m["jump-chords"] + 2.0, 3, True),          # Chords.
        (m["jump-holds"] + 2.5, 3, True),           # Holds and Brutes.
        (m["jump-mash"] + 1.2, 2, True),            # Mashes and Splitters.
        (m["overdrive"] - 0.4, 3, True),            # Overdrive.
        (m["jump-reverse-warden"] + 0.2, 4, False),  # "THE WARDEN APPROACHES", then the Warden walks in.
        (m["jump-ghosts"] + 1.0, 4, True),          # Ghosts, decoys, everything at once.
        (m["game-over"] - 3.3, 2, True),            # The last seconds before the fall.
        (m["saved"] - 0.4, 2, False),               # Name saved to the top 10.
    ]
    card_bars = 4
    body = sum(bars for _, bars, _ in clips) * BAR
    total = body + card_bars * BAR

    filters, labels = [], []
    for index, (start, bars, zoomed) in enumerate(clips):
        length = bars * BAR
        look = f"{FIT},{ZOOM}" if zoomed else FIT
        filters.append(f"[0:v]trim=start={start:.3f}:duration={length:.3f},setpts=PTS-STARTPTS,fps=60,{look},setsar=1[v{index}]")
        filters.append(f"[0:a]atrim=start={start:.3f}:duration={length:.3f},asetpts=PTS-STARTPTS[a{index}]")
        labels.append(f"[v{index}][a{index}]")
    filters.append(f"{''.join(labels)}concat=n={len(clips)}:v=1:a=1[body][sfx]")

    t = lambda bar: f"{bar * BAR:.3f}"
    captions = [
        ("EVERY ENEMY WEARS ITS COMBO", 5, 8),
        ("TYPE IT. PUNCH IT.", 8, 11),
        ("CHORDS", 11, 14),
        ("HOLDS", 14, 17),
        ("MASHES", 17, 19),
        ("OVERDRIVE", 19, 22),
        ("THE WARDEN", 22, 26),
        ("FASTER. AND FASTER.", 26, 30),
        ("HOW LONG CAN YOU GROOVE?", 30, 32),
    ]
    chain = ",".join(caption(text, float(t(a)) + 0.05, float(t(b)) - 0.05) for text, a, b in captions)
    filters.append(f"[body]{chain},fade=t=in:st=0:d=0.6[bodycap]")

    # End card: the logo on deep violet with the tagline and platforms.
    card = card_bars * BAR
    filters.append(f"color=c=0x0B0418:s=1920x1080:r=60:d={card:.3f}[bg]")
    filters.append("[1:v]scale=1300:-1,format=rgba[logo]")
    filters.append("[bg][logo]overlay=x=(W-w)/2:y=(H-h)/2-90:format=auto:shortest=1,setsar=1[cardlogo]")
    filters.append(f"[cardlogo]{caption('PLAY IT ON WINDOWS  -  KEYBOARD OR GAMEPAD', 0.6, card + 1, 44, CYAN, 'h*0.84', SANS)}"
                   f",fade=t=in:st=0:d=0.5,fade=t=out:st={card - 0.8:.3f}:d=0.8[card]")
    filters.append("[bodycap][card]concat=n=2:v=1:a=0[video]")

    # Music bed: run A's stems from the top, Drive from bar 5 and Peak from bar 11; fade out over the end card.
    def stem(index, name, start_bar):
        gate = f"volume='if(gte(t,{start_bar * BAR:.3f}),1,0)':eval=frame" if start_bar else "anull"
        return f"[{index}:a]atrim=duration={total:.3f},asetpts=PTS-STARTPTS,{gate}[{name}]"
    filters += [stem(2, "base", 0), stem(3, "drive", 5), stem(4, "peak", 11)]
    filters.append("[base][drive][peak]amix=inputs=3:normalize=0[music]")
    filters.append(f"[sfx]apad=whole_dur={total:.3f},volume=0.55[sfxpad]")
    # -14 LUFS with a -1.5 dB true-peak ceiling: the usual target for video sites.
    filters.append(f"[music][sfxpad]amix=inputs=2:normalize=0,"
                   f"afade=t=in:st=0:d=0.3,afade=t=out:st={total - 2.5:.3f}:d=2.5,"
                   f"loudnorm=I=-14:TP=-1.5:LRA=11,aresample=48000[audio]")

    run(["-i", os.path.join(RAW, "trailer-take.avi"), "-loop", "1", "-i", "assets/ui/logo.png",
         *[arg for name in ("base", "drive", "peak") for arg in ("-stream_loop", "3", "-i", f"{MUSIC}/mus_run_a_{name}.ogg")],
         "-filter_complex", ";".join(filters), "-map", "[video]", "-map", "[audio]", "-t", f"{total:.3f}",
         "-c:v", "libx264", "-preset", "slow", "-crf", "18", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "192k",
         "-movflags", "+faststart", os.path.join(OUT, "GrooveFist-Trailer.mp4")])


def gameplay():
    """The whole take as played: title, menu, one run to the end, the name at Game Over. Fades in and out."""
    m = marks("gameplay")
    start, end = 0.5, m["end"]
    length = end - start
    run(["-ss", f"{start}", "-i", os.path.join(RAW, "gameplay-take.avi"), "-t", f"{length:.3f}",
         "-vf", f"{FIT},setsar=1,fade=t=in:st=0:d=0.8,fade=t=out:st={length - 1.2:.3f}:d=1.2",
         "-af", f"afade=t=in:st=0:d=0.8,afade=t=out:st={length - 1.2:.3f}:d=1.2,loudnorm=I=-14:TP=-1.5:LRA=11,aresample=48000",
         "-c:v", "libx264", "-preset", "slow", "-crf", "18", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "192k",
         "-movflags", "+faststart", os.path.join(OUT, "GrooveFist-Gameplay.mp4")])


if __name__ == "__main__":
    which = sys.argv[1:] or ["trailer", "gameplay"]
    if "trailer" in which:
        trailer()
    if "gameplay" in which:
        gameplay()
