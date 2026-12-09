# The hookshot's (grapple beam's) sounds, made here (the base game has nothing like it to borrow from).
#
#   python tools\hooksound.py [--preview]
#
# writes mono 44.1 kHz WAVs into unity\Assets\Audio\Hook\ (committed, as the fire's are: the Island Gear pack holds
# them on switched-off AudioSources named "Hook Sound ...", and winterwalk\HookshotDriver.cs plays copies of those):
#
#   HookFire   once   the beam leaving the gun: a click, a zap that falls from a shriek to a buzz, a spit of crackle
#   HookReel   loop   the beam drawing a player in: a mains hum with a buzzing edge and a dense crackle (pitched up
#                     with speed while it plays)
#   HookLand   once   arriving: a low thump, a slap of noise, a short fizzle as the beam lets go
#
# --preview prints the level and peak of each and how the loop's seam compares with the rest. Nobody heard these when
# they were made (Claude cannot): the levels are by measurement, the judging is the user's.
import os
import sys

import numpy as np
from scipy import signal
from scipy.io import wavfile

SR = 44100
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "unity", "Assets", "Audio", "Hook")


def band(x, lo=None, hi=None, order=2):
    if lo and hi: sos = signal.butter(order, [lo, hi], "bandpass", fs=SR, output="sos")
    elif lo: sos = signal.butter(order, lo, "highpass", fs=SR, output="sos")
    else: sos = signal.butter(order, hi, "lowpass", fs=SR, output="sos")
    return signal.sosfilt(sos, x)


def env(n, attack, decay):
    t = np.arange(n) / SR
    a = np.minimum(1.0, t / max(attack, 1e-4))
    return a * np.exp(-t / decay)


def ticks(n, rate, rng, lo=1500.0, hi=7000.0, snap=0.2, width=0.004):
    """Crackle: single ticks, each a few milliseconds of band-passed noise dying away; mostly small, a few snaps."""
    out = np.zeros(n)
    count = int(rate * n / SR)
    for _ in range(count):
        at = rng.integers(0, n)
        w = int(SR * width * rng.uniform(0.5, 1.8))
        if w < 8: continue
        amp = rng.uniform(0.1, 0.5) if rng.random() > snap else rng.uniform(0.7, 1.4)
        burst = band(rng.standard_normal(w), lo, hi) * np.exp(-np.arange(w) / (w * 0.3))
        end = min(n, at + w)
        out[at:end] += burst[: end - at] * amp
        if at + w > n: out[: at + w - n] += burst[n - at:] * amp      # (wrapped, so a loop has no tick cut at its seam)
    return out


def fire(rng):
    n = int(SR * 0.55)
    t = np.arange(n) / SR
    # the zap: a sine that falls from a shriek to a buzz, shaken by a fast tremble
    freq = 5200.0 * np.exp(-t / 0.045) + 420.0 + 60.0 * np.sin(2 * np.pi * 70.0 * t)
    phase = 2 * np.pi * np.cumsum(freq) / SR
    zap = np.sin(phase) * env(n, 0.002, 0.11) * 0.7
    buzz = np.sign(np.sin(phase * 0.25)) * band(rng.standard_normal(n), hi=2500.0) * 0.15 * env(n, 0.004, 0.2)
    click = band(rng.standard_normal(n), lo=1800.0) * env(n, 0.0005, 0.006) * 1.6
    thump = np.sin(2 * np.pi * np.cumsum(150.0 * np.exp(-t / 0.05) + 60.0) / SR) * env(n, 0.002, 0.07) * 0.8
    spit = ticks(n, 120, rng) * env(n, 0.005, 0.22) * 0.9
    return zap + buzz + click + thump + spit


def reel(rng, seconds=1.6, fade=0.12):
    n = int(SR * seconds)
    m = n + int(SR * fade)
    t = np.arange(m) / SR
    # a hum on whole cycles over the loop, a sawtooth's buzz over it, wobbled by slow random flutter
    cycles = 100
    hz = cycles / seconds
    hum = signal.sawtooth(2 * np.pi * hz * t) * 0.5 + np.sin(2 * np.pi * hz * 2 * t) * 0.35
    hum = band(hum, hi=2200.0)
    flutter = band(rng.standard_normal(m + SR), hi=14.0)[SR:]
    flutter = 0.75 + 0.25 * np.tanh(flutter / (flutter.std() + 1e-9))
    shimmer = band(rng.standard_normal(m), 2200.0, 6500.0) * (0.3 + 0.7 * flutter) * 0.18
    body = hum * flutter * 0.5 + shimmer
    # the seam: its tail is faded into its head
    k = int(SR * fade)
    out = body[:n].copy()
    ramp = np.linspace(0.0, 1.0, k)
    out[:k] = out[:k] * np.sqrt(ramp) + body[n:n + k] * np.sqrt(1.0 - ramp)
    out += ticks(n, 90, rng, 1200.0, 6500.0, 0.25) * 0.55
    return out


def land(rng):
    n = int(SR * 0.45)
    t = np.arange(n) / SR
    thump = np.sin(2 * np.pi * np.cumsum(130.0 * np.exp(-t / 0.06) + 48.0) / SR) * env(n, 0.002, 0.11) * 1.1
    slap = band(rng.standard_normal(n), 350.0, 2000.0) * env(n, 0.001, 0.035) * 0.9
    fizz = ticks(n, 70, rng, 2000.0, 8000.0, 0.15) * env(n, 0.01, 0.16) * 0.55
    return thump + slap + fizz


def finish(x, peak=0.85):
    x = np.tanh(x * 1.1)
    x = x - x.mean()
    x = x * (peak / (np.abs(x).max() + 1e-9))
    return x


def main():
    preview = "--preview" in sys.argv
    os.makedirs(OUT, exist_ok=True)
    rng = np.random.default_rng(20261209)
    for name, make in (("HookFire", fire), ("HookReel", reel), ("HookLand", land)):
        x = finish(make(rng))
        wavfile.write(os.path.join(OUT, name + ".wav"), SR, (x * 32767).astype(np.int16))
        if preview:
            rms = float(np.sqrt(np.mean(x * x)))
            print("%-9s %5.2f s  rms %.3f (%5.1f dB)  peak %.2f" % (name, len(x) / SR, rms, 20 * np.log10(rms + 1e-9), np.abs(x).max()))
            if name == "HookReel":
                k = int(SR * 0.05)
                seam = float(np.sqrt(np.mean(np.concatenate([x[-k:], x[:k]]) ** 2)))
                print("          seam rms %.3f against %.3f over the whole" % (seam, rms))


if __name__ == "__main__":
    main()
