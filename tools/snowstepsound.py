# Footsteps in soft powder, made here (the base game has no snow to borrow from: its footsteps go by the physics material
# underfoot, 47 sets from sand to marble, and on a collider with none it plays concrete, which is what the Winter Isle's
# snow sounded like until 2026-12-13). The user: "It should sound slightly muddled and bassy, like walking on soft powder."
#
#   python tools\snowstepsound.py [--preview <dir>]
#
# writes mono 44.1 kHz WAVs into unity\Assets\Audio\SnowSteps\ (committed): the island's pack holds them on switched-off
# AudioSources under "Snow Effects/Snow Steps", and winterwalk\SnowSounds.cs builds the game's own footstep set from them
# (its containers, its "footstep" bus, its volume sliders), for a physics material it gives the island's snow.
#
#   SnowWalk01..10   a step: the heel's soft thump, the powder giving way under it (a muffled crump that swells and
#                    dies away, made of many tiny breaks of snow, all dulled), a breath of powder, the toe leaving
#   SnowRun01..10    shorter and harder, a little brighter
#   SnowJump01..04   the push off: a crump and a brush of kicked powder, no heel
#   SnowLand01..05   both feet down from a jump: a deep whumpf, a longer crump, a puff of powder
#   SnowStop01..04   a shuffle to a halt: two small crumps
#   SnowSit01..03    the body down into the snow: a low plop and a long soft settling
#   SnowStand01..03  getting up: scuffs and a shuffle
#
# Soft powder is mostly air: it does not squeak or crunch as cold packed snow does, it gives, so the breaks are dull
# (band-passed low, the whole low-passed at 1.3 to 2.6 kHz) and there is a body to it, the low thump of the weight going
# in (a falling sine under 100 Hz, low-passed noise). Each variation has its own timing, balance and pitch.
#
# --preview writes a spectrogram of each and prints its length, level and peak. Nobody heard these when they were made
# (Claude cannot): the game's level for them is set by measurement in the game (SnowSounds.TestMeter), the judging is
# the user's.
import os
import sys

import numpy as np
from scipy import signal
from scipy.io import wavfile

SR = 44100
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "unity", "Assets", "Audio", "SnowSteps")


def band(x, lo=None, hi=None, order=2):
    if lo and hi: sos = signal.butter(order, [lo, hi], "bandpass", fs=SR, output="sos")
    elif lo: sos = signal.butter(order, lo, "highpass", fs=SR, output="sos")
    else: sos = signal.butter(order, hi, "lowpass", fs=SR, output="sos")
    return signal.sosfilt(sos, x)


def env(n, attack, decay, hold=0.0, shape=1.0):
    """An envelope n samples long: a rise over `attack` s (curved), held `hold` s, an exponential fall with time constant `decay`."""
    t = np.arange(n) / SR
    a = np.clip(t / max(attack, 1e-4), 0.0, 1.0) ** shape
    a = a * a * (3.0 - 2.0 * a)
    d = np.where(t < attack + hold, 1.0, np.exp(-(t - attack - hold) / max(decay, 1e-4)))
    return a * d


def place(out, x, at):
    i = int(at * SR)
    if i >= len(out): return
    m = min(len(x), len(out) - i)
    out[i:i + m] += x[:m]


def thump(rng, length, f0, f1, decay, level):
    """The weight going in: a sine falling from f0 to f1 Hz, and low noise, dying away"""
    n = int(length * SR)
    t = np.arange(n) / SR
    f = f1 + (f0 - f1) * np.exp(-t / (decay * 0.6))
    ph = 2.0 * np.pi * np.cumsum(f) / SR
    tone = np.sin(ph + rng.uniform(0, 6.28))
    noise = band(rng.standard_normal(n), hi=220.0, order=2)
    noise /= np.sqrt(np.mean(noise ** 2)) + 1e-9
    e = env(n, 0.006 + rng.uniform(0, 0.006), decay)
    return level * e * (0.75 * tone + 0.45 * noise)


