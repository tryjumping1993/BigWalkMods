# The fireworks' bursts, made here (the game's own flare has a launch sound and a small pop; the big shells Winter Walk adds
# need a bang to go with them; 2026-12-16).
#
#   python tools\fireworksound.py [--preview]
#
# writes mono 44.1 kHz WAVs into unity\Assets\Audio\Firework\ (committed; the Island Gear pack holds them on switched-off
# AudioSources named "Firework Sound ...", and winterwalk\Fireworks.cs plays copies of those, each shell's as long after its
# flash as sound takes to come from there):
#
#   FireworkBoomA, B, C   a shell bursting some way off: a crack, the thump under it, and its echo rolling off the mountain
#   FireworkCrackle       glitter: a spit of small dry snaps dying away
#
# Only noise is used, shaped by gentle filters: a sine in a thump rings like struck metal (the first footsteps did, 2026-12-13).
# Nobody heard these when they were made (Claude cannot): the levels are by measurement, the judging is the user's.
import os
import sys

import numpy as np
from scipy import signal
from scipy.io import wavfile

SR = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "unity", "Assets", "Audio", "Firework")


def low(x, hz, order=2): return signal.sosfilt(signal.butter(order, hz, "lowpass", fs=SR, output="sos"), x)
def high(x, hz, order=1): return signal.sosfilt(signal.butter(order, hz, "highpass", fs=SR, output="sos"), x)
def unit(x): return x / (np.sqrt(np.mean(x * x)) + 1e-12)


def boom(rng, size):
    """size 1: a middling shell; larger is deeper and longer"""
    n = int(SR * 3.0)
    t = np.arange(n) / SR
    noise = lambda: rng.standard_normal(n)
    crack = high(low(noise(), 3400.0, 1), 240.0) * np.exp(-t / 0.018) * np.minimum(1, t / 0.0012)
    # (little of it under 55 Hz: the first try's energy lay at 60 to 85 Hz, which small speakers do not play at all)
    thump = unit(high(low(noise(), 150.0 / size), 55.0, 2)) * np.exp(-t / (0.15 * size)) * np.minimum(1, t / 0.006)
    body = unit(high(low(noise(), 620.0 / size, 1), 90.0)) * np.exp(-t / (0.11 * size)) * np.minimum(1, t / 0.003)
    direct = 0.6 * crack + 0.72 * thump + 0.68 * body
    # the echo: the same bang back from a dozen faces of the mountain, later, duller and softer each time, run together
    tail = np.zeros(n)
    for k in range(16):
        at = 0.16 + 1.5 * (k / 15.0) ** 1.35 + rng.uniform(-0.03, 0.03)
        d = int(at * SR)
        if d >= n: continue
        back = low(direct, 900.0 / (1 + 3.0 * at), 1)
        tail[d:] += back[: n - d] * 0.34 * np.exp(-at / 0.62) * rng.uniform(0.6, 1.2)
    rumble = unit(high(low(noise(), 190.0, 2), 60.0)) * 0.08 * np.minimum(1, t / 0.25) * np.exp(-t / 0.75)
    out = direct + tail + rumble
    out *= np.minimum(1, (n - np.arange(n)) / (0.35 * SR))
    return out


def crackle(rng):
    n = int(SR * 1.9)
    out = np.zeros(n)
    for _ in range(170):
        at = int(min(0.98, rng.beta(1.6, 2.4)) * (n - 2000))
        w = int(SR * rng.uniform(0.002, 0.007))
        snap = high(low(rng.standard_normal(w + 200), 6500.0, 1), 900.0)[200:] * np.exp(-np.arange(w) / (w * 0.22))
        out[at: at + w] += snap * rng.uniform(0.15, 1.0) ** 1.6
    t = np.arange(n) / SR
    return out * np.minimum(1, t / 0.08) * np.exp(-np.maximum(0, t - 0.7) / 0.55) * np.minimum(1, (n - np.arange(n)) / (0.2 * SR))


def main():
    os.makedirs(OUT, exist_ok=True)
    rng = np.random.default_rng(1216)
    for name, x in (("FireworkBoomA", boom(rng, 1.0)), ("FireworkBoomB", boom(rng, 1.22)), ("FireworkBoomC", boom(rng, 0.84)), ("FireworkCrackle", crackle(rng))):
        x = x - np.mean(x)
        x = x / np.max(np.abs(x)) * 10 ** (-3 / 20)
        wavfile.write(os.path.join(OUT, name + ".wav"), SR, (x * 32767).astype(np.int16))
        if "--preview" in sys.argv:
            f, p = signal.welch(x, SR, nperseg=8192)
            c = 2 ** (np.sum(np.log2(np.maximum(f[1:], 1)) * p[1:]) / np.sum(p[1:]))
            first = 20 * np.log10(np.sqrt(np.mean(x[: SR // 10] ** 2))); late = 20 * np.log10(np.sqrt(np.mean(x[SR: SR + SR // 4] ** 2)) + 1e-9)
            print("%-16s %.2f s, centre %.0f Hz, first 100 ms %.1f dB, after 1 s %.1f dB" % (name, len(x) / SR, c, first, late))


main()
