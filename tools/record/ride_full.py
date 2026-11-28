"""Records a whole lap of the mine from a mantrip's seat (the rider's own view), in real time, into parts of about
100 s of ride each: Z:\\Temp\\claude\\BigWalkMods\\videos\\<name>-NN.mp4, with <name>.csv (frame, seconds, x, y, z,
the mine driver's state) to find a frame's place. The game must be hosting a walk (bwm.ps1 play).

  python ride_full.py <name> [seconds=730] [seat="Mantrip 1/Seat 3"] [--outside]
"""
import glob, os, re, subprocess, sys, time, urllib.parse, urllib.request

REPO = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
SHOTS = os.path.join(REPO, "shots")
OUT = r"Z:\Temp\claude\BigWalkMods\videos"
FFMPEG = r"Z:\Tools\ffmpeg\ffmpeg-9.0.1-essentials_build\bin\ffmpeg.exe"
PART = 300          # frames a part


def g(q, t=60):
    try:
        return urllib.request.urlopen("http://127.0.0.1:17361/" + q, timeout=t).read().decode()
    except Exception as e:
        return "ERR " + str(e)


def encode(name, part, first, last, fps):
    out = os.path.join(OUT, "%s-%02d.mp4" % (name, part))
    cmd = [FFMPEG, "-hide_banner", "-loglevel", "error", "-y", "-framerate", str(fps), "-start_number", str(first),
           "-i", os.path.join(SHOTS, "r_%s_%%05d.png" % name), "-frames:v", str(last - first + 1),
           "-vf", "scale=960:540", "-c:v", "libx264", "-preset", "medium", "-crf", "27", "-pix_fmt", "yuv420p", "-movflags", "+faststart", out]
    subprocess.run(cmd, check=True)
    for n in range(first, last + 1):
        f = os.path.join(SHOTS, "r_%s_%05d.png" % (name, n))
        if os.path.exists(f):
            os.remove(f)
    return out


def main():
    name = sys.argv[1]
    seconds = float(sys.argv[2]) if len(sys.argv) > 2 else 730.0
    seat = sys.argv[3] if len(sys.argv) > 3 and not sys.argv[3].startswith("--") else "Mantrip 1/Seat 3"
    os.makedirs(OUT, exist_ok=True)
    for f in glob.glob(os.path.join(SHOTS, "r_%s_*.png" % name)):
        os.remove(f)
    g("render?awake=1"); g("time?hour=13"); g("active?name=GameOverlay&on=0")
    g("set?path=UnityEngine.Application.targetFrameRate&value=60")
    print("sit:", g("sit?path=" + urllib.parse.quote("WinterIsle/Mine Trips/" + seat)).strip()[:70], flush=True)
    time.sleep(2.5)
    log = open(os.path.join(OUT, name + ".csv"), "w")
    log.write("frame,seconds,x,y,z\n")
    t0 = time.time(); n = 0; part = 0; first = 1; parts = []
    try:
        while time.time() - t0 < seconds:
            n += 1
            if n % 60 == 1:
                g("time?hour=13")
            line = g("player").splitlines()[0]
            p = [float(v) for v in re.findall(r"-?\d+\.\d+", line)][:3]
            g("shot?file=r_%s_%05d" % (name, n))
            log.write("%d,%.1f,%.1f,%.1f,%.1f\n" % (n, time.time() - t0, p[0], p[1], p[2])); log.flush()
            if n - first + 1 >= PART:
                fps = max(1, round((n - first + 1) / max(1.0, (time.time() - t0) - (parts[-1][2] if parts else 0)) * 3))
                part += 1; parts.append((encode(name, part, first, n, 10), n, time.time() - t0)); first = n + 1
                print("part %d: frames to %d, %.0f s of ride" % (part, n, time.time() - t0), flush=True)
    finally:
        if n >= first:
            part += 1; encode(name, part, first, n, 10)
        log.close()
        g("sit?stand"); g("press?action=jump&ms=200"); g("active?name=GameOverlay&on=1")
        g("set?path=UnityEngine.Application.targetFrameRate&value=30")
        print("done: %d frames in %.0f s, %d parts" % (n, time.time() - t0, part), flush=True)


if __name__ == "__main__":
    main()
