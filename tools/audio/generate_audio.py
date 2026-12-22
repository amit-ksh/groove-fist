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

def kick(level=1.0, punch=1.0):
    t = times(0.42)
    freq = 48 + 110 * np.exp(-t * 32 * punch)
    phase = 2 * np.pi * np.cumsum(freq) / SR
    body = np.sin(phase) * np.exp(-t * 7.5)
    click = highpass(RNG.standard_normal(len(t)), 2500) * np.exp(-t * 260) * 0.25
    return np.tanh((body + click) * 1.6) * level


def snare(level=1.0):
    t = times(0.3)
    noise = bandpass(RNG.standard_normal(len(t)), 900, 8000) * np.exp(-t * 18)
    tone = np.sin(2 * np.pi * 190 * t) * np.exp(-t * 30)
    return (noise * 0.75 + tone * 0.5) * level


def clap(level=1.0):
    t = times(0.28)
    noise = bandpass(RNG.standard_normal(len(t)), 1000, 6000)
    gate = np.zeros_like(t)
    for offset in (0.0, 0.011, 0.022):
        gate += np.exp(-np.maximum(t - offset, 0) * 140) * (t >= offset)
    gate += np.exp(-np.maximum(t - 0.03, 0) * 22) * (t >= 0.03) * 0.6
    return noise * gate * 0.7 * level


def hat(level=1.0, open_hat=False):
    t = times(0.32 if open_hat else 0.06)
    noise = highpass(RNG.standard_normal(len(t)), 7000)
    return noise * np.exp(-t * (11 if open_hat else 75)) * 0.35 * level


def taiko(level=1.0, pitch=1.0):
    t = times(0.9)
    freq = (72 + 55 * np.exp(-t * 24)) * pitch
    phase = 2 * np.pi * np.cumsum(freq) / SR
    body = np.sin(phase) * np.exp(-t * 4.2) + 0.35 * np.sin(phase * 2.03) * np.exp(-t * 9)
    skin = lowpass(RNG.standard_normal(len(t)), 900) * np.exp(-t * 35) * 0.6
    return np.tanh((body + skin) * 1.4) * level


def koto(note, seconds=1.6, level=1.0):
    t = times(seconds)
    f = midi(note)
    out = np.zeros_like(t)
    for k, (amp, decay) in enumerate([(1.0, 3.2), (0.55, 4.5), (0.35, 6.0), (0.22, 8.0), (0.12, 11.0)], start=1):
        out += amp * np.sin(2 * np.pi * f * k * 1.0015 ** k * t) * np.exp(-t * decay)
    pluck = highpass(RNG.standard_normal(len(t)), 2500) * np.exp(-t * 180) * 0.25
    return (out * 0.45 + pluck) * np.minimum(1, t / 0.002) * level


def pluck(note, seconds=0.22, level=1.0, cutoff=3200):
    t = times(seconds)
    tone = square(midi(note), t, 15) * 0.6 + saw(midi(note) * 1.004, t, 20) * 0.4
    return lowpass(tone, cutoff) * env(t, 0.003, 0.07) * level


def pad(notes, seconds, level=1.0, cutoff=1400, attack=0.5, release=0.6):
    t = times(seconds + release)
    tone = np.zeros_like(t)
    for note in notes:
        for detune in (-0.08, 0.0, 0.08):
            tone += saw(midi(note + detune), t, 24)
    tone = lowpass(tone / (len(notes) * 3), cutoff)
    return tone * env(t, attack, 9.0, 1.0, seconds, release) * level


def bass(note, seconds, level=1.0, cutoff=420, drive=1.0):
    t = times(seconds + 0.03)
    tone = saw(midi(note), t, 30) * 0.7 + np.sin(2 * np.pi * midi(note - 12) * t) * 0.6
    tone = lowpass(tone, cutoff)
    return np.tanh(tone * 1.5 * drive) * env(t, 0.004, 0.25, 0.55, seconds, 0.03) * level


def bass_808(note, seconds, level=1.0):
    t = times(seconds + 0.05)
    freq = midi(note) * (1 + 0.6 * np.exp(-t * 40))
    phase = 2 * np.pi * np.cumsum(freq) / SR
    tone = np.tanh(np.sin(phase) * 2.2)
    return tone * env(t, 0.002, 1.4, 0.4, seconds, 0.05) * level


