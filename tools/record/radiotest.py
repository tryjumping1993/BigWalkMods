"""The radios in the vehicles, tried from the running game (bwm.ps1 play): for each vehicle the test player is sat in a
seat, the view is turned onto the radio's switch, the game's reach is asked what it sees (the companion's `use`), and use
is held for 2.5 s while Winter Walk's Radios.State is read (a radio sending shows "talking").

  python tools/record/radiotest.py [mantrip] [train] [plane] [back]
"""
import math, re, sys, threading, time, urllib.parse
import os
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from rec import g, setv, getv

CASES = {
    "mantrip": ("WinterIsle/Mine Trips/Mantrip 1/Seat 3", "Fixed Radio Mantrip 1"),
    "train": ("WinterIsle/Trains/Train 0 Car 1/Seat 3R", "Fixed Radio Train 0 Coach 1"),
    "plane": ("Airfield/Planes/Plane Stand 4/Model/Seat Front", "Fixed Radio Plane 4 Front"),
    "back": ("Airfield/Planes/Plane Stand 4/Model/Seat Back", "Fixed Radio Plane 4 Back"),
}


def vec(s):
    s = s[s.index("(") + 1:] if "(" in s else s      # ("Vector3 = (x, y, z)": not the 3 of Vector3)
    return [float(v) for v in re.findall(r"-?\d+(?:\.\d+)?", s)[:3]]


def switch_of(radio):
    for line in g("find?name=SwitchCollider&max=400").splitlines():
        if "/" + radio + "/" in line and " | " in line:
            return [float(v) for v in line.split(" | ")[1].split(",")]
    return None


def angles():
    e = vec(getv("UnityEngine.Camera.main.transform.eulerAngles"))
    pitch = e[0] - 360 if e[0] > 180 else e[0]
    return e[1], pitch      # yaw (degrees), pitch (degrees down)


def aim(target):
    # the look stick: stickLookX +1 turns right (yaw up), stickLookY +1 looks up (measured seated, 2026-11-29)
    for i in range(30):
        cam = vec(getv("UnityEngine.Camera.main.transform.position"))
        dx, dy, dz = target()[0] - cam[0], target()[1] - cam[1], target()[2] - cam[2]
        want_yaw = math.degrees(math.atan2(dx, dz)) % 360
        want_pitch = -math.degrees(math.atan2(dy, math.hypot(dx, dz)))
        yaw, pitch = angles()
        dyaw = (want_yaw - yaw + 540) % 360 - 180
        dpitch = want_pitch - pitch
        if abs(dyaw) < 3 and abs(dpitch) < 3: return True, math.dist(cam, target())
        if abs(dyaw) >= 3:
            ms = max(60, min(1500, int(abs(dyaw) / 25.0 * 1000)))
            g("press?action=stickLookX&value=%d&ms=%d" % (1 if dyaw > 0 else -1, ms)); time.sleep(ms / 1000 + 0.3)
        if abs(dpitch) >= 3:
            ms = max(60, min(1500, int(abs(dpitch) / 40.0 * 1000)))
            g("press?action=stickLookY&value=%d&ms=%d" % (-1 if dpitch > 0 else 1, ms)); time.sleep(ms / 1000 + 0.3)
    return False, 0.0


def run(name):
    seat, radio = CASES[name]
    print("==", name, "|", radio)
    if name == "mantrip": setv("WinterWalk.MineDriver.TestStop", 1)      # (every mantrip held 20 s: a moving one turns the view)
    print("   sit:", g("sit?path=" + urllib.parse.quote(seat)).strip()[:90])
    time.sleep(2.5)
    g("render?awake=1")
    if switch_of(radio) is None: print("   no switch found under", radio); return
    ok, dist = aim(lambda: switch_of(radio))
    print("   aimed: %s, %.2f m from the eye" % (ok, dist))
    print("   reach sees:", g("use").split(",")[0], "|", getv("WinterWalk.SeatReach.State"))
    states = []
    def hold(): g("press?action=use&ms=2500")
    th = threading.Thread(target=hold); th.start()
    for i in range(5):
        time.sleep(0.5)
        states.append(getv("WinterWalk.Radios.Last").replace("String = ", ""))
    th.join()
    talk = [s for s in states if radio + " talking" in s]
    print("   while use was held: %s" % ("SENDING (" + str(len(talk)) + " of 5 reads)" if talk else "not sending"))
    print("   ", getv("WinterWalk.Radios.State")[:200])
    g("sit?stand"); g("press?action=jump&ms=200"); time.sleep(1.5)


setv("WinterWalk.TrainDriver.ForceOpen", "false")      # (trains stand at their stations while closed)
setv("WinterWalk.PlaneDriver.ForceOpen", "true")
time.sleep(2)
for n in (sys.argv[1:] or list(CASES)):
    run(n)
