"""A clip of the game recorded in real time, picture and sound (2026-12-13; the user: "Make a short 10s clip showing players
walking around in snow", and "You could just record the system audio").

The companion's grab (the follow camera's picture, rendered into a texture of its own and read back inside the game every
1/30 s, whether or not the game's window is in front, each frame with the wall-clock time it shows) and
tools\\record\\loopback (WASAPI loopback: what the PC plays, with its wall-clock start) run side by side while the test
player walks. They are lined up by the clocks, and a landing's thump played at the camera at a known moment (Winter
Walk's SnowSounds.TestStep) measures how late the game's sound reaches the recording. (A desktop capture was tried first:
it records whatever window is in front, and the user was using the PC.) A camera of the companion's follows
the player over its shoulder (follow), and this PC's player is drawn whole (SnowCoat.TestSelf), as others see it.

  python tools\\record\\realtime.py <name> [--seconds 10] [--at x z] [--yaw d] [--storm s] [--hour h] [--cam back up side look] [--coat top side] [--keep] [--gain db]

  --storm s   a storm of s seconds at the weather's quick pace first: fresh powder to walk through, snow on the player
  --keep      keep the test save's snow as the storm left it (otherwise it is put back to the authored winter after)

Writes Z:\\Temp\\claude\\BigWalkMods\\clip\\<name>.mp4 (H.264, AAC) and prints how the sound was lined up and raised. The
game's window must be on the first monitor and uncovered, and the PC unlocked: a locked PC shows capture tools only its
lock screen. Everything the PC plays is recorded, so other programs' sounds would be in it too: the script says how loud the
sound is where nothing of the game's should be loud.
"""
import os, re, struct, subprocess, sys, threading, time
import numpy as np
from scipy.io import wavfile

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from client import g, setv, getv

REPO = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
FF = r"Z:\Tools\ffmpeg\ffmpeg-9.0.1-essentials_build\bin\ffmpeg.exe"
LOOP = os.path.join(REPO, "logs", "loopback", "Loopback.exe")
OUT = r"Z:\Temp\claude\BigWalkMods\clip"
FPS = 60


def arg(name, n=1, default=None):
    if name not in sys.argv: return default
    i = sys.argv.index(name); v = sys.argv[i + 1:i + 1 + n]
    return v[0] if n == 1 else v


d = open(os.path.join(REPO, "unity", "Land", "WinterIsle.land"), "rb").read()
X0, Z0, CELL, NX, NZ = struct.unpack_from("<fffii", d, 0)
ROW = NX + 1
H = struct.unpack_from("<%df" % (ROW * (NZ + 1)), d, 20)


def ground(x, z):
    fi, fj = (x - X0) / CELL, (z - Z0) / CELL
    i, j = int(fi), int(fj); u, v = fi - i, fj - j
    return (H[j*ROW+i]*(1-u)+H[j*ROW+i+1]*u)*(1-v)+(H[(j+1)*ROW+i]*(1-u)+H[(j+1)*ROW+i+1]*u)*v


W, HGT = 1280, 0      # (the grab's frame size: HGT from the companion's answer)


def onset(wav, around, window=1.5):
    """When the sync's thump starts in the recording (s): the first 2 ms block within `window` s of `around` that comes in
    15 dB over the level just before it, the loudest such rise"""
    sr, x = wavfile.read(wav)
    x = x.astype(np.float64) / 32768.0
    mono = x.mean(axis=1)
    blk = int(sr * 0.002)
    e = np.array([np.sqrt(np.mean(mono[i:i + blk] ** 2)) + 1e-9 for i in range(0, len(mono) - blk, blk)])
    db = 20 * np.log10(e)
    lo, hi = max(10, int((around - window) / 0.002)), min(len(db), int((around + window) / 0.002))
    best, at = 15.0, None      # (the strongest rise of 15 dB or more over the 0.1 s before)
    for i in range(lo, hi):
        before = np.median(db[max(0, i - 60):i - 5])
        rise = db[i] - before
        if rise > best: best, at = rise, i
    return (at * 0.002 if at is not None else None), sr, x


