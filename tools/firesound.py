# The monster's fire sounds, made here (the base game has no fire in it to borrow from).
#
#   python tools\firesound.py [--preview <dir>]
#
# writes mono 44.1 kHz WAVs into unity\Assets\Audio\Fire\ (committed, as the how-to boards are: the Dinosaurs pack
# holds them on switched-off AudioSources named "Fire Sound ...", and winterwalk\FireSound.cs plays copies of those):
#
#   FireBreath   loop   the jet from the monster's mouth: a low rumble, a fluttering roar, a tearing edge
#   FireStrike   loop   where the jet meets the ground: a duller roar and the hiss and spit of snow boiling off
#   FireBurnA/B  loops  a bonfire, a burning tree: the lapping of flames, a soft roar, crackle, snaps and pops
#                       (two, of different lengths, so fires side by side do not sound in step)
#   FireBurst    once   a fire taking hold all at once: a thump, a whoomph that falls in pitch, a tail of crackle
#   FireCatch    once   a tree catching: a rush that rises and falls, crackle coming up through it
#
# Fire is noise shaped three ways (after Andy Farnell's analysis in "Designing Sound"): lapping (the flames' own low
# flutter: band-passed noise about 30 Hz driven into clipping), hissing (high noise let through in gusts) and crackling
# (single ticks, each a few milliseconds of band-passed noise dying away; most tiny, a few snaps, now and then a pop).
# Loops are made by cross-fading a tail into the head at equal power; the crackle is laid afterwards, wrapped round the
# end, so no tick is cut at the seam.
#
# --preview writes a spectrogram of each and prints level, peak and how the loop's seam compares with the rest. Nobody
# heard these when they were made (Claude cannot): the levels are by measurement, the judging is the user's.
import os
import sys

import numpy as np
from scipy import signal
from scipy.io import wavfile

SR = 44100
HERE = os.path.dirname(os.path.abspath(__file__))
OUT = os.path.join(HERE, "..", "unity", "Assets", "Audio", "Fire")


def white(n, rng):
    return rng.standard_normal(n)


def band(x, lo=None, hi=None, order=2):
    if lo and hi: sos = signal.butter(order, [lo, hi], "bandpass", fs=SR, output="sos")
    elif lo: sos = signal.butter(order, lo, "highpass", fs=SR, output="sos")
    else: sos = signal.butter(order, hi, "lowpass", fs=SR, output="sos")
    return signal.sosfilt(sos, x)


def unit(x):
    return x / (np.sqrt(np.mean(x * x)) + 1e-12)


def gusts(n, rate, rng, lo=0.0, hi=1.0, power=1.0):
    """A slow random curve between lo and hi that changes about `rate` times a second."""
    x = band(white(n + SR, rng), hi=rate, order=2)[SR:]
    x = (x - x.mean()) / (x.std() + 1e-12)
    x = 0.5 + 0.5 * np.tanh(x * 0.9)
    return lo + (hi - lo) * x ** power


def looped(x, n, fade):
    """x is n + fade long: its tail is faded into its head (equal power, as the two are unrelated noise)."""
    t = np.linspace(0.0, 1.0, fade)
    out = x[:n].copy()
    out[:fade] = x[:fade] * np.sin(t * np.pi / 2) + x[n:n + fade] * np.cos(t * np.pi / 2)
    return out


def ticks(n, rate, rng, wrap, density=None, small=(0.0003, 0.003), band_hz=(1800.0, 11000.0), level=1.0,
          snaps=0.12, pops=0.02):
    """Crackle: about `rate` ticks a second over n samples (density, 0..1 a sample, bunches them)."""
    out = np.zeros(n)
    count = rng.poisson(rate * n / SR)
    at = rng.integers(0, n, count)
    if density is not None:
        keep = rng.random(count) < density[at] / max(density.max(), 1e-9)
        at = at[keep]
    for start in at:
        kind = rng.random()
        if kind < pops:                       # a pop: a knot of sap going, with a thump under it
            tau, lo, hi, amp = rng.uniform(0.012, 0.03), rng.uniform(160, 380), rng.uniform(1800, 4200), rng.uniform(2.6, 4.2)
        elif kind < pops + snaps:             # a snap
            tau, lo, hi, amp = rng.uniform(0.004, 0.012), rng.uniform(600, 1400), rng.uniform(3000, 7000), rng.uniform(1.0, 2.2)
        else:                                 # a tick
            tau = rng.uniform(*small)
            centre = np.exp(rng.uniform(np.log(band_hz[0]), np.log(band_hz[1])))
            lo, hi, amp = centre * 0.7, min(centre * 1.5, SR * 0.45), rng.lognormal(-0.9, 0.7)
        length = int(min(tau * 7, 0.25) * SR) + 8
        burst = white(length, rng) * np.exp(-np.arange(length) / (tau * SR))
        burst = band(burst, lo, hi, 1)
        burst *= amp / (np.abs(burst).max() + 1e-9)
        idx = start + np.arange(length)
        if wrap: np.add.at(out, idx % n, burst)
        else:
            idx = idx[idx < n]; out[idx] += burst[:len(idx)]
    return out * level


