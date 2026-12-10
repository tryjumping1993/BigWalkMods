# The Dino Fight Club's sounds, made here (the base game has no fight, bell or bellow in it to borrow from).
#
#   python tools\fightsound.py [--preview <dir>]
#
# writes mono 44.1 kHz 16-bit WAVs into unity\Assets\Audio\Fight\, each a one-shot with its peak at -1 dBFS:
#
#   FightBell     the ring's bell, struck once: a bright metallic strike that rings about 2 s
#   FightThud     a two-tonne body slamming into another: a deep thump, a knock of bone, a little dust
#   FightClash    horn on bone, heads meeting: a hard crack and a short dry knock, then two smaller clacks
#   FightWhoosh   a heavy spiked tail swung through the air: a swish rising and falling in pitch and loudness
#   FightBellow   a short angry bellow: a rough growl round 70-110 Hz, a snort before it, breath after it
#   FightSnort    a short nasal blast of breath, fluttering, with a low grunt in it
#   FightChime    a prize arriving: three quick bell notes going up (C, E, G), ringing out
#   FightFanfare  a golden prize: five bell notes going up to a held top C with a shimmer over it
#
# How each is made:
# - Bells (FightBell, the chime's and fanfare's notes) are modes: damped sines, each split into a pair a few Hz apart
#   (a real bell is never quite round, and the pair beats), higher modes dying sooner. The ring's bell takes the
#   ratios of a thin dome (1, 2.83, 5.42, 8.86, 13.2, the shell's bending modes) with a few weaker ones between, and
#   a hammer's click and a spray of short high clangs at the strike. The prize notes keep near-harmonic partials (1,
#   2, 3, then 4.2 and 5.4 that die fast) so they read as notes, not as clangs; the fanfare's top note is struck as
#   a chord, rolled softly and glittered with tiny high pings, its pairs beating as a shimmer.
# - Impacts (thud, clash) are an impulse ringing a few modes, with the size of the thing in how long each rings: a
#   body's thump is a sine falling from about 90 to 46 Hz under low noise (flesh), with a knock of bone at 240 Hz to
#   1.15 kHz and a second, smaller thump as the weight settles; horn on bone is a crack of high noise a few ms long
#   and modes from 520 Hz to 3.8 kHz that die in 10-40 ms (wood and bone ring briefly; metal would ring for seconds).
#   Grit is single ticks of band-passed noise, quieter as the dust settles.
# - The whoosh is dull noise through a band-pass whose centre follows the swing (about 150 to 830 Hz and back), a
#   brighter rush over it at the fastest, air pushed under it, a narrow whistle from the spikes 3.1 times up and an
#   irregular flutter as they pass.
# - The voice (bellow, snort) is a source and a filter, as speech is made: puffs of air from the throat (Rosenberg
#   pulses), each period and puff a little off (jitter, shimmer), every other period longer and weaker in places
#   (a growl an octave down, as big animals' roars have), driven into clipping (each puff's size and an irregular
#   rattle put on after, so the clipping does not even them out), and creaking as it dies away; then
#   four formants of a long throat that open and close (two banks of resonators cross-faded), breath noise pulsed
#   with the puffs, and a snort through the nose (noise with a nasal notch at 750 Hz, fluttering) before it.
#
# Every sound has its own seeded random generator, so the WAVs come out the same on every run. --preview writes a
# spectrogram of each (log frequency 25 Hz to 16 kHz above, linear 0 to 800 Hz below, where the bellow's pitch
# shows) and a sheet of all, and prints for each the energy by band and the checks: how fast each dies away,
# where the whoosh's pitch peaks, the bellow's and the snort's pitch. Nobody heard these when they were made (Claude cannot): the
# levels are by measurement, the judging is the user's.
import os
import sys

import numpy as np
from scipy import signal
from scipy.io import wavfile

SR = 44100
PEAK = 10 ** (-1.0 / 20.0)          # -1 dBFS
PRE = 0.002                         # every sound starts 2 ms in, so the fade-in touches only silence
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "unity", "Assets", "Audio", "Fight")


# ---------------------------------------------------------------------------------------------------- the pieces

def white(n, rng):
    return rng.standard_normal(n)