def flute(note, seconds, level=1.0, bend_from=None):
    """Shakuhachi-like lead: breathy sine pair with delayed vibrato."""
    t = times(seconds + 0.12)
    target = midi(note)
    start = midi(bend_from) if bend_from is not None else target
    freq = target + (start - target) * np.exp(-t * 28)
    vibrato = 1 + 0.006 * np.sin(2 * np.pi * 5.2 * t) * np.clip((t - 0.18) / 0.25, 0, 1)
    phase = 2 * np.pi * np.cumsum(freq * vibrato) / SR
    tone = np.sin(phase) + 0.28 * np.sin(2 * phase) + 0.08 * np.sin(3 * phase)
    breath = bandpass(RNG.standard_normal(len(t)), target * 0.8, target * 3.5) * 0.22
    breath *= np.exp(-t * 6) + 0.25
    return (tone + breath) * env(t, 0.06, 2.0, 0.8, seconds, 0.12) * level


def riser(seconds, level=1.0):
    t = times(seconds)
    sweep = np.zeros_like(t)
    noise = RNG.standard_normal(len(t))
    blocks = 24
    for i in range(blocks):
        a, b = i * len(t) // blocks, (i + 1) * len(t) // blocks
        cutoff = 300 * (40 ** (i / blocks))
        sweep[a:b] = lowpass(noise, cutoff)[a:b]
    freq = 110 * (8 ** (t / seconds))
    phase = 2 * np.pi * np.cumsum(freq) / SR
    rise = np.sin(phase) * 0.35 + np.sin(phase * 1.5) * 0.15
    return (sweep * 0.5 + rise) * (t / seconds) ** 2 * level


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


# ---------------------------------------------------------------- music

D_MINOR_PROGRESSION = [  # i - VI - III - VII, two bars each
    (50, [62, 65, 69]),  # Dm
    (46, [58, 62, 65]),  # Bb
    (53, [60, 65, 69]),  # F
    (48, [60, 64, 67]),  # C
]

F_MINOR_PROGRESSION = [
    (41, [65, 68, 72]),  # Fm
    (49, [65, 68, 73]),  # Db
    (44, [63, 68, 72]),  # Ab
    (51, [63, 67, 70]),  # Eb
]