def lapping(n, rng, drive=55.0):
    """The flames' own flutter: noise about 30 Hz, driven hard and clipped, the hum under it taken out."""
    x = band(white(n, rng), 18.0, 46.0, 1)
    x = np.clip(unit(x) * drive / 55.0 * 1.6, -0.9, 0.9)
    return band(band(x, lo=25.0, order=1), hi=420.0, order=1)


def burn(seconds, seed, wrap=True):
    rng = np.random.default_rng(seed)
    n, fade = int(seconds * SR), int(0.6 * SR)
    m = n + fade
    lap = unit(lapping(m, rng)) * 0.34
    roar = unit(band(white(m, rng), 70.0, 520.0, 2)) * gusts(m, 2.5, rng, 0.45, 1.0) * 0.22
    body = unit(band(white(m, rng), 380.0, 1900.0, 2)) * gusts(m, 6.0, rng, 0.15, 1.0, 1.6) * 0.12
    hiss = unit(band(white(m, rng), lo=2600.0, order=2)) * gusts(m, 1.3, rng, 0.0, 1.0, 2.6) * 0.05
    bed = looped(lap + roar + body + hiss, n, fade) if wrap else (lap + roar + body + hiss)[:n]
    bunch = gusts(n, 1.1, rng, 0.08, 1.0, 2.0)
    crack = ticks(n, 34.0, rng, wrap, bunch, level=0.36, snaps=0.14, pops=0.03)      # (the crackle is what says "fire": at 0.16 it was lost under the hiss)
    return bed + crack


def breath(seconds, seed):
    rng = np.random.default_rng(seed)
    n, fade = int(seconds * SR), int(0.5 * SR)
    m = n + fade
    flutter = 0.62 + 0.38 * np.tanh(unit(band(white(m, rng), 8.0, 14.0, 2)) * 1.2)      # a dragon's breath beats about eleven times a second
    rumble = unit(band(white(m, rng), 32.0, 150.0, 2)) * gusts(m, 9.0, rng, 0.55, 1.0) * 0.5
    roar = unit(band(white(m, rng), 140.0, 950.0, 2)) * flutter * 0.42
    tear = unit(band(white(m, rng), 900.0, 3600.0, 2)) * gusts(m, 30.0, rng, 0.0, 1.0, 1.6) * flutter * 0.26
    hiss = unit(band(white(m, rng), lo=4000.0, order=2)) * gusts(m, 40.0, rng, 0.55, 1.0) * 0.1
    x = (rumble + roar + tear + hiss) * gusts(m, 0.7, rng, 0.82, 1.0)
    return looped(np.tanh(x * 1.5) / 1.5, n, fade)


def strike(seconds, seed):
    rng = np.random.default_rng(seed)
    n, fade = int(seconds * SR), int(0.5 * SR)
    m = n + fade
    rumble = unit(band(white(m, rng), 28.0, 190.0, 2)) * gusts(m, 7.0, rng, 0.5, 1.0) * 0.5
    roar = unit(band(white(m, rng), 180.0, 760.0, 2)) * gusts(m, 14.0, rng, 0.4, 1.0) * 0.26
    steam = unit(band(white(m, rng), lo=3000.0, order=2)) * gusts(m, 8.0, rng, 0.1, 1.0, 2.0) * 0.17      # snow going straight to steam
    bed = looped(np.tanh((rumble + roar + steam) * 1.4) / 1.4, n, fade)
    sizzle = ticks(n, 520.0, rng, True, gusts(n, 5.0, rng, 0.25, 1.0), small=(0.00015, 0.0009), band_hz=(4000.0, 13000.0),
                   level=0.05, snaps=0.0, pops=0.0)
    spit = ticks(n, 9.0, rng, True, None, level=0.2, snaps=0.3, pops=0.05)
    return bed + sizzle + spit


def swept(x, cutoff, q=0.0):
    """x through a low-pass (q 0: two poles in a row) or a band-pass (q > 0: state variable) whose frequency moves."""
    out = np.zeros(len(x))
    if q <= 0:
        a = 1.0 - np.exp(-2.0 * np.pi * cutoff / SR)
        y1 = y2 = 0.0
        for i in range(len(x)):
            y1 += a[i] * (x[i] - y1); y2 += a[i] * (y1 - y2); out[i] = y2
        return out
    f = 2.0 * np.sin(np.pi * np.minimum(cutoff, SR / 6.5) / SR)
    low = bandv = 0.0
    for i in range(len(x)):
        low += f[i] * bandv
        high = x[i] - low - q * bandv
        bandv += f[i] * high
        out[i] = bandv
    return out


