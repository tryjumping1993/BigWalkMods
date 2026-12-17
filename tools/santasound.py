# The sounds of Santa's sleigh and of the baby T-rex, made here: mono 44.1 kHz WAVs into unity\Assets\Audio\Santa\ (committed).
#   python tools\santasound.py [--preview <dir>]      (--preview: their spectrograms, to look at: nobody who made them can hear)
# SantaBells   sleigh bells on a galloping team, a loop of six strides: small, bright brass bells shaken seven times a second, ringing on in a wide, cold
#              space (2026-12-17, the user, of the first: "too low pitched and slow tempo without enough reverb": they rang at 2.3 to 4.3 kHz, six to
#              the second in lopsided threes, dry. The "ho, ho, ho" went that day too, at their word: "Cut the 'ho ho ho'")
# RexChirp     two glad squeaks going up       RexTrill  a purring trill, for being petted
# RexRoar      a very small roar               RexSnore  asleep, a loop: a breath in with a flutter, a breath out with a thin whistle
import os, sys
import numpy as np
from scipy import signal
from scipy.io import wavfile

SR = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "unity", "Assets", "Audio", "Santa")
PREVIEW = sys.argv[sys.argv.index("--preview") + 1] if "--preview" in sys.argv else None
BELLS = -4.0      # (their peak, dB)

def band(x, lo, hi, n=2): return signal.sosfilt(signal.butter(n, [lo, hi], "band", fs=SR, output="sos"), x)
def curve(t, *points): return np.interp(t, [p[0] for p in points], [p[1] for p in points])

