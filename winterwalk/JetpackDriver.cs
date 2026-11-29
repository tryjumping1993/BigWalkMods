// Winter Walk: jetpacks.
//
// Six jetpacks lie in three opened presents under The Tree, and more at the gear stations: items named "Jetpack n".
// Picking one up straps it on this PC's player for as long as they hold it, or keep it in a belt or backpack: the model
// from The Tree's pack ("Jetpack Model") is hung on their back and the item itself is not drawn. Put down, it is off.
// (Walking up to a present strapped one on until 2026-11-29; the user: "walk-up pickup should also be removed for skis
// and jetpacks".) Other players see it on the wearer's back through OtherGear. To fly: jump, let go of jump, and press it again in the air; while it is held the
// jetpack fires (flames under its nozzles), pushing up hard and forward the way the camera looks, up to 24 m/s (seven
// times a sprint). Pulling the stick back (or S) turns the push against the flight instead, to stop over a spot.
// It never runs out of fuel.
//
// Only this player is driven; the game's networking shows the flight to the others. The climb goes through the
// player's Rigidbody, as the skiing does. The speed over the ground cannot: in the air the game's own mover
// (PlayerMover) sets it every step to what the player had on leaving the ground (PlayerMover.airbourneVelocity), so
// until 2026-11-24 the push "the way the camera looks" never moved anyone (a flier went up, and over the ground only as
// fast as they had jumped, 3.5 m/s at most). The flight's speed is now written into that field, so the mover itself
// flies the player, bumps them into things as it does anyone, and keeps the speed after the jetpack stops, down to
// the ground. The jump button is read from Rewired, the game's input system, by the action whose name has "jump" in it; if no
// such action is found it falls back to the space bar.
//
// Calm Air: a jetpack does not fire while the player is inside an empty object whose name starts "Calm Air" (an
// oriented box: the object's position, rotation and lossy scale as the box's size, like MineDriver's "Indoors ..."
// rooms). Puzzles put one over their whole area (IsleKit.CalmAir) so nobody flies over their walls or fences. The
// boxes are found once when the world is up and again when a pack reload destroys them; the per-frame test is plain
// arithmetic on cached floats. Each PC runs only its own player's jetpack, so nothing is networked.
using System;
using UnityEngine;

namespace WinterWalk
{
    public class JetpackDriver : MonoBehaviour
    {
        public JetpackDriver(IntPtr ptr) : base(ptr) { }

        public const float Tank = 40f;          // seconds of firing on a full tank
        const float Lift = 17f;                 // metres a second squared upwards while firing (gravity is 9.81)
        // ... and along where the camera looks: Push metres a second squared, up to MaxAcross metres a second (both
        // live). They were 5 and 12 until 2026-11-24 (the user: "move the player faster in general (i.e., in the forward
        // direction)"): two and a half seconds to reach a speed that crossed the island in four minutes. With the stick
        // pulled back the push goes against the flight (Brake), down to a hover, so the speed can still be put down
        // on a spot.
        public static float Push = 16f, MaxAcross = 24f, Brake = 20f;
        const float MaxRise = 8f;
        public static float TestStick;          // for testing without a controller: the stick's forward (1) or back (-1)
        public static float Speed;              // metres a second over the ground, at the last step (for tests)
        // In Calm Air a flier keeps no more speed over the ground than a sprint: coasting in at 24 m/s would carry
        // them over a puzzle's walls, which is what Calm Air is there to stop
        const float CalmDrift = 3.5f;
        bool carried;                           // in the air with the jetpack's speed (from the first firing to the ground)
        Vector3 lastPlace;
        float lastStep = -1f;
        const float BodyHeight = 0.75f;         // a standing player's origin above the ground