def chord_at(progression, bar, bars_per_chord=2):
    return progression[(bar // bars_per_chord) % len(progression)]


def run_track(bpm, bars, progression, hard):
    track = Track(bpm, bars)
    base, drive, peak = track.buffer(), track.buffer(), track.buffer()
    bar_seconds = 4 * track.beat

    for bar in range(bars):
        root, triad = chord_at(progression, bar)
        if bar % 2 == 0:
            add(base, pad(triad, bar_seconds * 2, 0.55, 1100 if not hard else 1500), track.at(bar))
        for eighth in range(8):
            start = track.at(bar, eighth / 2)
            if hard:
                if eighth in (0, 3, 6):
                    add(base, bass_808(root - 12, track.beat * (1.4 if eighth == 6 else 1.2), 0.75), start)
            else:
                accent = 1.0 if eighth % 2 == 0 else 0.7
                add(base, bass(root - 12, track.beat / 2 * 0.85, 0.55 * accent), start)
            if eighth % 2 == 1:
                add(base, hat(0.35), start)

        # Drive: drums and arps.
        if hard:
            for step in (0, 1.5, 2.75):
                add(drive, kick(0.95), track.at(bar, step))
            add(drive, clap(0.8), track.at(bar, 1))
            add(drive, clap(0.8), track.at(bar, 3))
            for sixteenth in range(16):
                roll = bar % 4 == 3 and sixteenth >= 12
                add(drive, hat(0.5 if sixteenth % 2 == 0 else 0.3), track.at(bar, sixteenth / 4))
                if roll:
                    add(drive, hat(0.35), track.at(bar, sixteenth / 4 + 0.125))
        else:
            for beat in range(4):
                add(drive, kick(0.9), track.at(bar, beat))
            add(drive, snare(0.55), track.at(bar, 1))
            add(drive, snare(0.55), track.at(bar, 3))
            add(drive, hat(0.4, open_hat=True), track.at(bar, 1.5))
            add(drive, hat(0.4, open_hat=True), track.at(bar, 3.5))
        arp_notes = triad + [n + 12 for n in triad]
        for sixteenth in range(16):
            note = arp_notes[(sixteenth * (3 if hard else 1)) % len(arp_notes)]
            add(drive, pluck(note, 0.16, 0.22 if not hard else 0.26, 2800 if not hard else 4200),
                track.at(bar, sixteenth / 4))
        if bar % 2 == 0:
            add(drive, taiko(0.7), track.at(bar))

        # Peak: lead melody and extra percussion.
        for beat in (0, 2.5) if not hard else (0, 1.5, 2.5, 3.5):
            add(peak, taiko(0.55, 1.25), track.at(bar, beat))

    melody = (
        [(0, 0, 74, 1.5), (0, 1.5, 72, 0.5), (0, 2, 69, 2), (1, 0, 70, 1), (1, 1, 69, 1), (1, 2, 65, 2),
         (2, 0, 67, 1.5), (2, 1.5, 69, 0.5), (2, 2, 72, 2), (3, 0, 70, 1), (3, 1, 69, 1), (3, 2, 67, 2),
         (4, 0, 65, 1.5), (4, 1.5, 67, 0.5), (4, 2, 69, 2), (5, 0, 72, 2), (5, 2, 74, 2),
         (6, 0, 76, 1), (6, 1, 74, 1), (6, 2, 72, 2), (7, 0, 69, 3)]
    )
    shift = 0 if progression is D_MINOR_PROGRESSION else 3
    for repeat in range(bars // 8):
        for bar, beat, note, length in melody:
            add(peak, flute(note + shift, length * track.beat * 0.95, 0.42,
                            bend_from=note + shift - 2 if beat == 0 else None),
                track.at(repeat * 8 + bar, beat))

    base = reverb(base, 1.8, 0.22)
    drive = reverb(drive, 0.9, 0.12)
    peak = reverb(peak, 2.2, 0.3)
    # Base must carry waves 1-2 alone; the lead sits on top rather than dominating.
    return master_stems([base * 1.7, drive, peak * 0.62])


def menu_track():
    track = Track(120, 16)
    out = track.buffer()
    bar_seconds = 4 * track.beat
    for bar in range(track.bars):
        root, triad = chord_at(D_MINOR_PROGRESSION, bar)
        if bar % 2 == 0:
            add(out, pad(triad, bar_seconds * 2, 0.5, 900, attack=1.2, release=1.2), track.at(bar))
            add(out, bass(root - 12, bar_seconds * 2 * 0.95, 0.25, 220), track.at(bar))
        pattern = [triad[0], triad[2], triad[1] + 12, triad[2], triad[0] + 12, triad[2], triad[1] + 12, triad[2]]
        for eighth, note in enumerate(pattern):
            if (bar + eighth) % 3 != 2:
                add(out, koto(note, 1.4, 0.35 if eighth % 2 == 0 else 0.22), track.at(bar, eighth / 2))
        add(out, kick(0.35, 0.6), track.at(bar, 0))
        add(out, kick(0.25, 0.6), track.at(bar, 2.5))
        add(out, hat(0.18), track.at(bar, 1))
        add(out, hat(0.18), track.at(bar, 3))
        if bar % 4 == 3:
            add(out, taiko(0.4), track.at(bar, 3))
    out = reverb(out, 2.6, 0.35, 3000)
    return master_stems([out], -2.0)[0]


def gameover_track():
    track = Track(70, 6)
    out = track.buffer()
    bar_seconds = 4 * track.beat
    chords = [(50, [62, 65, 69]), (46, [58, 62, 65]), (45, [57, 61, 64])]
    for bar in range(track.bars):
        root, triad = chords[(bar // 2) % len(chords)]
        if bar % 2 == 0:
            add(out, pad(triad, bar_seconds * 2, 0.6, 650, attack=1.5, release=1.5), track.at(bar))
            add(out, bass(root - 12, bar_seconds * 1.9, 0.22, 180), track.at(bar))
        for beat, note in ((0, triad[0] + 12), (1.5, triad[2]), (2.5, triad[1] + 12)):
            add(out, koto(note, 2.4, 0.22), track.at(bar, beat))
    out = lowpass(reverb(out, 3.2, 0.45, 2200), 2400)
    return master_stems([out], -3.0)[0]


# ---------------------------------------------------------------- stingers

def one_shot(seconds):
    return np.zeros(int(seconds * SR))


def place(buffer, sound, at):
    start = int(at * SR)
    end = min(len(buffer), start + len(sound))
    buffer[start:end] += sound[: end - start]


def stinger_wave_up():
    out = one_shot(2.6)
    place(out, riser(1.5, 0.8), 0.0)
    place(out, taiko(1.0), 1.5)
    place(out, kick(0.8), 1.5)
    place(out, pad([62, 65, 69, 74], 0.6, 0.9, 3500, attack=0.005, release=0.5), 1.5)
    place(out, clap(0.6), 1.5)
    return normalize_peak(reverb(out, 1.5, 0.25), -3.0)


def brass(notes, seconds, level=1.0):
    t = times(seconds + 0.2)
    tone = np.zeros_like(t)
    for note in notes:
        tone += saw(midi(note), t, 30) + saw(midi(note) * 1.003, t, 30)
    cutoff_env = 600 + 3500 * np.exp(-t * 6)
    filtered = np.zeros_like(t)
    blocks = 16
    for i in range(blocks):
        a, b = i * len(t) // blocks, (i + 1) * len(t) // blocks
        filtered[a:b] = lowpass(tone, cutoff_env[a])[a:b]
    return filtered / len(notes) * env(t, 0.015, 0.6, 0.5, seconds, 0.2) * level


def stinger_milestone():
    out = one_shot(1.7)
    place(out, brass([62, 69, 74], 0.18, 0.9), 0.0)
    place(out, brass([65, 72, 77], 0.7, 1.0), 0.2)
    place(out, taiko(0.8), 0.2)
    return normalize_peak(reverb(out, 1.2, 0.25), -1.0)


def stinger_new_high_score():
    out = one_shot(3.3)
    for i, note in enumerate([62, 65, 69, 74, 77, 81]):
        place(out, pluck(note, 0.3, 0.7, 5000), i * 0.12)
    place(out, brass([62, 69, 74, 78], 1.8, 1.0), 0.75)
    place(out, taiko(0.9), 0.75)
    place(out, hat(0.6, True), 0.75)
    for i, note in enumerate([86, 90, 93]):
        place(out, koto(note, 1.5, 0.4), 1.0 + i * 0.1)
    return normalize_peak(reverb(out, 2.0, 0.3), -1.0)


def stinger_warden():
    out = one_shot(3.3)
    for at, pitch in ((0.0, 0.8), (0.35, 0.8), (0.7, 1.0), (1.2, 0.7)):
        place(out, taiko(1.0, pitch), at)
    horn = brass([38, 45], 2.0, 1.2)
    place(out, lowpass(horn, 700), 1.2)
    return normalize_peak(reverb(out, 2.4, 0.35, 2500), -1.0)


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


def sfx_spawn_tell():
    t = times(0.5)
    noise = lowpass(RNG.standard_normal(len(t)), 700)
    swell = np.sin(np.pi * np.clip(t / 0.5, 0, 1)) ** 2
    return noise * swell * 1.4 + np.sin(2 * np.pi * 65 * t) * swell * 0.25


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

    print("music: run A (128 BPM, D minor, 3 stems)")
    for name, stem in zip(("base", "drive", "peak"), run_track(128, 16, D_MINOR_PROGRESSION, hard=False)):
        write_ogg(os.path.join(music, f"mus_run_a_{name}.ogg"), stem)
    print("music: run B (140 BPM, F minor, 3 stems)")
    for name, stem in zip(("base", "drive", "peak"), run_track(140, 16, F_MINOR_PROGRESSION, hard=True)):
        write_ogg(os.path.join(music, f"mus_run_b_{name}.ogg"), stem)
    print("music: menu and game over")
    write_ogg(os.path.join(music, "mus_menu.ogg"), menu_track())
    write_ogg(os.path.join(music, "mus_gameover.ogg"), gameover_track())

    print("stingers")
    write_ogg(os.path.join(stingers, "stinger_wave_up.ogg"), stinger_wave_up())
    write_ogg(os.path.join(stingers, "stinger_milestone.ogg"), stinger_milestone())
    write_ogg(os.path.join(stingers, "stinger_newhighscore.ogg"), stinger_new_high_score())
    write_ogg(os.path.join(stingers, "stinger_warden.ogg"), stinger_warden())

    print("sfx")
    one_shots = {
        "sfx_key_correct": sfx_key_correct,
        "sfx_key_wrong": sfx_key_wrong,
        "sfx_slash_light": sfx_slash_light,
        "sfx_slash_heavy": sfx_slash_heavy,
        "sfx_enemy_pop": sfx_enemy_pop,
        "sfx_chord_spin": sfx_chord_spin,
        "sfx_hit_taken": sfx_hit_taken,
        "sfx_spawn_tell": sfx_spawn_tell,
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