def save(name, x, peak, loop=False):
    x = x - np.mean(x)
    if not loop:
        n, m = int(.004 * SR), int(.03 * SR)
        x[:n] *= np.linspace(0, 1, n); x[-m:] *= np.linspace(1, 0, m)
    x = x / np.max(np.abs(x)) * 10 ** (peak / 20)
    os.makedirs(OUT, exist_ok=True)
    wavfile.write(os.path.join(OUT, name + ".wav"), SR, (x * 32767).astype(np.int16))
    print("%-11s %.2f s, rms %.1f dB" % (name, len(x) / SR, 20 * np.log10(np.sqrt(np.mean(x ** 2)))))
    if PREVIEW:
        from PIL import Image
        os.makedirs(PREVIEW, exist_ok=True); top = 14000 if "Bells" in name else 5000
        f, _, S = signal.spectrogram(x, SR, nperseg=1024, noverlap=896); S = 10 * np.log10(S[f <= top] + 1e-14); S = np.clip((S - S.max() + 75) / 75, 0, 1)[::-1]
        pic = Image.fromarray((S * 255).astype(np.uint8)).resize((900, 300)); wave = np.zeros((90, 900), np.uint8); k = np.abs(x[:len(x) // 900 * 900]).reshape(900, -1).max(1) / np.abs(x).max()
        for c in range(900): h = int(k[c] * 44); wave[45 - h:46 + h, c] = 200
        o = Image.new("L", (900, 395)); o.paste(Image.fromarray(wave), (0, 0)); o.paste(pic, (0, 95)); o.save(os.path.join(PREVIEW, name + ".png"))

def resonate(x, freq, width):
    """A formant whose frequency and width move (arrays): a two-pole resonator of unit gain at zero frequency, sample by sample."""
    c = -np.exp(-2 * np.pi * width / SR); b = 2 * np.exp(-np.pi * width / SR) * np.cos(2 * np.pi * freq / SR); a = 1 - b - c
    y = np.empty_like(x); y1 = y2 = 0.0
    for i in range(len(x)):
        v = a[i] * x[i] + b[i] * y1 + c[i] * y2
        y[i] = v; y2 = y1; y1 = v
    return y

def voice(f0, open_=.62, jitter=.008, shimmer=.05):
    """The flow through the cords at the pitch 'f0' (an array): a rounded pulse (Rosenberg's) a cycle, each cycle a little off the last."""
    n = len(f0); g = np.zeros(n); i = 0.0
    while i < n - 2:
        period = SR / f0[int(i)] * (1 + jitter * r.standard_normal()); amp = 1 + shimmer * r.standard_normal()
        k = np.arange(int(i), min(n, int(i + period))); p = (k - i) / period
        rise, fall = open_ * .68, open_ * .32
        g[k] = amp * np.where(p < rise, .5 * (1 - np.cos(np.pi * p / rise)), np.where(p < rise + fall, np.cos(np.pi / 2 * (p - rise) / fall), 0))
        i += period
    return g

# ---- sleigh bells ----
r = np.random.default_rng(1225)
STRIDE = 1 / 1.72      # (the reindeer's gallop, SantaSleigh.cs: two strong shakes to a stride, 206 to the minute, and a light one after each)
L = int(6 * STRIDE * SR); x = np.zeros(L)
def bell(f, amp, at):
    n = int(.3 * SR); t = np.arange(n) / SR; s = np.zeros(n)
    for ratio, a, d in ((1, 1, 17), (1.483, .6, 23), (2.02, .42, 31), (2.71, .25, 44)):
        if f * ratio < 18500: s += a * np.sin(2 * np.pi * f * ratio * (1 + .0015 * r.standard_normal()) * t + r.uniform(0, 6.28)) * np.exp(-t * d * r.uniform(.8, 1.3))
    s *= np.clip(t / .0004, 0, 1); i = (int(at * SR) + np.arange(n)) % L; np.add.at(x, i, amp * s)
brass = np.geomspace(4300, 7900, 40) * r.uniform(.985, 1.015, 40)      # (the same forty bells all through)
for k in range(12):
    beat = k * STRIDE / 2; strong = 1.0 if k % 2 == 0 else .84
    for at, level, count, loose in ((0.0, strong, 24, .009), (STRIDE / 4, .5 * strong, 14, .012)):      # (a shake: all of them at once, nearly; the light one as the strap falls back)
        for _ in range(count): bell(r.choice(brass), level * r.uniform(.3, 1), (beat + at + r.normal(0, loose)) % (L / SR))
# the space they ring in: a few early bounces, then two seconds and a half of fading wash, its top going first (wrapped round: a loop)
T = np.arange(int(2.9 * SR)) / SR; wash = np.zeros(len(T))
for lo, hi, last in ((700, 2500, 2.7), (2500, 5000, 2.5), (5000, 9000, 1.9), (9000, 15000, 1.2)): wash += band(r.standard_normal(len(T)), lo, hi) * np.exp(-6.91 * T / last)
wash *= np.clip((T - .018) / .02, 0, 1); wash /= np.sqrt(np.sum(wash ** 2))
for at, g in ((.013, .34), (.021, .28), (.034, .24), (.052, .2), (.077, .15)): wash[int(at * SR)] += g
ring = np.zeros(L); np.add.at(ring, np.arange(len(wash)) % L, wash); wet = np.fft.irfft(np.fft.rfft(x) * np.fft.rfft(ring), L)
dry = x / np.sqrt(np.mean(x ** 2)); wet = wet / np.sqrt(np.mean(wet ** 2)); WET = .8
x = signal.sosfiltfilt(signal.butter(2, 2600, "high", fs=SR, output="sos"), np.tile(dry + WET * wet, 3))[L:2 * L]
save("SantaBells", x, BELLS, True)

# ---- the baby T-rex ----
r = np.random.default_rng(2412); r.bit_generator.state = {'bit_generator': 'PCG64', 'state': {'state': 100907502472502280123651220883088978534, 'inc': 272736828448638088167762146868106558411}, 'has_uint32': 1, 'uinteger': 988519596}      # (where the numbers stood when these were first made, after the laugh that is gone: the same sounds to the last bit)
def creature(seconds, pitch, formants, loudness, growl=None, air=.02, open_=.55):
    t = np.arange(int(seconds * SR)) / SR; f = curve(t, *pitch); a = curve(t, *loudness)
    g = voice(f, open_, .012, .06); s = np.diff(g, prepend=0) * 6
    if growl: s = s * (1 - growl[1] * (.5 + .5 * np.sin(2 * np.pi * growl[0] * t + 1.5 * np.sin(2 * np.pi * 3 * t))))
    s = s * a + band(r.standard_normal(len(t)), 400, 9000) * air * a
    out = np.zeros(len(t))
    for pts, w, gain in formants: out += gain * signal.lfilter([1], [1], resonate(s, curve(t, *pts), np.full(len(t), float(w))))
    return out
a = creature(.26, ((0, 520), (.05, 640), (.2, 1080), (.26, 980)), ((((0, 900), (.26, 1500)), 180, 1), (((0, 2600), (.26, 3300)), 260, .5)), ((0, 0), (.03, 1), (.17, .85), (.26, 0)))
b = creature(.34, ((0, 600), (.06, 760), (.22, 1320), (.34, 1120)), ((((0, 1000), (.34, 1700)), 180, 1), (((0, 2800), (.34, 3500)), 260, .5)), ((0, 0), (.03, 1), (.22, .85), (.34, 0)))
x = np.zeros(int(.78 * SR)); x[:len(a)] += .8 * a / np.abs(a).max(); i = int(.32 * SR); x[i:i + len(b)] += b / np.abs(b).max(); save("RexChirp", x, -3)
x = creature(1.25, ((0, 330), (.3, 430), (.8, 470), (1.25, 360)), ((((0, 620), (.5, 900), (1.25, 600)), 130, 1), (((0, 2100), (1.25, 2300)), 240, .4)), ((0, 0), (.08, .8), (.6, 1), (1.05, .7), (1.25, 0)), (23, .85), .03); save("RexTrill", x, -5)
x = creature(.95, ((0, 250), (.14, 430), (.4, 390), (.95, 205)), ((((0, 380), (.2, 950), (.5, 1050), (.95, 480)), 150, 1), (((0, 1900), (.3, 1650), (.95, 1200)), 200, .7), (((0, 2900), (.95, 2700)), 300, .35)), ((0, 0), (.07, .7), (.22, 1), (.6, .75), (.95, 0)), (47, .5), .06, .5); save("RexRoar", x, -3)
L = int(3.4 * SR); t = np.arange(L) / SR; n = r.standard_normal(L)
inn = band(n, 220, 1100) * curve(t, (0, 0), (.25, 1), (1.05, .9), (1.3, 0)) * (.45 + .55 * np.clip(np.sin(2 * np.pi * 27 * t), 0, 1))
whistle = np.sin(2 * np.pi * np.cumsum(curve(t, (1.6, 700), (2.0, 660), (2.9, 560))) / SR) * curve(t, (1.6, 0), (1.85, .16), (2.4, .13), (2.95, 0))
exhale = band(n, 500, 2400) * curve(t, (1.5, 0), (1.75, .3), (2.5, .2), (3.05, 0)); save("RexSnore", inn + whistle * 2 + exhale, -8, True)