        public static bool Worn;                // whether this player has a jetpack on (the companion can set it)
        public static float Fuel;               // seconds left
        public static bool TestFire;            // for testing without a controller: fire as if jump were held in the air
        public static string State = "not loaded";
        // Calm Air (for tests: get InCalmAir / CalmBoxes; set RescanCalm true to find the boxes again now)
        public static bool InCalmAir;
        public static int CalmBoxes;
        public static bool RescanCalm;
        // where the jetpack sits: on the back of the round body the player sees ("localBottom_mesh", which bobs and swings
        // as they move, so the jetpack follows it every frame instead of hanging from the player's origin, where it cut
        // through the body), 'Back' metres behind its middle and 'Up' above; and its size (all can be set live)
        public static float Up = 0.02f, Back = 0.25f, Scale = 0.6f;
        Transform anchor, anchorOf;

        GameObject model, worn, flame;
        float nextLook, nextCarryCheck;
        bool fromItem;                          // worn because a jetpack item is held or pocketed (not set by a test)
        Prop hidden;                            // that item, not drawn while it is on the back
        int jumpAction = -2;                    // Rewired action id; -1 when none was found (space bar instead)
        int forwardAction = -2;                 // ... and the stick's forward and back (W and S instead)
        bool wasHeld, armed, firing;

        // Calm Air boxes: per box its centre and three half-axis vectors (rotation times half the scale), as floats
        readonly System.Collections.Generic.List<Transform> calm = new System.Collections.Generic.List<Transform>();
        float[] calmBox = new float[0];         // 12 per box: cx cy cz, ax ay az, bx by bz, ux uy uz
        float nextCalmCheck, nextCalmScan;
        bool calmScanned;
        GameObject calmSentinel;                // the jetpack model seen at the last scan: a pack reload replaces it

        void ScanCalm()
        {
            using var diag = Diag.Time("jetpack calm scan");
            calm.Clear();
            try
            {
                var boxes = new System.Collections.Generic.List<float>();
                // (only the puzzles' own top-level objects, where IsleKit.CalmAir puts its boxes, and one level under
                // them: searching every transform in the world took 180-290 ms, a hitch each time a jetpack went on)
                var found = new System.Collections.Generic.List<Transform>();
                foreach (BigPuzzleSDK.PuzzleSDK sdk in UnityEngine.Object.FindObjectsOfType<BigPuzzleSDK.PuzzleSDK>())
                {
                    if (sdk == null) continue;
                    Transform root = sdk.transform.root;
                    for (int i = 0; i < root.childCount; i++)
                    {
                        Transform c1 = root.GetChild(i);
                        found.Add(c1);
                        for (int j = 0; j < c1.childCount; j++) found.Add(c1.GetChild(j));
                    }
                }
                foreach (Transform t in found)
                {
                    if (t == null || !t.name.StartsWith("Calm Air")) continue;
                    Vector3 c = t.position;
                    Vector3 a = t.TransformPoint(new Vector3(0.5f, 0f, 0f)) - c;
                    Vector3 b = t.TransformPoint(new Vector3(0f, 0.5f, 0f)) - c;
                    Vector3 u = t.TransformPoint(new Vector3(0f, 0f, 0.5f)) - c;
                    calm.Add(t);
                    boxes.Add(c.x); boxes.Add(c.y); boxes.Add(c.z);
                    boxes.Add(a.x); boxes.Add(a.y); boxes.Add(a.z);
                    boxes.Add(b.x); boxes.Add(b.y); boxes.Add(b.z);
                    boxes.Add(u.x); boxes.Add(u.y); boxes.Add(u.z);
                }
                calmBox = boxes.ToArray();
                if (calm.Count != CalmBoxes || !calmScanned) Plugin.L.LogInfo("Winter Walk: jetpack: " + calm.Count + " Calm Air boxes");
            }
            catch (Exception e)
            {
                calm.Clear();
                calmBox = new float[0];
                Plugin.L.LogWarning("Winter Walk: jetpack: Calm Air scan failed: " + e.GetType().Name + ": " + e.Message);
            }
            CalmBoxes = calm.Count;
            calmScanned = true;
            calmSentinel = model;
            nextCalmScan = Time.unscaledTime + 30f;
        }

