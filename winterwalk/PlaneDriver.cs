// Winter Walk: the planes (the Airfield pack's two-seat pushers, by the bridge).
//
// Each plane is "Planes/Plane Stand N/Model" with its propeller "Propeller" and two of the game's own seats, "Seat Front"
// and "Seat Back" (PuzzleSeats: a player clicks one to sit, jump stands them up). Whoever sits in the front seat flies it
// from their own PC: forward on the move stick (or W) opens the throttle, back slows it (on the ground, brakes); looking
// off the nose turns the plane that way (the view turns with the seat, so a look to the left keeps it turning left until
// the view is ahead again), looking up or down climbs or dives, and on the strip it lifts off once fast enough with the
// view raised. Whoever sits in the back seat rides. Stop on the ground and jump to climb out (jumping out in the air
// falls). The plane is moved, not the players: the game carries everyone seated in it, on every PC.
//
// Seen by everyone (the user, 2026-11-29: "you can't currently see other players flying around"): the pilot's PC
// reports its plane's pose about ten times a second through the pack's PlaneControl script; the host keeps every
// plane's pose and publishes them as one synced text, and every other PC moves its copy of each plane towards the last
// pose it heard, carried on at its speed in between. The host also flies the planes nobody flies: one left in the air
// comes down, one standing away from its stand with nobody within NobodyWithin for RestSeconds goes back to it.
// Until 2026-11-29 the planes were biplanes boarded by walking up to the cockpit, and only the pilot's PC knew where
// the plane was: everyone else saw the pilot fly alone and the plane still parked.
//
// The hangar's doors ("Airport Gates") open once the airport tower's five plinths ("Airport Plinth 1".."5", The Tree's
// pack, first in its tower list) hold gourds; the two planes on the apron are there for anyone from the start.
//
// Tests: ForceOpen; TestBoard / TestBack (sit this PC's player in the front / back seat of the nearest plane within
// 60 m), TestThrottle (the stick), TestYaw (a heading to turn to; NaN follows the view), TestPitch; TestGhost k (the
// host draws a copy of plane k, without colliders or seats, 14 m to its right, moved only from the published poses, as
// another PC would see it); State, Last.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using UnityEngine;

namespace WinterWalk
{
    public class PlaneDriver : MonoBehaviour
    {
        public PlaneDriver(IntPtr ptr) : base(ptr) { }

        const float TopSpeed = 34f, Cruise = 24f, SlowFlight = 15f, Stall = 12f, Takeoff = 17f;
        const float Accel = 5f, Brake = 6f;
        public static float SettleUnder = 3f, SettleAt = 1.4f;      // (m up; m/s down)
        const float TurnRate = 55f, PitchRate = 32f, MaxPitch = 32f;
        public static float TurnPerDegree = 1.4f;      // degrees a second of turn for each degree the view is off the nose
        public static float RestSeconds = 900f, NobodyWithin = 30f;      // (abandoned for a quarter of an hour: the user, 2026-12-09; it was 30 s)

        public static bool ForceOpen;       // for testing: open the hangar without the airport tower's gourds
        public static bool Open;            // read-only: whether the hangar is open
        bool seatsOpen = true; float nextSeatCheck;
        internal static Transform PilotedModel;      // the plane this PC's player flies (the missiles leave from it)
        public static bool Flying;          // read-only: whether this PC's player sits in a plane (either seat)
        public static bool Piloting;        // read-only: ... in its front seat
        public static float Speed;          // read-only: the airspeed of the plane this player is in
        public static string State = "not loaded", Last = "";
        public static bool TestBoard, TestBack;
        public static float TestThrottle, TestYaw = float.NaN, TestPitch = float.NaN;
        public static int TestGhost;

