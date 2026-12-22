"""Generates every Ronin Rumble music stem, stinger and sound effect.

All audio is synthesized from scratch (no samples), so the output is original work
with no third-party licence. Run from the repo root:

    python tools/audio/generate_audio.py

Requires numpy and ffmpeg (with libvorbis) on PATH. Music and stingers are written as
OGG Vorbis q6, short SFX as 16-bit WAV. Loops wrap their tails (reverb, release) back
onto the start, and all stems of one track share the exact same sample count.
"""

import os
import subprocess
import sys
import tempfile
import wave

import numpy as np

SR = 44100
ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT = os.path.join(ROOT, "assets", "audio")
RNG = np.random.default_rng(20261222)


# ---------------------------------------------------------------- primitives

def midi(note):
    return 440.0 * 2.0 ** ((note - 69) / 12.0)


def times(seconds):
    return np.arange(int(round(seconds * SR))) / SR


def saw(freq, t, max_harmonics=36):
    out = np.zeros_like(t)
    count = int(min(max_harmonics, (SR / 2.2) // max(freq, 1)))
    for k in range(1, count + 1):
        out += np.sin(2 * np.pi * k * freq * t) / k
    return out * (2 / np.pi)


def square(freq, t, max_harmonics=25):
    out = np.zeros_like(t)
    count = int(min(max_harmonics, (SR / 2.2) // max(freq, 1)))
    for k in range(1, count + 1, 2):
        out += np.sin(2 * np.pi * k * freq * t) / k
    return out * (4 / np.pi)


def env(t, attack, decay, sustain=0.0, length=None, release=0.05):
    """ADSR envelope over t; length is the gate time (None = no sustain stage)."""
    a = np.clip(t / max(attack, 1e-4), 0, 1)
    d = sustain + (1 - sustain) * np.exp(-np.maximum(t - attack, 0) / max(decay, 1e-4))
    e = np.where(t < attack, a, d)
    if length is not None:
        e = e * np.clip(1 - (t - length) / max(release, 1e-4), 0, 1)
    return e


def spectral(signal, response):
    """Circular FFT filter. response(freqs) returns a gain per bin."""
    spectrum = np.fft.rfft(signal)
    freqs = np.fft.rfftfreq(len(signal), 1 / SR)
    return np.fft.irfft(spectrum * response(freqs), len(signal))


def lowpass(signal, cutoff, order=2):
    return spectral(signal, lambda f: 1 / np.sqrt(1 + (f / cutoff) ** (2 * order)))


def highpass(signal, cutoff, order=2):
    return spectral(signal, lambda f: 1 / np.sqrt(1 + (cutoff / np.maximum(f, 1e-3)) ** (2 * order)))


def bandpass(signal, low, high):
    return highpass(lowpass(signal, high), low)


def reverb(signal, seconds=1.6, mix=0.25, brightness=4000):
    """Circular convolution with decaying filtered noise (wraps onto loop start)."""
    n = len(signal)
    length = min(int(seconds * SR), n)
    tail = RNG.standard_normal(length) * np.exp(-np.arange(length) / (SR * seconds / 6.5))
    tail = lowpass(tail, brightness)
    impulse = np.zeros(n)
    impulse[:length] = tail
    impulse /= np.sqrt(np.sum(impulse ** 2)) + 1e-9
    wet = np.fft.irfft(np.fft.rfft(signal) * np.fft.rfft(impulse), n)
    return signal * (1 - mix) + wet * mix * 1.6


def add(buffer, sound, at):
    """Mixes sound into buffer at sample index; wraps around for seamless loops."""
    start = int(round(at * SR)) % len(buffer)
    end = start + len(sound)
    if end <= len(buffer):
        buffer[start:end] += sound
    else:
        first = len(buffer) - start
        buffer[start:] += sound[:first]
        rest = sound[first:]
        while len(rest) > 0:
            chunk = rest[: len(buffer)]
            buffer[: len(chunk)] += chunk
            rest = rest[len(buffer):]


def normalize_peak(signal, peak_db=-3.0):
    peak = np.max(np.abs(signal)) + 1e-9
    return signal * (10 ** (peak_db / 20) / peak)


def fade_edges(signal, seconds=0.004):
    n = min(int(seconds * SR), len(signal) // 2)
    ramp = np.linspace(0, 1, n)
    signal = signal.copy()
    signal[:n] *= ramp
    signal[-n:] *= ramp[::-1]
    return signal


# ---------------------------------------------------------------- instruments

def clap(level=1.0):
    t = times(0.28)
    noise = bandpass(RNG.standard_normal(len(t)), 1000, 6000)
    gate = np.zeros_like(t)
    for offset in (0.0, 0.011, 0.022):
        gate += np.exp(-np.maximum(t - offset, 0) * 140) * (t >= offset)
    gate += np.exp(-np.maximum(t - 0.03, 0) * 22) * (t >= 0.03) * 0.6
    return noise * gate * 0.7 * level


def taiko(level=1.0, pitch=1.0):
    t = times(0.9)
    freq = (72 + 55 * np.exp(-t * 24)) * pitch
    phase = 2 * np.pi * np.cumsum(freq) / SR
    body = np.sin(phase) * np.exp(-t * 4.2) + 0.35 * np.sin(phase * 2.03) * np.exp(-t * 9)
    skin = lowpass(RNG.standard_normal(len(t)), 900) * np.exp(-t * 35) * 0.6
    return np.tanh((body + skin) * 1.4) * level


# ---------------------------------------------------------------- sequencing

class Track:
    def __init__(self, bpm, bars):
        self.bpm = bpm
        self.beat = 60.0 / bpm
        self.bars = bars
        self.length = int(round(bars * 4 * self.beat * SR))

    def buffer(self):
        return np.zeros(self.length)

    def at(self, bar, beat=0.0):
        return (bar * 4 + beat) * self.beat


def write_wav(path, signal, channels=1):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    data = np.clip(signal, -1, 1)
    pcm = (data * 32767).astype("<i2")
    with wave.open(path, "wb") as handle:
        handle.setnchannels(channels)
        handle.setsampwidth(2)
        handle.setframerate(SR)
        handle.writeframes(pcm.tobytes())


def write_ogg(path, signal):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with tempfile.TemporaryDirectory() as folder:
        temporary = os.path.join(folder, "render.wav")
        write_wav(temporary, signal)
        subprocess.run(
            ["ffmpeg", "-y", "-loglevel", "error", "-i", temporary, "-c:a", "libvorbis", "-q:a", "6", path],
            check=True)


def master_stems(stems, target_peak_db=-1.0):
    """Scales stems together so the full mix peaks at target_peak_db; soft-clips the sum."""
    mix = np.sum(stems, axis=0)
    gain = 10 ** (target_peak_db / 20) / (np.max(np.abs(mix)) + 1e-9)
    return [stem * gain for stem in stems]


# ---------------------------------------------------------------- chip instruments

def pulse(freq, t, duty=0.25, max_harmonics=40):
    """Band-limited pulse wave: the narrow, nasal tone of an arcade sound chip."""
    out = np.zeros_like(t)
    count = int(min(max_harmonics, (SR / 2.2) // max(freq, 1)))
    for k in range(1, count + 1):
        out += np.sin(np.pi * k * duty) / k * np.cos(2 * np.pi * k * freq * t)
    return out * (4 / np.pi)


def triangle(freq, t, max_harmonics=15):
    out = np.zeros_like(t)
    count = int(min(max_harmonics, (SR / 2.2) // max(freq, 1)))
    for i, k in enumerate(range(1, count + 1, 2)):
        out += (-1) ** i * np.sin(2 * np.pi * k * freq * t) / (k * k)
    return out * (8 / np.pi ** 2)


def chip_lead(note, seconds, level=1.0, duty=0.25, slide_from=None):
    """Pulse lead with a short pitch slide in and delayed vibrato, gated like a chip channel."""
    t = times(seconds + 0.04)
    target = midi(note)
    start = midi(slide_from) if slide_from is not None else target
    freq = target + (start - target) * np.exp(-t * 60)
    vibrato = 1 + 0.008 * np.sin(2 * np.pi * 6.0 * t) * np.clip((t - 0.15) / 0.15, 0, 1)
    phase = np.cumsum(freq * vibrato) / SR
    # Phase-driven pulse: sum harmonics on the running phase so the slide stays band-limited enough.
    tone = np.zeros_like(t)
    count = int(min(24, (SR / 2.2) // max(target * 1.1, 1)))
    for k in range(1, count + 1):
        tone += np.sin(np.pi * k * duty) / k * np.cos(2 * np.pi * k * phase)
    return tone * (4 / np.pi) * 0.5 * env(t, 0.004, 0.35, 0.7, seconds, 0.04) * level


def chip_arp(note, seconds, level=1.0, duty=0.125):
    t = times(seconds)
    return pulse(midi(note), t, duty, 30) * 0.5 * env(t, 0.002, 0.06, 0.25, seconds * 0.8, 0.02) * level


def chip_bass(note, seconds, level=1.0):
    """Triangle bass with a little pulse bite on the attack, so it speaks on small speakers."""
    t = times(seconds + 0.01)
    f = midi(note)
    tone = triangle(f, t) + 0.25 * pulse(f, t, 0.5, 12) * np.exp(-t * 18)
    return tone * env(t, 0.002, 0.2, 0.75, seconds, 0.01) * level


def chip_noise(seconds, rate, level=1.0, decay=60.0):
    """Sample-and-hold noise (an LFSR-style crunch); a higher rate sounds brighter."""
    t = times(seconds)
    hold = max(1, int(SR / rate))
    steps = RNG.uniform(-1, 1, len(t) // hold + 1)
    noise = np.repeat(steps, hold)[: len(t)]
    return noise * np.exp(-t * decay) * level


def chip_hat(level=1.0, open_hat=False):
    return highpass(chip_noise(0.28 if open_hat else 0.05, 22000, 0.45, 10 if open_hat else 90), 5000) * level


def chip_snare(level=1.0):
    t = times(0.22)
    tone = np.sin(2 * np.pi * (220 + 120 * np.exp(-t * 40)) * t) * np.exp(-t * 28)
    return (chip_noise(0.22, 14000, 0.8, 16) + tone * 0.6) * level


def disco_kick(level=1.0):
    """A punchy dance kick: pitched sine drop plus a click."""
    t = times(0.3)
    freq = 50 + 140 * np.exp(-t * 38)
    body = np.sin(2 * np.pi * np.cumsum(freq) / SR) * np.exp(-t * 9)
    click = chip_noise(0.3, 18000, 0.3, 300)
    return np.tanh((body + click) * 1.5) * level


# ---------------------------------------------------------------- music

# Original bright arcade material in the style the user asked for (an upbeat major-key arcade track), under a
# four-on-the-floor disco beat for the disco arena: I - V - vi - IV, then I - V - IV - V, one bar per chord.
F_MAJOR_BARS = [
    (41, [65, 69, 72]),  # F
    (36, [64, 67, 72]),  # C
    (38, [62, 65, 69]),  # Dm
    (34, [62, 65, 70]),  # Bb
    (41, [65, 69, 72]),  # F
    (36, [64, 67, 72]),  # C
    (34, [62, 65, 70]),  # Bb
    (36, [64, 67, 72]),  # C
]

# The hook: (bar, beat, note, beats). Eight bars over F_MAJOR_BARS.
HOOK = [
    (0, 0, 72, 0.5), (0, 0.5, 69, 0.5), (0, 1, 72, 0.5), (0, 1.5, 77, 1), (0, 2.5, 76, 0.5), (0, 3, 74, 0.5),
    (0, 3.5, 72, 0.5),
    (1, 0, 76, 1), (1, 1, 74, 0.5), (1, 1.5, 72, 0.5), (1, 2, 67, 2),
    (2, 0, 69, 0.5), (2, 0.5, 72, 0.5), (2, 1, 74, 1), (2, 2, 77, 0.5), (2, 2.5, 76, 0.5), (2, 3, 74, 1),
    (3, 0, 74, 1.5), (3, 1.5, 72, 0.5), (3, 2, 70, 1), (3, 3, 69, 1),
    (4, 0, 72, 0.5), (4, 0.5, 69, 0.5), (4, 1, 72, 0.5), (4, 1.5, 77, 1), (4, 2.5, 79, 0.5), (4, 3, 81, 1),
    (5, 0, 79, 1), (5, 1, 76, 0.5), (5, 1.5, 72, 0.5), (5, 2, 76, 1), (5, 3, 79, 1),
    (6, 0, 77, 1), (6, 1, 74, 1), (6, 2, 70, 0.5), (6, 2.5, 74, 0.5), (6, 3, 77, 1),
    (7, 0, 76, 1.5), (7, 1.5, 74, 0.5), (7, 2, 76, 0.5), (7, 2.5, 79, 0.5), (7, 3, 72, 1),
]


def disco_beat(buffer, track, bar, hard):
    """Kick on every beat, snare (and claps when hard) on 2 and 4, open hats on the off-beats."""
    for beat in range(4):
        add(buffer, disco_kick(0.5), track.at(bar, beat))
        add(buffer, chip_hat(0.55, open_hat=True), track.at(bar, beat + 0.5))
    for beat in (1, 3):
        add(buffer, chip_snare(0.35), track.at(bar, beat))
        if hard:
            add(buffer, clap(0.5), track.at(bar, beat))
    for sixteenth in range(16 if hard else 8):
        step = sixteenth / (4 if hard else 2)
        if step % 0.5:
            add(buffer, chip_hat(0.3), track.at(bar, step))
    if bar % 8 == 7:  # A snare fill into the loop point.
        for sixteenth in range(12, 16):
            add(buffer, chip_snare(0.2 + 0.05 * (sixteenth - 12)), track.at(bar, sixteenth / 4))


def run_track(bpm, bars, shift, hard):
    """Three stems of one loop. Base carries a quiet run alone; Drive adds the beat and arps; Peak adds the hook."""
    track = Track(bpm, bars)
    base, drive, peak = track.buffer(), track.buffer(), track.buffer()
    for bar in range(bars):
        root, triad = F_MAJOR_BARS[bar % len(F_MAJOR_BARS)]
        root, triad = root + shift, [n + shift for n in triad]
        # Base: octave-bouncing disco bass and off-beat chord stabs.
        for eighth in range(8):
            note = root + (12 if eighth % 2 else 0)
            add(base, chip_bass(note, track.beat / 2 * 0.8, 0.5), track.at(bar, eighth / 2))
        for beat in range(4):
            for note in triad:
                add(base, chip_arp(note, track.beat * 0.3, 0.2, 0.5), track.at(bar, beat + 0.5))
        add(base, chip_hat(0.25), track.at(bar, 1))
        add(base, chip_hat(0.25), track.at(bar, 3))

        # Drive: the disco beat and a rippling arpeggio (32nds when hard, 16ths otherwise).
        disco_beat(drive, track, bar, hard)
        arp = triad + [n + 12 for n in triad]
        steps = 32 if hard else 16
        order = [0, 1, 2, 3, 4, 5, 4, 3, 2, 1] if hard else [0, 1, 2, 3, 2, 1]
        for step in range(steps):
            add(drive, chip_arp(arp[order[step % len(order)]] + 12, track.beat * 4 / steps * 0.9, 0.22),
                track.at(bar, step * 4 / steps))

    # Peak: the hook, then (second eight bars) the hook again with a third-below harmony; an octave up when hard.
    lift = 12 if hard else 0
    for repeat in range(bars // 8):
        for bar, beat, note, length in HOOK:
            at = track.at(repeat * 8 + bar, beat)
            add(peak, chip_lead(note + shift + lift, length * track.beat * 0.92, 0.5,
                                slide_from=note + shift + lift - 1 if length >= 1 else None), at)
            if repeat % 2 == 1:
                harmony = note + shift + lift - (4 if note % 12 in (5, 0, 7) else 3)
                add(peak, chip_lead(harmony, length * track.beat * 0.92, 0.25, duty=0.5), at)
            # A quiet echo an eighth later, the classic chip "delay".
            add(peak, chip_lead(note + shift + lift, length * track.beat * 0.6, 0.12, duty=0.125), at + track.beat / 2)

    base = reverb(base, 0.8, 0.12, 5000)
    drive = reverb(drive, 0.6, 0.08, 6000)
    peak = reverb(peak, 1.2, 0.18, 6000)
    # Mastered at -2 dB: the Music bus compressor (-6 dB, 2:1) only catches the loudest peaks, so the four-on-the-floor
    # kick never pumps the mix down and each added layer makes the music louder.
    return master_stems([base * 1.4, drive * 1.5, peak * 0.95], -2.0)


def menu_track():
    """Title loop: the same chords at a relaxed 112 BPM, a soft arp, bass and a light disco pulse; no hook."""
    track = Track(112, 16)
    out = track.buffer()
    for bar in range(track.bars):
        root, triad = F_MAJOR_BARS[bar % len(F_MAJOR_BARS)]
        for beat in range(4):
            add(out, chip_bass(root + (12 if beat % 2 else 0), track.beat * 0.85, 0.45), track.at(bar, beat))
            add(out, disco_kick(0.35), track.at(bar, beat))
            add(out, chip_hat(0.25, open_hat=True), track.at(bar, beat + 0.5))
        pattern = [triad[0], triad[1], triad[2], triad[0] + 12, triad[2], triad[1]]
        for eighth in range(8):
            add(out, chip_arp(pattern[eighth % len(pattern)] + 12, track.beat * 0.45, 0.25, 0.25),
                track.at(bar, eighth / 2))
        if bar % 4 == 0:
            add(out, chip_lead(triad[2] + 12, track.beat * 3.5, 0.18, duty=0.5), track.at(bar))
    out = reverb(out, 1.6, 0.25, 4500)
    return master_stems([out], -2.0)[0]


def gameover_track():
    """A slow, wistful chip loop in D minor (the relative minor): vi - IV - I - V."""
    track = Track(80, 8)
    out = track.buffer()
    chords = [(38, [62, 65, 69]), (34, [62, 65, 70]), (41, [65, 69, 72]), (36, [64, 67, 72])]
    for bar in range(track.bars):
        root, triad = chords[(bar // 2) % len(chords)]
        if bar % 2 == 0:
            add(out, chip_bass(root, track.beat * 7.6, 0.4), track.at(bar))
        for eighth in range(8):
            add(out, chip_arp(triad[eighth % 3] + 12, track.beat * 0.9, 0.18, 0.5), track.at(bar, eighth / 2))
        add(out, chip_lead(triad[2] + 12, track.beat * 3.6, 0.2, duty=0.5, slide_from=triad[2] + 10),
            track.at(bar, 0))
    out = lowpass(reverb(out, 2.4, 0.35, 3500), 5000)
    return master_stems([out], -3.0)[0]


# ---------------------------------------------------------------- stingers

def one_shot(seconds):
    return np.zeros(int(seconds * SR))


def place(buffer, sound, at):
    start = int(at * SR)
    end = min(len(buffer), start + len(sound))
    buffer[start:end] += sound[: end - start]


def jingle(notes, step, hold, level=1.0, duty=0.25):
    """A rising chip run (notes `step` seconds apart) ending on a held chord of the last three notes."""
    out = one_shot(len(notes) * step + hold + 0.6)
    for i, note in enumerate(notes):
        place(out, chip_lead(note, step * 0.9, 0.5 * level, duty), i * step)
    end = len(notes) * step
    for note in notes[-3:]:
        place(out, chip_lead(note, hold, 0.32 * level, 0.5, slide_from=note - 2), end)
    return out, end


def stinger_unlock():
    """A new combo kind: a quick up-run in F and a held F major chord over a kick and crash."""
    out, end = jingle([65, 69, 72, 77, 81, 84], 0.07, 0.9)
    place(out, disco_kick(1.0), end)
    place(out, chip_hat(0.9, open_hat=True), end)
    place(out, chip_bass(41, 0.9, 0.8), end)
    return normalize_peak(reverb(out, 1.0, 0.2, 6000), -3.0)


def stinger_milestone():
    """Streak milestone: two quick stabs, the arcade 'level up'."""
    out = one_shot(1.4)
    for at, notes in ((0.0, [72, 76, 79]), (0.16, [77, 81, 84])):
        for note in notes:
            place(out, chip_lead(note, 0.12 if at == 0 else 0.6, 0.4, 0.5), at)
    place(out, disco_kick(0.8), 0.16)
    return normalize_peak(reverb(out, 0.9, 0.2, 6000), -1.0)


def stinger_new_high_score():
    """New high score: a full two-octave fanfare run, a held I chord and sparkle arps."""
    out, end = jingle([65, 67, 69, 72, 74, 77, 79, 81, 84], 0.075, 1.6)
    place(out, disco_kick(1.0), end)
    place(out, chip_hat(0.8, open_hat=True), end)
    for i, note in enumerate([89, 93, 96, 101] * 2):
        place(out, chip_arp(note, 0.1, 0.25), end + 0.1 + i * 0.09)
    return normalize_peak(reverb(out, 1.4, 0.25, 6500), -1.0)


def stinger_warden():
    """The boss arrives: a low, descending minor siren over heavy kicks."""
    out = one_shot(2.8)
    for i, note in enumerate([50, 49, 48, 47]):
        place(out, chip_lead(note, 0.45, 0.7, 0.5, slide_from=note + 1), i * 0.4)
        place(out, disco_kick(1.0), i * 0.4)
    for note in (38, 45, 50):
        place(out, chip_lead(note, 1.1, 0.4, 0.5), 1.6)
    place(out, chip_snare(0.8), 1.6)
    return normalize_peak(reverb(out, 1.6, 0.3, 4000), -1.0)


# ---------------------------------------------------------------- sfx

def sfx_key_correct():
    t = times(0.07)
    tone = np.sin(2 * np.pi * 1568 * t) + 0.4 * np.sin(2 * np.pi * 3136 * t)
    click = highpass(RNG.standard_normal(len(t)), 5000) * np.exp(-t * 400) * 0.4
    return tone * np.exp(-t * 55) * 0.6 + click


def sfx_key_wrong():
    t = times(0.16)
    buzz = np.tanh(3 * np.sin(2 * np.pi * (152 * t - 360 * t * t)))
    thud = np.sin(2 * np.pi * (90 - 200 * t) * t)
    return (buzz * 0.5 + thud * 0.5) * np.exp(-t * 18)


def swish(seconds=0.22, center=0.05, width=900, cutoff=5000):
    t = times(seconds)
    noise = RNG.standard_normal(len(t))
    shaped = bandpass(noise, 600, cutoff) * np.exp(-width * (t - center) ** 2)
    return shaped


def sfx_slash_light():
    t = times(0.24)
    snap = 0.42 * np.sin(2 * np.pi * (330 * t - 1400 * t * t)) * np.exp(-42 * t)
    steel = 0.12 * np.sin(2 * np.pi * 1720 * t) * np.exp(-18 * t)
    return swish(0.24) * 0.9 + snap + steel


def sfx_slash_heavy():
    t = times(0.6)
    ring = np.zeros_like(t)
    for f, a in ((1180, 0.3), (2210, 0.2), (3470, 0.12), (5120, 0.08)):
        ring += a * np.sin(2 * np.pi * f * t) * np.exp(-t * 6)
    body = np.sin(2 * np.pi * (180 - 160 * t) * t) * np.exp(-t * 14) * 0.6
    return swish(0.6, 0.07, 500, 7000) * 1.1 + ring * np.minimum(1, t / 0.03) + body


def sfx_enemy_pop():
    t = times(0.22)
    freq = 150 + 520 * np.exp(-t * 45)
    phase = 2 * np.pi * np.cumsum(freq) / SR
    pop = np.sin(phase) * np.exp(-t * 22)
    sparkle = np.zeros_like(t)
    for _ in range(9):
        start = RNG.uniform(0.02, 0.12)
        f = RNG.uniform(3500, 7500)
        sparkle += np.sin(2 * np.pi * f * t) * np.exp(-np.maximum(t - start, 0) * 60) * (t >= start) * 0.12
    return pop * 0.8 + sparkle


def sfx_chord_spin():
    out = one_shot(0.42)
    place(out, swish(0.24, 0.05, 1100, 6000), 0.0)
    place(out, swish(0.24, 0.05, 1100, 7500) * 0.85, 0.12)
    t = times(0.42)
    return out + 0.15 * np.sin(2 * np.pi * 1950 * t) * np.exp(-t * 9)


def sfx_hold_charge():
    """One-second seamless hum; the game raises its pitch while a Hold charges."""
    t = times(1.0)
    hum = saw(110, t, 20) * 0.35 + np.sin(2 * np.pi * 220 * t) * 0.3 + np.sin(2 * np.pi * 330 * t) * 0.12
    hum *= 1 + 0.25 * np.sin(2 * np.pi * 8 * t)
    return lowpass(hum, 1800)


def sfx_hit_taken():
    t = times(0.7)
    freq = 45 + 90 * np.exp(-t * 18)
    phase = 2 * np.pi * np.cumsum(freq) / SR
    thump = np.tanh(np.sin(phase) * 2) * np.exp(-t * 6)
    crack = np.zeros_like(t)
    for _ in range(14):
        start = RNG.uniform(0.0, 0.09)
        f = RNG.uniform(2500, 9000)
        crack += np.sin(2 * np.pi * f * t) * np.exp(-np.maximum(t - start, 0) * 45) * (t >= start) * 0.08
    shatter = highpass(RNG.standard_normal(len(t)), 3000) * np.exp(-t * 16) * 0.3
    return thump * 0.85 + crack + shatter


def sfx_overdrive_on():
    t = times(1.3)
    drop_freq = 40 + 160 * np.exp(-t * 5)
    phase = 2 * np.pi * np.cumsum(drop_freq) / SR
    drop = np.tanh(np.sin(phase) * 2.5) * np.exp(-t * 1.8)
    reverse = lowpass(RNG.standard_normal(len(t)), 3000) * (t / 1.3) ** 3 * np.exp(-np.maximum(t - 1.1, 0) * 40)
    return drop * 0.8 + reverse[::-1] * 0.7


def sfx_heartbeat_loop():
    """Seamless one-second lub-dub at 60 BPM."""
    out = np.zeros(SR)
    for at, level in ((0.0, 1.0), (0.22, 0.7)):
        t = times(0.3)
        beat = np.sin(2 * np.pi * (55 - 20 * t) * t) * np.exp(-t * 16) * level
        add(out, beat, at)
    return lowpass(out, 220)


def blip(f1, f2, seconds=0.05, level=0.5):
    t = times(seconds)
    freq = np.where(t < seconds / 2, f1, f2)
    phase = 2 * np.pi * np.cumsum(freq) / SR
    return np.sin(phase) * np.exp(-t * 30) * level


def sfx_countdown():
    """Beeps at 0, 1 and 2 s and a gong at 3 s, matching a 3-2-1-GO countdown."""
    out = one_shot(5.2)
    for second in range(3):
        t = times(0.18)
        place(out, np.sin(2 * np.pi * 880 * t) * np.exp(-t * 14) * 0.6, second)
    t = times(2.2)
    gong = np.zeros_like(t)
    for f, a, d in ((196, 1.0, 1.2), (294.5, 0.5, 1.6), (392.8, 0.35, 2.0), (523, 0.25, 2.6), (741, 0.15, 3.5)):
        gong += a * np.sin(2 * np.pi * f * t) * np.exp(-t * d)
    place(out, gong * 0.45, 3.0)
    place(out, taiko(0.8), 3.0)
    return out


# ---------------------------------------------------------------- main

def main():
    music = os.path.join(OUT, "music")
    stingers = os.path.join(OUT, "stingers")
    sfx = os.path.join(OUT, "sfx")

    global RNG
    # Music, stingers and effects each draw noise from their own stream, so changing one never reshuffles the others.
    RNG = np.random.default_rng(31_01)
    print("music: run A (140 BPM, F major, 3 stems)")
    for name, stem in zip(("base", "drive", "peak"), run_track(140, 16, 0, hard=False)):
        write_ogg(os.path.join(music, f"mus_run_a_{name}.ogg"), stem)
    print("music: run B (150 BPM, G major, 3 stems)")
    for name, stem in zip(("base", "drive", "peak"), run_track(150, 16, 2, hard=True)):
        write_ogg(os.path.join(music, f"mus_run_b_{name}.ogg"), stem)
    print("music: menu and game over")
    write_ogg(os.path.join(music, "mus_menu.ogg"), menu_track())
    write_ogg(os.path.join(music, "mus_gameover.ogg"), gameover_track())

    RNG = np.random.default_rng(31_02)
    print("stingers")
    write_ogg(os.path.join(stingers, "stinger_unlock.ogg"), stinger_unlock())
    write_ogg(os.path.join(stingers, "stinger_milestone.ogg"), stinger_milestone())
    write_ogg(os.path.join(stingers, "stinger_newhighscore.ogg"), stinger_new_high_score())
    write_ogg(os.path.join(stingers, "stinger_warden.ogg"), stinger_warden())

    RNG = np.random.default_rng(20261222)
    print("sfx")
    one_shots = {
        "sfx_key_correct": sfx_key_correct,
        "sfx_key_wrong": sfx_key_wrong,
        "sfx_slash_light": sfx_slash_light,
        "sfx_slash_heavy": sfx_slash_heavy,
        "sfx_enemy_pop": sfx_enemy_pop,
        "sfx_chord_spin": sfx_chord_spin,
        "sfx_hit_taken": sfx_hit_taken,
        "sfx_overdrive_on": sfx_overdrive_on,
        "sfx_ui_move": lambda: blip(1200, 1200, 0.035, 0.4),
        "sfx_ui_select": lambda: blip(900, 1350, 0.08, 0.5),
        "sfx_ui_back": lambda: blip(1100, 700, 0.08, 0.45),
        "sfx_countdown": sfx_countdown,
    }
    for name, render in one_shots.items():
        write_wav(os.path.join(sfx, f"{name}.wav"), normalize_peak(fade_edges(render()), -3.0))
    # Loops keep their edges: fading them would click at the loop point.
    write_wav(os.path.join(sfx, "sfx_hold_charge.wav"), normalize_peak(sfx_hold_charge(), -6.0))
    write_wav(os.path.join(sfx, "sfx_heartbeat_loop.wav"), normalize_peak(sfx_heartbeat_loop(), -4.0))
    print("done")


if __name__ == "__main__":
    sys.exit(main())
