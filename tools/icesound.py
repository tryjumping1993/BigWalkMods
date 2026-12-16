# The ice island's puzzle sounds, made here: mono 44.1 kHz WAVs into unity\Assets\Audio\IcePuzzles\ (committed).
#   python tools\icesound.py
# IceCrack   a plate giving way: a sharp crack, a splintering after it, a low boom of the sheet
# IceSlide   a block pushed one cell: a grinding hiss half a second long, a dull knock as it stops
# IceKnock   a snowball meeting a post: a soft thud with a click of ice in it
# IceChime   something right: two glassy notes going up        IceWrong  something wrong: two dull notes going down
# IceRoll    a snowball on the ramp, a loop: a low rumble with crunch in it
# No sound here was heard by whoever made it (Claude cannot): the levels are by measurement, the judging is the user's.
import os
import numpy as np
from scipy import signal
from scipy.io import wavfile
SR = 44100; OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "unity", "Assets", "Audio", "IcePuzzles")
def t(s): return np.arange(int(s * SR)) / SR
def band(x, lo, hi): return signal.sosfilt(signal.butter(2, [lo, hi], "band", fs=SR, output="sos"), x)
def low(x, f): return signal.sosfilt(signal.butter(2, f, fs=SR, output="sos"), x)
def modes(tt, fs, ds, amps): return sum(a * np.sin(2 * np.pi * f * tt) * np.exp(-tt * d) for f, d, a in zip(fs, ds, amps))
def save(name, x, peak=-2.0, loop=False):
    x = x - np.mean(x)
    if not loop: n = int(.002 * SR); x[:n] *= np.linspace(0, 1, n); m = int(.02 * SR); x[-m:] *= np.linspace(1, 0, m)
    x = x / np.max(np.abs(x)) * 10 ** (peak / 20); os.makedirs(OUT, exist_ok=True); wavfile.write(os.path.join(OUT, name + ".wav"), SR, (x * 32767).astype(np.int16)); print(name, "%.2f s" % (len(x) / SR), "rms %.1f dB" % (20 * np.log10(np.sqrt(np.mean(x ** 2)))))
r = np.random.default_rng(16)
T = t(1.5); n = r.standard_normal(len(T)); x = band(n, 1500, 7000) * np.exp(-T * 90) * 1.6 + modes(T, (1870, 2630, 3410, 4720), (38, 46, 60, 80), (.5, .4, .3, .2)) + modes(T, (74, 118), (5, 8), (.75, .35))
for k in range(34):
    a = .03 + r.exponential(.16); i = int(a * SR); 
    if i + 2000 < len(T): q = t(2000 / SR); x[i:i + 2000] += r.uniform(.08, .5) * np.exp(-a * 3) * np.sin(2 * np.pi * r.uniform(1800, 6500) * q) * np.exp(-q * r.uniform(90, 300))
save("IceCrack", x)
T = t(.75); n = r.standard_normal(len(T)); env = np.clip(T / .05, 0, 1) * np.clip((.5 - T) / .08, 0, 1); grit = low(np.abs(r.standard_normal(len(T))), 60); grit /= grit.max()
x = (band(n, 500, 2600) * .5 + band(n, 120, 420) * .9) * env * (.5 + .8 * grit); i = int(.49 * SR); q = t(.75)[:len(T) - i]; x[i:] += modes(q, (96, 160, 420), (22, 30, 60), (1.0, .5, .25)) * 1.2
save("IceSlide", x)
T = t(.35); x = modes(T, (88, 150, 235), (26, 34, 50), (1, .5, .3)) + band(r.standard_normal(len(T)), 300, 1800) * np.exp(-T * 70) * .5 + modes(T, (1750, 2900), (70, 95), (.22, .12)); save("IceKnock", x)
def glass(f, s): q = t(s); return modes(q, (f, f * 1.003, f * 2.76, f * 5.4), (2.6, 2.7, 6, 14), (.6, .5, .28, .12))
x = np.zeros(int(1.9 * SR)); a = glass(1046.5, 1.6); b = glass(1568, 1.6); x[:len(a)] += a; i = int(.17 * SR); x[i:i + len(b)] += b; save("IceChime", x, -4)
x = np.zeros(int(1.2 * SR)); a = modes(t(.9), (392, 786, 1180), (6, 9, 14), (1, .3, .12)); b = modes(t(.9), (294, 590, 885), (5, 8, 13), (1, .3, .12)); x[:len(a)] += a; i = int(.2 * SR); x[i:i + len(b)] += b; save("IceWrong", x, -5)
L = int(2.4 * SR); n = np.fft.rfft(r.standard_normal(L)); f = np.fft.rfftfreq(L, 1 / SR); shape = np.where(f < 25, 0, 1 / np.maximum(f, 60) ** .9) * np.exp(-f / 1400); x = np.fft.irfft(n * shape, L); c = np.fft.irfft(np.fft.rfft(r.standard_normal(L)) * np.exp(-((f - 1300) / 700) ** 2), L); g = np.fft.irfft(np.fft.rfft(np.abs(r.standard_normal(L)) ** 6) * np.exp(-f / 45), L); g = np.clip(g / g.max(), 0, 1); x = x / np.std(x) + c / np.std(c) * g * .8; save("IceRoll", x, -3, True)