        sealed class Plane
        {
            public int k; public Transform model, prop; public MeshCollider col;
            public PlayerPose front, back;
            public BigPuzzleSDK.PuzzleSeat frontSeat;
            public Vector3 home; public float homeYaw;
            public Vector3 pos, velocity; public float yaw, pitch, bank, speed, spin;
            public bool onGround = true, atHome = true;
            public Vector3 tPos, tVelocity; public float tYaw, tPitch, tBank, tSpeed, tAt = -1f;      // the pose last heard
            public float reportedAt = -10f, restSince = -1f, sentAt;
        }
        readonly List<Plane> planes = new List<Plane>();
        GameObject gates, ghost; Transform ghostProp; int ghostOf;
        bool found, towerComplete;
        float nextLook, nextAlive, nextPlinthCheck, nextPublish;
        int generation = -1;
        readonly List<BigPuzzleSDK.PuzzleGourdPlinth> plinths = new List<BigPuzzleSDK.PuzzleGourdPlinth>();
        static int jumpAction = -2, forwardAction = -2;
        static MethodInfo enterPose;
        // the pack's PlaneControl (another assembly: by reflection)
        static MethodInfo reportM, publishM; static FieldInfo posesF, versionF, inboxF; static PropertyInfo presentP;
        int seenVersion = -1;

        static bool IsHost { get { try { return Mirror.NetworkServer.active; } catch (Exception) { return false; } } }
        static string F(float v, string f) => v.ToString(f, CultureInfo.InvariantCulture);

        void Find()
        {
            planes.Clear();
            found = false;
            // a new walk: nothing of the walk before is kept (the tower's plinths and the hangar's doors included: until
            // 2026-11-24 they were kept for the whole game session, and a second hosting watched plinths that were gone)
            plinths.Clear(); towerComplete = false; nextPlinthCheck = 0f;
            gates = null; seenVersion = -1;
            DropGhost();
            GameObject root = WalkRuntime.Find("Planes");
            if (root == null) return;
            for (int i = 0; i < root.transform.childCount; i++)
            {
                Transform stand = root.transform.GetChild(i);
                if (!stand.name.StartsWith("Plane Stand ", StringComparison.Ordinal)) continue;
                Transform model = stand.Find("Model");
                if (model == null || !int.TryParse(stand.name.Substring(12), NumberStyles.Integer, CultureInfo.InvariantCulture, out int k)) continue;
                var p = new Plane { k = k, model = model, prop = model.Find("Propeller"), col = model.GetComponent<MeshCollider>() };
                p.home = model.position; p.homeYaw = model.eulerAngles.y;
                p.pos = p.home; p.yaw = p.homeYaw;
                planes.Add(p);
            }
            planes.Sort((a, b) => a.k.CompareTo(b.k));
            gates = WalkRuntime.Find("Airport Gates");
            found = planes.Count > 0;
            if (found) Plugin.L.LogInfo("Winter Walk: planes: " + planes.Count + " at the airfield");
        }

        static void Seats(Plane p)
        {
            if (p.model == null || (p.front != null && p.back != null)) return;
            Transform front = p.model.Find("Seat Front"), back = p.model.Find("Seat Back");
            if (front != null)
            {
                p.frontSeat = front.GetComponent<BigPuzzleSDK.PuzzleSeat>();
                p.front = front.GetComponentInChildren<PlayerPose>(true);
            }
            if (back != null) p.back = back.GetComponentInChildren<PlayerPose>(true);
        }

        static bool Occupied(PlayerPose pose) { try { return pose != null && pose.occupant != null; } catch (Exception) { return false; } }

        static void FindActions()
        {
            jumpAction = -1; forwardAction = -1;
            try
            {
                // (the action list is an IL2CPP collection that does not walk from here: ask for each id instead)
                for (int id = 0; id < 256; id++)
                {
                    Rewired.InputAction a = Rewired.ReInput.mapping.GetAction(id);
                    if (a == null || a.name == null) continue;
                    string n = a.name.ToLowerInvariant().Replace(" ", "");
                    if (jumpAction < 0 && n.Contains("jump")) jumpAction = a.id;
                    if (forwardAction < 0 && !n.StartsWith("ui") && (n == "movey" || n == "movevertical" || n == "vertical" || n.Contains("forward"))) forwardAction = a.id;      // (the game's is "moveY"; "UIVertical" is the menus')
                }
            }
            catch (Exception) { }
            Plugin.L.LogInfo("Winter Walk: planes read the throttle from " + (forwardAction >= 0 ? "Rewired action " + forwardAction : "W and S"));
        }

        float Forward() => TestThrottle != 0f ? TestThrottle : Stick();

        // the move stick, forward 1 to back -1 (the skis' poling reads it too)
        internal static float Stick()
        {
            if (jumpAction == -2) FindActions();
            try
            {
                if (forwardAction >= 0) { Rewired.Player p = Rewired.ReInput.players.GetPlayer(0); if (p != null) return p.GetAxis(forwardAction); }
            }
            catch (Exception) { forwardAction = -1; }
            try { return (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f); } catch (Exception) { return 0f; }
        }