def burst(seed):
    rng = np.random.default_rng(seed)
    n = int(1.9 * SR)
    t = np.arange(n) / SR
    attack = np.minimum(t / 0.012, 1.0)
    phase = 2 * np.pi * np.cumsum(32.0 + 44.0 * np.exp(-t / 0.09)) / SR
    thump = np.sin(phase) * attack * np.exp(-t / 0.2) * 0.9
    body = swept(white(n, rng), 150.0 + 2600.0 * np.exp(-t / 0.22))
    body = unit(body) * np.minimum(t / 0.03, 1.0) * np.exp(-t / 0.42) * 0.55
    air = unit(band(white(n, rng), 1200.0, 6000.0, 2)) * np.minimum(t / 0.05, 1.0) * np.exp(-t / 0.16) * 0.2
    tail = ticks(n, 70.0, rng, False, np.exp(-t / 0.5) * (t > 0.05), level=0.2)
    x = thump + body + air + tail
    return x * np.minimum((t[-1] - t) / 0.12, 1.0)


def catch(seed):
    rng = np.random.default_rng(seed)
    n = int(1.6 * SR)
    t = np.arange(n) / SR
    env = np.minimum(t / 0.28, 1.0) ** 1.5 * np.exp(-np.maximum(t - 0.28, 0.0) / 0.42)
    centre = 260.0 + 1700.0 * np.exp(-((t - 0.34) / 0.3) ** 2)
    rush = unit(swept(white(n, rng), centre, q=0.9)) * env * 0.5
    low = unit(band(white(n, rng), 50.0, 300.0, 2)) * env * gusts(n, 12.0, rng, 0.5, 1.0) * 0.3
    crack = ticks(n, 90.0, rng, False, np.minimum(t / 0.5, 1.0) * np.exp(-np.maximum(t - 0.5, 0.0) / 0.5), level=0.18)
    x = rush + low + crack
    return x * np.minimum((t[-1] - t) / 0.15, 1.0)


# name, maker, loop, level (RMS of the bed as a fraction of full scale, before the peak limit)
SOUNDS = [
    ("FireBreath", lambda: breath(6.0, 11), True, 0.2),
    ("FireStrike", lambda: strike(6.4, 23), True, 0.17),
    ("FireBurnA", lambda: burn(10.0, 37), True, 0.11),
    ("FireBurnB", lambda: burn(8.3, 53), True, 0.11),
    ("FireBurst", lambda: burst(71), False, 0.2),
    ("FireCatch", lambda: catch(89), False, 0.15),
]


def finish(x, level):
    x = x - x.mean()
    x = x * level / (np.sqrt(np.mean(x * x)) + 1e-12)
    # peaks (pops) above 0.93 are bent over, not cut off
    over = np.abs(x) > 0.7
    x[over] = np.sign(x[over]) * (0.7 + 0.25 * np.tanh((np.abs(x[over]) - 0.7) / 0.25))
    return x


def main():
    preview = sys.argv[sys.argv.index("--preview") + 1] if "--preview" in sys.argv else None
    os.makedirs(OUT, exist_ok=True)
    if preview: os.makedirs(preview, exist_ok=True)
    for name, make, loop, level in SOUNDS:
        x = finish(make(), level)
        wavfile.write(os.path.join(OUT, name + ".wav"), SR, (x * 32767.0).astype(np.int16))
        rms = 20 * np.log10(np.sqrt(np.mean(x * x)))
        line = "%-11s %5.2f s  rms %6.1f dB  peak %5.2f" % (name, len(x) / SR, rms, np.abs(x).max())
        if loop:
            # the seam: the step from the last sample to the first against the usual step, and the level each side
            step = abs(x[0] - x[-1]) / (np.abs(np.diff(x)).mean() + 1e-12)
            k = SR // 4
            side = 20 * np.log10(np.sqrt(np.mean(x[:k] ** 2)) / np.sqrt(np.mean(x[-k:] ** 2)))
            line += "  seam step x%.1f, level across it %+.1f dB" % (step, side)
        print(line)
        if preview:
            from PIL import Image
            f, tt, s = signal.spectrogram(x, SR, nperseg=1024, noverlap=768)
            db = 10 * np.log10(s + 1e-12)
            db = np.clip((db - db.max() + 80) / 80, 0, 1)
            # log frequency rows, 40 Hz to 16 kHz
            rows = np.exp(np.linspace(np.log(16000), np.log(40), 256))
            img = np.stack([np.interp(rows[::-1], f, db[:, c])[::-1] for c in range(db.shape[1])], axis=1)
            Image.fromarray((img * 255).astype(np.uint8)).resize((min(1600, img.shape[1]), 256)).save(os.path.join(preview, name + ".png"))


if __name__ == "__main__":
    main()
