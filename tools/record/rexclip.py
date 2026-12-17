"""A clip of the baby T-rex, picture and sound, in real time (as santaclip.py): it wakes as the player looks in, hops, trots after them and is petted.
  python rexclip.py <name>"""
import json, math, os, re, subprocess, sys, threading, time
import realtime as rt
from client import g, setv, getv
from rex import den, rex

name = sys.argv[1]; os.makedirs(rt.OUT, exist_ok=True); wav = os.path.join(rt.OUT, name + "-sound.wav"); raw = os.path.join(rt.OUT, name + "-frames.raw")
g("render?quality=4"); g("render?awake=1"); g("active?name=GameOverlay&on=0"); g("time?hour=10.5"); setv("WinterWalk.SnowCoat.TestSelf", "true")
p = den(14, 0, 1.6); g("teleport?x=%.2f&y=%.2f&z=%.2f&yaw=137" % p); time.sleep(5)
for _ in range(4):
    if "isSittingLocal=False" in g("player"): break
    g("press?action=jump&ms=200"); time.sleep(1.5)
setv("UnityEngine.Application.targetFrameRate", 60)
# first from inside the den, then beside it as it follows
a, b = den(1.7, 1.0, 1.15), den(2.3, .5, 1.05)
print(g("follow?on=1&path=%s;%s&secs=9&track=Rex&aim=1&soft=0.25&fov=48" % (",".join("%.2f" % v for v in a) + ",0,0.55,0", ",".join("%.2f" % v for v in b) + ",0,0.6,0")).strip()); time.sleep(1)
total = 25; loop = subprocess.Popen([rt.LOOP, wav, "%d" % (total + 1)], stdout=subprocess.PIPE, text=True); audio0 = int(re.search(r"started (\d+)", loop.stdout.readline()).group(1)) / 1000.0
m = re.search(r"grabbing (\d+) x (\d+)", g("grab?on=1&file=%s&w=1280&h=720&fps=30" % raw)); fw, fh = int(m.group(1)), int(m.group(2)); t0 = time.time()
at = lambda s: time.sleep(max(0, t0 + s - time.time()))
at(1.5); q = den(5.0, -.4, 1.2); g("teleport?x=%.2f&y=%.2f&z=%.2f&yaw=137" % q)      # (somebody at the door)
at(3.0); g("press?action=jump&ms=200")
at(7.2); print(getv("WinterWalk.IcePuzzles.RexPlace")); g("follow?on=1&path=-2.3,0.9,1.6,0,0.6,0.2;-1.9,0.85,2.1,0,0.6,0;-2.2,1.0,0.8,0,0.6,0.2&secs=18&track=Rex&rel=1&frame=yaw&soft=0.35&fov=50")
q = den(12, 3, 1.2); g("teleport?x=%.2f&y=%.2f&z=%.2f&yaw=20" % q); at(9.5); g("press?action=jump&ms=200"); at(11); threading.Thread(target=g, args=("press?action=moveY&ms=4500",)).start()
at(17.5); setv("WinterWalk.IcePuzzles.TestPet", "true"); at(total); print(g("grab?on=0").strip()); loop.wait(); g("follow?on=0"); setv("UnityEngine.Application.targetFrameRate", 30); setv("WinterWalk.SnowCoat.TestSelf", "false")
json.dump({"t_sync": t0, "audio0": audio0, "fw": fw, "fh": fh}, open(os.path.join(rt.OUT, name + "-timing.json"), "w")); sys.argv += ["--offset", "0.126"]
rt.encode(name, total - 1.5, t0, audio0, fw, fh); os.remove(raw)