        bool AirportOpen()
        {
            if (Time.unscaledTime < nextPlinthCheck) return towerComplete;
            nextPlinthCheck = Time.unscaledTime + 1f;
            plinths.RemoveAll(p => p == null);
            if (plinths.Count < 5)
            {
                plinths.Clear();
                for (int i = 1; i <= 5; i++)
                {
                    GameObject p = WalkRuntime.Find("Airport Plinth " + i);
                    BigPuzzleSDK.PuzzleGourdPlinth plinth = p != null ? p.GetComponent<BigPuzzleSDK.PuzzleGourdPlinth>() : null;
                    if (plinth != null) plinths.Add(plinth);
                }
            }
            int filled = 0;
            foreach (BigPuzzleSDK.PuzzleGourdPlinth plinth in plinths) if (Towers.Filled(plinth)) filled++;
            towerComplete = plinths.Count == 5 && filled == 5;
            return towerComplete;
        }

        // ---- PlaneControl ----
        static bool Control()
        {
            if (reportM != null) return presentP == null || (bool)presentP.GetValue(null);
            foreach (Assembly asm in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type t = asm.GetType("PlaneControl");
                if (t == null) continue;
                reportM = t.GetMethod("Report"); publishM = t.GetMethod("Publish");
                posesF = t.GetField("Poses"); versionF = t.GetField("PosesVersion"); inboxF = t.GetField("Inbox");
                presentP = t.GetProperty("Present");
                return reportM != null && (presentP == null || (bool)presentP.GetValue(null));
            }
            return false;
        }

        static string Pose(int k, Vector3 p, float yaw, float pitch, float bank, float speed, Vector3 velocity) =>
            FormattableString.Invariant($"{k} {p.x:0.00} {p.y:0.00} {p.z:0.00} {Mathf.Repeat(yaw, 360f):0.0} {pitch:0.0} {bank:0.0} {speed:0.0} {velocity.x:0.0} {velocity.y:0.0} {velocity.z:0.0}");