def main():
    name = sys.argv[1] if len(sys.argv) > 1 and not sys.argv[1].startswith("--") else "walk"
    if "--encode" in sys.argv:      # (a take already recorded, encoded again: --offset s sets the sound's delay by hand)
        import json
        t = json.load(open(os.path.join(OUT, name + "-timing.json")))
        encode(name, float(arg("--seconds", default="10")), t["t_sync"], t["audio0"], t["fw"], t["fh"])
        return
    seconds = float(arg("--seconds", default="10"))
    at = arg("--at", 2)
    px, pz = (float(at[0]), float(at[1])) if at else (-575.0, -890.0)
    yaw = float(arg("--yaw", default="70"))
    storm = float(arg("--storm", default="0"))
    hour = float(arg("--hour", default="12"))
    os.makedirs(OUT, exist_ok=True)
    wav, out = os.path.join(OUT, name + "-sound.wav"), os.path.join(OUT, name + ".mp4")

    # the scene
    g("render?quality=4"); g("render?awake=1"); g("active?name=GameOverlay&on=0")
    setv("UnityEngine.Application.targetFrameRate", FPS)
    g("teleport?x=%.2f&y=%.2f&z=%.2f&yaw=%d" % (px, ground(px, pz) + 1.6, pz, yaw)); time.sleep(4)
    for _ in range(3):
        g("press?action=jump&ms=200"); time.sleep(2)
        if "isSittingLocal=True" not in g("player"): break
    if storm > 0:
        setv("WinterWalk.SnowClimate.Rate", 30); setv("WinterWalk.WeatherDriver.ForceBlizzard", 1)
        time.sleep(storm)
        setv("WinterWalk.WeatherDriver.ForceBlizzard", -1); setv("WinterWalk.SnowClimate.Rate", 1)
    g("time?hour=%.1f" % hour)
    coat = arg("--coat", 2)      # top side: the player's snow set to these loads to start with (then it goes on by the weather)
    if coat:
        setv("WinterWalk.SnowCoat.TestLow", 0); setv("WinterWalk.SnowCoat.TestTop", float(coat[0])); setv("WinterWalk.SnowCoat.TestSide", float(coat[1])); time.sleep(0.6)
        setv("WinterWalk.SnowCoat.TestTop", -1); setv("WinterWalk.SnowCoat.TestSide", -1); setv("WinterWalk.SnowCoat.TestLow", -1)
    setv("WinterWalk.SnowCoat.TestSelf", "true")
    cam = arg("--cam", 4)      # back up side look: a negative back is ahead of the player, looking back at it
    back, up, side, look = (float(v) for v in cam) if cam else (3.6, 1.6, 1.1, 0.85)
    print(g("follow?on=1&back=%.2f&up=%.2f&side=%.2f&look=%.2f&fov=55&smooth=0.35" % (back, up, side, look)).strip())
    time.sleep(2.5)
    print("coat:", getv("WinterWalk.SnowCoat.State")[-150:])
    print("footsteps:", getv("WinterWalk.SnowSounds.State"))

    # record: the sound first (it prints when it runs), then the picture
    total = seconds + 4.5
    frames_file = os.path.join(OUT, name + "-frames.raw")
    loop = subprocess.Popen([LOOP, wav, "%.1f" % (total + 1.5)], stdout=subprocess.PIPE, text=True)
    first = loop.stdout.readline().strip()
    audio0 = int(re.search(r"started (\d+)", first).group(1)) / 1000.0
    print(first)
    answer = g("grab?on=1&file=%s&w=%d&fps=30" % (frames_file, W)).strip()
    print(answer)
    m = re.search(r"grabbing (\d+) x (\d+)", answer)
    if not m: raise SystemExit("the companion would not grab: " + answer)
    fw, fh = int(m.group(1)), int(m.group(2))
    t0 = time.time()
    time.sleep(1.2)
    t_sync = time.time()
    setv("WinterWalk.SnowSounds.TestSync", "true")
    time.sleep(1.0)
    m = re.search(r"at (\d+) \(Unix ms\)", getv("WinterWalk.SnowSounds.Last"))
    if m: t_sync = int(m.group(1)) / 1000.0      # (the moment the game played it, not the moment it was asked)
    # the walk: on through the powder, a turn, a stop and a look round, on again faster, a hop
    g("press?action=moveY&ms=3000")
    look = threading.Thread(target=g, args=("press?action=stickLookX&value=0.45&ms=1600",)); look.start()      # (the companion runs both presses at once)
    g("press?action=moveY&ms=1600"); look.join()
    time.sleep(0.8)
    g("press?action=sprint,moveY&ms=2200")
    g("press?action=jump&ms=150"); time.sleep(0.9)
    g("press?action=moveY&ms=1500")
    while time.time() - t0 < total: time.sleep(0.1)
    print(g("grab?on=0").strip())
    loop.wait()
    g("follow?on=0"); setv("WinterWalk.SnowCoat.TestSelf", "false"); setv("UnityEngine.Application.targetFrameRate", 30)
    if storm > 0 and "--keep" not in sys.argv:
        setv("WinterWalk.SnowClimate.TestReset", "true")

    import json
    json.dump({"t_sync": t_sync, "audio0": audio0, "fw": fw, "fh": fh}, open(os.path.join(OUT, name + "-timing.json"), "w"))
    encode(name, seconds, t_sync, audio0, fw, fh)