        // Keeps the boxes current: scan once the world is up, again when one of them (or the jetpack model, which every
        // pack reload replaces) is destroyed, and every 30 s while none are known
        void KeepCalm()
        {
            if (RescanCalm) { RescanCalm = false; ScanCalm(); return; }
            if (Time.unscaledTime < nextCalmCheck) return;
            nextCalmCheck = Time.unscaledTime + 2f;
            bool rescan = !calmScanned || (calm.Count == 0 && Time.unscaledTime >= nextCalmScan) || (model != null && calmSentinel != model);
            for (int i = 0; !rescan && i < calm.Count; i++)
                if (calm[i] == null) rescan = true;
            if (rescan) { if (Setup.Turn()) ScanCalm(); else nextCalmCheck = Time.unscaledTime; }
        }

        // Whether a point is inside any Calm Air box: |d . axis| <= axis . axis for each half axis (plain arithmetic)
        bool Calm(Vector3 p)
        {
            float[] k = calmBox;
            for (int i = 0; i + 11 < k.Length; i += 12)
            {
                float dx = p.x - k[i], dy = p.y - k[i + 1], dz = p.z - k[i + 2];
                bool inside = true;
                for (int j = 3; j < 12 && inside; j += 3)
                {
                    float ax = k[i + j], ay = k[i + j + 1], az = k[i + j + 2];
                    float along = dx * ax + dy * ay + dz * az, len = ax * ax + ay * ay + az * az;
                    if (along < 0f) along = -along;
                    inside = along <= len;
                }
                if (inside) return true;
            }
            return false;
        }

        // The model hung on a back (The Tree's pack keeps it switched off under "Jetpack Models", which Find cannot see:
        // it is looked for beside the opened presents' mesh, "Jetpack Presents")
        internal static GameObject FindModel()
        {
            GameObject first = GameObject.Find("Jetpack Presents");
            Transform root = first != null ? first.transform.parent : null;
            Transform models = root != null ? root.Find("Jetpack Models") : null;
            Transform m = models != null ? models.Find("Jetpack Model") : null;
            return m != null ? m.gameObject : null;
        }

        void Find() { model = FindModel(); }

        bool JumpHeld()
        {
            try
            {
                if (jumpAction == -2)
                {
                    jumpAction = -1;
                    // (the action list is an IL2CPP collection that does not walk from here: ask for each id instead)
                    for (int id = 0; id < 256 && jumpAction < 0; id++)
                    {
                        Rewired.InputAction a = Rewired.ReInput.mapping.GetAction(id);
                        if (a != null && a.name != null && a.name.ToLowerInvariant().Contains("jump")) jumpAction = a.id;
                    }
                    Plugin.L.LogInfo("Winter Walk: jetpack reads jump from " + (jumpAction >= 0 ? "Rewired action " + jumpAction : "the space bar"));
                }
                if (jumpAction >= 0)
                {
                    Rewired.Player player = Rewired.ReInput.players.GetPlayer(0);
                    if (player != null) return player.GetButton(jumpAction);
                }
            }
            catch (Exception) { jumpAction = -1; }
            try { return Input.GetKey(KeyCode.Space); } catch (Exception) { return false; }
        }

        // The stick's forward (1) and back (-1), as the planes read their throttle
        float Stick()
        {
            if (TestStick != 0f) return TestStick;
            try
            {
                if (forwardAction == -2)
                {
                    forwardAction = -1;
                    for (int id = 0; id < 256 && forwardAction < 0; id++)
                    {
                        Rewired.InputAction a = Rewired.ReInput.mapping.GetAction(id);
                        if (a == null || a.name == null) continue;
                        string n = a.name.ToLowerInvariant().Replace(" ", "");
                        if (!n.StartsWith("ui") && (n == "movey" || n == "movevertical" || n == "vertical" || n.Contains("forward"))) forwardAction = a.id;
                    }
                    Plugin.L.LogInfo("Winter Walk: jetpack reads forward and back from " + (forwardAction >= 0 ? "Rewired action " + forwardAction : "W and S"));
                }
                if (forwardAction >= 0)
                {
                    Rewired.Player player = Rewired.ReInput.players.GetPlayer(0);
                    if (player != null) return player.GetAxis(forwardAction);
                }
            }
            catch (Exception) { forwardAction = -1; }
            try { return (Input.GetKey(KeyCode.W) ? 1f : 0f) - (Input.GetKey(KeyCode.S) ? 1f : 0f); } catch (Exception) { return 0f; }
        }