        static bool Parse(string s, out int k, out Vector3 p, out float yaw, out float pitch, out float bank, out float speed, out Vector3 velocity)
        {
            k = 0; p = velocity = Vector3.zero; yaw = pitch = bank = speed = 0f;
            string[] f = s.Trim().Split(' ');
            if (f.Length != 11 || !int.TryParse(f[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out k)) return false;
            float[] v = new float[10];
            for (int i = 0; i < v.Length; i++) if (!float.TryParse(f[i + 1], NumberStyles.Float, CultureInfo.InvariantCulture, out v[i]) || !float.IsFinite(v[i])) return false;
            p = new Vector3(v[0], v[1], v[2]); yaw = v[3]; pitch = v[4]; bank = v[5]; speed = v[6];
            velocity = new Vector3(v[7], v[8], v[9]);
            return true;
        }

        Plane ByNumber(int k) { foreach (Plane p in planes) if (p.k == k) return p; return null; }

        static void Hear(Plane p, Vector3 pos, float yaw, float pitch, float bank, float speed, Vector3 velocity, float now)
        {
            p.tPos = pos; p.tYaw = yaw; p.tPitch = pitch; p.tBank = bank; p.tSpeed = speed; p.tVelocity = velocity; p.tAt = now;
        }

        // ---- the ground under a plane, and what stands in its way ----
        static bool Ours(RaycastHit hit, Transform model)
        {
            Collider c = hit.collider;
            if (c == null || c.isTrigger) return true;
            if (hit.rigidbody != null) return true;            // players, carried things
            if (c.transform.IsChildOf(model)) return true;
            return c.name == "FloatFloorCollider";             // the swimmers' floor: the sea, not ground
        }

        // how far the wheels are above what is under them (negative: below it); 99 when nothing is within 60 m
        static float Gap(Vector3 wheels, Transform model)
        {
            float gap = 99f;
            foreach (RaycastHit hit in Physics.RaycastAll(wheels + Vector3.up * 1.5f, Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore))
                if (!Ours(hit, model)) gap = Mathf.Min(gap, hit.distance - 1.5f);
            return gap;
        }

        // whether moving by 'step' runs the nose (or, in the air, a wingtip) into something
        static bool Blocked(Plane p, Vector3 step, bool onGround)
        {
            float len = step.magnitude;
            if (len < 1e-4f) return false;
            Vector3 dir = step / len;
            Quaternion q = Quaternion.Euler(-p.pitch, p.yaw, p.bank);
            Vector3 fwd = q * Vector3.forward, right = q * Vector3.right, up = q * Vector3.up;
            var from = new List<Vector3> { p.pos + fwd * 3.2f + up * 1.0f };
            if (!onGround) { from.Add(p.pos + right * 5.3f + up * 0.75f - fwd * 0.4f); from.Add(p.pos - right * 5.3f + up * 0.75f - fwd * 0.4f); }
            foreach (Vector3 o in from)
                foreach (RaycastHit hit in Physics.RaycastAll(o, dir, len + 0.6f, ~0, QueryTriggerInteraction.Ignore))
                    if (!Ours(hit, p.model)) return true;
            return false;
        }

        // ---- the plane this PC's player flies ----
        void Fly(Plane p, float dt)
        {
            Vector3 before = p.pos;
            float gap = Gap(p.pos, p.model);
            bool onGround = gap < 0.35f;
            float throttle = Forward();
            Camera cam = Camera.main;
            float offset = 0f, wantPitch = 0f;
            if (cam != null)
            {
                Vector3 look = cam.transform.forward;
                offset = Mathf.DeltaAngle(p.yaw, Mathf.Atan2(look.x, look.z) * Mathf.Rad2Deg);
                wantPitch = Mathf.Asin(Mathf.Clamp(look.y, -1f, 1f)) * Mathf.Rad2Deg * 1.3f + 6f;      // the view looks a little down on the nose
            }
            // while the pilot talks on the radio before them, the plane holds its course: they steer by looking, and the
            // radio sits on the nose below the view (Radios)
            if (Radios.Talking(p.model, "Front")) { offset = 0f; wantPitch = p.pitch; }
            if (!float.IsNaN(TestYaw)) offset = Mathf.DeltaAngle(p.yaw, TestYaw);
            if (!float.IsNaN(TestPitch)) wantPitch = TestPitch;
            wantPitch = Mathf.Clamp(wantPitch, -MaxPitch, MaxPitch);
            // on the ground the stick sets the speed (a little forward taxis slowly: an all-or-nothing throttle ran the
            // test plane off the strip's far edge before it could turn onto it); in the air forward is full power, back
            // slow flight, neither a cruise
            float target = onGround ? (throttle > 0.1f ? TopSpeed * Mathf.Clamp01(throttle) : 0f)
                                    : (throttle > 0.3f ? TopSpeed : throttle < -0.3f ? SlowFlight : Cruise);
            p.speed = Mathf.MoveTowards(p.speed, target, (target > p.speed ? Accel : Brake) * dt);
            float rate = Mathf.Clamp(offset * TurnPerDegree, -TurnRate, TurnRate);
            if (onGround) rate *= 0.6f * Mathf.Clamp01(p.speed / 6f);
            p.yaw += rate * dt;
            p.bank = Mathf.Lerp(p.bank, onGround ? 0f : Mathf.Clamp(-rate * 0.7f, -40f, 40f), dt * 3f);
            if (onGround && (p.speed < Takeoff || wantPitch < 4f)) wantPitch = 0f;
            p.pitch = Mathf.MoveTowards(p.pitch, wantPitch, PitchRate * dt);
            Vector3 v = Quaternion.Euler(-p.pitch, p.yaw, 0f) * Vector3.forward * p.speed;
            if (onGround && p.pitch <= 0.5f) v.y = Mathf.Clamp(-gap * 6f, -3f, 3f);      // on its wheels
            else if (p.speed < Stall) v.y -= (Stall - p.speed) * 0.8f;                     // too slow to fly: sinking
            // low with the throttle let go and the nose not up, it settles onto its wheels (2026-12-16: a pilot who levelled off a metre up
            // glided on for ever, off the end of the ice island's shorter runway)
            if (!onGround && gap < SettleUnder && throttle < 0.1f && p.pitch < 3f) v.y = Mathf.Min(v.y, -SettleAt);
            if (Blocked(p, v * dt, onGround))
            {
                if (p.speed > 8f) { Last = "plane " + p.k + " struck something at " + F(p.speed, "0") + " m/s"; Diag.Event("planes: " + Last); }
                p.speed = 0f;
                v = onGround ? Vector3.zero : Vector3.down * (Stall * 0.8f);
            }
            p.pos += v * dt;
            p.onGround = onGround;
            Float(p, dt);
            p.velocity = dt > 0f ? (p.pos - before) / dt : Vector3.zero;
            Speed = p.speed;
            State = "flying plane " + p.k + ": " + (onGround ? "on the ground" : F(gap, "0") + " m up") + " at " + F(p.speed, "0") + " m/s, heading " + F(Mathf.Repeat(p.yaw, 360f), "0");
        }

        // the sea: a plane that comes down in it floats where it is, slowing to a stop (riders jump out and swim)
        static void Float(Plane p, float dt)
        {
            if (p.pos.y >= 0.15f) return;
            p.pos.y = 0.15f;
            p.speed = Mathf.Max(0f, p.speed - 12f * dt);
            p.pitch = Mathf.MoveTowards(p.pitch, 0f, 40f * dt);
            p.onGround = true;
        }

        // ---- the host: a plane nobody here flies ----
        void HostPlane(Plane p, float dt, float now, List<Vector3> players)
        {
            bool occupied = Occupied(p.front);
            bool reported = occupied && now - p.reportedAt < 1.0f;
            if (reported) { Follow(p, dt, now); p.restSince = -1f; p.atHome = false; return; }
            p.velocity = Vector3.zero;
            bool seated = occupied || Occupied(p.back);
            if (occupied) { p.restSince = -1f; return; }      // a pilot whose PC has not been heard from yet: hold
            if (p.reportedAt > 0f)
            {
                p.reportedAt = -10f;
                p.onGround = Gap(p.pos, p.model) < 0.35f;
            }
            if (p.atHome) return;
            // nobody flies it: bring it down, slowing, and let it stand
            if (!p.onGround || p.speed > 0.05f)
            {
                Vector3 before = p.pos;
                float gap = Gap(p.pos, p.model);
                p.onGround = gap < 0.35f;
                if (p.onGround) { p.speed = Mathf.MoveTowards(p.speed, 0f, Brake * dt); p.pitch = Mathf.MoveTowards(p.pitch, 0f, 30f * dt); p.bank = Mathf.MoveTowards(p.bank, 0f, 30f * dt); }
                else { p.speed = Mathf.MoveTowards(p.speed, SlowFlight, Brake * dt); p.pitch = Mathf.MoveTowards(p.pitch, -8f, 15f * dt); p.bank = Mathf.MoveTowards(p.bank, 0f, 20f * dt); }
                Vector3 v = Quaternion.Euler(0f, p.yaw, 0f) * Vector3.forward * p.speed;
                v.y = p.onGround ? Mathf.Clamp(-gap * 6f, -3f, 3f) : -5f;
                if (Blocked(p, v * dt, p.onGround)) { p.speed = 0f; v.x = v.z = 0f; }
                p.pos += v * dt;
                Float(p, dt);
                p.velocity = dt > 0f ? (p.pos - before) / dt : Vector3.zero;
                p.restSince = -1f;
                return;
            }
            // standing away from its stand: back to it once nobody has been near for a while
            float nearest = float.MaxValue;
            foreach (Vector3 q in players) nearest = Mathf.Min(nearest, (q - p.pos).magnitude);
            // (on the ice island it is the way down for everybody up there, however far off their puzzle is)
            bool waited = false;
            if (p.pos.y > 450f) foreach (Vector3 q in players) if (q.y > 450f && new Vector2(q.x - p.pos.x, q.z - p.pos.z).sqrMagnitude < 300f * 300f) waited = true;
            if (seated || waited || nearest < NobodyWithin) { p.restSince = -1f; return; }
            if (p.restSince < 0f) p.restSince = now;
            if (now - p.restSince < RestSeconds) return;
            p.pos = p.home; p.yaw = p.homeYaw; p.pitch = p.bank = p.speed = 0f; p.atHome = true; p.onGround = true; p.restSince = -1f;
            Last = "plane " + p.k + " back on its stand (it stood " + F(RestSeconds, "0") + " s with nobody near)";
            Diag.Event("planes: " + Last);
        }

        // ---- every other PC: towards the pose last heard, carried on at its speed meanwhile ----
        static void Follow(Plane p, float dt, float now)
        {
            if (p.tAt < 0f) return;
            float ahead = Mathf.Min(now - p.tAt, 0.4f);
            Vector3 target = p.tPos + p.tVelocity * ahead;
            if ((target - p.pos).sqrMagnitude > 30f * 30f) { p.pos = target; p.yaw = p.tYaw; p.pitch = p.tPitch; p.bank = p.tBank; }
            // (plain arithmetic: engine methods the game never calls may be stripped from it)
            float k = 1f - (float)Math.Exp(-12.0 * dt);
            p.pos = p.pos + (target - p.pos) * k;
            p.yaw += Mathf.DeltaAngle(p.yaw, p.tYaw) * k;
            p.pitch += Mathf.DeltaAngle(p.pitch, p.tPitch) * k;
            p.bank += Mathf.DeltaAngle(p.bank, p.tBank) * k;
            p.speed = p.tSpeed;
            p.atHome = (p.pos - p.home).sqrMagnitude < 0.05f && p.speed < 0.05f;
        }

        static void Apply(Plane p, float dt)
        {
            p.model.position = p.pos;
            p.model.rotation = Quaternion.Euler(-p.pitch, p.yaw, p.bank);
            float turning = p.speed > 0.5f || p.tSpeed > 0.5f ? 300f + p.speed * 40f : 0f;
            p.spin = (p.spin + turning * dt) % 360f;
            if (p.prop != null) p.prop.localRotation = Quaternion.Euler(0f, 0f, p.spin);
            // solid only while it stands still (a collider moved every frame shoves whoever stands near it)
            bool still = p.speed < 0.3f && Mathf.Abs(p.pitch) < 1f;
            if (p.col != null && p.col.enabled != still) p.col.enabled = still;
        }

        // sits this PC's player in a free seat of the nearest plane, by the game's own command (what a click sends)
        void TestSit(PlayerCharacter pc, bool front)
        {
            Plane best = null; float bestD = 60f;
            foreach (Plane p in planes) { float d = (p.pos - pc.transform.position).magnitude; if (d < bestD) { bestD = d; best = p; } }
            if (best == null) { Last = "test: no plane within 60 m"; return; }
            Seats(best);
            PlayerPose pose = front ? best.front : best.back;
            if (pose == null || Occupied(pose)) { Last = "test: that seat is not free"; return; }
            if (!EnterPose(pc, pose, out string why)) { Last = "test: " + why; return; }
            Last = "test: sat in plane " + best.k + "'s " + (front ? "front" : "back") + " seat";
        }

        // sits this PC's player in a seat (its PlayerPose), wherever they are, by the game's own command (what a click sends);
        // the dinosaurs' saddles use it too (DinoDriver.Ride.cs)
        internal static bool EnterPose(PlayerCharacter pc, PlayerPose pose, out string why)
        {
            why = "";
            PlayerNetworking net = pc != null ? pc.playerNetworking : null;
            if (net == null || pose == null) { why = "no player or seat"; return false; }
            if (enterPose == null)
                foreach (MethodInfo m in typeof(PlayerNetworking).GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance))
                    if (m.Name == "CmdEnterPose" && m.GetParameters().Length == 2) { enterPose = m; break; }
            if (enterPose == null) { why = "the game has no CmdEnterPose"; return false; }
            int action = 1;
            try { action = net.poseReference.actionNumber + 1; } catch (Exception) { }
            try { enterPose.Invoke(net, new object[] { pose.shellReference, action }); }
            catch (Exception e) { why = (e.InnerException ?? e).Message; return false; }
            return true;
        }

