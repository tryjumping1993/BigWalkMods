// Winter Walk: jetpacks.
//
// Six jetpacks lie in three opened presents under The Tree, and more at the gear stations: items named "Jetpack n".
// Picking one up straps it on this PC's player: it goes straight from the hand into their back pocket (the game's slot
// for a backpack; see "On the back" below), so the hands stay free, and it stays on until they press drop with empty
// hands. One in a belt, a backpack or the hand counts as worn too. The model from The Tree's pack ("Jetpack Model") is
// hung on their back and the item itself is not drawn. (Walking up to a present strapped one on until 2026-11-29; the
// user: "walk-up pickup should also be removed for skis and jetpacks".) Other players see it on the wearer's back
// through OtherGear. To fly: jump, let go of jump, and press it again in the air; while it is held the jetpack fires
// (flames under its nozzles), pushing up hard and forward the way the camera looks, up to 24 m/s (seven times a
// sprint). Pulling the stick back (or S) turns the push against the flight instead, to stop over a spot.
// It never runs out of fuel, and a wearer is never dazed by a fall (see "No daze" below).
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
        public static float Push = 16f, MaxAcross = 24f, Brake = 20f, Coast = 6f;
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

        public static bool Firing;              // thrust is on this step (SkiDriver lets go of a flier)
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
        int dropAction = -2;                    // ... and drop (none: no taking off but by the tests)
        bool wasHeld, armed, firing;

        // On the back (2026-11-30; the user: jetpacks "shouldn't prevent the player from picking up other items"): a
        // jetpack picked up is put in the player's back pocket, the game's slot for a backpack, through the game's own
        // action for putting a held prop in a home (PlayerActions.ActionPlaceInHome, which the host checks and every PC
        // is told of), so the hands are free and it comes off as a backpack would. Drop with empty hands takes it off
        // (PlayerMisc.EmptyPocket: it falls behind the player). With a backpack already on the back it stays in the hand.
        public static bool OnBack;              // this player's jetpack is in a pocket, not the hand (for tests)
        public static bool TestPockets;         // log this player's pockets and what the game says of a jetpack in each
        public static bool TestTakeOff;         // as if drop were held with empty hands
        static float testDropUntil;
        public static string BackState = "";
        float lastHandFull = -9f, nextBackTry, missingSince = -1f;
        int backTries;
        bool wasDrop, tookOff; float dropSince;
        public static float TakeOffHold = 1f;   // seconds drop is held with empty hands to take the jetpack off
        // No daze: the game sits a player down for 2.75 s after a fall of more than 4 m below where they last stood
        // (PlayerFaller: fallDistance 4, sitPauseDuration 2.75), and they drop what they hold. Nearly every landing
        // from a flight is such a fall: in the walk of 2026-11-29 each one sat the flier down and threw the jetpack out
        // of their hands, which had to be picked up again (the user: they "shouldn't need to recharge"). While a
        // jetpack is worn, falls are ignored (PlayerFaller.ignoreFalling), and given back as they were when it is off.
        bool fallOff, savedIgnoreFalling;
        PlayerCharacter wearer;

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
                foreach (BigPuzzleSDK.PuzzleSDK sdk in WalkRuntime.Roots())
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
            GameObject first = WalkRuntime.Find("Jetpack Presents");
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

        bool DropHeld()
        {
            if (TestTakeOff) { if (testDropUntil < Time.unscaledTime) testDropUntil = Time.unscaledTime + TakeOffHold + 0.2f; TestTakeOff = false; }
            if (Time.unscaledTime < testDropUntil) return true;
            try
            {
                if (dropAction == -2)
                {
                    dropAction = -1;
                    for (int id = 0; id < 256 && dropAction < 0; id++)
                    {
                        Rewired.InputAction a = Rewired.ReInput.mapping.GetAction(id);
                        if (a != null && a.name != null && a.name.ToLowerInvariant() == "drop") dropAction = a.id;
                    }
                    Plugin.L.LogInfo("Winter Walk: jetpack reads drop from " + (dropAction >= 0 ? "Rewired action " + dropAction : "nothing (no action named drop)"));
                }
                if (dropAction >= 0)
                {
                    Rewired.Player player = Rewired.ReInput.players.GetPlayer(0);
                    if (player != null) return player.GetButton(dropAction);
                }
            }
            catch (Exception) { dropAction = -1; }
            return false;
        }

        // The jetpack from the hand into the back pocket (a few tries: the host may say no, or a pose lock the pockets)
        void OntoBack(PlayerCharacter pc, Prop jetpack, float now)
        {
            OnBack = false;
            if (now < nextBackTry || backTries >= 3) return;
            nextBackTry = now + 1f;
            backTries++;
            try
            {
                // The jetpack goes into the belt's slot (the holster pocket) if that is free, so the back pocket stays
                // free for a backpack (the user, 2026-12-08: "make it possible to have the jetpack and a backpack on at
                // the same time"); with a belt on it takes the back pocket as before, and with both taken it stays in
                // the hand. Wherever the item is, the model is drawn on the back.
                GearItems.LetOnBack(jetpack);
                PlayerRegistry reg = pc.registry;
                if (reg == null) { BackState = "no pockets"; return; }
                string taken = "";
                foreach (var (name, home) in new[] { ("the belt's slot", reg.holsterPocket), ("the back", reg.backpackPocket) })
                {
                    if (home == null) continue;
                    Prop there = home.pinnedProp;
                    if (there != null) { taken += (taken == "" ? "" : ", ") + name + " holds " + there.gameObject.name; continue; }
                    if (!home.IsSafeToPlace(jetpack)) { taken += (taken == "" ? "" : ", ") + name + " will not take it"; continue; }
                    pc.actions.ActionPlaceInHome(jetpack, home);
                    BackState = "put in " + name;
                    Diag.Event("jetpack: into " + name + " (try " + backTries + ")");
                    return;
                }
                BackState = "no pocket free (" + taken + "): the jetpack stays in the hand";
                if (backTries == 1) Diag.Event("jetpack: " + BackState);
            }
            catch (Exception e) { BackState = "onto the back failed: " + e.GetType().Name + ": " + e.Message; Plugin.L.LogWarning("Winter Walk: jetpack: " + BackState); }
        }

        // Drop pressed with empty hands (and none in them for the last 0.3 s, so the press that drops a held thing does
        // not take the jetpack off as well): the back pocket is emptied
        void TakeOff(PlayerCharacter pc, bool handFull, float now)
        {
            // (held for TakeOffHold seconds, not a tap: drop is the right mouse button, pressed for other things; the
            // host's players took theirs off by accident, 2026-12-09)
            bool drop = DropHeld();
            if (drop && !wasDrop) dropSince = now;
            wasDrop = drop;
            if (!drop) { tookOff = false; return; }
            if (tookOff || now - dropSince < TakeOffHold) return;
            if (pc == null || handFull || now - lastHandFull < 0.3f + TakeOffHold || !OnBack || hidden == null) return;
            tookOff = true;
            try
            {
                PropHome home = hidden.currentHome;
                if (home == null || home.parentCharacter == null || home.parentCharacter.Pointer != pc.Pointer) return;
                pc.misc.EmptyPocket(home);
                BackState = "taken off";
                Diag.Event("jetpack: taken off");
            }
            catch (Exception e) { BackState = "taking off failed: " + e.GetType().Name + ": " + e.Message; Plugin.L.LogWarning("Winter Walk: jetpack: " + BackState); }
        }

        void NoDaze(PlayerCharacter pc)
        {
            PlayerFaller faller = pc != null ? pc.faller : null;
            if (faller == null) return;
            try
            {
                if (Worn)
                {
                    if (!fallOff) { savedIgnoreFalling = faller.ignoreFalling; fallOff = true; }
                    if (!faller.ignoreFalling) faller.ignoreFalling = true;
                }
                else if (fallOff) { faller.ignoreFalling = savedIgnoreFalling; fallOff = false; }
            }
            catch (Exception) { }
        }

        // For tests: this player's three pockets and what each says of a jetpack
        void LogPockets(PlayerCharacter pc)
        {
            try
            {
                Prop jet = hidden;
                if (jet == null) for (int i = 0; i < GearItems.Props.Count && jet == null; i++) if (GearItems.Kinds[i] == 3) jet = GearItems.Props[i];
                var sb = new System.Text.StringBuilder("Winter Walk: jetpack pockets:");
                if (jet != null)
                {
                    sb.Append(" jetpack ").Append(jet.gameObject.name).Append(" groups");
                    var g = jet.propGroups;
                    if (g != null) for (int i = 0; i < g.Count; i++) sb.Append(' ').Append(g[i].ToString());
                    PropHome h = jet.currentHome;
                    sb.Append("; in ").Append(h != null ? h.gameObject.name + " of " + (h.parentCharacter != null ? "a player" : "nobody") : "no home");
                }
                PlayerRegistry r = pc.registry;
                foreach (var (name, home) in new[] { ("back", r.backpackPocket), ("holster", r.holsterPocket), ("blindfold", r.blindfoldPocket) })
                {
                    sb.Append(" | ").Append(name).Append(": ");
                    if (home == null) { sb.Append("none"); continue; }
                    sb.Append(home.gameObject.name).Append(" pin ").Append(home.pinGroup.ToString())
                      .Append(", holds ").Append(home.pinnedProp != null ? home.pinnedProp.gameObject.name : "nothing")
                      .Append(", inventory ").Append(home.isInventory).Append(", blockPlacing ").Append(home.blockPlacing)
                      .Append(", parent ").Append(home.parentCharacter != null ? "a player" : "none");
                    if (jet != null) sb.Append(", takes the jetpack ").Append(home.IsSafeToPlace(jet));
                }
                Plugin.L.LogInfo(sb.ToString());
            }
            catch (Exception e) { Plugin.L.LogWarning("Winter Walk: jetpack pockets: " + e.GetType().Name + ": " + e.Message); }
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
                if (wearer == null || wearer.transform != player) wearer = player.GetComponent<PlayerCharacter>();
                worn.transform.position = centre - forward * (Back + GearItems.PackExtra(wearer)) + Vector3.up * Up;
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
                if (me == null) { Firing = false; State = "no player"; return; }
                float now = Time.unscaledTime;
                if (now >= nextLook && model == null && Setup.Turn())
                {
                    nextLook = now + 3f;
                    Find();
                }
                Transform t = me.transform;
                Vector3 p = t.position;
                // a jetpack item on the back, in a pocket or in the hand: it is on (and not drawn where it is: our model
                // is on the back). One in the hand goes onto the back at once, so the hands stay free.
                GearItems.Keep(now);
                PlayerCharacter me_pc = me.GetComponent<PlayerCharacter>();
                bool handFull = me_pc != null && me_pc.hands != null && me_pc.hands.heldProp != null;
                if (handFull) lastHandFull = now;
                if (now >= nextCarryCheck)
                {
                    nextCarryCheck = now + 0.1f;
                    Prop want = GearItems.JetpackOf(me_pc, out bool inHand);
                    // (between the hand and the back pocket it may be in neither for a moment, until the host answers:
                    // it is not put down unless it stays gone)
                    if (want == null && hidden != null && fromItem)
                    {
                        if (missingSince < 0f) missingSince = now;
                        if (now - missingSince < 0.6f) { want = hidden; inHand = false; }
                    }
                    else missingSince = -1f;
                    if ((want != null ? want.Pointer : IntPtr.Zero) != (hidden != null ? hidden.Pointer : IntPtr.Zero))
                    {
                        try { GearItems.Show(hidden, true); } catch (Exception) { }
                        hidden = want;
                        GearItems.Show(hidden, false);
                        backTries = 0;
                    }
                    if (want != null) { if (!fromItem) Diag.Event("jetpack: picked up"); Worn = true; Fuel = Tank; fromItem = true; }
                    else if (fromItem) { fromItem = false; Worn = false; Diag.Event("jetpack: put down"); }
                    if (want != null && inHand) OntoBack(me_pc, want, now);
                    else OnBack = want != null;
                }
                TakeOff(me_pc, handFull, now);
                NoDaze(me_pc);
                if (TestPockets) { TestPockets = false; LogPockets(me_pc); }
                Wear(t);
                if (!Worn) { Firing = false; State = "no jetpack"; InCalmAir = false; return; }

                if (!Driven.Available("jetpack")) { armed = false; firing = false; Firing = false; State = "jetpack: another driver active"; return; }      // (the hookshot has the player)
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
                firing = (armed || TestFire) && held && Unlocks.Jetpacks;      // (no fuel: it never runs out; every tower complete: Unlocks.cs)
                Firing = firing;
                if (firing) Driven.Give("ski");
                // (Calm Air is gone: the user, 2026-12-08, "remove the calm skies regions". Until then a jetpack did not
                // fire inside a puzzle's "Calm Air ..." box and kept only a sprint's speed there. The packs still carry
                // the boxes; nothing reads them.)
                InCalmAir = false;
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
                    else if (stick > 0.3f && look.sqrMagnitude > 1e-4f)
                    {
                        // stick forward: pushed the way the camera looks. (Until 2026-12-08 firing alone pushed, stick
                        // or no stick: the user, "easier to control by not making them propel you forward automatically")
                        flight += look.normalized * (Push * stick * dt);
                        if (flight.magnitude > MaxAcross) flight = flight.normalized * MaxAcross;
                    }
                    else
                    {
                        // stick let go: the flight slows to a hover, so holding jump alone goes straight up and hangs
                        float less = Mathf.Min(speed, Coast * dt);
                        if (speed > 1e-3f) flight -= flight * (less / speed);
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
                Firing = false;
                if (State.StartsWith("stopped")) return;
                State = "stopped: " + e.GetType().Name + ": " + e.Message;
                Plugin.L.LogWarning("Winter Walk: jetpack stopped: " + e.GetType().Name + ": " + e.Message);
            }
        }
    }
}