def crump(rng, length, swell, decay, lo, hi, cutoff, grains, level):
    """The powder giving way: tiny breaks of snow (a few milliseconds of band-passed noise each) coming thicker as the
    weight goes in and thinning as it settles, over a soft bed of low noise; all of it dulled"""
    n = int(length * SR)
    out = np.zeros(n)
    density = env(n, swell, decay, shape=1.4)
    density /= density.max() + 1e-9
    # the bed: low noise with the same rise and fall
    bed = band(rng.standard_normal(n), lo=lo * 0.6, hi=hi * 0.7, order=2)
    bed /= np.sqrt(np.mean(bed ** 2)) + 1e-9
    out += 0.35 * bed * density
    # the breaks
    expected = grains * length
    count = rng.poisson(expected)
    cdf = np.cumsum(density); cdf /= cdf[-1]
    starts = np.searchsorted(cdf, rng.uniform(0, 1, count))
    for s in starts:
        g = int(SR * rng.uniform(0.0008, 0.004))
        if s + g >= n: continue
        rise = np.minimum(1.0, np.arange(g) / max(1.0, 0.0004 * SR))      # (a soft onset: an instant one is a click)
        burst = rng.standard_normal(g) * np.exp(-np.arange(g) / (g * 0.3)) * np.sin(rise * np.pi / 2) ** 2
        out[s:s + g] += burst * rng.uniform(0.2, 1.0) ** 2 * 1.4
    out = band(out, lo=lo, hi=hi, order=2)
    out = band(out, hi=cutoff, order=4)      # muddled
    out /= np.sqrt(np.mean(out ** 2)) + 1e-9
    return level * out * np.sqrt(density + 0.02)


def puff(rng, length, attack, decay, cutoff, level):
    """A breath of powder pushed out"""
    n = int(length * SR)
    x = band(rng.standard_normal(n), lo=90.0, hi=cutoff, order=2)
    x /= np.sqrt(np.mean(x ** 2)) + 1e-9
    return level * x * env(n, attack, decay, shape=1.6)


def finish(x, cutoff, bass_db=4.0, pitch=1.0):
    # warmth below 180 Hz, dull above the cutoff, a soft round of the peaks, resampled for this variation's pitch
    lows = band(x, hi=180.0, order=2)
    x = x + lows * (10 ** (bass_db / 20.0) - 1.0)
    x = x / (np.abs(x).max() + 1e-9)
    x = np.tanh(x * 1.2) / np.tanh(1.2)      # (rounded before the dulling: after it, the rounding put crisp highs back)
    x = band(x, hi=cutoff, order=4)
    x = band(x, lo=28.0, order=2)
    if abs(pitch - 1.0) > 1e-3:
        x = signal.resample(x, int(len(x) / pitch))
    # fade the very end, normalise: peaks at -3 dBFS (the game's containers set the level)
    fade = min(len(x), int(0.02 * SR))
    x[-fade:] *= np.linspace(1.0, 0.0, fade)
    return x / (np.abs(x).max() + 1e-9) * 0.708


def walk(seed, run=False):
    rng = np.random.default_rng(seed)
    length = rng.uniform(0.26, 0.32) if run else rng.uniform(0.36, 0.46)
    out = np.zeros(int((length + 0.05) * SR))
    k = 0.8 if run else 1.0
    heel = rng.uniform(0.0, 0.012)
    place(out, thump(rng, 0.25, rng.uniform(85, 115), rng.uniform(45, 60), rng.uniform(0.05, 0.08) * k, rng.uniform(0.8, 1.0) * (1.15 if run else 1.0)), heel)
    place(out, crump(rng, length * 0.9, rng.uniform(0.035, 0.07) * k, rng.uniform(0.07, 0.12) * k, 140.0, rng.uniform(900, 1300) * (1.3 if run else 1.0),
                     rng.uniform(1300, 1700) * (1.5 if run else 1.0), rng.uniform(260, 420) * (1.3 if run else 1.0), rng.uniform(0.55, 0.75) * (1.1 if run else 1.0)), heel + rng.uniform(0.004, 0.015))
    place(out, puff(rng, length * 0.8, rng.uniform(0.04, 0.08), rng.uniform(0.06, 0.1), rng.uniform(500, 800), rng.uniform(0.12, 0.2)), heel + 0.02)
    if not run or rng.uniform() < 0.5:
        # the toe leaving: a small scuff
        place(out, crump(rng, 0.09, 0.015, 0.025, 200.0, 1100.0, 1500.0, 300.0, rng.uniform(0.12, 0.22)), heel + length * rng.uniform(0.62, 0.75))
    return finish(out, rng.uniform(1900, 2400) if run else rng.uniform(1500, 1900), bass_db=rng.uniform(3.0, 5.0), pitch=rng.uniform(0.94, 1.06))


def jump(seed):
    rng = np.random.default_rng(seed)
    out = np.zeros(int(0.42 * SR))
    place(out, crump(rng, 0.25, 0.02, 0.06, 160.0, 1300.0, 1900.0, 420.0, 0.8), 0.0)
    place(out, puff(rng, 0.35, 0.03, 0.09, 900.0, 0.35), 0.03)
    place(out, thump(rng, 0.15, 90.0, 60.0, 0.035, 0.35), 0.0)
    return finish(out, 2400, bass_db=3.0, pitch=rng.uniform(0.95, 1.05))