        // ---- the test copy ----
        void DropGhost() { if (ghost != null) { try { Destroy(ghost); } catch (Exception) { } } ghost = null; ghostProp = null; ghostOf = 0; }

        void Ghost(float dt, float now)
        {
            if (TestGhost <= 0 || !IsHost) { if (ghost != null) DropGhost(); return; }
            Plane src = ByNumber(TestGhost);
            if (src == null) return;
            if (ghost == null || ghostOf != TestGhost)
            {
                DropGhost();
                ghost = new GameObject("Plane Ghost " + TestGhost);
                ghost.AddComponent<MeshFilter>().sharedMesh = src.model.GetComponent<MeshFilter>().sharedMesh;
                ghost.AddComponent<MeshRenderer>().sharedMaterial = src.model.GetComponent<MeshRenderer>().sharedMaterial;
                if (src.prop != null)
                {
                    var gp = new GameObject("Propeller");
                    gp.transform.SetParent(ghost.transform, false);
                    gp.transform.localPosition = src.prop.localPosition;
                    gp.AddComponent<MeshFilter>().sharedMesh = src.prop.GetComponent<MeshFilter>().sharedMesh;
                    gp.AddComponent<MeshRenderer>().sharedMaterial = src.prop.GetComponent<MeshRenderer>().sharedMaterial;
                    ghostProp = gp.transform;
                }
                ghostOf = TestGhost;
                ghostState = new Plane { k = -1, model = ghost.transform, pos = src.pos, yaw = src.yaw };
            }
            // moved only from the published text, as another PC moves its copy
            Follow(ghostState, dt, now);
            Quaternion q = Quaternion.Euler(-ghostState.pitch, ghostState.yaw, ghostState.bank);
            ghost.transform.position = ghostState.pos + Quaternion.Euler(0f, ghostState.yaw, 0f) * Vector3.right * 14f;
            ghost.transform.rotation = q;
            ghostState.spin = (ghostState.spin + (ghostState.speed > 0.5f ? 300f + ghostState.speed * 40f : 0f) * dt) % 360f;
            if (ghostProp != null) ghostProp.localRotation = Quaternion.Euler(0f, 0f, ghostState.spin);
        }
        Plane ghostState;