def band(x, lo=None, hi=None, order=2):
    if lo and hi: sos = signal.butter(order, [lo, hi], "bandpass", fs=SR, output="sos")
    elif lo: sos = signal.butter(order, lo, "highpass", fs=SR, output="sos")
    else: sos = signal.butter(order, hi, "lowpass", fs=SR, output="sos")
    return signal.sosfilt(sos, x)


def unit(x):
    return x / (np.sqrt(np.mean(x * x)) + 1e-12)


def peak1(x):
    return x / (np.abs(x).max() + 1e-12)


def times(n):
    return np.arange(n) / SR


def env(n, attack, decay, start=0.0):
    """0 before `start`, then up over `attack` seconds (a raised cosine) and dying away by e every `decay` seconds."""
    t = times(n) - start
    a = np.where(t < 0, 0.0, np.where(t < attack, 0.5 - 0.5 * np.cos(np.pi * np.clip(t / max(attack, 1e-5), 0, 1)), 1.0))
    return a * np.exp(-np.maximum(t, 0.0) / decay)


def gusts(n, rate, rng, lo=0.0, hi=1.0, power=1.0):
    """A slow random curve between lo and hi that changes about `rate` times a second."""
    x = band(white(n + SR, rng), hi=rate, order=2)[SR:]
    x = (x - x.mean()) / (x.std() + 1e-12)
    x = 0.5 + 0.5 * np.tanh(x * 0.9)
    return lo + (hi - lo) * x ** power


def ticks(n, rate, rng, density, band_hz=(1500.0, 7000.0), small=(0.0003, 0.002), level=1.0):
    """Grit: about `rate` ticks a second, each a few ms of band-passed noise dying away; `density` (0..1 a sample)
    says when they fall."""
    out = np.zeros(n)
    at = rng.integers(0, n, rng.poisson(rate * n / SR))
    keep = rng.random(len(at)) < density[at] / max(density.max(), 1e-9)
    for start in at[keep]:
        tau = rng.uniform(*small)
        centre = np.exp(rng.uniform(np.log(band_hz[0]), np.log(band_hz[1])))
        length = int(tau * 7 * SR) + 8
        burst = band(white(length, rng) * np.exp(-np.arange(length) / (tau * SR)), centre * 0.7, min(centre * 1.5, SR * 0.45), 1)
        burst *= rng.lognormal(-0.7, 0.6) / (np.abs(burst).max() + 1e-9)
        idx = start + np.arange(length)
        idx = idx[idx < n]
        out[idx] += burst[:len(idx)]
    return out * level


def modes(n, freqs, taus, gains, rng, start=0.0, pair=0.0, attack=0.0008):
    """A struck thing: damped sines from `start` (each from zero, so no step), each split into a pair `pair` apart
    (a fraction of its frequency) that beat."""
    t = times(n) - start
    live = t >= 0
    tl = t[live]
    out = np.zeros(n)
    ramp = np.minimum(tl / attack, 1.0) if attack > 0 else 1.0
    for f, tau, g in zip(freqs, taus, gains):
        if f >= SR * 0.45: continue
        d = pair * rng.uniform(0.4, 1.0) * rng.choice([-1.0, 1.0])
        w = rng.uniform(0.22, 0.38)                                    # the pair's weaker half: the beat never quite dies
        s = (1 - w) * np.sin(2 * np.pi * f * (1 - d) * tl) + w * np.sin(2 * np.pi * f * (1 + d) * tl)
        out[live] += g * np.exp(-tl / tau) * s * ramp
    return out


def ring(x, freqs, taus, gains):
    """x (an impulse, a short burst) ringing modes: convolved with their damped sines."""
    length = int(max(taus) * 7 * SR)
    t = times(length)
    ir = sum(g * np.exp(-t / tau) * np.sin(2 * np.pi * f * t) for f, tau, g in zip(freqs, taus, gains))
    return signal.fftconvolve(x, ir)[:len(x)]


def swept(x, cutoff, q):
    """x through a band-pass (state variable; q is its damping, small = narrow) whose centre moves."""
    out = np.zeros(len(x))
    f = 2.0 * np.sin(np.pi * np.minimum(cutoff, SR / 6.5) / SR)
    low = bandv = 0.0
    for i in range(len(x)):
        low += f[i] * bandv
        high = x[i] - low - q * bandv
        bandv += f[i] * high
        out[i] = bandv
    return out