def encode(name, seconds, t_sync, audio0, fw, fh):
    wav, out = os.path.join(OUT, name + "-sound.wav"), os.path.join(OUT, name + ".mp4")
    frames_file = os.path.join(OUT, name + "-frames.raw")
    # the frames and their wall-clock times
    times = np.array([int(v) / 1000.0 for v in open(frames_file + ".times").read().split()])
    size = fw * fh * 4
    count = min(len(times), os.path.getsize(frames_file) // size)
    frames = np.memmap(frames_file, np.uint8, "r", shape=(count, fh, fw, 4))
    # line up by the clocks; the thump says how late the game's sound reaches the recording (its frame, its mixing, the device)
    t_audio, sr, x = onset(wav, t_sync - audio0 + 0.05, window=0.6)
    if arg("--offset") is not None:
        offset = float(arg("--offset")); how = "the clocks, the sound %.0f ms late (given)" % (offset * 1000)
    elif t_audio is not None and 0.0 <= (audio0 + t_audio) - t_sync < 0.4:
        offset = (audio0 + t_audio) - t_sync
        how = "the clocks, the sound %.0f ms late (the thump at %.3f s of the sound)" % (offset * 1000, t_audio)
    else:
        offset = 0.128
        how = "the clocks alone, the sound taken as 128 ms late, as measured in two takes (no thump found)"
    start = t_sync + 0.6
    # the clip at 30 fps: for each of its frames, the grabbed frame nearest in time
    picks = [int(np.argmin(np.abs(times - (start + k / 30.0)))) for k in range(int(seconds * 30))]
    a0 = int((start + offset - audio0) * sr)
    clip = x[a0:a0 + int(seconds * sr)]
    quiet = 20 * np.log10(np.percentile(np.abs(clip), 50) + 1e-9)
    peak = np.abs(clip).max() + 1e-9
    gain_db = min(30.0, 20 * np.log10(0.7 / peak))      # (the whole clip raised as one: the sounds keep their levels against each other)
    if arg("--gain") is not None:
        # a fixed gain, to compare takes: raised to its own peak, a quieter step came back up to the last one's level
        gain_db = float(arg("--gain"))
        if peak * 10 ** (gain_db / 20.0) > 1.0: print("  (--gain %.1f dB clips its loudest %.0f ms)" % (gain_db, 1000 * np.sum(np.abs(clip) * 10 ** (gain_db / 20.0) > 1.0) / sr))
    print("lined up " + how + "; the sound raised %.1f dB; its median level %.1f dBFS before that" % (gain_db, quiet))
    clip_wav = os.path.join(OUT, name + "-clip.wav")
    wavfile.write(clip_wav, sr, np.clip(clip * 10 ** (gain_db / 20.0) * 32767.0, -32768, 32767).astype(np.int16))
    enc = subprocess.Popen([FF, "-y", "-v", "error", "-f", "rawvideo", "-pix_fmt", "rgba", "-s", "%dx%d" % (fw, fh), "-r", "30", "-i", "-",
                            "-i", clip_wav, "-map", "0:v", "-map", "1:a", "-vf", "vflip" if "--noflip" not in sys.argv else "null",      # (a render texture reads back bottom row first)
                            "-c:v", "libx264", "-preset", "slow", "-crf", "18", "-pix_fmt", "yuv420p", "-c:a", "aac", "-b:a", "192k", "-shortest", out],
                           stdin=subprocess.PIPE)
    for k in picks: enc.stdin.write(frames[k].tobytes())
    enc.stdin.close(); enc.wait()
    print("wrote", out, "(%d frames from %d grabbed)" % (len(picks), count))


if __name__ == "__main__":
    main()