        void Wear(Transform player)
        {
            if (Worn && worn == null && model != null)
            {
                worn = Instantiate((UnityEngine.Object)model, player).Cast<GameObject>();
                worn.transform.localRotation = Quaternion.identity;
                worn.SetActive(true);
                Transform f = worn.transform.Find("Flame");
                flame = f != null ? f.gameObject : null;
                if (flame != null) flame.SetActive(false);
            }
            if (!Worn && worn != null) { Destroy(worn); worn = null; flame = null; }
            if (worn != null)
            {
                worn.transform.localScale = Vector3.one * Scale;
                if (worn.activeSelf == OtherGear.TestSelf) worn.SetActive(!OtherGear.TestSelf);      // (a test draws it through OtherGear instead)
            }
        }

        // the body ball under the player (found once per player by name, anywhere below it)
        static Transform FindBelow(Transform t, string name)
        {
            for (int i = 0; i < t.childCount; i++)
            {
                Transform c = t.GetChild(i);
                if (c.name == name) return c;
                Transform deeper = FindBelow(c, name);
                if (deeper != null) return deeper;
            }
            return null;
        }

        void LateUpdate()
        {
            using var diag = Diag.Time("jetpack");
            try
            {
                if (worn == null) return;
                Transform player = worn.transform.parent;
                if (player == null) return;
                if (anchorOf != player || anchor == null) { anchorOf = player; anchor = FindBelow(player, "localBottom_mesh") ?? FindBelow(player, "torso_mesh"); }
                Vector3 forward = player.forward;
                forward.y = 0f;
                if (forward.sqrMagnitude < 1e-4f) forward = Vector3.forward;
                forward.Normalize();
                Vector3 centre = anchor != null ? anchor.position : player.position + Vector3.up * -0.5f;
                worn.transform.position = centre - forward * Back + Vector3.up * Up;
                worn.transform.rotation = Quaternion.LookRotation(forward, Vector3.up);
            }
            catch (Exception) { }
        }

