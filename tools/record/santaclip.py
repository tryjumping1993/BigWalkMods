"""A clip of Santa's sleigh passing a player by night, picture and sound, recorded in real time (as realtime.py is: the companion's
grab for the picture, the PC's own output for the sound, so anything else the PC plays is in it too).

  python santaclip.py <name> [--at x z] [--from 8] [--seconds 22] [--cam eye|behind] [--hour 23] [--meter]

The sleigh is sent by the player (SantaSleigh.TestHere), the clock held 'from' seconds before it is nearest, then let run while a camera at the
player's eye (or behind the player, drawn whole) turns after it. --meter: no clip, only how loud it is in the game every half second (dB, the
listener's whole mix) and how far off.
"""
import math, os, re, subprocess, sys, time
import realtime as rt
from client import g, setv, getv

arg = rt.arg
S = "WinterWalk.SantaSleigh."


def state():
    s = getv(S + "State"); m = re.search(r"flying, (-?\d+) s of (\d+), at (-?\d+), (-?\d+), (-?\d+), (\d+) m off", s)
    return [int(v) for v in m.groups()] if m else None


def main():
    name = sys.argv[1]; at = arg("--at", 2); x, z = (float(at[0]), float(at[1])) if at else (-760.0, -900.0); hour = arg("--hour", default="23"); seconds = float(arg("--seconds", default="22")); lead = float(arg("--from", default="9"))
    g("render?quality=4"); g("render?awake=1"); g("active?name=GameOverlay&on=0"); setv(S + "TestStop", "true"); setv(S + "TestAt", -1); g("time?hour=" + hour)
    y = rt.ground(x, z); g("teleport?x=%.2f&y=%.2f&z=%.2f&yaw=250" % (x, y + 1.6, z)); time.sleep(4); setv(S + "TestHere", "true")
    while not state(): time.sleep(0.5)
    # when is it nearest?
    best = (1e9, 0)
    for t in range(20, state()[1], 3):
        setv(S + "TestAt", t); time.sleep(0.16); s = state(); d = math.hypot(s[2] - x, s[4] - z)
        if d < best[0]: best = (d, t, s)
    for t in range(best[1] - 3, best[1] + 4):
        setv(S + "TestAt", t); time.sleep(0.2); s = state(); d = math.hypot(s[2] - x, s[4] - z)
        if d < best[0]: best = (d, t, s)
    print("nearest %d m aside, %d m over the player, %d s into the flight" % (best[0], best[2][3] - y, best[1]))
    t0 = best[1] - lead; setv(S + "TestAt", t0); time.sleep(1); s0 = state(); setv(S + "TestAt", best[1] + seconds - lead); time.sleep(0.4); s1 = state(); setv(S + "TestAt", t0); time.sleep(1)
    print("from", s0[2:5], "to", s1[2:5]); g("time?hour=" + hour)
    return name, x, y, z, t0, seconds, best


# (let go: it flies on from there)
def play(t0): setv(S + "TestFrom", t0); setv(S + "TestAt", -1)


if __name__ == "__main__":
    name, x, y, z, t0, seconds, best = main()
    if "--meter" in sys.argv:
        setv("WinterWalk.SnowSounds.TestMeter", "true"); time.sleep(1); quiet = []
        setv(S + "TestAt", 2); time.sleep(3)
        for _ in range(6): quiet.append(float(re.search(r"(-?[\d.]+) dB the loudest", getv("WinterWalk.SnowSounds.Meter")).group(1))); time.sleep(0.5)
        print("without it: %.1f dB" % (sum(quiet) / len(quiet))); play(t0); b = time.time()
        while time.time() - b < seconds: s = state(); print("%4.1f s  %4d m  %s" % (time.time() - b, s[5] if s else -1, re.search(r"(-?[\d.]+) dB the loudest", getv("WinterWalk.SnowSounds.Meter")).group(1))); time.sleep(0.5)
        setv("WinterWalk.SnowSounds.TestMeter", "false"); raise SystemExit
    wav = os.path.join(rt.OUT, name + "-sound.wav"); raw = os.path.join(rt.OUT, name + "-frames.raw"); setv("UnityEngine.Application.targetFrameRate", 60)
    # the camera turns after the sleigh: the companion's follow camera looks at a moving object
    cam = arg("--cam", default="eye"); print(g("follow?on=1&path={0:.2f},{1:.2f},{2:.2f},0,0.8,3;{0:.2f},{1:.2f},{2:.2f},0,0.8,3&secs={3:.0f}&track=Sleigh%20Body&aim=1&soft=0.3&fov={4}".format(x, y + (1.7 if cam == "eye" else 1.2), z, seconds + 4, arg("--fov", default="52"))).strip()); time.sleep(1.5)
    total = seconds + 2; loop = subprocess.Popen([rt.LOOP, wav, "%.1f" % (total + 1)], stdout=subprocess.PIPE, text=True); audio0 = int(re.search(r"started (\d+)", loop.stdout.readline()).group(1)) / 1000.0
    m = re.search(r"grabbing (\d+) x (\d+)", g("grab?on=1&file=%s&w=1280&h=720&fps=30" % raw)); fw, fh = int(m.group(1)), int(m.group(2)); b = time.time(); time.sleep(0.4); g("time?hour=" + arg("--hour", default="23")); play(t0); t_sync = time.time()
    while time.time() - b < total: time.sleep(0.1)
    print(g("grab?on=0").strip()); loop.wait(); g("follow?on=0"); setv("UnityEngine.Application.targetFrameRate", 30)
    import json
    json.dump({"t_sync": t_sync, "audio0": audio0, "fw": fw, "fh": fh}, open(os.path.join(rt.OUT, name + "-timing.json"), "w"))
    if "--offset" not in sys.argv: sys.argv += ["--offset", "0.126"]
    rt.encode(name, seconds, t_sync, audio0, fw, fh)
