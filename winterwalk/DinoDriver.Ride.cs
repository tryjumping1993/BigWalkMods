// Winter Walk: riding the dinosaurs (2026-12-10; the user: "make the wild dinosaurs rideable by players who sneak up to
// them and use the action button").
//
// Sneaking. Each PC judges its own player against every calm dinosaur near them (calm: wandering, walking home, or
// standing where a rider left it), from what every PC knows: the dinosaur's place and heading, and this player's crouch,
// speed and noise. A dinosaur notices a player it can see (ahead of it, within SeeRange standing or SeeCrouched
// crouching, half that while it grazes with its head down, and nothing between its eyes and theirs), footsteps (walking
// upright within StepRange, running within RunRange), a jump within 20 m, and the noise DinoDriver already measures
// (voice, a cowbell, waving). What it notices adds up (Alert); at 1 it snorts and shies away from that player for a few
// seconds (the host's order, "startle"), and will not be mounted by them for WarySeconds. Unnoticed, crouched from behind
// or while it grazes, a player can get close.
//
// Mounting. A press of use looking at a dinosaur (the camera's ray against its parts' boxes, within MountReach) whose
// Alert is under 1 sits the player in its "Saddle" (the Dinosaurs pack: one of the game's seats in the carousel pony's
// pose, its click box a speck inside the body) by the game's own command (PlaneDriver.EnterPose). The seat moves with the
// dinosaur, so the game carries the rider on every PC. With a light gun or a hookshot in hand too: point blank at a calm dinosaur, use gets on it and fires neither (2026-12-12).
// Open from the start, no tower needed (the user, 2026-12-10: "Riding the dinosaurs can be available by default,
// ungated"; the first release had it wait for The Tree's tower).
//
// Riding. The rider's PC walks the dinosaur: the move stick forward walks then runs it (up to Top: the long-neck 5.5 m/s,
// the plated one 5, the three-horned 7.5; the game's sprint is 3.5), back stops it; the stick's sideways axis (A and D)
// turns it; the rider looks round freely. It steps round trunks, rocks and walls ahead (rays ahead of its body:
// dinosaurs have no colliders) and along the shore, and stops where neither side is clear or the slope is too steep. It reports where it is ten times a second ("rpose"); the
// host publishes it with the other dinosaurs (mode 5, after whom, the heading) and every other PC follows. The rider is
// out of reach of the other dinosaurs. Jump gets off: the player is set on the ground beside it, with no fall daze.
// A dinosaur stunned by a light gun or knocked out by the monster throws its rider.
//
// After a ride it walks back to where its calm walk is, if that is near and the way is dry; otherwise it stays where it
// was left, grazing (mode 7, still rideable), until nobody is near it or its home, and then it is home again.
//
// Tests: TestRide k (sit in dinosaur k's saddle now, from anywhere, no sneaking), TestIdle k (host: dinosaur k stands where
// it is, as if left by a rider), TestStun k (host: stunned), TestRideStick, TestRideYaw (a heading; NaN follows the view),
// RideOff; RideState, RideLast, SneakState, Alert (this player's alert for the nearest dinosaur).
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace WinterWalk
{
    public partial class DinoDriver
    {
        public static float SeeRange = 18f, SeeCrouched = 5f, StepRange = 9f, RunRange = 16f, SeeCone = 65f;
        public static float MountReach = 3.4f, WarySeconds = 8f, ShySeconds = 4f, ShySpeed = 3.5f;
        public static float RideTurn = 75f, RideTurnPerDegree = 1.6f, RideAccel = 2.5f, RideBrake = 5f;
        public static float LeftNobody = 70f;          // a dinosaur left after a ride goes home once nobody is this near it or its home
        public static float[] Top = { 5.5f, 5f, 7.5f };
        public static int TestRide = -1, TestIdle = -1, TestStun = -1;
        // for filming (tools\record\dinos.py): TestPlace k sets dinosaur k down at (TestPlaceX, TestPlaceZ) facing TestPlaceYaw, as
        // if a rider had left it there (host); TestActDino k makes it do TestAct (Act.*: 1 graze, 2 look, 3 lie, 4 stunned, 6
        // shake, 7 bellow) whatever its schedule says
        public static int TestPlace = -1, TestActDino = -1, TestAct;
        public static int RigWatch = -1; public static string RigInfo = "";      // dinosaur k's rig, read out (QuadRig.Info)
        public static float TestPlaceX, TestPlaceZ, TestPlaceYaw;
        public static float TestRideStick, TestRideYaw = float.NaN;
        public static bool RideOff;
        public static string RideState = "not riding", RideLast = "", SneakState = "";
        public static float Alert;                     // read-only: this player's alert for the nearest calm dinosaur
        internal static Transform Mount;                   // the one this PC's player rides (Travellers)
        public static bool RidingDino;                 // read-only: this PC's player rides one

        // per species: half the body's length and width, and heights over the ground of the rays that look ahead
        static readonly float[] HalfLength = { 2.2f, 1.9f, 1.75f }, HalfWidth = { 1.2f, 0.95f, 1.0f };
        static readonly float[][] RayHeights = { new[] { 0.8f, 2.2f, 3.6f }, new[] { 0.6f, 1.5f, 2.3f }, new[] { 0.6f, 1.4f, 2.2f } };
        static readonly float[] Pitch = { 0.72f, 1.0f, 1.2f };

        int riding = -1; bool rSeated;
        Vector2 rPos; float rHeading, rSpeed; double rSince; float rSent, rAheadAt; bool rAheadOk = true; string rStop = "";
        bool rideUseWas; int sideAction = -2;
        float thumpAt = -10f, nextClick, fallBackAt = -1f, walkSpeed, quietUntil; bool fallSaved, fallWas;
        Vector3 lastMp;
        bool ordersDirty;

        static bool CalmMode(int m) => m == 0 || m == 2 || m == 7;

        // ---- input ----
        static int FindAction(params string[] names)
        {
            try
            {
                for (int id = 0; id < 256; id++)
                {
                    Rewired.InputAction a = Rewired.ReInput.mapping.GetAction(id);
                    if (a == null || a.name == null) continue;
                    string n = a.name.ToLowerInvariant().Replace(" ", "");
                    foreach (string want in names) if (n == want) return a.id;
                }
            }
            catch (Exception) { }
            return -1;
        }
        float SideStick()
        {
            if (sideAction == -2) sideAction = FindAction("movex", "movehorizontal", "horizontal");
            try { if (sideAction >= 0) { Rewired.Player p = Rewired.ReInput.players.GetPlayer(0); if (p != null) return p.GetAxis(sideAction); } } catch (Exception) { sideAction = -1; }
            return 0f;
        }

        // ---- the saddle ----
        static void Saddle(Dino d)
        {
            if (d.saddle == null) d.saddle = d.root.Find("Saddle");
            if (d.saddle != null && d.pose == null) { try { d.pose = d.saddle.GetComponentInChildren<PlayerPose>(true); } catch (Exception) { } }
        }
        static PlayerCharacter Occupant(Dino d) { try { return d.pose != null ? d.pose.occupant : null; } catch (Exception) { return null; } }

        // ---- sneaking (this PC's player) ----
        bool Sees(Dino d, Vector3 eye, double now)
        {
            if (now < d.clearUntil) return d.clear;
            d.clearUntil = now + 0.25;
            Vector3 from = d.head != null ? d.head.position + Vector3.up * 0.3f : d.root.position + Vector3.up * 2.5f;
            Vector3 to = eye - from;
            float len = to.magnitude;
            d.clear = true;
            if (len < 0.5f) return true;
            foreach (RaycastHit hit in Physics.RaycastAll(from, to / len, len - 0.4f, ~0, QueryTriggerInteraction.Ignore))
                if (hit.rigidbody == null) { d.clear = false; break; }      // ground, a cabin, rock or a trunk between them (not players or carried things)
            return d.clear;
        }

        void Sneak(PlayerCharacter me, uint myId, double now, float dt)
        {
            Vector3 mp = me.transform.position;
            Vector3 eye = me.cameraTransform != null ? me.cameraTransform.position : mp + Vector3.up * 0.6f;
            bool crouched = false, sprint = false, seated = riding >= 0;
            try
            {
                crouched = me.croucher != null && me.croucher.localTrueCrouchness > 0.5f;
                sprint = me.sprinter != null && me.sprinter.isSprinting;
                if (me.poser != null && me.poser.currentPose != null) seated = true;
            }
            catch (Exception) { }
            // how fast they go, from where they are (the body's velocity reads 0 while the game walks it)
            float mx = mp.x - lastMp.x, mz = mp.z - lastMp.z;
            float moved = dt > 0f ? (float)Math.Sqrt(mx * mx + mz * mz) / dt : 0f;
            lastMp = mp;
            if (moved < 20f) walkSpeed += (moved - walkSpeed) * Mathf.Clamp01(dt * 6f);      // (not a teleport)
            float speed = walkSpeed;
            // just off a dinosaur's back (the jump that gets them off is a thump), nothing is noticed for a moment
            if (Time.unscaledTime < quietUntil) seated = true;
            bool thump = Time.unscaledTime - thumpAt < 0.05f + dt;
            float nearest = 1e9f; Alert = 0f;
            string say = "";
            for (int i = 0; i < dinos.Count; i++)
            {
                Dino d = dinos[i];
                if (seated || !CalmMode(d.mode) || !d.root.gameObject.activeSelf || PlaneDriver.Flying) { d.alert = Mathf.Max(0f, d.alert - dt * 0.5f); continue; }
                float dx = mp.x - d.shown.x, dz = mp.z - d.shown.y;
                float dist = (float)Math.Sqrt(dx * dx + dz * dz);
                if (dist > 30f || Math.Abs(mp.y - d.ground) > 40f) { d.alert = Mathf.Max(0f, d.alert - dt * 0.3f); continue; }
                float h = d.heading * Mathf.Deg2Rad;
                float ahead = dist > 0.01f ? ((float)Math.Sin(h) * dx + (float)Math.Cos(h) * dz) / dist : 1f;
                bool front = ahead > (float)Math.Cos(SeeCone * Mathf.Deg2Rad);
                float see = (crouched ? SeeCrouched : SeeRange) * (d.grazing ? 0.5f : 1f);
                float rate = 0f; string why = "";
                if (front && dist < see && Sees(d, eye, now)) { rate += 1.2f * (1f - dist / see) + 0.3f; why += "sees "; }
                if (!crouched && speed > 1.2f && dist < (sprint || speed > 3f ? RunRange : StepRange)) { rate += 0.7f; why += "steps "; }
                if (Noise > 0.05f && dist < 20f) { rate += Noise * 1.5f * (1f - dist / 20f); why += "noise "; }
                if (thump && dist < 20f) { d.alert += 0.6f * (1f - dist / 20f); why += "jump "; }
                d.alert = rate > 0f ? d.alert + rate * dt : Mathf.Max(0f, d.alert - 0.3f * dt);
                if (dist < nearest) { nearest = dist; Alert = d.alert; say = "dinosaur " + i + " " + dist.ToString("0.0") + " m" + (front ? " (ahead of it)" : " (behind it)") + (d.grazing ? " grazing" : "") + ": alert " + d.alert.ToString("0.00") + (why != "" ? " (" + why.Trim() + ")" : "") + (crouched ? ", crouched" : ""); }
                if (d.alert >= 1f)
                {
                    d.alert = 0f;
                    d.wary = now + WarySeconds;
                    RideLast = "dinosaur " + i + " noticed this player (" + why.Trim() + ") at " + dist.ToString("0.0") + " m";
                    Diag.Event("dinosaurs: " + RideLast);
                    Report("startle " + myId + " " + i);
                }
            }
            SneakState = say;
        }

        // ---- getting on ----
        // whether this PC's player looks at a calm dinosaur within reach (a press of use then gets on it: the hookshot does not
        // fire, HookshotDriver.Fire)
        static DinoDriver live;
        internal static bool MountAimedNow()
        {
            try
            {
                if (live == null || RideOff) return false;
                PlayerCharacter me = null;
                var id = Mirror.NetworkClient.localPlayer;
                if (id != null) me = id.GetComponent<PlayerCharacter>();
                if (me == null) return false;
                int k = live.Aimed(me);
                return k >= 0 && CalmMode(live.dinos[k].mode);
            }
            catch (Exception) { return false; }
        }

        int Aimed(PlayerCharacter me)
        {
            Transform cam = me.cameraTransform;
            if (cam == null) { Camera c = Camera.main; if (c == null) return -1; cam = c.transform; }
            Vector3 from = cam.position, aim = cam.forward;
            float best = MountReach; int found = -1;
            for (int i = 0; i < dinos.Count; i++)
            {
                Dino d = dinos[i];
                if (!d.root.gameObject.activeSelf || (d.root.position - from).sqrMagnitude > 15f * 15f) continue;
                foreach (var (part, bounds) in d.boltTargets)
                {
                    var ray = new Ray(part.InverseTransformPoint(from), part.InverseTransformVector(aim));
                    if (!bounds.IntersectRay(ray, out float impact)) continue;
                    float metres = (part.TransformPoint(ray.GetPoint(impact)) - from).magnitude;      // (a hit box is scaled)
                    if (metres < best) { best = metres; found = i; }
                }
                // the torso's box down to 2.5 m below its feet ("Hit Mount"): a look under its belly, between its legs, from
                // lower ground behind it, takes it
                if (d.mountBox != null)
                {
                    var ray = new Ray(d.mountBox.InverseTransformPoint(from), d.mountBox.InverseTransformVector(aim));
                    // (the ray's length is measured in the box's own space, which is scaled: back into metres)
                    if (UnitBox.IntersectRay(ray, out float impact))
                    {
                        float metres = (d.mountBox.TransformPoint(ray.GetPoint(impact)) - from).magnitude;
                        if (metres < best) { best = metres; found = i; }
                    }
                }
            }
            return found;
        }

        void TryMount(PlayerCharacter me, uint myId, int i, double now, bool test)
        {
            Dino d = dinos[i];
            Saddle(d);
            // (a light gun or the hookshot in hand does not stop it since 2026-12-12: point blank at a calm dinosaur, use gets on
            // and neither fires (FireCrossbow, HookshotDriver.Fire: MountAimedNow). Until then they fired, and a player holding a
            // light gun pressed use at a dinosaur 13 times and stunned it every time: "There's no way to click on the dinosaurs")
            string no = d.pose == null ? "it has no saddle (the Dinosaurs pack is older than this plugin)"
                : RideOff ? "riding is switched off (RideOff)"
                : !test && !CalmMode(d.mode) ? "it is busy (mode " + d.mode + ")"
                : !test && now < d.wary ? "it is wary of this player for " + (d.wary - now).ToString("0") + " s more"
                : Occupant(d) != null ? "someone rides it"
                : null;
            if (no != null) { if (no != "") RideLast = "dinosaur " + i + ": " + no; return; }
            if (!PlaneDriver.EnterPose(me, d.pose, out string why)) { RideLast = "dinosaur " + i + ": could not sit: " + why; return; }
            riding = i; rSeated = false; rSince = now; rPos = d.shown; rHeading = d.heading; rSpeed = 0f; rSent = 0f; rStop = "";
            RideLast = "got on dinosaur " + i + (test ? " (test)" : "");
            Diag.Event("dinosaurs: " + RideLast);
            Report("ride " + myId + " " + i);
        }

        static readonly Bounds UnitBox = new Bounds(Vector3.zero, Vector3.one);

        static Transform Deep(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++) { Transform f = Deep(t.GetChild(i), name); if (f != null) return f; }
            return null;
        }

        // the hit boxes: every empty named "Hit ..." under a dinosaur, a unit cube in its own (scaled) space
        static void CollectHits(Transform t, Dino d)
        {
            if (t.name.StartsWith("Hit ", StringComparison.Ordinal))
            {
                if (t.name == "Hit Mount") d.mountBox = t; else d.boltTargets.Add((t, UnitBox));
                return;
            }
            for (int i = 0; i < t.childCount; i++) CollectHits(t.GetChild(i), d);
        }

        // ---- what a dinosaur is doing, for its rig (all PCs alike where it matters: the clock, its segment, positions) ----
        void Behave(Dino d, int index, double now, bool moving, float stood, float standing, int segment, ref Drive drv)
        {
            float t = (float)now;
            uint h = Hash(index * 31 + 7, segment);
            drv.act = Act.Walk;
            bool calm = CalmMode(d.mode);
            switch (d.mode)
            {
                case 0:
                    if (!moving)
                    {
                        // a stop on its walk: a look round, then grazing (or, one stop in five that is long enough, lying down
                        // for a while), and a look round again before it moves on; now and then a shake first
                        bool lie = standing > 14f && h % 5 == 0;
                        if (h % 7 == 3 && stood < 1.4f) drv.act = Act.Shake;
                        else if (lie) drv.act = stood > 1.5f && stood < standing - 3.5f ? Act.Lie : Act.Look;
                        else drv.act = stood > 2.2f && stood < standing - 2.5f ? Act.Graze : Act.Look;
                    }
                    break;
                case 1:
                    drv.alert = 1f;
                    drv.jaw = Mathf.Sin(t * 2.3f + index) > 0.55f ? 0.8f : 0f;
                    PlayerCharacter prey = PlayerById(d.target);
                    if (prey != null) { drv.hasLook = true; drv.look = prey.transform.position; }
                    break;
                case 3: drv.act = Act.Stunned; break;
                case 4: drv.act = Act.Out; break;
                case 5:
                    drv.alert = 0.3f;
                    drv.headYaw = Mathf.Clamp(drv.turn * 0.25f, -30f, 30f);      // it looks into its turns
                    break;
                case 6:
                    {
                        // startled: it rears and bellows, then trots off with its head high
                        float since = (float)(now - d.shySince);
                        drv.alert = 1f;
                        if (since < 0.9f) { drv.rear = 15f * Mathf.Sin(Mathf.PI * since / 0.9f); drv.act = Act.Bellow; }
                        PlayerCharacter who = PlayerById(d.target);
                        if (who != null && since < 1.5f) { drv.hasLook = true; drv.look = who.transform.position; }
                        break;
                    }
                case 7:
                    {
                        // left where a rider got off: it grazes, looks up now and then, and after a while lies down
                        float since = (float)(now - d.t0);
                        drv.act = since > 45f ? Act.Lie : Mathf.Repeat(since, 20f) > 16f ? Act.Look : Act.Graze;
                        break;
                    }
            }
            if (calm && drv.act != Act.Lie && drv.act != Act.Shake)
            {
                // what it looks at: this PC's player creeping up, once it half notices them (only here); else whoever is
                // near (players are where every PC sees them); else another dinosaur near it (a greeting)
                if (d.alert > 0.4f && meShown != null)
                {
                    drv.hasLook = true; drv.look = meShown.transform.position + Vector3.up * 0.6f;
                    drv.alert = Mathf.Clamp01((d.alert - 0.4f) / 0.5f);
                    if (drv.act == Act.Graze) drv.act = Act.Look;
                }
                else
                {
                    float best = 11f * 11f; Vector3 at = default; bool any = false;
                    try
                    {
                        var all = PlayerCharacter.allPlayerCharacters;
                        for (int i = 0; all != null && i < all.Count; i++)
                        {
                            PlayerCharacter pc = all[i];
                            if (pc == null) continue;
                            Vector3 p = pc.transform.position;
                            if (Math.Abs(p.y - d.ground) > 40f) continue;
                            float dx = p.x - d.shown.x, dz = p.z - d.shown.y, dd = dx * dx + dz * dz;
                            if (dd < best) { best = dd; at = p + Vector3.up * 0.6f; any = true; }
                        }
                    }
                    catch (Exception) { }
                    if (!any)
                        for (int i = 0; i < dinos.Count; i++)
                        {
                            Dino o = dinos[i];
                            if (o == d || !o.root.gameObject.activeSelf || o.head == null) continue;
                            float dx = o.shown.x - d.shown.x, dz = o.shown.y - d.shown.y, dd = dx * dx + dz * dz;
                            if (dd < 9f * 9f && dd < best) { best = dd; at = o.head.position; any = true; }
                        }
                    if (any && (drv.act != Act.Graze || best < 7f * 7f)) { drv.hasLook = true; drv.look = at; if (drv.act == Act.Graze) drv.act = Act.Look; }
                }
            }
            if (TestActDino == index) drv.act = TestAct;
            d.grazing = drv.act == Act.Graze || drv.act == Act.Lie;
        }

        // ---- riding (the rider's PC) ----
        bool Blocked(Dino d, Vector2 at, Vector2 dir, float step)
        {
            float reach = HalfLength[d.kind] + step + 0.4f;
            Vector3 fwd = new Vector3(dir.x, 0f, dir.y), side = new Vector3(dir.y, 0f, -dir.x) * (HalfWidth[d.kind] * 0.8f);
            float[] heights = RayHeights[d.kind];
            for (int k = 0; k < heights.Length + 2; k++)
            {
                Vector3 o = new Vector3(at.x, d.ground + (k < heights.Length ? heights[k] : heights[1]), at.y) + (k == heights.Length ? side : k == heights.Length + 1 ? -side : Vector3.zero);
                foreach (RaycastHit hit in Physics.RaycastAll(o, fwd, reach, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.rigidbody != null) continue;      // players, carried things
                    Collider c = hit.collider;
                    if (c == null || c.name == "FloatFloorCollider" || c.name.StartsWith("Island ") || c.TryCast<TerrainCollider>() != null) continue;      // the ground: slopes are Walkable's
                    rStop = "stopped by " + c.name;
                    return true;
                }
            }
            return false;
        }

        bool Walkable(Dino d, Vector2 at, Vector2 dir)
        {
            float run = HalfLength[d.kind] + 0.8f;
            Vector2 p = at + dir * run;
            if (!GroundAt(p, d.ground, out float y)) { rStop = "no ground ahead"; return false; }
            if (y < 1.2f) { rStop = "water ahead"; return false; }
            float rise = y - d.ground;
            if (rise > run * 0.84f) { rStop = "too steep up"; return false; }      // (40 degrees)
            if (-rise > run * 1.2f) { rStop = "too steep down"; return false; }    // (50 degrees)
            return true;
        }

        void Ride(PlayerCharacter me, uint myId, bool host, double now, float dt)
        {
            Dino d = dinos[riding];
            PlayerPose cur = null;
            try { cur = me.poser != null ? me.poser.currentPose : null; } catch (Exception) { }
            bool inSaddle = cur != null && d.pose != null && cur.Pointer == d.pose.Pointer;
            if (!rSeated)
            {
                if (inSaddle) rSeated = true;
                else { if (now - rSince > 2.0) { RideLast = "dinosaur " + riding + ": the seat did not take"; riding = -1; } return; }
            }
            if (!inSaddle) { GotOff(me, myId, "jumped off", true); return; }
            if (d.mode == 3 || d.mode == 4) { Throw(me, myId, d.mode == 3 ? "it was stunned" : "it was knocked out"); return; }
            if (!host && now - rSince > 3.0 && (d.mode != 5 || d.target != myId)) { Throw(me, myId, "the host did not let it be ridden"); return; }

            float stick = TestRideStick != 0f ? TestRideStick : PlaneDriver.Stick();
            float top = Top[Mathf.Clamp(d.kind, 0, 2)];
            float want = stick > 0.1f ? top * Mathf.Clamp01(stick) : stick < -0.3f ? -1.2f : 0f;
            rSpeed = Mathf.MoveTowards(rSpeed, want, (Mathf.Abs(want) > Mathf.Abs(rSpeed) ? RideAccel : RideBrake) * dt);
            // turning: the move stick's sideways axis (A and D), standing or walking. Not by the view: a seated rider's view
            // turns with the seat, so a look aside kept it turning until the rider looked ahead again (as the planes do;
            // tried on 2026-12-10, it circled), and a rider should be free to look round
            float rate = 0f, sideways = SideStick();
            if (Math.Abs(sideways) > 0.15f) rate = sideways * RideTurn;
            else if (!float.IsNaN(TestRideYaw)) rate = Mathf.Clamp(Mathf.DeltaAngle(rHeading, TestRideYaw) * RideTurnPerDegree, -RideTurn, RideTurn);
            rHeading = Mathf.Repeat(rHeading + rate * dt, 360f);
            float hr = rHeading * Mathf.Deg2Rad;
            Vector2 fwd = new Vector2((float)Math.Sin(hr), (float)Math.Cos(hr));
            Vector2 dir = rSpeed >= 0f ? fwd : -fwd;
            float step = Math.Abs(rSpeed) * dt;
            if (step > 1e-4f)
            {
                if (Time.unscaledTime >= rAheadAt) { rAheadAt = Time.unscaledTime + 0.1f; rAheadOk = Walkable(d, rPos, dir); }
                bool moved = false;
                if (rAheadOk && !Blocked(d, rPos, dir, step)) { rPos += dir * step; moved = true; }
                else
                {
                    // a trunk, a rock, a wall or the shore ahead: it steps round it, or along it, if one side is clear, slower,
                    // turning that way
                    foreach (float turn in new[] { 28f, -28f, 55f, -55f })
                    {
                        float a = turn * Mathf.Deg2Rad;
                        Vector2 side = new Vector2(dir.x * (float)Math.Cos(a) + dir.y * (float)Math.Sin(a), -dir.x * (float)Math.Sin(a) + dir.y * (float)Math.Cos(a));
                        if (Blocked(d, rPos, side, step) || !Walkable(d, rPos, side)) continue;
                        rPos += side * step * 0.6f;
                        if (rSpeed > 0f) rHeading = Mathf.Repeat(rHeading + turn * Mathf.Clamp01(dt * 2f), 360f);
                        rSpeed *= 1f - Mathf.Clamp01(dt * 1.5f);
                        moved = true;
                        break;
                    }
                }
                if (!moved)
                {
                    if (Math.Abs(rSpeed) > 2f) Diag.Event("dinosaurs: dinosaur " + riding + " " + rStop + " at " + Math.Abs(rSpeed).ToString("0.0") + " m/s");
                    rSpeed = 0f; rAheadAt = 0f;
                }
            }
            Vector2 vel = dir * Math.Abs(rSpeed);
            if (host)
            {
                d.mode = 5; d.target = myId; d.pos = rPos; d.h0 = rHeading; d.reportedAt = now;
                if (now - d.t0 > 0.1) { d.t0 = now; d.p0 = rPos; d.v0 = vel; ordersDirty = true; }
            }
            else if (Time.unscaledTime >= rSent + 0.1f)
            {
                rSent = Time.unscaledTime;
                Report(FormattableString.Invariant($"rpose {myId} {riding} {rPos.x:0.00} {rPos.y:0.00} {rHeading:0.0} {vel.x:0.00} {vel.y:0.00}"));
            }
            RideState = "riding dinosaur " + riding + " at " + Math.Abs(rSpeed).ToString("0.0") + " m/s, heading " + rHeading.ToString("0") + (rStop != "" && rSpeed == 0f ? " (" + rStop + ")" : "");
        }

        void Throw(PlayerCharacter me, uint myId, string why)
        {
            try { if (me.poser != null && me.poser.currentPose != null) me.actions.ActionExitPose(); } catch (Exception) { }
            GotOff(me, myId, why, true);
        }

        // off: set down on the ground beside it (from a long-neck's back the drop would daze them and they would drop what
        // they hold), the side that is clear
        void GotOff(PlayerCharacter me, uint myId, string why, bool place)
        {
            int i = riding;
            riding = -1; rSpeed = 0f;
            quietUntil = Time.unscaledTime + 4f;
            RideLast = "got off dinosaur " + i + " (" + why + ")";
            Diag.Event("dinosaurs: " + RideLast);
            Report("unride " + myId + " " + i);
            if (!place || i < 0 || i >= dinos.Count) return;
            Dino d = dinos[i];
            try
            {
                Vector3 c = new Vector3(d.shown.x, d.ground + 1.2f, d.shown.y);
                Quaternion turn = Quaternion.Euler(0f, d.heading, 0f);
                // (the clear side whose ground a player can walk on, else the first clear side: a dinosaur grazing on a 50 degree
                // hillside set its rider down where the game gave them no grip, 2026-12-12)
                Vector3 spot = Vector3.zero, firstClear = Vector3.zero; bool found = false, anyClear = false;
                foreach (Vector3 way in new[] { turn * Vector3.left, turn * Vector3.right, turn * Vector3.back, turn * Vector3.forward })
                {
                    float out_ = way == turn * Vector3.back || way == turn * Vector3.forward ? HalfLength[d.kind] + 1.0f : HalfWidth[d.kind] + 0.9f;
                    bool hit = false;
                    foreach (RaycastHit h in Physics.RaycastAll(c, way, out_ + 0.4f, ~0, QueryTriggerInteraction.Ignore)) if (h.rigidbody == null) { hit = true; break; }
                    if (hit) continue;
                    Vector3 candidate = c + way * out_;
                    if (!anyClear) { anyClear = true; firstClear = candidate; }
                    if (Physics.Raycast(candidate + Vector3.up * 3f, Vector3.down, out RaycastHit below, 12f, ~0, QueryTriggerInteraction.Ignore) && below.normal.y >= 0.77f)
                    { spot = candidate; found = true; break; }
                }
                if (!found) spot = anyClear ? firstClear : c;
                float gy = GroundBelow(spot + Vector3.up * 3f);
                Vector3 at = new Vector3(spot.x, gy + 1.0f, spot.z);
                if (me.faller != null) { if (!fallSaved) { fallWas = me.faller.ignoreFalling; fallSaved = true; } me.faller.ignoreFalling = true; fallBackAt = Time.unscaledTime + 1.5f; }
                try { if (me.faller != null) me.faller.ClearNextFall(); } catch (Exception) { }
                Diag.Touched("dinosaur ride");
                me.transform.position = at;
                if (me.rb != null) { me.rb.position = at; me.rb.linearVelocity = Vector3.zero; }
            }
            catch (Exception e) { Plugin.L.LogWarning("Winter Walk: dinosaurs: could not set the rider down: " + e.Message); }
        }

        // ---- each frame, every PC ----
        void Riding(PlayerCharacter me, bool host, double now, float dt)
        {
            RidingDino = riding >= 0; Mount = riding >= 0 && riding < dinos.Count ? dinos[riding].root : null;
            if (fallBackAt >= 0f && Time.unscaledTime >= fallBackAt)
            {
                fallBackAt = -1f;
                try { if (me != null && me.faller != null && fallSaved) { me.faller.ClearNextFall(); me.faller.ignoreFalling = JetpackDriver.Worn || HookshotDriver.Pulling ? me.faller.ignoreFalling : fallWas; } } catch (Exception) { }
                fallSaved = false;
            }
            if (Time.unscaledTime >= nextClick)
            {
                // nobody clicks a saddle (its click box is a speck inside the body anyway; SeatReach turns a rider's own back on)
                nextClick = Time.unscaledTime + 2f;
                foreach (Dino d in dinos)
                {
                    Saddle(d);
                    Transform t = d.saddle != null ? d.saddle.Find("trigger") : null;
                    Collider box = t != null ? t.GetComponent<Collider>() : null;
                    if (box != null && box.enabled) box.enabled = false;
                }
            }
            if (host) HostTests(now);
            if (me == null) { riding = -1; return; }
            uint myId = NetId(me);
            if (riding >= dinos.Count) riding = -1;
            Sneak(me, myId, now, dt);
            bool use = UseHeld(), pressed = use && !rideUseWas;      // (UseHeld: DinoDriver.Missile.cs)
            rideUseWas = use;
            if (TestRide >= 0 && TestRide < dinos.Count) { int k = TestRide; TestRide = -1; if (riding < 0) TryMount(me, myId, k, now, true); }
            else if (pressed && riding < 0)
            {
                bool seated = false;
                try { seated = me.poser != null && me.poser.currentPose != null; } catch (Exception) { }
                int k = seated ? -1 : Aimed(me);
                if (k >= 0) TryMount(me, myId, k, now, false);
            }
            if (riding >= 0) Ride(me, myId, host, now, dt);
            else RideState = "not riding";
            RidingDino = riding >= 0; Mount = riding >= 0 && riding < dinos.Count ? dinos[riding].root : null;
        }

        void HostTests(double now)
        {
            if (TestIdle >= 0 && TestIdle < dinos.Count) { Dino d = dinos[TestIdle]; Leave(d, now); RideLast = "test: dinosaur " + TestIdle + " stands where it is"; TestIdle = -1; ordersDirty = true; }
            if (TestPlace >= 0 && TestPlace < dinos.Count)
            {
                Dino d = dinos[TestPlace];
                Leave(d, now);
                d.pos = d.p0 = d.shown = new Vector2(TestPlaceX, TestPlaceZ);
                d.h0 = d.heading = d.lastHeading = TestPlaceYaw;
                if (GroundAt(d.pos, d.ground + 200f, out float gy)) d.ground = gy;
                RideLast = "test: dinosaur " + TestPlace + " set down at " + d.pos;
                TestPlace = -1; ordersDirty = true;
            }
            if (TestStun >= 0 && TestStun < dinos.Count) { Dino d = dinos[TestStun]; GoHome(d, now); d.pos = d.p0 = d.shown; d.mode = 3; RideLast = "test: dinosaur " + TestStun + " stunned"; TestStun = -1; ordersDirty = true; }
        }

        // ---- the host ----
        void Leave(Dino d, double now) { d.mode = 7; d.t0 = now; d.p0 = d.pos = d.shown; d.v0 = Vector2.zero; d.target = 0; d.h0 = d.heading; d.annoyed = 0f; }

        void EndRide(Dino d, int i, double now, string why)
        {
            Vector2 calm = Wander(d, i, now, out _, out _);
            bool walk = (calm - d.pos).magnitude < 80f && LandTo(d.pos, calm, d.ground);
            if (walk) GoHome(d, now); else Leave(d, now);
            ordersDirty = true;
            Plugin.L.LogInfo("Winter Walk: dinosaur " + i + "'s ride ended (" + why + "); it " + (walk ? "walks home" : "stays where it is until nobody is near"));
        }

        void Startle(Dino d, int i, uint who, double now)
        {
            if (!CalmMode(d.mode)) return;
            PlayerCharacter pc = PlayerById(who);
            Vector2 from = pc != null ? new Vector2(pc.transform.position.x, pc.transform.position.z) : d.pos - new Vector2((float)Math.Sin(d.heading * Mathf.Deg2Rad), (float)Math.Cos(d.heading * Mathf.Deg2Rad));
            Vector2 away = d.pos - from;
            away = away.sqrMagnitude > 0.01f ? away.normalized : Vector2.up;
            Vector2 go = Vector2.zero;
            foreach (float turn in new[] { 0f, 40f, -40f, 80f, -80f, 120f, -120f })
            {
                float a = turn * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(away.x * (float)Math.Cos(a) - away.y * (float)Math.Sin(a), away.x * (float)Math.Sin(a) + away.y * (float)Math.Cos(a));
                Vector2 end = d.pos + dir * ShySpeed * ShySeconds;
                if (GroundAt(end, d.ground, out float y) && y > 1.5f && Mathf.Abs(y - d.ground) < 6f && LandTo(end, d.pos, d.ground)) { go = dir; break; }
            }
            d.mode = 6; d.target = who; d.t0 = now; d.p0 = d.pos; d.v0 = go * ShySpeed; d.annoyed = 0f;
            d.h0 = go.sqrMagnitude > 0.01f ? Mathf.Atan2(go.x, go.y) * Mathf.Rad2Deg : d.heading;
            d.shySince = now;
            ordersDirty = true;
            Last = "dinosaur " + i + " shies away from player " + who;
        }

        // reports: "ride <id> <k>", "rpose <id> <k> x z heading vx vz", "unride <id> <k>", "startle <id> <k>"
        bool RideReport(string[] w, double now)
        {
            if (w.Length < 3 || !uint.TryParse(w[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out uint id) || !int.TryParse(w[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int k) || k < 0 || k >= dinos.Count) return false;
            Dino d = dinos[k];
            if (w[0] == "startle") { Startle(d, k, id, now); return true; }
            if (w[0] == "unride") { if (d.mode == 5 && d.target == id) EndRide(d, k, now, "the rider got off"); return true; }
            if (w[0] == "ride" || w[0] == "rpose")
            {
                if (d.mode == 3 || d.mode == 4 || (d.mode == 5 && d.target != id)) return true;      // stunned, knocked out, or someone else's
                if (d.mode != 5) { d.mode = 5; d.target = id; d.t0 = now; d.p0 = d.pos; d.v0 = Vector2.zero; d.h0 = d.heading; d.annoyed = 0f; ordersDirty = true; }
                d.reportedAt = now;
                if (w[0] == "rpose" && w.Length >= 8)
                {
                    float x = P(w[3]), z = P(w[4]), h = P(w[5]), vx = P(w[6]), vz = P(w[7]);
                    if (float.IsFinite(x) && float.IsFinite(z) && float.IsFinite(h) && float.IsFinite(vx) && float.IsFinite(vz))
                    { d.pos = d.p0 = new Vector2(x, z); d.h0 = h; d.v0 = new Vector2(vx, vz); d.t0 = now; ordersDirty = true; }
                }
                return true;
            }
            return false;
        }

        // Decide's part for modes 5 to 7 (true: the orders changed)
        bool DecideRide(Dino d, int i, double now, float dt)
        {
            if (d.mode == 5)
            {
                if (riding == i) return false;      // (the host rides it: Ride keeps it)
                PlayerCharacter occ = Occupant(d);
                if ((occ == null || NetId(occ) != d.target) && now - d.reportedAt > 1.5) { EndRide(d, i, now, occ == null ? "nobody in the saddle" : "someone else in the saddle"); return true; }
                if (now - d.reportedAt > 0.5) d.v0 = Vector2.zero;      // a rider not heard from: it stands
                return false;
            }
            if (d.mode == 6)
            {
                if (now - d.shySince >= ShySeconds) { GoHome(d, now); return true; }
                d.pos += d.v0 * dt;
                if (now - d.t0 > 0.4) { d.t0 = now; d.p0 = d.pos; return true; }
                return false;
            }
            if (d.mode == 7)
            {
                if (now < d.leftCheck) return false;
                d.leftCheck = now + 1.0;
                Vector2 calm = Wander(d, i, now, out _, out _);
                var all = PlayerCharacter.allPlayerCharacters;
                for (int p = 0; all != null && p < all.Count; p++)
                {
                    PlayerCharacter pc = all[p];
                    if (pc == null) continue;
                    Vector2 at = new Vector2(pc.transform.position.x, pc.transform.position.z);
                    if ((at - d.pos).sqrMagnitude < LeftNobody * LeftNobody || (at - calm).sqrMagnitude < LeftNobody * LeftNobody) return false;
                }
                d.mode = 0; d.annoyed = 0f; d.shown = calm;      // home again, unseen
                Plugin.L.LogInfo("Winter Walk: dinosaur " + i + " is home again (nobody near where it was left)");
                return true;
            }
            return false;
        }

        // the host also notices a seat taken without a report (a joiner's "ride" lost): mode 5 for whoever sits there
        bool SeatedWithoutWord(Dino d, double now)
        {
            if (!CalmMode(d.mode) && d.mode != 6) return false;
            PlayerCharacter occ = Occupant(d);
            if (occ == null) return false;
            d.mode = 5; d.target = NetId(occ); d.t0 = now; d.p0 = d.pos; d.v0 = Vector2.zero; d.h0 = d.heading; d.reportedAt = now;
            return true;
        }

        // ---- sounds: copies of the pack's sources at the level the game's sliders give ----
        Transform soundStore; float soundGain = 1f, nextSoundGain;
        // (measured on 2026-12-10 beside a long-neck on the lowland, ambience -38 dB, its peaks -33: the bellow -25 dB at a peak,
        // the snort -21 at 0.3, so 0.2)
        public static float SnortLevel = 0.2f, BellowLevel = 0.2f;
        void Sound(string name, Vector3 at, float level, float pitch)
        {
            try
            {
                if (soundStore == null && packRoot != null) soundStore = packRoot.transform.Find("Dino Sounds");
                if (soundStore == null) return;
                Transform proto = soundStore.Find("Dino Sound " + name);
                if (proto == null) return;
                float now = Time.realtimeSinceStartup;
                if (now >= nextSoundGain) { nextSoundGain = now + 1f; AudioSource s0 = proto.GetComponent<AudioSource>(); soundGain = s0 != null ? Mathf.Clamp01(s0.volume) : 1f; }
                GameObject copy = UnityEngine.Object.Instantiate((UnityEngine.Object)proto.gameObject).Cast<GameObject>();
                copy.name = "Dino Voice " + name; copy.SetActive(true);
                copy.transform.position = at;
                AudioSource source = copy.GetComponent<AudioSource>();
                if (source == null) { UnityEngine.Object.Destroy(copy); return; }
                source.playOnAwake = false; source.loop = false; source.pitch = pitch;
                source.volume = Mathf.Clamp01(level * soundGain);
                source.Play();
                UnityEngine.Object.Destroy(copy, (source.clip != null ? source.clip.length : 2f) / Mathf.Max(0.3f, pitch) + 0.3f);
            }
            catch (Exception) { }
        }

        // a change of mode as every PC sees it: a snort when it shies, a bellow when it is mounted
        void Voice(Dino d)
        {
            if (d.mode == d.shownMode) return;
            int was = d.shownMode;
            d.shownMode = d.mode;
            if (was < 0) return;
            Vector3 at = d.head != null ? d.head.position : d.root.position + Vector3.up * 2f;
            float pitch = Pitch[Mathf.Clamp(d.kind, 0, 2)];
            if (d.mode == 6) Sound("Snort", at, SnortLevel, pitch);
            else if (d.mode == 5) Sound("Bellow", at, BellowLevel, pitch * 0.9f);
        }
    }
}
