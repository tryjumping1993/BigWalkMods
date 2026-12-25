# Prop hunt's ping, made here: a mono 44.1 kHz WAV into unity\Assets\Audio\Hunt\ (committed).
#   python tools\huntsound.py
# HuntPing   what a hider who has kept to one place gives away: a sonar's ping, one clear note that rings out over about a
#            second. Its seeker must hear where it comes from, which a pure tone hides from the ear: so it starts sharp, with a
#            click of noise and the note's overtones up to 8 kHz, and only its tail is a plain note.
# No sound here was heard by whoever made it (Claude cannot): the levels are by measurement, the judging is the user's.
import os
import numpy as np
from scipy import signal
from scipy.io import wavfile
SR = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "unity", "Assets", "Audio", "Hunt")
r = np.random.default_rng(24)
T = np.arange(int(1.6 * SR)) / SR
x = np.zeros(len(T))
# the note falls a hair as it starts, then holds
phase = 2 * np.pi * np.cumsum(1320 * (1 + 0.012 * np.exp(-T * 30))) / SR
for harmonic, amp, decay in ((1, 1.0, 4.2), (2, 0.42, 8.0), (3, 0.30, 13.0), (4, 0.18, 20.0), (6, 0.12, 34.0)):
    x += amp * np.sin(harmonic * phase) * np.exp(-T * decay)
noise = signal.sosfilt(signal.butter(2, [2000, 9000], "band", fs=SR, output="sos"), r.standard_normal(len(T)))
x += 0.9 * noise * np.exp(-T * 160)
x[:int(.001 * SR)] *= np.linspace(0, 1, int(.001 * SR))
x[-int(.1 * SR):] *= np.linspace(1, 0, int(.1 * SR))
x = x / np.max(np.abs(x)) * 10 ** (-2 / 20)
os.makedirs(OUT, exist_ok=True)
wavfile.write(os.path.join(OUT, "HuntPing.wav"), SR, (x * 32767).astype(np.int16))
print("HuntPing %.2f s, rms of its first 0.3 s %.1f dB" % (len(x) / SR, 20 * np.log10(np.sqrt(np.mean(x[:int(.3 * SR)] ** 2)))))
