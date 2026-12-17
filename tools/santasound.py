# The sounds of Santa's sleigh and of the baby T-rex, made here: mono 44.1 kHz WAVs into unity\Assets\Audio\Santa\ (committed).
#   python tools\santasound.py [--preview <dir>]      (--preview: their spectrograms, to look at: nobody who made them can hear)
# SantaBells   sleigh bells on a trotting team, a loop: five strides, at each a handful of little brass balls shaken twice
# SantaHo      "ho, ho, ho!": a big man's laugh, made as speech is: a glottal pulse train with breath in it through the formants of "oh"
# RexChirp     two glad squeaks going up       RexTrill  a purring trill, for being petted
# RexRoar      a very small roar               RexSnore  asleep, a loop: a breath in with a flutter, a breath out with a thin whistle
import os, sys
import numpy as np
from scipy import signal
from scipy.io import wavfile

SR = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "unity", "Assets", "Audio", "Santa")
PREVIEW = sys.argv[sys.argv.index("--preview") + 1] if "--preview" in sys.argv else None
r = np.random.default_rng(2412)

def band(x, lo, hi, n=2): return signal.sosfilt(signal.butter(n, [lo, hi], "band", fs=SR, output="sos"), x)
def low(x, f, n=2): return signal.sosfilt(signal.butter(n, f, fs=SR, output="sos"), x)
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

# ---- ho, ho, ho! ----
T = np.arange(int(2.75 * SR)) / SR
#        breath from, voice from, to, pitch at its start, middle, end, loudness
hos = [(.03, .10, .50, 128, 136, 104, .95), (.62, .69, 1.09, 122, 128, 98, .92), (1.22, 1.30, 2.05, 118, 124, 76, 1.0)]
f0 = np.full(len(T), 100.0); loud = np.zeros(len(T)); breath = np.zeros(len(T)); f1 = np.full(len(T), 470.0); f2 = np.full(len(T), 820.0)
for b0, v0, v1, p0, p1, p2, amp in hos:
    m = (T >= b0 - .02) & (T <= v1 + .12); t = T[m]; d = v1 - v0
    f0[m] = curve(t, (b0, p0), (v0 + .07, p1), (v0 + d * .55, (p1 + p2) / 2 + 2), (v1, p2))
    loud[m] = np.maximum(loud[m], amp * curve(t, (v0 - .015, 0), (v0 + .035, 1), (v0 + d * .35, .86), (v0 + d * .75, .5), (v1, .05), (v1 + .05, 0)) ** 1.2)
    breath[m] = np.maximum(breath[m], curve(t, (b0, 0), (b0 + .035, 1), (v0 + .01, .75), (v0 + .06, .12), (v1 - .05, .1), (v1 + .07, 0)))
    # "oh" closes towards "oo" as it ends
    f1[m] = curve(t, (b0, 560), (v0 + .05, 540), (v0 + d * .6, 470), (v1, 390)); f2[m] = curve(t, (b0, 980), (v0 + .06, 930), (v0 + d * .6, 840), (v1, 740))
f0 *= 1 + .012 * np.sin(2 * np.pi * 5.1 * T)
flow = voice(f0, .5); noise = band(r.standard_normal(len(T)), 250, 7000)
source = np.diff(flow, prepend=0) * 9 * loud + noise * (.035 * loud * (.35 + flow) + .075 * breath)
y = source
for f, w in ((f1, 75), (f2, 95), (np.full(len(T), 2380.), 130), (np.full(len(T), 3150.), 190), (np.full(len(T), 4100.), 300)): y = resonate(y, f, np.full(len(T), float(w)))
for f, k in ((700, 1.5), (1500, 1.6)): y = y + k * signal.sosfilt(signal.butter(1, f, "high", fs=SR, output="sos"), y)      # (a loud voice is a bright one: the cords shut with a snap)
y = y / np.max(np.abs(y)) + .16 * band(flow * loud, 70, 220)      # (the chest)
# heard across open air: a soft early bounce, and the mountain's answer
far = low(y, 1500); out = low(y, 5200).copy()
for delay, g in ((.047, .13), (.41, .11), (.56, .07)): k = int(delay * SR); out[k:] += g * far[:-k]
save("SantaHo", out, -1.5)

# ---- sleigh bells ----
L = int(2.4 * SR); x = np.zeros(L)
def bell(f, amp, at):
    n = int(.5 * SR); t = np.arange(n) / SR; s = np.zeros(n)
    for ratio, a, d in ((1, 1, 13), (1.483, .55, 17), (2.02, .5, 22), (2.71, .33, 30), (3.46, .2, 42)):
        if f * ratio < 17000: s += a * np.sin(2 * np.pi * f * ratio * (1 + .0015 * r.standard_normal()) * t + r.uniform(0, 6.28)) * np.exp(-t * d * r.uniform(.8, 1.3))
    s *= np.clip(t / .0006, 0, 1); i = (int(at * SR) + np.arange(n)) % L; np.add.at(x, i, amp * s)
brass = r.uniform(2300, 4300, 22)      # (the same two dozen bells all through)
for stride in range(5):
    for at, strong, count in ((0.0, 1.0, 15), (.16, .42, 8), (.31, .62, 10)):
        for _ in range(count): bell(r.choice(brass), strong * r.uniform(.25, 1), (stride * .48 + at + r.normal(0, .014)) % 2.4)
save("SantaBells", signal.sosfiltfilt(signal.butter(2, 1400, "high", fs=SR, output="sos"), np.tile(x, 3))[L:2 * L], -4, True)

# ---- the baby T-rex ----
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