        void FixedUpdate()
        {
            using var diag = Diag.Time("jetpack");
            try
            {
                Mirror.NetworkIdentity me = Mirror.NetworkClient.localPlayer;
                if (me == null) { State = "no player"; return; }
                float now = Time.unscaledTime;
                if (now >= nextLook && model == null && Setup.Turn())
                {
                    nextLook = now + 3f;
                    Find();
                }
                Transform t = me.transform;
                Vector3 p = t.position;
                // a jetpack item in the hand or a pocket: it is on (and not drawn where it is: it is on the back)
                GearItems.Keep(now);
                if (now >= nextCarryCheck)
                {
                    nextCarryCheck = now + 0.1f;
                    Prop item = GearItems.Worn(me.GetComponent<PlayerCharacter>(), out int kind);
                    Prop want = kind == 3 ? item : null;
                    if ((want != null ? want.Pointer : IntPtr.Zero) != (hidden != null ? hidden.Pointer : IntPtr.Zero))
                    {
                        try { GearItems.Show(hidden, true); } catch (Exception) { }
                        hidden = want;
                        GearItems.Show(hidden, false);
                    }
                    if (want != null) { if (!fromItem) Diag.Event("jetpack: picked up"); Worn = true; Fuel = Tank; fromItem = true; }
                    else if (fromItem) { fromItem = false; Worn = false; Diag.Event("jetpack: put down"); }
                }
                Wear(t);
                if (!Worn) { State = "no jetpack"; InCalmAir = false; return; }

                bool held = JumpHeld() || TestFire;
                float gap = 99f;
                foreach (RaycastHit hit in Physics.RaycastAll(p + Vector3.up * 0.3f, Vector3.down, 3f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider == null || hit.collider.transform.IsChildOf(t)) continue;
                    gap = Mathf.Min(gap, hit.distance - 0.3f - BodyHeight);
                }
                bool grounded = gap < 0.25f;
                if (grounded && !TestFire) { armed = false; firing = false; }
                else if (!held) armed = true;      // let go after the jump (or walked off an edge): the next press fires
                firing = (armed || TestFire) && held;      // (no fuel: it never runs out)
                KeepCalm();
                InCalmAir = calmBox.Length > 0 && Calm(p);
                if (InCalmAir) firing = false;             // Calm Air: no thrust over a puzzle (TestFire included)
                if (flame != null && flame.activeSelf != firing) flame.SetActive(firing);
                wasHeld = held;
                PlayerCharacter pc = me.GetComponent<PlayerCharacter>();
                PlayerMover mover = pc != null ? pc.mover : null;
                Rigidbody body = pc != null ? pc.rb : null;
                if (body == null || mover == null) { State = "no body"; return; }
                float dt = Time.fixedDeltaTime;
                // how fast the player really went over the ground in the step before this one
                float went = -1f;
                Vector3 wentBy = Vector3.zero;
                if (lastStep >= 0f && Time.fixedTime - lastStep < dt * 1.5f) { wentBy = (p - lastPlace) / dt; wentBy.y = 0f; went = wentBy.magnitude; }
                lastPlace = p; lastStep = Time.fixedTime;
                if (firing) carried = true;
                else if (grounded && carried)
                {
                    // down: the flight is over (the mover takes its speed in the air afresh at the next jump; this makes sure of it)
                    carried = false;
                    mover.airbourneVelocity = Vector3.zero;
                }
                if (!carried)
                {
                    Speed = 0f;
                    State = InCalmAir ? "jetpack: calm air" : "jetpack on" + (grounded ? "" : armed ? ", ready to fire" : "");
                    return;
                }

                // The flight over the ground, kept in the game's mover (see the top of this file)
                Vector3 flight = mover.airbourneVelocity;
                flight.y = 0f;
                float speed = flight.magnitude;
                bool changed = false;
                // stopped by something (a wall, a trunk, a cliff): the flight has the speed that is left, not a push kept
                // up against the wall for when the flier turns away
                if (speed > 4f && went >= 0f && went < speed * 0.5f) { flight = wentBy; speed = went; changed = true; }
                if (InCalmAir && speed > CalmDrift) { flight *= CalmDrift / speed; speed = CalmDrift; changed = true; }
                if (firing)
                {
                    Camera cam = Camera.main;
                    Vector3 look = cam != null ? cam.transform.forward : Vector3.zero;
                    look.y = 0f;
                    float stick = Stick();
                    if (stick < -0.3f)
                    {
                        // stick back: against the flight, to a stop (never past it: no flying backwards)
                        float less = Mathf.Min(speed, Brake * -stick * dt);
                        if (speed > 1e-3f) flight -= flight * (less / speed);
                    }
                    else if (look.sqrMagnitude > 1e-4f)
                    {
                        flight += look.normalized * (Push * dt);
                        if (flight.magnitude > MaxAcross) flight = flight.normalized * MaxAcross;
                    }
                    changed = true;
                }
                if (changed) mover.airbourneVelocity = flight;
                Speed = flight.magnitude;
                if (!firing)
                {
                    State = InCalmAir ? "jetpack: calm air" : "jetpack on, " + (armed ? "ready to fire" : "in the air");
                    return;
                }
                Vector3 v = body.linearVelocity;
                v.y = Mathf.Min(MaxRise, v.y + Lift * dt);
                v.x = flight.x; v.z = flight.z;
                Diag.Touched("jetpack");
                body.linearVelocity = v;
                State = "jetpack firing";
            }
            catch (Exception e)
            {
                if (State.StartsWith("stopped")) return;
                State = "stopped: " + e.GetType().Name + ": " + e.Message;
                Plugin.L.LogWarning("Winter Walk: jetpack stopped: " + e.GetType().Name + ": " + e.Message);
            }
        }
    }
}
