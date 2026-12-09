// Winter Walk: what other players see of a hookshot (the user, 2026-12-09). The shot and the pull are this PC's own
// (HookshotDriver); a friend's chain and claw are told through the machinery the dinosaurs already have, as a missile
// is: the shooter's PC reports "hook <netId> <x> <y> <z> <hit 1|0> <eye x y z>" (and "hookend <netId>" when the pull is
// over) to the host, which publishes it through the pack's bolt channel in the nine words the missile uses, the last
// "H" (the claw took hold at x y z), "h" (it found nothing; x y z is where it stopped) or "e" (over). Every PC but the
// shooter's own then draws the claw flying out from that player's hand and the chain to it (HookshotDriver.ShowOther).
using System;
using System.Globalization;
using UnityEngine;

namespace WinterWalk
{
    public partial class DinoDriver
    {
        internal static uint IdOf(PlayerCharacter pc) => NetId(pc);

        // this PC's player has shot the hookshot (HookshotDriver)
        internal static void HookFired(PlayerCharacter me, Vector3 eye, bool hit, Vector3 point)
        {
            if (me == null) return;
            Report("hook " + NetId(me) + " " + F(point.x) + " " + F(point.y) + " " + F(point.z) + " " + (hit ? "1" : "0") + " " + F(eye.x) + " " + F(eye.y) + " " + F(eye.z));
        }

        internal static void HookEnded(PlayerCharacter me)
        {
            if (me == null) return;
            Report("hookend " + NetId(me));
        }

        // host: a player's PC says it shot, or that its pull is over
        void HookReported(string[] w, double now)
        {
            if (publishBolt == null) return;
            string payload;
            if (w[0] == "hookend" && w.Length >= 2)
                payload = string.Join(" ", new[] { now.ToString("0.###", CultureInfo.InvariantCulture), w[1], "0", "0", "0", "0", "0", "0", "e" });
            else if (w.Length >= 9)
                payload = string.Join(" ", new[] { now.ToString("0.###", CultureInfo.InvariantCulture), w[1], w[6], w[7], w[8], w[2], w[3], w[4], w[5] == "1" ? "H" : "h" });
            else return;
            try { publishBolt.Invoke(null, new object[] { payload }); } catch (Exception) { }
        }

        // every PC: the host's word of a hook
        void ReceiveHook(PlayerCharacter me, string[] parts, double now)
        {
            if (!double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out double at) || Math.Abs(now - at) > 6.0) return;
            if (!uint.TryParse(parts[1], out uint who) || (who == NetId(me) && !HookshotDriver.TestEcho)) return;      // (this PC's own shot is drawn as it is fired)
            HookshotDriver hook = HookshotDriver.Instance;
            if (hook == null) return;
            if (parts[8] == "e") { hook.EndOther(who); return; }
            var point = new Vector3(P(parts[5]), P(parts[6]), P(parts[7]));
            hook.ShowOther(who, point, parts[8] == "H", Math.Max(0.0, now - at));
        }
    }
}