def resonators(x, freqs, widths, gains):
    """x through resonators side by side (formants): each `width` Hz wide at its centre."""
    out = np.zeros(len(x))
    for f, bw, g in zip(freqs, widths, gains):
        b, a = signal.iirpeak(f, f / bw, fs=SR)
        out += g * signal.lfilter(b, a, x)
    return out


def glottal(n, f0, rng, jitter=0.03, shimmer=0.2, sub=None, oq=0.62, sq=2.4):
    """A throat's buzz: one Rosenberg puff of air a period, each period (jitter: a number, or one a sample) and puff
    (shimmer) a little off; where `sub` (0..1 a sample) is up, every other period is longer and weaker, which puts a
    growl an octave down. Returns the derivative of the flow with every puff the same size (what the mouth sends
    out: clip it here, so the clipping does not even out the puffs) and each puff's size, a sample at a time
    (multiply by it after)."""
    flow = np.zeros(n + SR // 10)
    gain = np.zeros(n + SR // 10)
    jit = np.broadcast_to(np.asarray(jitter, float), (n,))
    pos, k = PRE * SR, 0
    while pos < n:
        i = min(int(pos), n - 1)
        period = SR / f0[i] * (1 + jit[i] * rng.standard_normal())
        amp = rng.lognormal(0.0, shimmer)
        if sub is not None and k % 2:
            period *= 1 + 0.2 * sub[i]
            amp *= 1 - 0.7 * sub[i]
        length = int(period)
        tp = max(int(length * oq * sq / (1 + sq)), 2)
        tn = max(int(length * oq / (1 + sq)), 2)
        puff = np.concatenate([0.5 - 0.5 * np.cos(np.pi * np.arange(tp) / tp), np.cos(0.5 * np.pi * np.arange(tn) / tn)])
        j = int(pos)
        flow[j:j + len(puff)] += puff
        gain[j:j + int(period) + 1] = amp
        pos += period
        k += 1
    return np.diff(flow[:n], prepend=0.0), gain[:n]


def contour(n, points):
    """A curve through (time, value) points."""
    tt, vv = zip(*points)
    return np.interp(times(n), tt, vv)


# ---------------------------------------------------------------------------------------------------- the sounds

def bell():
    rng = np.random.default_rng(1101)
    n = int(2.3 * SR)
    t = times(n)
    f0 = 560.0
    ratios = [1.0, 1.19, 2.83, 3.47, 5.42, 6.31, 8.86, 13.2]          # a dome's bending modes, weaker ones between
    gains = [0.8, 0.16, 1.0, 0.22, 0.62, 0.18, 0.42, 0.24]
    taus = [0.52, 0.4, 0.46, 0.3, 0.3, 0.19, 0.16, 0.08]
    body = modes(n, [f0 * r for r in ratios], taus, gains, rng, PRE, pair=0.0022)
    # the strike: the hammer's click, and a spray of short high clangs that are gone in a few tens of ms
    click = band(white(n, rng), 2500.0, 12000.0, 2) * env(n, 0.0002, 0.0025, PRE) * 0.9
    k = 9
    clang = modes(n, np.exp(rng.uniform(np.log(3200.0), np.log(10500.0), k)), rng.uniform(0.012, 0.045, k),
                  rng.uniform(0.08, 0.22, k), rng, PRE)
    return body + click + clang, 0.3


def thud():
    rng = np.random.default_rng(2203)
    n = int(0.6 * SR)
    t = times(n)
    tl = np.maximum(t - PRE, 0.0)
    # the thump: a sine falling from about 90 Hz to 48 as the bodies give, with a little of its octave
    phase = 2 * np.pi * np.cumsum(46.0 + 44.0 * np.exp(-tl / 0.05)) / SR
    boom = (np.sin(phase) + 0.25 * np.sin(2 * phase) * np.exp(-tl / 0.06)) * env(n, 0.004, 0.095, PRE)
    # a second, smaller one as the weight settles
    tl2 = np.maximum(t - PRE - 0.11, 0.0)
    boom2 = np.sin(2 * np.pi * np.cumsum(40.0 + 26.0 * np.exp(-tl2 / 0.04)) / SR) * env(n, 0.006, 0.07, PRE + 0.11) * 0.32
    flesh = unit(band(white(n, rng), hi=380.0, order=2)) * env(n, 0.002, 0.05, PRE) * 0.28
    slap = unit(band(white(n, rng), 500.0, 2600.0, 2)) * env(n, 0.0008, 0.012, PRE) * 0.28
    # the knock of bone under it
    hit = np.zeros(n)
    m = int(0.002 * SR)
    i0 = int(PRE * SR)
    hit[i0:i0 + m] = white(m, rng) * np.hanning(m)
    knock = peak1(ring(hit, [240.0, 410.0, 690.0, 1150.0], [0.05, 0.035, 0.02, 0.012], [1.0, 0.75, 0.45, 0.25])) * 0.55
    # sand thrown up: a hiss and grit, coming a moment after
    dust_env = env(n, 0.02, 0.15, PRE + 0.012)
    dust = unit(band(white(n, rng), 1500.0, 6000.0, 2)) * dust_env * 0.035
    grit = ticks(n, 260.0, rng, dust_env, (1500.0, 7000.0), level=0.11) * dust_env / dust_env.max()
    x = boom + boom2 + flesh + slap + knock + dust + grit
    return np.tanh(x * 1.3) / 1.3, 0.12


def clash():
    rng = np.random.default_rng(3307)
    n = int(0.45 * SR)
    freqs = np.array([520.0, 1180.0, 1900.0, 2750.0, 3800.0])
    taus = [0.04, 0.03, 0.022, 0.015, 0.01]                            # wood and bone ring briefly
    gains = [0.7, 1.0, 0.8, 0.55, 0.35]
    x = np.zeros(n)
    # the first meeting, then two smaller clacks as the horns knock again
    for at, size, scale in ((PRE, 1.0, 1.0), (PRE + 0.022, 0.38, 1.07), (PRE + 0.047, 0.18, 0.94)):
        i0 = int(at * SR)
        m = int(0.001 * SR)
        hit = np.zeros(n)
        hit[i0:i0 + m] = np.sin(np.pi * np.arange(m) / m) + 0.5 * white(m, rng) * np.hanning(m)
        knock = ring(hit, freqs * scale, taus, gains)
        crack = band(white(n, rng), lo=1800.0, order=2) * env(n, 0.0002, 0.0025, at)
        x += size * (0.8 * peak1(knock) + 1.0 * peak1(crack))
    tl = np.maximum(times(n) - PRE, 0.0)
    skull = np.sin(2 * np.pi * np.cumsum(75.0 + 60.0 * np.exp(-tl / 0.02)) / SR) * env(n, 0.002, 0.035, PRE) * 0.35
    grit_env = env(n, 0.01, 0.08, PRE + 0.005)
    grit = ticks(n, 140.0, rng, grit_env, (2000.0, 8000.0), level=0.07) * grit_env / grit_env.max()
    return x + skull + grit, 0.1


def whoosh():
    rng = np.random.default_rng(4409)
    n = int(0.55 * SR)
    t = times(n)
    tp = 0.3
    shape = np.where(t < tp, np.exp(-0.5 * ((t - tp) / 0.12) ** 2), np.exp(-0.5 * ((t - tp) / 0.075) ** 2))
    centre = 150.0 + 680.0 * shape
    dull = band(white(n, rng), hi=2500.0, order=1)                     # a big thing moves air low
    swish = unit(swept(dull, centre, 0.7)) * shape ** 1.2
    rush = unit(swept(white(n, rng), centre * 2.3, 0.9)) * shape ** 2.4 * 0.3
    whistle = unit(swept(white(n, rng), centre * 3.1, 0.1)) * shape ** 2.2 * 0.16
    push = unit(band(white(n, rng), hi=150.0, order=2)) * shape ** 1.5 * 0.45
    # the spikes passing: an irregular flutter round 30 a second, most at the fastest
    flutter = 1.0 + 0.3 * shape * np.tanh(unit(band(white(n, rng), 22.0, 42.0, 2)))
    return band((swish + rush + whistle) * flutter + push, hi=5000.0, order=2), 0.06


def bellow():
    rng = np.random.default_rng(5501)
    n = int(1.2 * SR)
    t = times(n)
    f0 = contour(n, [(0.0, 80.0), (0.08, 92.0), (0.3, 106.0), (0.6, 98.0), (0.9, 86.0), (1.2, 64.0)])
    f0 *= 1.0 + 0.05 * np.tanh(unit(band(white(n + SR, rng), hi=6.0, order=2)[SR:]))   # the pitch wanders
    f0 *= 1.0 + 0.03 * np.tanh(unit(band(white(n + SR, rng), 10.0, 25.0, 2)[SR:]))    # and trembles
    sub = gusts(n, 3.0, rng, 0.45, 1.0) * contour(n, [(0.0, 0.0), (0.15, 0.4), (0.3, 1.0), (0.9, 1.0), (1.05, 0.5), (1.2, 0.3)])
    jitter = contour(n, [(0.0, 0.06), (0.15, 0.045), (0.85, 0.045), (1.05, 0.1), (1.2, 0.12)])   # creaking as it dies
    src, gain = glottal(n, f0, rng, jitter=jitter, shimmer=0.25, sub=sub)
    rattle = 1.0 + 0.5 * np.tanh(unit(band(white(n, rng), 18.0, 38.0, 2)))          # an irregular growl in the throat
    flow = np.cumsum(src) * gain
    src = np.tanh(unit(src) * 1.1) * gain * rattle                                    # pressed hard: clipped
    # breath noise in the throat, pulsed with each puff
    puffs = flow / (flow.max() + 1e-9)
    aspir = unit(band(white(n, rng), 300.0, 5000.0, 2)) * (0.25 + puffs) * 0.7
    voiced = src + aspir
    # a long throat's formants, opening and closing
    shut = resonators(voiced, [230.0, 560.0, 1100.0, 2100.0], [90.0, 130.0, 220.0, 320.0], [1.0, 0.75, 0.45, 0.25])
    wide = resonators(voiced, [360.0, 820.0, 1450.0, 2400.0], [110.0, 160.0, 260.0, 360.0], [1.0, 0.8, 0.5, 0.28])
    o = contour(n, [(0.0, 0.15), (0.3, 1.0), (0.75, 0.9), (1.2, 0.25)])
    mouth = unit((1 - o) * shut + o * wide)
    chest = unit(band(src, hi=180.0, order=2)) * 0.5
    voice = (mouth + chest) * env(n, 0.06, 1e9, PRE + 0.05) * contour(n, [(0.0, 1.0), (0.75, 1.0), (1.2, 0.0)]) ** 1.3
    voice *= gusts(n, 7.0, rng, 0.75, 1.0)
    # a snort before it, breath after it
    nose = snort_noise(n, rng)
    snort = nose * env(n, 0.008, 0.05, PRE) * 0.9
    exhale = unit(band(white(n, rng), 250.0, 3500.0, 2)) * contour(n, [(0.0, 0.0), (0.85, 0.0), (1.02, 0.35), (1.2, 0.0)])
    x = voice + snort + exhale * 0.4
    return np.tanh(x * 0.55), 0.12


def snort_noise(n, rng):
    """Breath blown through the nose: noise with the nose's resonances and its notch, fluttering as the nostrils
    flap."""
    x = band(white(n, rng), hi=4500.0, order=2)
    x = resonators(x, [260.0, 1150.0, 2700.0], [220.0, 380.0, 900.0], [1.0, 0.7, 0.45]) + 0.15 * x
    b, a = signal.iirnotch(750.0, 2.5, fs=SR)
    x = signal.lfilter(b, a, x)
    flap = 1.0 + 0.6 * np.tanh(unit(band(white(n, rng), 25.0, 45.0, 2)) * 1.4)
    return unit(x) * flap


def snort():
    rng = np.random.default_rng(6607)
    n = int(0.5 * SR)
    t = times(n)
    blast = snort_noise(n, rng) * env(n, 0.009, 1e9, PRE) * contour(n, [(0.0, 1.0), (0.07, 1.0), (0.5, 0.0)]) ** 2.2
    puff = unit(band(white(n, rng), 40.0, 220.0, 2)) * env(n, 0.006, 0.04, PRE) * 0.6
    f0 = contour(n, [(0.0, 76.0), (0.12, 72.0), (0.3, 60.0), (0.5, 56.0)])
    src, gain = glottal(n, f0, rng, jitter=0.04, shimmer=0.25)
    src = np.tanh(unit(src) * 0.9) * gain
    grunt = resonators(src, [230.0, 520.0, 1000.0], [90.0, 130.0, 220.0], [1.0, 0.6, 0.3])
    grunt = unit(grunt + 0.6 * unit(band(src, hi=170.0, order=2)))
    grunt *= env(n, 0.03, 1e9, PRE + 0.025) * contour(n, [(0.0, 1.0), (0.12, 1.0), (0.3, 0.0), (0.5, 0.0)]) * 0.55
    return np.tanh((blast + puff + grunt) * 0.9), 0.08


def note(n, start, f0, rng, level=1.0, length=1.0, pair=0.0008):
    """One bell note at `start`: near-harmonic partials (so it reads as a note), its high ones dying fast, a click."""
    ratios = [1.0, 2.0, 3.0, 4.2, 5.4]
    gains = [1.0, 0.45, 0.15, 0.12, 0.08]
    taus = [0.45 * length, 0.27 * length, 0.16 * length, 0.07, 0.04]
    x = modes(n, [f0 * r for r in ratios], taus, gains, rng, start, pair=pair)
    x += band(white(n, rng), 3000.0, 12000.0, 2) * env(n, 0.0002, 0.0015, start) * 0.12
    return x * level


C6, E6, G6, C7 = 1046.5, 1318.5, 1568.0, 2093.0
E5, G5 = 659.25, 784.0


def chime():
    rng = np.random.default_rng(7703)
    n = int(1.3 * SR)
    x = note(n, PRE, C6, rng, 0.8) + note(n, PRE + 0.1, E6, rng, 0.85) + note(n, PRE + 0.2, G6, rng, 1.0, 1.25)
    return x, 0.35


def fanfare():
    rng = np.random.default_rng(8807)
    n = int(2.8 * SR)
    t = times(n)
    x = np.zeros(n)
    for i, f in enumerate((E5, G5, C6, E6, G6)):
        x += note(n, PRE + 0.1 * i, f, rng, 0.62 + 0.06 * i, 0.8)
    top = PRE + 0.55
    # the held top C, struck as a chord, its pairs beating as a shimmer
    x += note(n, top, C7, rng, 1.0, 2.6, pair=0.0016)
    x += note(n, top, G6, rng, 0.45, 2.4, pair=0.0016)
    x += note(n, top, E6, rng, 0.35, 2.4, pair=0.0016)
    x += note(n, top, C6, rng, 0.4, 2.6, pair=0.0016)
    # rolled softly, as a glockenspiel player holds a note
    roll = top + 0.15
    k = 0
    while roll < top + 1.75:
        fade = 1.0 - (roll - top) / 1.9
        x += note(n, roll, (C7, G6)[k % 2], rng, 0.16 * fade * rng.uniform(0.8, 1.15), 0.5)
        roll += 1.0 / 14.0 * rng.uniform(0.9, 1.1)
        k += 1
    # glitter: tiny high pings over the hold
    gl = 60
    when = top + 0.05 + rng.uniform(0, 1.8, gl) ** 1.3
    for w in when:
        f = np.exp(rng.uniform(np.log(4200.0), np.log(9000.0)))
        x += modes(n, [f], [rng.uniform(0.02, 0.06)], [0.06 * np.exp(-(w - top) / 0.9) * rng.uniform(0.5, 1.2)], rng, w)
    return x, 0.45


SOUNDS = [
    ("FightBell", bell),
    ("FightThud", thud),
    ("FightClash", clash),
    ("FightWhoosh", whoosh),
    ("FightBellow", bellow),
    ("FightSnort", snort),
    ("FightChime", chime),
    ("FightFanfare", fanfare),
]


def finish(x, fade_out):
    """The low rumble under 18 Hz taken out, the ends faded (so neither clicks), the peak set to -1 dBFS."""
    x = band(x, lo=18.0, order=2)
    n = len(x)
    i = int(0.0015 * SR)
    x[:i] *= 0.5 - 0.5 * np.cos(np.pi * np.arange(i) / i)
    k = int(fade_out * SR)
    x[n - k:] *= 0.5 + 0.5 * np.cos(np.pi * np.arange(k) / (k - 1))
    return x * PEAK / (np.abs(x).max() + 1e-12)


# ---------------------------------------------------------------------------------------------------- checks

def db(v):
    return 20 * np.log10(max(v, 1e-12))


def bands_of(x):
    """Share of the energy below 150 Hz, 150 Hz-1 kHz, 1-4 kHz and above 4 kHz."""
    f, p = signal.welch(x, SR, nperseg=4096)
    total = p.sum() + 1e-30
    edges = [(0, 150), (150, 1000), (1000, 4000), (4000, SR / 2 + 1)]
    return [p[(f >= lo) & (f < hi)].sum() / total for lo, hi in edges]


def frames(x, size, hop):
    count = 1 + max(0, (len(x) - size) // hop)
    return np.stack([x[i * hop:i * hop + size] for i in range(count)]), (np.arange(count) * hop + size / 2) / SR


def checks(name, x):
    lines = []
    # how fast it dies away: the level in 10 ms frames, from its loudest
    fr, tt = frames(x, int(0.01 * SR), int(0.005 * SR))
    e = np.sqrt(np.mean(fr ** 2, axis=1))
    top = e.argmax()
    fall = []
    for d in (20, 30, 40):
        below = np.nonzero(e[top:] < e[top] * 10 ** (-d / 20))[0]
        fall.append("%d dB in %.2f s" % (d, tt[top + below[0]] - tt[top]) if len(below) else "%d dB not reached" % d)
    lines.append("loudest at %.2f s, falls " % tt[top] + ", ".join(fall))
    if name == "FightWhoosh":
        fr, tt = frames(x, int(0.02 * SR), int(0.01 * SR))
        spec = np.abs(np.fft.rfft(fr * np.hanning(fr.shape[1]), axis=1)) ** 2
        f = np.fft.rfftfreq(fr.shape[1], 1 / SR)
        use = (f > 50) & (f < 10000)
        cen = (spec[:, use] * f[use]).sum(1) / (spec[:, use].sum(1) + 1e-30)
        energy = spec.sum(1)
        ok = energy > energy.max() * 1e-4
        c, tc = cen[ok], tt[ok]
        lines.append("centroid %.0f Hz at %.2f s, highest %.0f Hz at %.2f s, %.0f Hz at %.2f s; loudest at %.2f s"
                     % (c[0], tc[0], c.max(), tc[c.argmax()], c[-1], tc[-1], tt[energy.argmax()]))
    if name in ("FightBellow", "FightSnort"):
        y = band(x, hi=1000.0, order=4)
        fr, tt = frames(y, int(0.05 * SR), int(0.025 * SR))
        e = np.sqrt(np.mean(fr ** 2, axis=1))
        lo_lag, hi_lag = int(SR / 150), int(SR / 55)
        f0s = []
        for row, level in zip(fr, e):
            if level < e.max() * 0.1: continue
            row = row - row.mean()
            ac = np.correlate(row, row, "full")[len(row) - 1:]
            lag = lo_lag + ac[lo_lag:hi_lag].argmax()
            if ac[lag] > 0.3 * ac[0]: f0s.append(SR / lag)
        if f0s:
            lines.append("pitch in %d voiced 50 ms frames: median %.0f Hz, %.0f to %.0f Hz" % (len(f0s), np.median(f0s), min(f0s), max(f0s)))
        else:
            lines.append("no clear pitch found")
    return lines


# ---------------------------------------------------------------------------------------------------- the pictures

def colour(img):
    """0..1 to a dark-blue, red, yellow, white scale."""
    stops = np.array([[0, 0, 0], [20, 10, 90], [150, 20, 110], [230, 80, 30], [250, 200, 40], [255, 255, 255]], float)
    pos = np.clip(img, 0, 1) * (len(stops) - 1)
    i = np.minimum(pos.astype(int), len(stops) - 2)
    w = (pos - i)[..., None]
    return (stops[i] * (1 - w) + stops[i + 1] * w).astype(np.uint8)


def panel(x, width, height, log, nperseg, hop, fmin, fmax, nfft=None):
    from PIL import Image
    f, tt, s = signal.spectrogram(x, SR, nperseg=nperseg, noverlap=nperseg - hop, nfft=nfft)
    d = 10 * np.log10(s + 1e-14)
    d = np.clip((d - d.max() + 80) / 80, 0, 1)
    rows = np.exp(np.linspace(np.log(fmax), np.log(fmin), height)) if log else np.linspace(fmax, fmin, height)
    img = np.stack([np.interp(rows, f, d[:, c]) for c in range(d.shape[1])], axis=1)
    pic = Image.fromarray(colour(img)).resize((width, height), Image.BILINEAR)
    return pic, rows, tt


def picture(name, x):
    from PIL import Image, ImageDraw
    dur = len(x) / SR
    width = int(np.clip(dur * 500, 640, 1400))
    top, rows_top, _ = panel(x, width, 300, True, 1024, 128, 25.0, 16000.0)
    low, rows_low, _ = panel(x, width, 200, False, 4096, 256, 0.0, 800.0, nfft=8192)
    left, gap, head = 54, 6, 22
    img = Image.new("RGB", (left + width + 8, head + 300 + gap + 200 + 22), (24, 24, 24))
    img.paste(top, (left, head))
    img.paste(low, (left, head + 300 + gap))
    dr = ImageDraw.Draw(img)
    dr.text((left, 4), "%s  %.2f s" % (name, dur), fill=(235, 235, 235))
    for hz in (25, 50, 100, 200, 500, 1000, 2000, 5000, 10000):
        y = head + int(np.interp(np.log(hz), np.log(rows_top[::-1]), np.arange(300)[::-1]))
        dr.line([(left - 4, y), (left + width, y)], fill=(90, 90, 90))
        dr.text((2, y - 6), ("%dk" % (hz // 1000)) if hz >= 1000 else str(hz), fill=(200, 200, 200))
    for hz in (100, 200, 400, 600, 800):
        y = head + 300 + gap + int((800 - hz) / 800 * 199)
        dr.line([(left - 4, y), (left + 10, y)], fill=(200, 200, 200))
        dr.text((2, y - 6), str(hz), fill=(200, 200, 200))
    step = 0.1 if dur < 1.5 else 0.25
    for k in range(int(dur / step) + 1):
        xx = left + int(k * step / dur * (width - 1))
        y0 = head + 300 + gap + 200
        dr.line([(xx, y0), (xx, y0 + 5)], fill=(200, 200, 200))
        if k % (2 if step == 0.1 else 2) == 0:
            dr.text((xx - 8, y0 + 7), "%.1f" % (k * step), fill=(200, 200, 200))
    return img


def main():
    preview = sys.argv[sys.argv.index("--preview") + 1] if "--preview" in sys.argv else None
    os.makedirs(OUT, exist_ok=True)
    if preview: os.makedirs(preview, exist_ok=True)
    pictures = []
    for name, make in SOUNDS:
        raw, fade_out = make()
        x = finish(raw, fade_out)
        wavfile.write(os.path.join(OUT, name + ".wav"), SR, np.round(x * 32767.0).astype(np.int16))
        rms = np.sqrt(np.mean(x * x))
        shares = bands_of(x)
        print("%-12s %5.2f s  peak %5.1f dB  rms %6.1f dB  ends %.4f %.4f  energy <150 %2.0f%%  150-1k %2.0f%%  1-4k %2.0f%%  >4k %2.0f%%"
              % (name, len(x) / SR, db(np.abs(x).max()), db(rms), abs(x[0]), abs(x[-1]), *[100 * s for s in shares]))
        if preview:
            for line in checks(name, x): print("             " + line)
            img = picture(name, x)
            img.save(os.path.join(preview, name + ".png"))
            pictures.append(img)
    if preview:
        from PIL import Image
        w = max(p.width for p in pictures)
        sheet = Image.new("RGB", (w, sum(p.height for p in pictures)), (24, 24, 24))
        y = 0
        for p in pictures:
            sheet.paste(p, (0, y)); y += p.height
        sheet.save(os.path.join(preview, "FightSounds.png"))


if __name__ == "__main__":
    main()