        void ReadTable(float now, bool host)
        {
            if (versionF == null || posesF == null) return;
            int version = (int)versionF.GetValue(null);
            if (version == seenVersion) return;
            seenVersion = version;
            string text = posesF.GetValue(null) as string;
            if (string.IsNullOrEmpty(text)) return;
            foreach (string entry in text.Split(';'))
            {
                if (!Parse(entry, out int k, out Vector3 pos, out float yaw, out float pitch, out float bank, out float speed, out Vector3 velocity)) continue;
                if (ghostState != null && k == ghostOf) Hear(ghostState, pos, yaw, pitch, bank, speed, velocity, now);
                if (host) continue;      // (the host's own table)
                Plane p = ByNumber(k);
                if (p != null) Hear(p, pos, yaw, pitch, bank, speed, velocity, now);
            }
        }

        void Update()
        {
            using var diag = Diag.Time("plane");
            try
            {
                float now = Time.unscaledTime;
                Mirror.NetworkIdentity me = Mirror.NetworkClient.localPlayer;
                if (me == null) { State = "no player"; Flying = Piloting = false; return; }
                if (generation != WalkRuntime.Generation)
                {
                    generation = WalkRuntime.Generation;
                    planes.Clear();
                    found = Flying = Piloting = false;
                    PilotedModel = null;
                    nextLook = 0;
                }
                if (found && now >= nextAlive)
                {
                    nextAlive = now + 1f;
                    if (planes.Count == 0 || planes[0].model == null) { found = false; Open = false; }
                }
                if (!found)
                {
                    Flying = Piloting = false;
                    if (now < nextLook || !Setup.Turn()) return;
                    nextLook = now + 3f;
                    Find();
                    if (!found) { State = "no planes in the loaded packs"; return; }
                }
                if (jumpAction == -2) FindActions();
                Open = ForceOpen || Unlocks.Planes;      // (the airport tower complete: Unlocks.cs; the hangar and every plane)
                if (gates != null && gates.activeSelf == Open) gates.SetActive(!Open);
                if (Open != seatsOpen || now >= nextSeatCheck)
                {
                    // the planes' seats cannot be clicked until the airport tower is complete, the two on the apron too
                    nextSeatCheck = now + 2f; seatsOpen = Open;
                    foreach (Plane p in planes)
                        foreach (string seatName in new[] { "Seat Front", "Seat Back" })
                        {
                            Transform seat = p.model != null ? p.model.Find(seatName) : null;
                            Transform click = seat != null ? seat.Find("trigger") : null;
                            Collider box = click != null ? click.GetComponent<Collider>() : null;
                            if (box != null && box.enabled != Open) box.enabled = Open;
                        }
                }
                bool control = Control(), host = IsHost;
                PlayerCharacter pc = me.GetComponent<PlayerCharacter>();
                PlayerPose sitting = null;
                try { sitting = pc != null && pc.poser != null ? pc.poser.currentPose : null; } catch (Exception) { }
                Plane mine = null; bool pilot = false;
                foreach (Plane p in planes)
                {
                    Seats(p);
                    if (sitting == null) continue;
                    if (p.front != null && p.front.Pointer == sitting.Pointer) { mine = p; pilot = true; }
                    else if (p.back != null && p.back.Pointer == sitting.Pointer) mine = p;
                }
                if (!Open && !ForceOpen) pilot = false;      // (locked: nothing flies)
                Flying = mine != null; Piloting = pilot; PilotedModel = pilot ? mine.model : null;
                if (pc != null && (TestBoard || TestBack)) { bool front = TestBoard; TestBoard = TestBack = false; TestSit(pc, front); }
                if (control) ReadTable(now, host);
                if (host && control && inboxF != null)
                {
                    var inbox = inboxF.GetValue(null) as List<(BigPuzzleSDK.PuzzleSeat seat, string pose)>;
                    if (inbox != null && inbox.Count > 0)
                    {
                        foreach (var (seat, pose) in inbox)
                            if (Parse(pose, out int k, out Vector3 pos, out float yaw, out float pitch, out float bank, out float speed, out Vector3 velocity))
                            {
                                Plane p = ByNumber(k);
                                // The host can be in the back seat of a plane flown by a guest.
                                if (p == null || p.frontSeat == null || seat != p.frontSeat || (pilot && p == mine)) continue;
                                Hear(p, pos, yaw, pitch, bank, speed, velocity, now);
                                p.reportedAt = now;
                            }
                        inbox.Clear();
                    }
                }
                var players = new List<Vector3>();
                if (host)
                {
                    var all = PlayerCharacter.allPlayerCharacters;
                    if (all != null) for (int i = 0; i < all.Count; i++) { PlayerCharacter c = all[i]; if (c != null) players.Add(c.transform.position); }
                }
                float dt = Mathf.Min(Time.deltaTime, 0.05f);
                foreach (Plane p in planes)
                {
                    if (p.model == null) continue;
                    if (pilot && p == mine)
                    {
                        Fly(p, dt);
                        p.atHome = false;
                        p.reportedAt = -10f;
                        if (!host && control && now >= p.sentAt + 0.1f)
                        {
                            p.sentAt = now;
                            reportM.Invoke(null, new object[] { Pose(p.k, p.pos, p.yaw, p.pitch, p.bank, p.speed, p.velocity) });
                        }
                    }
                    else if (host) HostPlane(p, dt, now, players);
                    else Follow(p, dt, now);
                    Apply(p, dt);
                }
                if (host && control && now >= nextPublish)
                {
                    nextPublish = now + 0.1f;
                    var parts = new List<string>();
                    foreach (Plane p in planes)
                    {
                        bool heard = now - p.reportedAt < 1.0f && Occupied(p.front);
                        parts.Add(heard ? Pose(p.k, p.tPos, p.tYaw, p.tPitch, p.tBank, p.tSpeed, p.tVelocity)
                                        : Pose(p.k, p.pos, p.yaw, p.pitch, p.bank, p.speed, p.velocity));
                    }
                    publishM.Invoke(null, new object[] { string.Join(";", parts) });
                }
                Ghost(dt, now);
                if (mine == null)
                {
                    Speed = 0f;
                    int away = 0; foreach (Plane p in planes) if (!p.atHome) away++;
                    State = (Open ? "hangar open" : "hangar shut") + (ForceOpen ? " (forced open for testing)" : "") + "; " + planes.Count + " planes, " + away + " away from their stands" + (control ? "" : "; no PlaneControl (poses not shared)");
                }
                else if (!pilot) { Speed = mine.speed; State = "riding in plane " + mine.k + "'s back seat at " + F(mine.speed, "0") + " m/s"; }
            }
            catch (Exception e)
            {
                if (State.StartsWith("stopped")) return;
                State = "stopped: " + e.GetType().Name + ": " + e.Message;
                Plugin.L.LogWarning("Winter Walk: planes stopped: " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace);
            }
        }
    }
}