def land(seed):
    rng = np.random.default_rng(seed)
    out = np.zeros(int(0.7 * SR))
    place(out, thump(rng, 0.4, rng.uniform(70, 85), rng.uniform(36, 44), rng.uniform(0.09, 0.12), 1.0), 0.0)
    place(out, thump(rng, 0.3, 95.0, 55.0, 0.06, 0.45), rng.uniform(0.012, 0.03))      # (the second foot)
    place(out, crump(rng, 0.55, 0.05, 0.14, 120.0, 1100.0, 1500.0, 460.0, 0.75), 0.006)
    place(out, puff(rng, 0.6, 0.06, 0.16, 700.0, 0.3), 0.03)
    return finish(out, 1900, bass_db=5.5, pitch=rng.uniform(0.95, 1.04))


def stop(seed):
    rng = np.random.default_rng(seed)
    out = np.zeros(int(0.38 * SR))
    place(out, crump(rng, 0.14, 0.02, 0.04, 150.0, 1000.0, 1500.0, 360.0, 0.6), 0.0)
    place(out, thump(rng, 0.15, 100.0, 60.0, 0.04, 0.4), 0.0)
    place(out, crump(rng, 0.16, 0.025, 0.05, 150.0, 1000.0, 1500.0, 320.0, 0.45), rng.uniform(0.11, 0.16))
    return finish(out, 2000, bass_db=3.5, pitch=rng.uniform(0.95, 1.05))


def sit(seed):
    rng = np.random.default_rng(seed)
    out = np.zeros(int(0.75 * SR))
    place(out, thump(rng, 0.45, 75.0, 38.0, 0.13, 1.0), 0.0)
    place(out, crump(rng, 0.65, 0.08, 0.2, 110.0, 900.0, 1300.0, 380.0, 0.6), 0.01)
    place(out, puff(rng, 0.6, 0.08, 0.18, 600.0, 0.3), 0.04)
    return finish(out, 1700, bass_db=5.0, pitch=rng.uniform(0.95, 1.04))


def stand(seed):
    rng = np.random.default_rng(seed)
    out = np.zeros(int(0.6 * SR))
    t = 0.0
    for i in range(3):
        place(out, crump(rng, 0.16, 0.025, 0.05, 160.0, 1100.0, 1600.0, 380.0, rng.uniform(0.4, 0.7)), t)
        t += rng.uniform(0.12, 0.18)
    place(out, thump(rng, 0.2, 95.0, 60.0, 0.05, 0.35), 0.1)
    return finish(out, 2100, bass_db=3.0, pitch=rng.uniform(0.95, 1.05))


SOUNDS = [("SnowWalk%02d" % (i + 1), lambda i=i: walk(100 + i)) for i in range(10)] \
    + [("SnowRun%02d" % (i + 1), lambda i=i: walk(200 + i, run=True)) for i in range(10)] \
    + [("SnowJump%02d" % (i + 1), lambda i=i: jump(300 + i)) for i in range(4)] \
    + [("SnowLand%02d" % (i + 1), lambda i=i: land(400 + i)) for i in range(5)] \
    + [("SnowStop%02d" % (i + 1), lambda i=i: stop(500 + i)) for i in range(4)] \
    + [("SnowSit%02d" % (i + 1), lambda i=i: sit(600 + i)) for i in range(3)] \
    + [("SnowStand%02d" % (i + 1), lambda i=i: stand(700 + i)) for i in range(3)]


def main():
    preview = sys.argv[sys.argv.index("--preview") + 1] if "--preview" in sys.argv else None
    os.makedirs(OUT, exist_ok=True)
    if preview: os.makedirs(preview, exist_ok=True)
    for name, make in SOUNDS:
        x = make()
        wavfile.write(os.path.join(OUT, name + ".wav"), SR, (x * 32767.0).astype(np.int16))
        rms = 20 * np.log10(np.sqrt(np.mean(x ** 2)) + 1e-12)
        f, p = signal.welch(x, SR, nperseg=2048)
        centroid = float(np.sum(f * p) / np.sum(p))
        low = float(np.sum(p[f < 200]) / np.sum(p))
        print("%-12s %.2f s  rms %5.1f dBFS  centroid %4.0f Hz  below 200 Hz %3.0f %%" % (name, len(x) / SR, rms, centroid, low * 100))
        if preview:
            from PIL import Image
            ff, tt, s = signal.spectrogram(x, SR, nperseg=512, noverlap=448)
            keep = ff < 6000
            img = 10 * np.log10(s[keep] + 1e-10)
            img = np.clip((img - img.max() + 70) / 70, 0, 1)[::-1]
            Image.fromarray((img * 255).astype(np.uint8)).resize((800, 256)).save(os.path.join(preview, name + ".png"))


if __name__ == "__main__":
    main()
