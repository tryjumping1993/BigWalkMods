// Winter Walk: worn gear fitted to the body that wears it (2026-12-16; the user, of the trailer: "objects were not placed on
// the players body correctly (jetpack looks like its floating in space)").
//
// Friends saw it so in the game too. The jetpack hung from "localBottom_mesh", the copy of a player's bottom that the game
// draws for their own eyes only, which stands 0.37 m behind the real one. The skis were two planks under the player's middle,
// the feet beside them where the game's walk had put them, and a skier's hands held out nothing at all (skis are worn by
// holding them). Now, for every player this PC draws, this one included:
//   - the jetpack's pack lies against the backs of the body's two balls, wherever the pose has them, its shoulder loops round the
//     upper and its belt round the lower (ItemModels.cs draws them to fit);
//   - skis and a board lie on the snow under their wearer along the way they run, and the feet stand in the boots: the game
//     sets every foot on the ground itself each frame (PlayerFeet.UpdateForFoot, which SnowSteps.cs follows), and for a wearer
//     the foot is then put into its boot, the leg following. Seated (a lift chair), the skis hang from the feet instead;
//   - a skier holds a pole in each hand, its tip on the snow when slow, swept back when fast;
//   - as others see them, riders lean into their turns and bend their knees. Their own view is left alone.
// And whoever rides a dinosaur has their feet against its flanks (Straddle; the pack marks the places).
// Since 2026-12-21 a burning jetpack's exhaust throws light (FireLights: a warm pool under a flier at night) and, within
// BlastReach of the island's snow, blows powder out from under them (Exhaust); and the fire's own tick (FireDriver.Late)
// runs from GearLate, after this, so that it is last in the frame.
//
// SkiDriver and JetpackDriver say what this PC's player wears, OtherGear what everyone else does. Tests: OtherGear.TestSelf
// (this PC's player as others see them: the skis go by movement alone), State, TestRest (prints the rest pose the constants
// below were read from), Off; the numbers are live.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace WinterWalk
{
    // Runs GearFit last of all in the frame. The game sets the hands, the feet and the bend of the limbs in its own LateUpdate
    // (PlayerCharacter's, which walks through arms, feet and the rest), and Unity runs components of one order in the order they
    // were switched on: so this one is switched off and on again whenever a player or some gear is new (Last), which puts it
    // behind them. (Run with Winter Walk's other drivers, it read the hands where the animation had them, 0.17 m beside where
    // they were drawn, and the legs were bent before their feet were in the boots.)
    public class GearLate : MonoBehaviour
    {
        public GearLate(IntPtr ptr) : base(ptr) { }
        static GearLate me;
        void Awake() { me = this; }
        void LateUpdate()
        {
            using (var diag = Diag.Time("gear fit"))
            {
                try { GearFit.Tick(); } catch (Exception e) { WalkRuntime.Warn("gear fit", e); }
            }
            // The fire, after everything that burns has said so this frame (the jetpacks' exhausts just above, the monster,
            // the missiles): its particles fly and are drawn, its lights are set (FireLights.cs's FireDriver, 2026-12-21: it
            // was ticked by the monster's own update, and stopped with it)
            using var fire = Diag.Time("fire");
            try { FireDriver.Late(); } catch (Exception e) { WalkRuntime.Warn("fire", e); }
        }
        internal static void Last() { if (me != null) { me.enabled = false; me.enabled = true; } }
    }

    internal static class GearFit
    {
        public static bool Off, NoFeet, NoPoles, NoLean, TestRest;
        public static float Stance = 0.115f;            // a ski's middle this far from the skier's
        public static float FootBack = 0.063f;          // a foot's middle is this far ahead of its bone (the heel)
        public static float Sole = 0.05f;               // the heel's bone over the snow in a ski's boot (ItemModels.WornSole and a little)
        public static float PackScale = 0.6f, PackFace = 0.052f, PackPress = 0.004f;      // the pack's size, how far its pads stand ahead of its origin (its own units), how deep they press in
        public static float TorsoR = 0.126f, BottomR = 0.225f;      // the body's balls (read in the game)
        public static float Crouch = 0.1f, Pitch = 7f, LeanMost = 32f;      // a rider's stance as others see it: lower, forward, into the turn (degrees at most)
        public static float PoleSide = 0.3f, PoleSweep = 62f;
        public static string State = "", Rest = "";

        // The bones' turns at rest, in the frame of a body that faces +z (read in the game with TestRest, 2026-12-16): the torso's,
        // the bottom's, and a foot's in the frame of its own toe
        public static Quaternion ChestRest = new Quaternion(0.1035f, 0f, 0f, 0.9946f), PelvisRest = new Quaternion(0.0282f, 0f, 0f, 0.9996f),
            FootRestL = new Quaternion(-0.4983f, -0.5019f, 0.5017f, 0.4981f), FootRestR = new Quaternion(-0.4983f, 0.5019f, -0.5017f, 0.4981f);

        // ---- a player's bones ----
        internal sealed class Body
        {
            public PlayerCharacter pc; public Transform kernal, dummy, pelvis, chest, footL, footR, toeL, toeR, handL, handR, kneeL, kneeR;
            public Transform elbowL, elbowR;
            public readonly List<LimbSpline> legs = new List<LimbSpline>(), arms = new List<LimbSpline>();
            public Vector3 dummyAt; public Quaternion dummyTurn; public bool leaning;
            public float looked;
            internal void Bend() { for (int i = 0; i < arms.Count; i++) if (arms[i] != null) arms[i].RefreshShaderMode(); }
        }
        static readonly Dictionary<IntPtr, Body> bodies = new Dictionary<IntPtr, Body>();

        static void Walk(Transform t, Dictionary<string, Transform> found)
        {
            for (int i = 0; i < t.childCount; i++)
            {
                Transform c = t.GetChild(i);
                string n = c.name;
                if (!found.ContainsKey(n)) found[n] = c;
                Walk(c, found);
            }
        }

        internal static Body Of(PlayerCharacter pc)
        {
            if (pc == null) return null;
            IntPtr id = pc.Pointer;
            if (bodies.TryGetValue(id, out Body b) && b.pc != null && b.pelvis != null && b.footL != null) return b;
            if (b != null && Time.unscaledTime - b.looked < 2f) return null;
            b = new Body { pc = pc, looked = Time.unscaledTime };
            bodies[id] = b;
            b.kernal = pc.kernal;
            if (b.kernal == null) return null;
            var found = new Dictionary<string, Transform>();
            Walk(b.kernal, found);
            Transform F(string n) => found.TryGetValue(n, out Transform t) ? t : null;
            b.dummy = F("dummy"); b.pelvis = F("pelvis_bone"); b.chest = F("chest_bone");
            b.footL = F("foot_Target_bone_L"); b.footR = F("foot_Target_bone_R"); b.toeL = F("SH_foot_bone_L_end"); b.toeR = F("SH_foot_bone_R_end");
            b.handL = F("SH_hand_bone_L"); b.handR = F("SH_hand_bone_R"); b.kneeL = F("SH_knee_bone_L"); b.kneeR = F("SH_knee_bone_R");
            try
            {
                PlayerRegistry r = pc.registry;
                if (r != null) { foreach (LimbSpline l in new[] { r.leftLegLimbSpline, r.rightLegLimbSpline, r.localLeftLegLimbSpline, r.localRightLegLimbSpline }) if (l != null) b.legs.Add(l); b.elbowL = r.leftElbow; b.elbowR = r.rightElbow; }
                PlayerArms a = pc.arms;
                if (a != null) foreach (LimbSpline l in new[] { a.leftArmLimbSpline, a.rightArmLimbSpline, a.localLeftArmSpline, a.localRightArmSpline }) if (l != null) b.arms.Add(l);
            }
            catch (Exception) { }
            if (b.dummy != null) { b.dummyAt = b.dummy.localPosition; b.dummyTurn = b.dummy.localRotation; }
            return b.pelvis != null && b.footL != null ? b : null;
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; float m = v.magnitude; return m > 1e-4f ? v / m : Vector3.forward; }
        static Vector3 Unit(Vector3 v, Vector3 other) { float m = v.magnitude; return m > 1e-5f ? v / m : other; }

        // ---- the models (the island's pack: "Gear Models"; The Tree's: "Jetpack Models") ----
        static Transform gear, jet;
        static float nextLook;
        internal static bool Ready => gear != null;
        static void Models()
        {
            if ((gear != null && jet != null) || Time.unscaledTime < nextLook) return;
            nextLook = Time.unscaledTime + 2f;
            if (gear == null) gear = WalkRuntime.PackChild("Gear Models");
            if (jet == null) jet = WalkRuntime.PackChild("Jetpack Models");
        }
        static GameObject Make(Transform store, string name, Transform parent)
        {
            Transform p = store != null ? store.Find(name) : null;
            if (p == null) return null;
            GameObject go = UnityEngine.Object.Instantiate((UnityEngine.Object)p.gameObject, parent).Cast<GameObject>();
            go.name = "Worn " + name;
            go.SetActive(true);
            return go;
        }

        // an item's colour, from its number, as its pack gives them out (three kinds of skis, two of boards: ItemModels)
        internal static int ColourOf(string item, int kind)
        {
            int sp = item != null ? item.LastIndexOf(' ') : -1;
            if (sp < 0 || !int.TryParse(item.Substring(sp + 1), out int n)) return 0;
            return Math.Max(0, n > 100 ? n - 101 : n - 1) % (kind == 2 ? 2 : 3);
        }

        // ---- skis and boards ----
        sealed class Feet
        {
            public IntPtr id; public Body body; public PlayerCharacter pc; public int kind, colour;
            public GameObject left, right, poleL, poleR;      // (a board: left)
            public Transform socketL, socketR;                // the board's bindings
            public Vector3 fwd = Vector3.forward, up = Vector3.up, at;
            public int frame = -1; public bool hung;
            public Vector3 last, vel; public float lastT = -1f, turn, roll, sweep = 12f, lean;
            // told by SkiDriver for this PC's player (others' skis go by how they move)
            public float toldUntil; public Vector3 toldFwd, toldUp; public float toldYaw, toldRoll;
            // where the feet go this frame
            public Vector3 footL, footR, lower; public Quaternion turnL, turnR, over = Quaternion.identity;
            public bool stood;                                // (the game has set the feet this frame, and they are in the boots)
        }
        static readonly List<Feet> feet = new List<Feet>();
        static Feet Wearing(IntPtr pc) { for (int i = 0; i < feet.Count; i++) if (feet[i].id == pc) return feet[i]; return null; }

        static void Drop(Feet f)
        {
            foreach (GameObject go in new[] { f.left, f.right, f.poleL, f.poleR }) if (go != null) UnityEngine.Object.Destroy(go);
            Upright(f.body);
        }

        // What a player has on their feet: 1 skis, 2 a board, 0 nothing
        internal static void SetFeet(PlayerCharacter pc, int kind, int colour)
        {
            if (pc == null) return;
            Feet f = Wearing(pc.Pointer);
            if (Off) kind = 0;
            if (f != null && (kind == 0 || f.kind != kind || f.colour != colour || f.left == null)) { Drop(f); feet.Remove(f); f = null; }
            if (kind == 0 || f != null) return;
            Models();
            Body b = Of(pc);
            if (gear == null || b == null) return;
            f = new Feet { id = pc.Pointer, body = b, pc = pc, kind = kind, colour = colour, fwd = Flat(pc.transform.forward) };
            if (kind == 1)
            {
                f.left = Make(gear, "Worn Ski " + colour, null); f.right = Make(gear, "Worn Ski " + colour, null);
                f.poleL = Make(gear, "Worn Pole", null); f.poleR = Make(gear, "Worn Pole", null);
            }
            else
            {
                f.left = Make(gear, "Worn Board " + colour, null);
                if (f.left != null) { f.socketL = f.left.transform.Find("Foot L"); f.socketR = f.left.transform.Find("Foot R"); }
            }
            if (f.left == null) { State = "the island's pack has no worn gear models (an older one)"; return; }
            feet.Add(f);
            GearLate.Last();
        }

        // SkiDriver, every step: the way this PC's player's skis point, the slope under them, how far they are turned across
        // (braking) and tipped onto their edges
        internal static void Told(PlayerCharacter pc, Vector3 fwd, Vector3 up, float yaw, float roll)
        {
            Feet f = pc != null ? Wearing(pc.Pointer) : null;
            if (f == null) return;
            f.toldUntil = Time.time + 0.15f; f.toldFwd = fwd; f.toldUp = up; f.toldYaw = yaw; f.toldRoll = roll;
        }

        const int Skip = ~((1 << 11) | (1 << 15) | (1 << 13) | (1 << 20) | (1 << 21) | (1 << 23) | (1 << 24) | (1 << 8));      // (players, their parts, carried things)

        static bool Posed(PlayerCharacter pc) { try { return pc.poser != null && pc.poser.currentPose != null; } catch (Exception) { return false; } }

        // Where the gear is this frame, worked out once: by the feet's own hook or by LateUpdate, whichever comes first
        static void Place(Feet f)
        {
            if (f.frame == Time.frameCount) return;
            f.frame = Time.frameCount;
            Body b = f.body;
            if (f.pc == null || b == null || b.pelvis == null || f.left == null) return;
            float now = Time.time, dt = Mathf.Min(Time.deltaTime, 0.1f);
            Vector3 p = f.pc.transform.position;
            // how they move (smoothed: other players' places arrive in steps)
            if (f.lastT >= 0f && now > f.lastT)
            {
                float gap = now - f.lastT;
                Vector3 v = (p - f.last) / gap;
                if (v.sqrMagnitude > 60f * 60f) v = Vector3.zero;      // (set down somewhere else)
                f.vel += (v - f.vel) * Mathf.Min(1f, gap / 0.12f);
            }
            f.last = p; f.lastT = now;
            f.hung = Posed(f.pc);
            if (f.hung)
            {
                // seated: the skis hang from the feet, the way the seat faces
                Quaternion q = b.kernal.rotation;
                f.fwd = q * Vector3.forward; f.up = q * Vector3.up;
                if (f.kind == 1)
                {
                    Put(f.left, b.footL.position - f.up * 0.005f, q); Put(f.right, b.footR.position - f.up * 0.005f, q);
                }
                else Put(f.left, (b.footL.position + b.footR.position) * 0.5f - f.up * Sole, q * Quaternion.AngleAxis(70f, Vector3.up));
                return;
            }
            // the snow under them
            bool ground = Physics.Raycast(p + Vector3.up * 0.4f, Vector3.down, out RaycastHit hit, 1.9f, Skip, QueryTriggerInteraction.Ignore);
            bool told = now < f.toldUntil && !OtherGear.TestSelf;
            float yaw = 0f, roll = 0f;
            Vector3 fwd, up;
            if (told) { fwd = f.toldFwd; up = f.toldUp; yaw = f.toldYaw; roll = f.toldRoll; }
            else
            {
                up = ground && hit.normal.y > 0.4f ? hit.normal : f.up;
                float flat = (float)Math.Sqrt(f.vel.x * f.vel.x + f.vel.z * f.vel.z);
                fwd = flat > 1f ? f.vel : Flat(f.pc.transform.forward);
            }
            bool low = ground && p.y - hit.point.y < 1.0f;
            f.up = Unit(Vector3.Slerp(f.up, up, 1f - (float)Math.Exp(-dt / (low ? 0.05f : 0.3f))), Vector3.up);
            Vector3 was = f.fwd;
            fwd = Vector3.ProjectOnPlane(fwd, f.up);
            f.fwd = Unit(Vector3.ProjectOnPlane(told ? fwd : Vector3.Slerp(f.fwd, Unit(fwd, f.fwd), 1f - (float)Math.Exp(-dt / 0.08f)), f.up), Flat(f.pc.transform.forward));
            // how fast they turn, for the skis' edges and the rider's lean
            float turned = dt > 0f ? Vector3.SignedAngle(was, f.fwd, f.up) * Mathf.Deg2Rad / dt : 0f;
            if (Math.Abs(turned) > 6f) turned = 0f;
            f.turn += (turned - f.turn) * Mathf.Min(1f, dt / 0.15f);
            float speed = f.vel.magnitude, side = f.turn * speed / 9.81f;      // the sideways pull (g), over to the right positive
            if (!told) roll = Mathf.Clamp(side * 26f, -24f, 24f);
            f.roll += (roll - f.roll) * Mathf.Min(1f, dt / 0.08f);
            f.at = low ? hit.point : p - Vector3.up * 0.75f;
            Quaternion run = Quaternion.LookRotation(f.fwd, f.up) * Quaternion.AngleAxis(yaw, Vector3.up);
            Quaternion edge = run * Quaternion.AngleAxis(-f.roll, Vector3.forward);
            if (f.kind == 1)
            {
                // each ski tips about its own middle, the outer foot a little ahead in no case: a pair, side by side
                f.footL = f.at + run * new Vector3(-Stance, Sole, -FootBack); f.footR = f.at + run * new Vector3(Stance, Sole, -FootBack);
                float dig = Math.Abs((float)Math.Sin(f.roll * Mathf.Deg2Rad)) * 0.04f;      // (tipped, its edge rather than its sole is on the snow)
                f.footL += f.up * dig; f.footR += f.up * dig;
                f.turnL = f.turnR = edge;
                Put(f.left, f.footL, edge); Put(f.right, f.footR, edge);
            }
            else
            {
                float dig = Math.Abs((float)Math.Sin(f.roll * Mathf.Deg2Rad)) * 0.13f;
                Put(f.left, f.at + f.up * (0.012f + dig), edge);
                if (f.socketL != null && f.socketR != null)
                {
                    f.footL = f.socketL.position; f.turnL = f.socketL.rotation;
                    f.footR = f.socketR.position; f.turnR = f.socketR.rotation;
                }
            }
            Lean(f, side, speed, dt);
        }

        static void Put(GameObject go, Vector3 at, Quaternion turn) { if (go != null) { go.transform.position = at; go.transform.rotation = turn; } }

        // ---- the rider's stance, as others see it (their own camera is not on these bones, but their hands are) ----
        static void Lean(Feet f, float side, float speed, float dt)
        {
            Body b = f.body;
            bool want = !NoLean && b.dummy != null && b.kernal != null && (!f.pc.isLocalPlayer || SnowCoat.TestSelf);
            if (!want) { Upright(b); return; }
            float lean = Mathf.Clamp((float)Math.Atan(side) * Mathf.Rad2Deg * 0.8f, -LeanMost, LeanMost);
            f.lean += (lean - f.lean) * Mathf.Min(1f, dt / 0.18f);
            float stance = Mathf.Clamp01(speed / 5f);
            Quaternion over = Quaternion.AngleAxis(-f.lean, f.fwd) * Quaternion.AngleAxis(Pitch * stance, Vector3.Cross(f.up, f.fwd));
            Vector3 at = b.kernal.TransformPoint(b.dummyAt); Quaternion turn = b.kernal.rotation * b.dummyTurn;
            f.over = over; f.lower = f.up * (Crouch * stance);
            b.dummy.position = f.at + over * (at - f.at) - f.lower;
            b.dummy.rotation = over * turn;
            b.leaning = true;
        }

        // The hands of a rider who leans: the game has put them on the thing held (the skis, which are not drawn), and that does
        // not lean: so they are leaned here with the body, the elbows set between, and the arms bent anew
        static void Arms(Feet f)
        {
            Body b = f.body;
            if (!b.leaning || f.hung || b.handL == null || b.handR == null || b.chest == null) return;
            bool holds = false;
            try { holds = f.pc.hands != null && f.pc.hands.heldProp != null; } catch (Exception) { }
            if (holds)
            {
                Vector3 right = Vector3.Cross(f.up, f.fwd), chest = b.chest.position;
                for (int s = -1; s <= 1; s += 2)
                {
                    Transform hand = s < 0 ? b.handL : b.handR, elbow = s < 0 ? b.elbowL : b.elbowR;
                    Vector3 to = f.at + f.over * (hand.position - f.at) - f.lower;
                    hand.position = to;
                    if (elbow != null) elbow.position = Vector3.Lerp(chest, to, 0.5f) + right * (s * 0.1f) - f.up * 0.07f;
                }
            }
            b.Bend();
        }
        static void Upright(Body b)
        {
            if (b == null || !b.leaning || b.dummy == null) return;
            b.dummy.localPosition = b.dummyAt; b.dummy.localRotation = b.dummyTurn; b.leaning = false;
        }

        // ---- the feet: after the game has set one on the ground (SnowSteps' hook on PlayerFeet.UpdateForFoot). True: it stands in
        // a boot, so it presses no print ----
        static readonly Dictionary<IntPtr, IntPtr> owners = new Dictionary<IntPtr, IntPtr>();
        internal static bool Foot(PlayerFeet owner, Transform foot)
        {
            if (feet.Count == 0 || NoFeet) return false;
            IntPtr key = owner.Pointer;
            if (!owners.TryGetValue(key, out IntPtr who)) { PlayerCharacter pc = owner.playerCharacter; who = pc != null ? pc.Pointer : IntPtr.Zero; owners[key] = who; }
            Feet f = who != IntPtr.Zero ? Wearing(who) : null;
            if (f == null || f.body == null || f.body.footL == null) return false;
            Place(f);
            if (f.hung) return false;
            bool left = foot.Pointer == f.body.footL.Pointer;
            if (!left && (f.body.footR == null || foot.Pointer != f.body.footR.Pointer)) return false;
            foot.position = left ? f.footL : f.footR;
            foot.rotation = (left ? f.turnL : f.turnR) * (left ? FootRestL : FootRestR);
            f.stood = true;
            return true;
        }

        // The knees over the boots: a leg is drawn as one bend through its knee, and the pose's own knee, well ahead of the foot,
        // brought the shin down in front of the boot's cuff instead of through it
        public static float KneeUp = 0.3f, KneeFwd = 0.05f, KneeBend = 0.1f;
        static void Knees(Feet f)
        {
            Body b = f.body;
            if (b.kneeL == null || b.kneeR == null) return;
            float bend = KneeFwd + KneeBend * Mathf.Clamp01(f.vel.magnitude / 5f);
            b.kneeL.position = f.footL + f.turnL * new Vector3(0f, KneeUp, bend);
            b.kneeR.position = f.footR + f.turnR * new Vector3(0f, KneeUp, bend);
        }

        // ---- the poles ----
        static void Poles(Feet f, float dt)
        {
            if (f.poleL == null || f.poleR == null) return;
            bool on = !NoPoles && !f.hung && f.left.activeSelf && f.body.handL != null && f.body.handR != null;
            if (f.poleL.activeSelf != on) { f.poleL.SetActive(on); f.poleR.SetActive(on); }
            if (!on) return;
            float want = Mathf.Lerp(0f, PoleSweep, Mathf.Clamp01((f.vel.magnitude - 2f) / 6f));
            f.sweep += (want - f.sweep) * Mathf.Min(1f, dt / 0.3f);
            Vector3 right = Vector3.Cross(f.up, f.fwd);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 hand = (s < 0 ? f.body.handL : f.body.handR).position;
                // hanging from the hand: out to the side a little, and leaning back as far as puts the tip on the snow (1 m of pole)
                float high = Vector3.Dot(hand - f.at, f.up);
                float back = high < 1f ? (float)Math.Acos(Mathf.Clamp(high, -0.2f, 1f)) * Mathf.Rad2Deg : 0f;
                back = Mathf.Min(Mathf.Max(back, f.sweep), 80f) * Mathf.Deg2Rad;
                float outside = PoleSide - Math.Abs(Vector3.Dot(hand - f.at, right));
                Vector3 down = -f.up * (float)Math.Cos(back) - f.fwd * (float)Math.Sin(back) + right * (s * Mathf.Clamp(outside, 0f, 0.3f));
                down = Unit(down, -f.up);
                GameObject pole = s < 0 ? f.poleL : f.poleR;
                pole.transform.position = hand;
                pole.transform.rotation = Quaternion.LookRotation(Unit(Vector3.ProjectOnPlane(f.fwd, down), f.fwd), -down);
            }
        }

        // ---- jetpacks ----
        sealed class Back { public IntPtr id; public PlayerCharacter pc; public Body body; public GameObject pack, loops, belt, flame; public float extra; public bool burning; public float nextBlast; }
        // The exhaust's light and what it does to the snow under it (2026-12-21; it lit nothing and left the snow untouched):
        // a warm pool under a flier at night, and within BlastReach of the island's snow, powder blown out from under them.
        // Every PC works it out for every flier it draws, as it does their flames; no pit is left (tracks are saved and sent)
        public static float JetLight = 1.6f, JetLightRange = 10f, BlastReach = 3.5f, BlastEvery = 0.2f;
        public static int Blasts;
        static readonly List<Back> backs = new List<Back>();

        static void Drop(Back k) { foreach (GameObject go in new[] { k.pack, k.loops, k.belt }) if (go != null) UnityEngine.Object.Destroy(go); }

        // extra: how much further out (a backpack on as well)
        internal static void SetBack(PlayerCharacter pc, bool on, float extra)
        {
            if (pc == null) return;
            Back k = null;
            for (int i = 0; i < backs.Count; i++) if (backs[i].id == pc.Pointer) { k = backs[i]; break; }
            if (Off) on = false;
            if (k != null && (!on || k.pack == null)) { Drop(k); backs.Remove(k); k = null; }
            if (!on) return;
            if (k == null)
            {
                Models();
                Body b = Of(pc);
                if (jet == null || b == null || b.chest == null) return;
                k = new Back { id = pc.Pointer, pc = pc, body = b, extra = -1f };
                k.pack = Make(jet, "Jetpack Model", null);
                if (k.pack == null) return;
                k.pack.transform.localScale = Vector3.one * PackScale;
                k.loops = Make(jet, "Jetpack Harness Top", null);
                k.belt = Make(jet, "Jetpack Harness Belt", null);
                Transform flame = k.pack.transform.Find("Flame");
                k.flame = flame != null ? flame.gameObject : null;
                if (k.flame != null) k.flame.SetActive(false);
                backs.Add(k);
                GearLate.Last();
            }
            k.extra = extra;
        }

        // Against the back, as the body is this frame: the plane that touches the backs of both balls (the torso, the smaller,
        // over the bottom), so it leans in as they do. (Hung from the torso's bone alone, its lower half sank into the bottom in
        // the air, where the pose swings that back)
        static void Fit(Back k)
        {
            Body b = k.body;
            if (b.chest == null || b.pelvis == null) return;
            bool show = !Unseen(k.pc);
            if (k.pack.activeSelf != show) { k.pack.SetActive(show); if (k.loops != null) k.loops.SetActive(show); if (k.belt != null) k.belt.SetActive(show); }
            if (!show) return;
            Vector3 low = b.pelvis.position, high = b.chest.position, axis = high - low;
            float apart = axis.magnitude;
            Quaternion chest = b.chest.rotation * Quaternion.Inverse(ChestRest);
            axis = apart > 0.05f ? axis / apart : chest * Vector3.up;
            Vector3 fwd = Vector3.ProjectOnPlane(chest * Vector3.forward, axis);
            fwd = Unit(fwd, Flat(b.kernal.forward));
            float sin = Mathf.Clamp((BottomR - TorsoR) / Mathf.Max(apart, 0.2f), 0f, 0.8f), cos = (float)Math.Sqrt(1f - sin * sin);
            if (k.extra > 0.01f) { sin *= 0.25f; cos = (float)Math.Sqrt(1f - sin * sin); }      // (over a backpack it hangs upright)
            Vector3 outward = axis * sin - fwd * cos, up = axis * cos + fwd * sin;
            Vector3 touch = (low + high) * 0.5f + outward * ((BottomR + TorsoR) * 0.5f);
            Transform t = k.pack.transform;
            t.position = touch + outward * (PackFace * PackScale - PackPress + k.extra);
            t.rotation = Quaternion.LookRotation(-outward, up);
            Quaternion body = Quaternion.LookRotation(fwd, axis);
            if (k.loops != null) { k.loops.transform.position = high; k.loops.transform.rotation = body; }
            if (k.belt != null) { k.belt.transform.position = low; k.belt.transform.rotation = body; }
            if (k.flame != null && k.burning)
            {
                // the flames lick (the shader tears them): a little longer and shorter many times a second, from the nozzles' mouths
                float f = Time.time * 31f + (k.id.ToInt64() & 63);
                float s = 1.15f + 0.12f * (float)Math.Sin(f) + 0.09f * (float)Math.Sin(f * 1.73f + 1f);
                k.flame.transform.localScale = new Vector3(1.05f, s, 1.05f);
                k.flame.transform.localPosition = new Vector3(0f, -0.275f * (1f - s), 0.00425f);
                Exhaust(k, t.position - up * (0.4f * PackScale));
            }
        }

        static void Exhaust(Back k, Vector3 nozzles)
        {
            if (JetLight > 0f) FireLights.Add(nozzles.x, nozzles.y - 0.25f, nozzles.z, 0.35f, JetLight, JetLightRange, 1000 + (int)(k.id.ToInt64() & 0xFFFF));
            if (BlastReach <= 0f || Time.time < k.nextBlast) return;
            k.nextBlast = Time.time + BlastEvery;
            try
            {
                // (the first thing under the nozzles that is not a player or what they carry: only the island's snow is blown about)
                RaycastHit best = default; float nearest = float.MaxValue; bool found = false;
                foreach (RaycastHit hit in Physics.RaycastAll(nozzles, Vector3.down, BlastReach, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider == null || hit.rigidbody != null || hit.distance >= nearest) continue;
                    nearest = hit.distance; best = hit; found = true;
                }
                if (!found || !SnowTrails.IsSnowCollider(best.collider)) return;
                float hard = 1f - nearest / BlastReach;
                SnowSpray.Plop(best.point.x, best.point.y, best.point.z, 0.35f + 0.25f * hard, 30f, 0.5f + hard, 0f, 0f);
                Blasts++;
            }
            catch (Exception e) { WalkRuntime.Warn("a jetpack's blast", e); }
        }

        // a player dressed as a thing (prop hunt): nothing they wear may give them away
        static bool Unseen(PlayerCharacter pc) => PropHunt.InDisguise.Count > 0 && PropHunt.InDisguise.Contains(pc.Pointer);

        internal static void Burn(PlayerCharacter pc, bool on)
        {
            if (pc == null) return;
            foreach (Back k in backs)
                if (k.id == pc.Pointer && k.flame != null && k.burning != on) { k.burning = on; k.flame.SetActive(on); }
        }

        // ---- a rider on a dinosaur: each foot at its stirrup (a place on the animal's flank), the knee out over the back's edge ----
        struct Rider { public PlayerCharacter pc; public Transform left, right; public Vector3 up; }
        static readonly List<Rider> riders = new List<Rider>();
        static int players = -1;
        // (said each frame by DinoDriver, done at the frame's end)
        internal static void Rides(PlayerCharacter pc, Transform left, Transform right, Vector3 up) { if (riders.Count < 16) riders.Add(new Rider { pc = pc, left = left, right = right, up = up }); }
        // (a few times a second, by OtherGear)
        internal static void Count(int now) { if (now != players) { players = now; GearLate.Last(); } }

        static void Straddle(PlayerCharacter pc, Transform left, Transform right, Vector3 up)
        {
            if (NoFeet || pc == null || left == null || right == null) return;
            Body b = Of(pc);
            if (b == null || b.footR == null) return;
            b.footL.position = left.position; b.footL.rotation = left.rotation * FootRestL;
            b.footR.position = right.position; b.footR.rotation = right.rotation * FootRestR;
            Vector3 hip = b.pelvis.position;
            if (b.kneeL != null) b.kneeL.position = Vector3.Lerp(hip, left.position, 0.55f) + (left.position - right.position) * 0.16f + up * 0.06f;
            if (b.kneeR != null) b.kneeR.position = Vector3.Lerp(hip, right.position, 0.55f) + (right.position - left.position) * 0.16f + up * 0.06f;
            Refresh(b);
        }

        // the legs are bent by the game in their shader, from where their ends were when it last looked
        static void Refresh(Body b) { for (int i = 0; i < b.legs.Count; i++) if (b.legs[i] != null) b.legs[i].RefreshShaderMode(); }

        // ---- once a frame, after the game has moved everyone (GearLate) ----
        internal static void Tick()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.1f);
            for (int i = feet.Count - 1; i >= 0; i--)
            {
                Feet f = feet[i];
                if (f.pc == null || f.left == null) { Drop(f); feet.RemoveAt(i); continue; }
                bool show = !Unseen(f.pc);
                if (f.left.activeSelf != show) { f.left.SetActive(show); if (f.right != null) f.right.SetActive(show); }
                Place(f);
                Arms(f);
                if (f.stood) { f.stood = false; Knees(f); Refresh(f.body); }      // (the legs were bent before their feet were moved)
                Poles(f, dt);
            }
            foreach (Rider r in riders) Straddle(r.pc, r.left, r.right, r.up);
            riders.Clear();
            for (int i = backs.Count - 1; i >= 0; i--)
            {
                if (backs[i].pc == null || backs[i].pack == null) { Drop(backs[i]); backs.RemoveAt(i); continue; }
                Fit(backs[i]);
            }
            HookshotDriver.AimAll();
            if (TestRest) { TestRest = false; Measure(); }
            State = feet.Count + " on skis or a board, " + backs.Count + " with a jetpack";
        }

        internal static void Reset()
        {
            foreach (Feet f in feet) Drop(f);
            foreach (Back k in backs) Drop(k);
            feet.Clear(); backs.Clear(); bodies.Clear(); owners.Clear(); riders.Clear(); players = -1;
            gear = jet = null; nextLook = 0f;
        }

        // For the constants: this PC's player's bones as they stand now (stand still on level ground, looking level)
        static void Measure()
        {
            Mirror.NetworkIdentity me = Mirror.NetworkClient.localPlayer;
            Body b = Of(me != null ? me.GetComponent<PlayerCharacter>() : null);
            if (b == null) { Rest = "no player"; return; }
            Quaternion face = Quaternion.LookRotation(Flat(b.pc.transform.forward), Vector3.up), inv = Quaternion.Inverse(face);
            string Q(Quaternion q) => "new Quaternion(" + q.x.ToString("0.0000") + "f, " + q.y.ToString("0.0000") + "f, " + q.z.ToString("0.0000") + "f, " + q.w.ToString("0.0000") + "f)";
            string P(Transform t) => (inv * (t.position - b.pc.transform.position)).ToString("0.000");
            string Toe(Transform foot, Transform toe)
            {
                Vector3 way = Flat(toe.position - foot.position);
                return Q(Quaternion.Inverse(Quaternion.LookRotation(way, Vector3.up)) * foot.rotation) + " (toe " + (inv * way).ToString("0.000") + ", up " + (toe.position.y - foot.position.y).ToString("0.000") + ")";
            }
            Rest = "chest " + Q(inv * b.chest.rotation) + " at " + P(b.chest) + "; pelvis " + Q(inv * b.pelvis.rotation) + " at " + P(b.pelvis)
                + "; foot L " + Toe(b.footL, b.toeL) + " at " + P(b.footL) + "; foot R " + Toe(b.footR, b.toeR) + " at " + P(b.footR)
                + "; kernal forward " + (inv * b.kernal.forward).ToString("0.000") + ", dummy " + (b.dummy != null ? P(b.dummy) + " turn " + Q(inv * b.dummy.rotation) : "none")
                + "; hands " + P(b.handL) + " " + P(b.handR) + "; knees " + (b.kneeL != null ? P(b.kneeL) : "none") + " " + (b.kneeR != null ? P(b.kneeR) : "none") + "; " + b.legs.Count + " leg splines";
            Plugin.L.LogInfo("Winter Walk: rest pose: " + Rest);
        }
    }
}
