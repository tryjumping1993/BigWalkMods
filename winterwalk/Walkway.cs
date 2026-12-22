// Winter Walk: the covered bridge's moving walkways.
//
// The user, 2026-12-21: "the bridge to the island is far too long by foot. Have the bridge function as a two-way
// conveyer belt (like an Airport's accelerators for folks walking around) so players can get on the island quicker".
// The bridge is 83.7 m: 46 s at the game's walk, 23 s at its sprint, every time anyone goes to the island or back.
//
// The island's pack marks each belt with an empty object straight under its root, "Moving Walkway <name> <m/s> <ramp>
// <slow>": an oriented box (position its middle, +z the way it runs, scale its width, height and length) laid over one
// lane of the deck. Nothing in the pack moves and nothing new is solid: players stand on the bridge's own deck, and the
// belt drawn on it only looks as if it ran (BWM/Belt runs its tread from the same numbers, by the clock this driver hands it).
//
// This PC's player, while their feet are on the deck inside a belt's box (and for Hold seconds after they leave it, so
// through a jump), is moved along it each frame by the belt's speed there, on top of whatever the game's own mover
// does: they walk, sprint, turn round, stop and jump as anywhere, and the belt's speed adds to theirs. That is how
// Riders carries someone standing in a coach (9 m/s), and as there each PC moves only its own player; the others see them
// through the game's ordinary position updates. A belt creeps at its two ends (<slow>) and takes <ramp> metres to reach its
// speed and to lose it again, as an airport's accelerating walkways do. What is added to a player's movement never
// changes faster than Gain: someone who hops the railing from one belt to the other, or steps off a belt's side, is
// taken up and let go over about half a second, not in one frame. Not carried: anyone seated, on a vehicle, flying,
// pulled by a hookshot, on skis, or while another driver moves them.
//
// Measured with the test player on 2026-12-21 (belts of 78.5 m at 7 m/s): standing, 13 s from end to end; a jump while
// riding lands on the belt 5 m further on, still riding (no speed is counted twice in the air); walking adds its 2 m/s.
//
// For tests: State, Carried (frames), Speed, Scale (all belts' speed times this), Gain, Hold, OffEnd, Off; TestBelt k
// sets the player down at the start of belt k (the log lists them). Config [General] MovingWalkway.
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace WinterWalk
{
    public class Walkway : MonoBehaviour
    {
        public Walkway(IntPtr ptr) : base(ptr) { }

        public static bool Off;
        public static float Scale = 1f;         // every belt's speed times this (live; the tread is drawn for 1)
        public static float Gain = 15f;         // m/s2: how fast what a belt adds to a player's movement may change
        public static float Hold = 1.2f;        // seconds a rider stays with a belt after their feet leave the deck (a jump is 0.92 s in the air)
        public static float OffEnd = 0.4f;      // metres past a belt's end that it sets a standing rider down
        public static float DeckTo = 0.35f;     // a rider's feet are on the deck if no more than this over the belt (a sill, a rail's foot: not)
        public static string State = "not started";
        public static int Carried;              // frames this PC's player was carried
        public static float Speed;              // what the belts add to the player's movement now (m/s)
        public static int TestBelt = -1;

        const string Prefix = "Moving Walkway ";
        const float FeetUnder = 0.75f;          // the player's origin rides this far over what they stand on

        sealed class Belt
        {
            public Transform mark; public string name;
            public float px, py, pz;            // the box's middle
            public float fx, fy, fz;            // the way it runs (unit)
            public float rx, rz;                // across it, level (unit)
            public float halfWide, halfLong, halfHigh, speed, ramp = 8f, slow = 1f;
        }

        readonly List<Belt> belts = new List<Belt>();
        PlayerCharacter player;
        float nextPlayer, nextScan, onDeckAt = -10f;
        int generation = -1, riding = -1;
        IntPtr colliderSeen = IntPtr.Zero;
        bool colliderIsDeck;
        float addX, addY, addZ;                 // what is being added to the player's movement (m/s, world)
        float lastX, lastY, lastZ; bool haveLast;
        double clock;                           // the tread's clock (seconds, taken round each hour: a float holds that finely)
        static int clockId;

        void Scan()
        {
            belts.Clear();
            // (the island's root alone: found through its bridge, not by reading every pack's children's names)
            Transform bridge = WalkRuntime.PackChild("Covered Bridge");
            Transform root = bridge != null ? bridge.parent : null;
            if (root == null) return;
            int n = root.childCount;
            for (int i = 0; i < n; i++)
            {
                Transform t = root.GetChild(i);
                if (t == null) continue;
                string name = t.name;
                if (name == null || !name.StartsWith(Prefix, StringComparison.Ordinal)) continue;
                // "<name> <m/s> [<ramp> <slow>]": the numbers are the last one or three words
                string[] words = name.Substring(Prefix.Length).Split(' ');
                int numbers = 0;
                var value = new float[3];
                while (numbers < 3 && numbers < words.Length - 1 && float.TryParse(words[words.Length - 1 - numbers], NumberStyles.Float, CultureInfo.InvariantCulture, out float parsed))
                { value[numbers] = parsed; numbers++; }
                if (numbers != 1 && numbers != 3) continue;
                float speed = value[numbers - 1];
                if (speed <= 0f) continue;
                Vector3 p = t.position, f = t.forward, r = t.right, s = t.lossyScale;
                float rl = (float)Math.Sqrt(r.x * r.x + r.z * r.z);
                if (rl < 1e-4f || s.z < 1f) continue;
                var belt = new Belt
                {
                    mark = t, name = string.Join(" ", words, 0, words.Length - numbers), px = p.x, py = p.y, pz = p.z,
                    fx = f.x, fy = f.y, fz = f.z, rx = r.x / rl, rz = r.z / rl,
                    halfWide = Math.Abs(s.x) / 2f, halfHigh = Math.Abs(s.y) / 2f, halfLong = Math.Abs(s.z) / 2f, speed = speed
                };
                if (numbers == 3) { belt.ramp = Math.Max(0f, value[1]); belt.slow = Math.Max(0f, value[0]); }
                belts.Add(belt);
            }
            if (belts.Count > 0)
            {
                string list = "";
                for (int i = 0; i < belts.Count; i++)
                {
                    Belt b = belts[i];
                    list += (i > 0 ? "; " : "") + i + " " + b.name + " " + (b.halfLong * 2f).ToString("0.0", CultureInfo.InvariantCulture) + " m at " + b.speed.ToString("0.0", CultureInfo.InvariantCulture) + " m/s";
                }
                Plugin.L.LogInfo("Winter Walk: moving walkways: " + belts.Count + " (" + list + ")");
            }
        }

        // Where a point is on a belt: along it from its middle (m), across it (m), over its middle (m)
        static void Local(Belt b, float x, float y, float z, out float along, out float across, out float up)
        {
            float dx = x - b.px, dy = y - b.py, dz = z - b.pz;
            along = dx * b.fx + dy * b.fy + dz * b.fz;
            across = dx * b.rx + dz * b.rz;
            up = dy - along * b.fy;
        }

        // A belt's speed at a place along it: its slow speed at both ends, its own between the ramps (the island's build
        // draws the tread from the same curve: WinterIslePuzzle's BeltSpeedAt)
        static float SpeedAt(Belt b, float along)
        {
            float top = b.speed * Scale, slow = Math.Min(b.slow, top);
            if (top <= 0f) return 0f;
            float fromEnd = b.halfLong - Math.Abs(along);
            if (fromEnd <= 0f) return slow;
            float ramp = Math.Min(b.ramp, b.halfLong);
            if (fromEnd >= ramp || ramp <= 0f) return top;
            float k = fromEnd / ramp;
            k = k * k * (3f - 2f * k);
            return slow + (top - slow) * k;
        }

        void Still() { addX = addY = addZ = 0f; Speed = 0f; riding = -1; }

        void LateUpdate()
        {
            using var diag = Diag.Time("walkway");
            try
            {
                if (Off || (Plugin.WalkwayOn != null && !Plugin.WalkwayOn.Value)) { Still(); haveLast = false; State = "off"; return; }
                float now = Time.unscaledTime, dt = Time.deltaTime;
                if (dt > 0.1f) dt = 0.1f;      // (a stall: no leap down the bridge)
                if (generation != WalkRuntime.Generation) { generation = WalkRuntime.Generation; belts.Clear(); nextScan = 0f; player = null; colliderSeen = IntPtr.Zero; Still(); haveLast = false; }
                bool stale = false;
                for (int i = 0; i < belts.Count; i++) if (belts[i].mark == null) { stale = true; break; }
                if (stale) belts.Clear();
                if (belts.Count == 0)
                {
                    Still();
                    if (now < nextScan || !WalkRuntime.CanDiscover || !Setup.Turn()) { State = "no belts in the loaded packs"; return; }
                    nextScan = now + 20f;
                    Scan();
                    if (belts.Count == 0) { State = "no belts in the loaded packs"; return; }
                }
                // the tread's clock (BWM/Belt): the game's own, as a number small enough to keep its thousandths all session
                clock += dt;
                if (clock >= 3600.0) clock -= 3600.0;
                if (clockId == 0) clockId = Shader.PropertyToID("_BwmBeltClock");
                Shader.SetGlobalFloat(clockId, (float)clock + 1f);      // (never 0: the shader reads 0 as "no driver")

                if (player == null || now >= nextPlayer)
                {
                    nextPlayer = now + 1f;
                    Mirror.NetworkIdentity me = Mirror.NetworkClient.localPlayer;
                    player = me != null ? me.GetComponent<PlayerCharacter>() : null;
                    if (player == null) { Still(); haveLast = false; State = "not in a walk"; return; }
                }
                Transform body = player.transform;
                if (TestBelt >= 0)
                {
                    int k = TestBelt; TestBelt = -1;
                    if (k < belts.Count)
                    {
                        Belt b = belts[k];
                        float a = -b.halfLong + 1.5f;
                        Vector3 to = new Vector3(b.px + b.fx * a, b.py + b.fy * a - b.halfHigh + 1.0f, b.pz + b.fz * a);
                        Diag.Touched("walkway");
                        body.position = to;
                        body.rotation = Quaternion.Euler(0f, (float)(Math.Atan2(b.fx, b.fz) * 180.0 / Math.PI), 0f);
                        if (player.rb != null) { player.rb.position = to; player.rb.linearVelocity = Vector3.zero; }
                        Still(); haveLast = false;
                        State = "test: set down on " + b.name;
                    }
                    return;
                }

                Vector3 at = body.position;
                // set down somewhere else since the last frame (a teleporter, a monster's catch, a rescue): nothing of the belt goes with them
                if (haveLast)
                {
                    float jx = at.x - lastX, jy = at.y - lastY, jz = at.z - lastZ;
                    if (jx * jx + jy * jy + jz * jz > 9f) Still();
                }

                int on = -1; float along = 0f, over = 0f;
                for (int i = 0; i < belts.Count; i++)
                {
                    Belt b = belts[i];
                    Local(b, at.x, at.y, at.z, out float al, out float ac, out float up);
                    // (a belt reaches OffEnd past its far end: a rider who only stands is set down just beyond it, on the
                    // landing past the comb plate, as a real walkway slides you off its end; stopped exactly at the end, the
                    // test player stood on the last of the belt for good)
                    if (al >= -b.halfLong && al <= b.halfLong + OffEnd && Math.Abs(ac) <= b.halfWide && Math.Abs(up) <= b.halfHigh) { on = i; along = al; over = up + b.halfHigh; break; }
                }

                string why = null;
                if (on >= 0)
                {
                    // feet on the bridge's deck (not up on a sill or a rail, which are the same collider), or just off it in a jump
                    PlayerGround ground = player.ground;
                    Collider under = ground != null ? ground.groundCollider : null;
                    if (under != null)
                    {
                        if (under.Pointer != colliderSeen)
                        {
                            colliderSeen = under.Pointer;
                            string n = under.name;
                            colliderIsDeck = n != null && n.StartsWith("Covered Bridge", StringComparison.Ordinal);
                        }
                        // (the box's foot is 0.1 m under the deck: 'over' less that and the body's own height is the feet's height over the deck)
                        if (colliderIsDeck && over - 0.1f - FeetUnder <= DeckTo) onDeckAt = now; else onDeckAt = -10f;
                    }
                    if (now - onDeckAt > Hold) why = "not on its deck";
                    else
                    {
                        // others who move the player, or hold them: a seat, a vehicle, a plane, the hookshot, skis, a jetpack firing
                        bool seated = false;
                        try { seated = player.poser != null && player.poser.currentPose != null; } catch (Exception) { }
                        if (seated) why = "seated";
                        else if (Driven.By != "") why = Driven.By;
                        else if (PlaneDriver.Flying || HookshotDriver.Pulling || JetpackDriver.Firing || now - Riders.MovingAt < 0.4f) why = "another driver";
                        if (seated || Driven.By != "" || PlaneDriver.Flying || HookshotDriver.Pulling) { addX = addY = addZ = 0f; }      // (theirs to move, wholly)
                    }
                }

                // what the belt would add here, and what is added: it follows at no more than Gain
                float wantX = 0f, wantY = 0f, wantZ = 0f;
                if (on >= 0 && why == null)
                {
                    Belt belt = belts[on];
                    // (the speed half a step on, not here: stepped by the speed at the frame's start a rider fell behind
                    // the tread under their feet all through a ramp, the more the lower the frame rate)
                    float v = SpeedAt(belt, along);
                    v = SpeedAt(belt, along + v * dt * 0.5f);
                    wantX = belt.fx * v; wantY = belt.fy * v; wantZ = belt.fz * v;
                    if (riding != on) { riding = on; Diag.Event("walkway: on " + belt.name + " at " + at.x.ToString("0") + ", " + at.z.ToString("0")); }
                }
                else riding = -1;
                float ex = wantX - addX, ey = wantY - addY, ez = wantZ - addZ, err = (float)Math.Sqrt(ex * ex + ey * ey + ez * ez), most = Gain * dt;
                if (err <= most || err < 1e-5f) { addX = wantX; addY = wantY; addZ = wantZ; }
                else { float k = most / err; addX += ex * k; addY += ey * k; addZ += ez * k; }
                Speed = (float)Math.Sqrt(addX * addX + addY * addY + addZ * addZ);

                if (Speed > 0.02f)
                {
                    float sx = addX * dt, sy = addY * dt, sz = addZ * dt;
                    if (on >= 0 && why == null)
                    {
                        // never far past the belt's end in one step
                        Belt belt = belts[on];
                        float left = belt.halfLong + OffEnd - along, step = sx * belt.fx + sy * belt.fy + sz * belt.fz;
                        if (step > left && step > 1e-6f) { float k = Math.Max(0f, left) / step; sx *= k; sy *= k; sz *= k; }
                    }
                    Vector3 to = new Vector3(at.x + sx, at.y + sy, at.z + sz);
                    Diag.Touched("walkway");
                    body.position = to;
                    Rigidbody rb = player.rb;
                    if (rb != null) rb.position = to;
                    Carried++;
                    at = to;
                }
                lastX = at.x; lastY = at.y; lastZ = at.z; haveLast = true;

                if (on < 0) State = belts.Count + " belts" + (Speed > 0.02f ? ", letting go at " + Speed.ToString("0.0", CultureInfo.InvariantCulture) + " m/s" : "");
                else if (why != null) State = "over " + belts[on].name + ", not carried (" + why + ")";
                else State = "on " + belts[on].name + " at " + Speed.ToString("0.0", CultureInfo.InvariantCulture) + " m/s, " + Math.Max(0f, belts[on].halfLong - along).ToString("0", CultureInfo.InvariantCulture) + " m to go";
            }
            catch (Exception e)
            {
                if (!State.StartsWith("stopped")) Plugin.L.LogWarning("Winter Walk: walkway: " + e.GetType().Name + ": " + e.Message);
                State = "stopped: " + e.GetType().Name + ": " + e.Message;
                Still(); haveLast = false; player = null; nextPlayer = Time.unscaledTime + 5f;
            }
        }
    }
}
