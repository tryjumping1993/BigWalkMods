// Winter Walk: the hookshot (the user, 2026-12-09: "a hookshot tool (a la the legend of zelda) ... that allows players to
// quickly drag themselves to any point in the world within 100m").
//
// The items are "Hookshot n" (Island Gear's tables: a barrel with a lens). It is made close to the grapple beam mod the
// user pointed at (Gogo Gadget Justice's "Grapple Beam Laser" for Big Walk: "traverse across terrain, reel into walls,
// and launch across distances on a crackling beam ... customizable movement boosts, fall-damage grace protection, and
// custom SFX support"; seen only in its demo video, never run). Held, a press of use fires a beam along the way this
// PC's player looks, out to Range (100 m) from the eyes; it arrives at once, a thin ice-blue line that crackles, with a
// glowing star where it strikes; the first solid thing it meets takes it, and the beam draws the player to that place,
// fast (up to PullSpeed, a ramp up and a gentle last few metres), where they stand if it was a floor, hang off the wall
// (and fall) if it was a wall, keeping Keep of their speed along a slope or a wall as a boost. A wall's top lip that is
// close above the strike is climbed ("Mantle"): the pull carries on over the edge and sets them on the top. Aimed at
// nothing in reach (sky, open sea, past 100 m) the beam flashes out and goes and nobody moves. Pressing jump or use again
// lets go, and they fly on with all the speed they had: that is the launch.
//
// All of it is this PC's own: the player is moved through its own Rigidbody with the game's mover held off (Driven.cs,
// as the skis and the jetpack do) and the game's networking shows the movement to the others. The beam other players
// see is told through DinoControl's reports and bolt channel (DinoDriver.Hook.cs: "hook", and a 9th word "h"). The pull
// checks its way every step with a bundle of rays round the body and ends against anything solid; it ends too when it
// makes no headway, or after MaxPullSeconds. While it runs, and until the player has landed after it (at most
// ProtectSeconds), the game's fall daze is off, since a daze drops what is held: the hookshot itself. The sounds are
// ours (tools\hooksound.py; the pack holds them on switched-off sources "Hook Sound Fire / Reel / Land" and this plays
// copies, at the level the game's sliders give). Config: HookshotRange, HookshotSpeed, HookshotBoost, HookshotVolume.
//
// Tests: `TestFire` (fire now, from the camera, held or not), `TestX/Y/Z` (aim at that point instead), `Range`,
// `PullSpeed`, `State`, `Last`, `Pulling`, `Phase`; the log's "hookshot:" lines say each shot and how it ended.
using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace WinterWalk
{
    public class HookshotDriver : MonoBehaviour
    {
        public HookshotDriver(IntPtr ptr) : base(ptr) { }

        public static float Range = 100f, MinRange = 2f;            // metres from the eyes: farther is a miss, nearer is nothing
        public static float ExtendSpeed = 2400f, RetractSpeed = 3000f; // the beam's flight out (100 m in 0.04 s) and its going
        public static float PullSpeed = 46f, PullAccel = 120f;       // the player's top speed and how quickly they reach it
        public static float Reload = 0.5f;                           // seconds between shots
        public static float Keep = 0.35f;                            // the share of the pull's speed a player keeps along a wall or slope on arriving
        public static float WallOff = 0.55f, FloorUp = 0.82f;         // where their origin ends: off a wall, over a floor (it rides 0.75 above the ground)
        public static float BodyRadius = 0.3f, MaxPullSeconds = 5f, ProtectSeconds = 8f;
        public static bool Off, Mantle = true;
        public static bool TestFire, TestDry, TestEcho;              // TestEcho: the host's word of this PC's own shot is drawn too, as a friend's would be; a dry shot only says what it would take (the log, Last) and moves nobody
        public static float TestX, TestY, TestZ;                     // aim here (world) instead of along the camera
        public static string State = "not loaded", Last = "";
        public static bool InHand;                                   // read-only: this PC's player holds a hookshot (DinoDriver.Ride does not mount on use then)
        public static bool Pulling;                                  // read by the jetpack, which does not fire during a pull
        public static int Phase;                                     // 0 idle, 1 beam out, 2 pulling, 3 beam going
        internal static HookshotDriver Instance;

        const int Points = 20;
        static readonly System.Random Rng = new System.Random();      // (it was seeded 2026: the same flicker every game start)

        // what rays may hit: everything but the layers the player and ghosts are on (as Unstuck)
        static readonly int Mask = ~((1 << 11) | (1 << 15));

        // the hookshot props in the packs (found by name; not GearItems' kinds, which the skis read)
        readonly List<Prop> props = new List<Prop>();
        float nextLook;
        GameObject headProto;         // the star at the strike
        Material chainMaterial;
        bool configRead;

        // a shot
        sealed class Shot
        {
            public Vector3 point, normal, hand;
            public bool hit;
            public List<Vector3> way = new List<Vector3>();
            public float dist, startedAt, pullSince, lastCheckT, lastCheckDist, speed;
            public int index, blocked;
            public bool heldAtFire, floor, sounded, landed; public float holdUntil;
            public Vector3 vel;
            public float jitterAt; public readonly float[] jx = new float[Points], jy = new float[Points];
            public AudioSource reel;
            public GameObject head, chain; public LineRenderer line;
            public Vector3 headAt, tip; public bool star;      // (tip, star: as the beam was last drawn)
            public string outcome = "";
        }
        Shot shot;
        float nextShot;
        bool useWas, jumpWas;
        int useAction = -2, jumpAction = -2;
        float protectUntil, landedSince = -1f;
        float nextHeldCheck; bool holding;

        // ---- input (Rewired, by action name: the companion's press reaches it too) ----
        bool Button(ref int action, string[] names, KeyCode fallback)
        {
            try
            {
                if (action == -2)
                {
                    action = -1;
                    for (int id = 0; id < 256 && action < 0; id++)
                    {
                        Rewired.InputAction a = Rewired.ReInput.mapping.GetAction(id);
                        if (a == null || a.name == null) continue;
                        string n = a.name.ToLowerInvariant().Replace(" ", "");
                        foreach (string want in names) if (n == want) { action = a.id; break; }
                    }
                    Plugin.L.LogInfo("Winter Walk: hookshot reads " + names[0] + " from " + (action >= 0 ? "Rewired action " + action : "a key"));
                }
                if (action >= 0)
                {
                    Rewired.Player player = Rewired.ReInput.players.GetPlayer(0);
                    if (player != null) return player.GetButton(action);
                }
            }
            catch (Exception) { action = -1; }
            try { return Input.GetKey(fallback); } catch (Exception) { return false; }
        }

        void Find()
        {
            if (!configRead)
            {
                configRead = true;
                try { Range = Plugin.HookRange.Value; PullSpeed = Plugin.HookSpeed.Value; Keep = Plugin.HookBoost.Value; HookSound.Volume = Plugin.HookVolume.Value; } catch (Exception) { }
            }
            props.Clear();
            foreach (BigPuzzleSDK.PuzzleItem item in FindObjectsOfType<BigPuzzleSDK.PuzzleItem>())
            {
                if (item == null || !item.gameObject.name.StartsWith("Hookshot ", StringComparison.Ordinal)) continue;
                Prop prop = DiscGolf.PropOf(item);
                if (prop != null) props.Add(prop);
            }
            // (the pack keeps the claw and the chain's material switched off under "Hook Models", which Find cannot see: it is
            // looked for under the pack's root, which the items hang from)
            Transform root = null;
            foreach (BigPuzzleSDK.PuzzleItem item in FindObjectsOfType<BigPuzzleSDK.PuzzleItem>())
                if (item != null && item.gameObject.name.StartsWith("Hookshot ", StringComparison.Ordinal)) { root = item.transform.parent; break; }
            Transform models = root != null ? root.Find("Hook Models") : null;
            if (models != null)
            {
                Transform head = models.Find("Hook Head"), glow = models.Find("Chain Glow");
                headProto = head != null ? head.gameObject : null;
                MeshRenderer r = glow != null ? glow.GetComponent<MeshRenderer>() : null;
                chainMaterial = r != null ? r.sharedMaterial : null;
                HookSound.Use(models);
            }
            if (props.Count > 0) Plugin.L.LogInfo("Winter Walk: hookshots: " + props.Count + (headProto != null ? "" : " (no claw model)"));
        }

        bool Holds(PlayerCharacter pc)
        {
            Prop held = pc != null && pc.hands != null ? pc.hands.heldProp : null;
            if (held == null) return false;
            IntPtr p = held.Pointer;
            for (int i = 0; i < props.Count; i++) if (props[i] != null && props[i].Pointer == p) return true;
            return false;
        }

        static bool Mine(RaycastHit hit, PlayerCharacter pc)
        {
            Collider c = hit.collider;
            if (c == null) return true;
            Rigidbody body = hit.rigidbody;
            if (body != null && pc.rb != null && body.Pointer == pc.rb.Pointer) return true;
            if (c.transform.IsChildOf(pc.transform)) return true;
            if (body != null && (!body.isKinematic || body.GetComponent<Prop>() != null)) return true;      // props, other players, anything that is not fixed: not to be hooked, nor in the way
            string n = c.name;
            return n == "FloatFloorCollider" || n.StartsWith("Ocean", StringComparison.Ordinal);      // the sea's floating floor (swimmers stand on it)
        }

        // ---- the shot ----
        void Fire(PlayerCharacter pc, Camera cam)
        {
            if (!Unlocks.Hookshot) { Last = "locked: the summit's tower is not half full (Unlocks.cs)"; return; }
            if (DinoDriver.MountAimedNow()) { Last = "use on a calm dinosaur within reach: getting on it, not a shot"; return; }      // (DinoDriver.Ride.cs)
            Vector3 eye = cam.transform.position, dir = cam.transform.forward;
            if (TestX != 0f || TestY != 0f || TestZ != 0f) { Vector3 to = new Vector3(TestX, TestY, TestZ) - eye; if (to.sqrMagnitude > 1f) dir = to.normalized; }
            var s = new Shot { hand = HandOf(cam.transform), startedAt = Time.time, heldAtFire = holding };
            float best = Range; RaycastHit bestHit = default;
            bool found = false;
            foreach (RaycastHit hit in Physics.RaycastAll(eye, dir, Range, Mask, QueryTriggerInteraction.Ignore))
            {
                if (hit.distance >= best || hit.distance < 0.6f || Mine(hit, pc)) continue;
                best = hit.distance; bestHit = hit; found = true;
            }
            if (found && best < MinRange) { Last = "too close (" + best.ToString("0.0") + " m: " + bestHit.collider.name + " on " + (bestHit.collider.transform.parent != null ? bestHit.collider.transform.parent.name : "-") + ", layer " + bestHit.collider.gameObject.layer + ")"; Diag.Event("hookshot: " + Last); return; }
            s.hit = found;
            s.dist = found ? best : Range;
            s.point = found ? bestHit.point : eye + dir * Range;
            s.normal = found ? bestHit.normal : -dir;
            if (found) Plan(s, pc, bestHit);
            if (TestDry)
            {
                Last = (found ? "would hook " + bestHit.collider.name + " at " + s.point.ToString("0.0") + ", " + s.dist.ToString("0.0") + " m, normal " + s.normal.ToString("0.00") + (s.way.Count > 1 ? ", over a lip to " + s.way[s.way.Count - 1].ToString("0.0") : ", to " + (s.way.Count > 0 ? s.way[0].ToString("0.0") : "?")) : "would find nothing");
                Diag.Event("hookshot: " + Last);
                return;
            }
            shot = s;
            Phase = 1; nextShot = Time.unscaledTime + Reload;
            MakeVisual(s);
            HookSound.Play("Fire", s.hand, false, 1f, 1f);
            s.sounded = true;
            string how = found ? "hooked " + bestHit.collider.name + " at " + s.point.ToString("0.0") + ", " + s.dist.ToString("0.0") + " m, normal " + s.normal.ToString("0.00") + (s.way.Count > 1 ? ", over a lip" : "") : "nothing within " + Range.ToString("0") + " m";
            Last = how;
            Diag.Event("hookshot: fired from " + eye.ToString("0.0") + ": " + how);
            DinoDriver.HookFired(pc, eye, found, s.point);
        }

        // where the player's origin goes: off a wall, over a floor, under a ceiling; and, for a wall whose lip is close
        // above the claw, over the lip onto its top
        void Plan(Shot s, PlayerCharacter pc, RaycastHit hit)
        {
            Vector3 n = hit.normal;
            if (n.y > 0.6f) { s.floor = true; s.way.Add(s.point + Vector3.up * FloorUp); return; }
            if (n.y < -0.5f) { s.way.Add(s.point + n * 0.6f); return; }
            Vector3 flat = new Vector3(n.x, 0f, n.z);
            if (Mantle && flat.sqrMagnitude > 0.2f)
            {
                flat.Normalize();
                // the tops within 3 m above the claw, 0.8 m in from the face: the lowest one with room for a standing player
                // over it and a clear way up the face to it (not under an eave)
                RaycastHit[] downs = Physics.RaycastAll(s.point - flat * 0.8f + Vector3.up * 3.2f, Vector3.down, 3.5f, Mask, QueryTriggerInteraction.Ignore);
                float floor = s.point.y - 0.2f;
                for (int pass = 0; pass < 6; pass++)
                {
                    int best = -1; float lowest = float.MaxValue;
                    for (int i = 0; i < downs.Length; i++)
                    {
                        RaycastHit d = downs[i];
                        if (d.collider == null || Mine(d, pc) || d.normal.y < 0.6f || d.point.y < floor || d.point.y >= lowest) continue;
                        best = i; lowest = d.point.y;
                    }
                    if (best < 0) break;
                    Vector3 top = downs[best].point;
                    floor = top.y + 0.05f;      // (the next pass looks above this one)
                    bool roomy = true;
                    foreach (RaycastHit up in Physics.RaycastAll(top + Vector3.up * 0.1f, Vector3.up, 1.7f, Mask, QueryTriggerInteraction.Ignore))
                        if (up.collider != null && !Mine(up, pc)) { roomy = false; break; }
                    if (!roomy) continue;
                    Vector3 low = s.point + n * WallOff;
                    float rise = top.y - 0.15f - low.y;
                    bool eave = false;
                    if (rise > 0.1f)
                        foreach (RaycastHit up in Physics.RaycastAll(low, Vector3.up, rise + 0.5f, Mask, QueryTriggerInteraction.Ignore))
                            if (up.collider != null && !Mine(up, pc)) { eave = true; break; }
                    if (eave) continue;
                    s.way.Add(new Vector3(low.x, Mathf.Max(low.y, top.y - 0.15f), low.z));      // up the face, clear of it, to the lip's height
                    s.way.Add(top + Vector3.up * FloorUp - flat * 0.25f);                          // then over it, onto the top
                    return;
                }
            }
            s.way.Add(Settle(s.point + n * WallOff, pc));
        }

        // a waypoint beside a wall's foot is lifted clear of the ground under it (the origin rides 0.75 m up)
        static Vector3 Settle(Vector3 wp, PlayerCharacter pc)
        {
            float top = float.MinValue;
            foreach (RaycastHit h in Physics.RaycastAll(wp + Vector3.up * 0.6f, Vector3.down, 2.4f, Mask, QueryTriggerInteraction.Ignore))
                if (h.collider != null && !Mine(h, pc) && h.normal.y > 0.3f && h.point.y > top) top = h.point.y;
            if (top > float.MinValue && top + FloorUp > wp.y) wp.y = top + FloorUp;
            return wp;
        }

        static Vector3 HandOf(Transform cam) => cam.position + cam.forward * 0.5f + cam.right * 0.24f - cam.up * 0.24f;

        // ---- looks: a thin ice-blue beam that crackles (twenty points on it thrown about, afresh 22 times a second), and a
        // spinning star where it strikes ----
        void MakeVisual(Shot s)
        {
            try
            {
                s.chain = new GameObject("Hook Beam");
                s.line = s.chain.AddComponent<LineRenderer>();
                if (chainMaterial != null) s.line.sharedMaterial = chainMaterial;
                s.line.useWorldSpace = true; s.line.positionCount = Points; s.line.widthMultiplier = 1f;
                try { s.line.startWidth = 0.032f; s.line.endWidth = 0.026f; s.line.startColor = s.line.endColor = new Color(0.55f, 0.9f, 1f); } catch (Exception) { s.line.widthMultiplier = 0.05f; }
                if (headProto != null && s.hit)
                {
                    s.head = Instantiate((UnityEngine.Object)headProto).Cast<GameObject>();
                    s.head.name = "Hook Star"; s.head.SetActive(true);
                }
                s.headAt = s.hand;
            }
            catch (Exception e) { Plugin.L.LogWarning("Winter Walk: hookshot visual: " + e.GetType().Name + ": " + e.Message); }
        }

        static void Place(Shot s, Vector3 hand, Vector3 tip, bool star)
        {
            s.tip = tip; s.star = star;
            if (s.line != null)
            {
                Vector3 d = tip - hand;
                float len = d.magnitude;
                if (Time.time >= s.jitterAt)
                {
                    s.jitterAt = Time.time + 0.045f;
                    for (int i = 0; i < Points; i++) { s.jx[i] = (float)(Rng.NextDouble() * 2.0 - 1.0); s.jy[i] = (float)(Rng.NextDouble() * 2.0 - 1.0); }
                    try { s.line.widthMultiplier = 0.65f + 0.7f * (float)Rng.NextDouble(); } catch (Exception) { }
                }
                Vector3 fwd = len > 1e-3f ? d / len : Vector3.forward;
                Vector3 a = Vector3.Cross(fwd, Vector3.up);
                if (a.sqrMagnitude < 1e-4f) a = Vector3.right;
                a.Normalize();
                Vector3 b = Vector3.Cross(fwd, a);
                float amp = Mathf.Min(0.4f, 0.03f + 0.008f * len);
                for (int i = 0; i < Points; i++)
                {
                    float t = i / (Points - 1f);
                    float e = Mathf.Sqrt(Mathf.Max(0f, Mathf.Sin(t * Mathf.PI)));      // still at both ends, wildest in the middle
                    s.line.SetPosition(i, hand + d * t + (a * s.jx[i] + b * s.jy[i]) * (amp * e));
                }
            }
            if (s.head != null)
            {
                s.head.transform.position = tip;
                s.head.transform.rotation = Quaternion.AngleAxis(Time.time * 220f, new Vector3(0.3f, 1f, 0.2f).normalized);
                float scale = Mathf.Clamp(0.6f + (tip - hand).magnitude * 0.012f, 0.6f, 2f);      // (to read from afar)
                s.head.transform.localScale = new Vector3(scale, scale, scale);
                if (s.head.activeSelf != star) s.head.SetActive(star);
            }
        }

        // ---- as others see a hookshot held (2026-12-16): the game holds every item upright, a hand either side, which left the tool
        // pointing up at its holder's own face while its beam came out of the air beside them. So for everyone but its holder's own
        // eyes it is levelled where they look, or along its beam, one hand on the grip and one under the barrel, and the beam leaves
        // the lens. (From the holder's own eyes: AimMine, since 2026-12-24.)
        // Last in the frame (GearFit's Tick), after the game has set the hands ----
        static readonly Vector3 GripAt = new Vector3(0f, -0.15f, 0.02f), BarrelAt = new Vector3(0f, -0.085f, 0.2f), LensAt = new Vector3(0f, -0.035f, 0.31f);
        readonly Dictionary<IntPtr, Transform> modelOf = new Dictionary<IntPtr, Transform>();
        Transform ModelOf(Prop prop, Transform kernal)
        {
            if (modelOf.TryGetValue(prop.Pointer, out Transform t) && t != null) return t;
            t = null;
            foreach (Component c in kernal.GetComponentsInChildren(Il2CppInterop.Runtime.Il2CppType.Of<MeshRenderer>(), true))
            {
                MeshRenderer r = c != null ? c.TryCast<MeshRenderer>() : null;
                if (r == null || !r.enabled) continue;
                MeshFilter f = r.GetComponent<MeshFilter>();
                if (f == null || f.sharedMesh == null) continue;
                t = r.transform;
                if (f.sharedMesh.name.StartsWith("Hookshot", StringComparison.Ordinal)) break;
            }
            if (modelOf.Count > 32) modelOf.Clear();
            modelOf[prop.Pointer] = t;
            return t;
        }

        internal static void AimAll() { if (Instance != null && !Off && Instance.props.Count > 0) { try { Instance.Aim(); } catch (Exception e) { WalkRuntime.Warn("held hookshot", e); } } }

        void Aim()
        {
            var all = PlayerCharacter.allPlayerCharacters;
            for (int i = 0; all != null && i < all.Count; i++)
            {
                PlayerCharacter pc = all[i];
                if (pc == null || pc.cameraTransform == null || !Holds(pc)) continue;
                Prop prop = pc.hands.heldProp;
                Transform kernal = prop.kernal, model = kernal != null ? ModelOf(prop, kernal) : null;
                if (pc.isLocalPlayer && !SnowCoat.TestSelf) { if (model != null) AimMine(pc, kernal, model); continue; }
                GearFit.Body b = model != null ? GearFit.Of(pc) : null;
                if (b == null || b.handL == null || b.handR == null || b.chest == null) continue;
                Shot s = null;
                if (pc.isLocalPlayer) s = Phase != 0 ? shot : null;
                else { uint who = DinoDriver.IdOf(pc); for (int k = 0; k < seen.Count; k++) if (seen[k].who == who) { s = seen[k].s; break; } }
                // where it points: along the beam, else where they look, held a little low of the shoulder
                Vector3 look = pc.cameraTransform.forward, flat = look; flat.y = 0f;
                flat = flat.sqrMagnitude > 1e-4f ? flat.normalized : b.kernal.forward;
                Vector3 right = Vector3.Cross(Vector3.up, flat);
                Vector3 grip = b.chest.position + flat * 0.3f + right * 0.1f - Vector3.up * 0.06f;
                Vector3 aim = s != null ? s.tip - grip : look;
                if (aim.sqrMagnitude < 0.04f) aim = look;
                Quaternion turn = Quaternion.LookRotation(aim.normalized, Vector3.up);
                kernal.rotation = turn * Quaternion.Inverse(model.rotation) * kernal.rotation;
                kernal.position += grip - model.TransformPoint(GripAt);
                b.handR.position = model.TransformPoint(GripAt) + turn * new Vector3(0.02f, -0.01f, 0f);
                b.handL.position = model.TransformPoint(BarrelAt) + turn * new Vector3(-0.03f, -0.045f, 0f);
                Vector3 chest = b.chest.position;
                if (b.elbowR != null) b.elbowR.position = Vector3.Lerp(chest, b.handR.position, 0.5f) + right * 0.14f - Vector3.up * 0.08f;
                if (b.elbowL != null) b.elbowL.position = Vector3.Lerp(chest, b.handL.position, 0.5f) - right * 0.14f - Vector3.up * 0.08f;
                b.Bend();
                if (s != null && s.line != null) Place(s, model.TransformPoint(LensAt), s.tip, s.star);
            }
        }

        // The same for its holder's own eyes (2026-12-24, the user: "The grappling hook looks strange in first person; it faces
        // straight up towards the player"). The game stands whatever is held upright before the eyes, and this gun's barrel
        // came out pointing up into them. Held low on the right of the view, level with where they look and turned in a
        // little to the reticle, or along its beam; the first-person hands (the game's own copies) go to its grip and
        // barrel, and the beam leaves its lens.
        public static float MineAhead = 0.46f, MineRight = 0.19f, MineDown = 0.33f, MineMeets = 14f;
        public static bool NoMine;
        void AimMine(PlayerCharacter pc, Transform kernal, Transform model)
        {
            Camera cam = Camera.main;
            if (NoMine || cam == null) return;
            Transform eye = cam.transform;
            Vector3 fwd = eye.forward, right = eye.right, up = eye.up;
            Vector3 grip = eye.position + fwd * MineAhead + right * MineRight - up * MineDown;
            Shot s = Phase != 0 ? shot : null;
            Vector3 aim = s != null && (s.tip - eye.position).sqrMagnitude > 4f ? s.tip - grip : eye.position + fwd * MineMeets - grip;
            Quaternion turn = Quaternion.LookRotation(aim.normalized, up);
            kernal.rotation = turn * Quaternion.Inverse(model.rotation) * kernal.rotation;
            kernal.position += grip - model.TransformPoint(GripAt);
            PlayerArms arms = pc.arms;
            if (arms != null)
            {
                if (arms.localRightHand != null) arms.localRightHand.position = model.TransformPoint(GripAt) + turn * new Vector3(0.02f, -0.01f, 0f);
                if (arms.localLeftHand != null) arms.localLeftHand.position = model.TransformPoint(BarrelAt) + turn * new Vector3(-0.03f, -0.045f, 0f);
                if (arms.localRightArmSpline != null) arms.localRightArmSpline.RefreshShaderMode();
                if (arms.localLeftArmSpline != null) arms.localLeftArmSpline.RefreshShaderMode();
            }
            if (s != null && s.line != null) Place(s, model.TransformPoint(LensAt), s.tip, s.star);
        }

        static void Free(Shot s)
        {
            if (s == null) return;
            if (s.head != null) Destroy(s.head);
            if (s.chain != null) Destroy(s.chain);
            if (s.reel != null) { try { Destroy(s.reel.gameObject); } catch (Exception) { } }
            s.head = s.chain = null; s.reel = null;
        }

        // ---- every frame ----
        void Update()
        {
            using var diag = Diag.Time("hookshot");
            try
            {
                Instance = this;
                HookSound.Meters();
                if (Off) { if (Phase != 0) End("switched off", false); Protect(null); State = "off"; return; }
                Mirror.NetworkIdentity me = Mirror.NetworkClient.localPlayer;
                if (me == null) { State = "no player"; return; }
                float now = Time.unscaledTime;
                if (props.Count == 0 && now >= nextLook && Setup.Turn()) { nextLook = now + 4f; Find(); }
                else if (props.Count > 0 && now >= nextLook + 20f && Setup.Turn()) { nextLook = now; bool stale = false; for (int i = 0; i < props.Count; i++) if (props[i] == null) stale = true; if (stale) Find(); else nextLook = now + 20f; }
                PlayerCharacter pc = me.GetComponent<PlayerCharacter>();
                Camera cam = Camera.main;
                if (pc == null || cam == null || pc.rb == null) { State = "no body"; return; }
                Protect(pc);

                bool use = Button(ref useAction, new[] { "use", "interact", "useitem" }, KeyCode.E);
                bool jump = Button(ref jumpAction, new[] { "jump" }, KeyCode.Space);
                bool usePressed = use && !useWas, jumpPressed = jump && !jumpWas;
                useWas = use; jumpWas = jump;

                if (now >= nextHeldCheck) { nextHeldCheck = now + 0.1f; holding = Holds(pc); InHand = holding; }
                bool test = TestFire; TestFire = false;
                bool seated = false;
                try { seated = pc.poser != null && pc.poser.currentPose != null; } catch (Exception) { }
                bool busy = seated || PlaneDriver.Flying || (SkiDriver.Gear != 0 && SkiDriver.Speed > 2f) || Time.unscaledTime - Riders.MovingAt < 0.4f;

                if (Phase == 0)
                {
                    State = holding ? "hookshot in hand" : "no hookshot";
                    if (busy) { if (test) Last = "not now: seated, flying, skiing or on a moving vehicle"; return; }
                    if (((holding && usePressed) || test) && now >= nextShot) Fire(pc, cam);
                    return;
                }
                if (Phase == 2 && (jumpPressed || usePressed) && now > shot.pullSince + 0.15f) { End("let go", true); }
                else if (Phase == 2 && shot != null && shot.heldAtFire && !holding) End("the hookshot was dropped", false);
                else if (Phase == 2 && seated) End("sat down", false);

                Shot s = shot;
                if (s == null) { Phase = 0; return; }
                Vector3 hand = HandOf(cam.transform);
                s.hand = hand;
                float dt = Time.deltaTime;
                if (Phase == 1)
                {
                    Vector3 end = s.point;
                    float flown = (Time.time - s.startedAt) * ExtendSpeed;
                    Vector3 to = end - hand;
                    if (flown >= to.magnitude)
                    {
                        Place(s, hand, end, s.hit);
                        if (s.hit) { Phase = 2; s.pullSince = Time.time; s.lastCheckT = Time.time; s.lastCheckDist = float.MaxValue; s.speed = 8f; Pulling = true; Diag.Event("hookshot: the beam has taken hold; pulling from " + pc.rb.position.ToString("0.0") + " over " + s.dist.ToString("0.0") + " m"); }
                        else { Phase = 3; s.headAt = end; s.holdUntil = Time.time + 0.14f; }      // (a miss stays a moment, to be seen)
                    }
                    else Place(s, hand, hand + to.normalized * flown, false);
                    State = s.hit ? "beam flying out" : "beam flying out (nothing to take)";
                }
                else if (Phase == 2)
                {
                    Place(s, hand, s.point, true);
                    if (s.reel == null) s.reel = HookSound.Play("Reel", hand, true, 1f, 1f);
                    if (s.reel != null) { try { s.reel.transform.position = hand; s.reel.pitch = 0.85f + 0.55f * Mathf.Clamp01(s.speed / PullSpeed); } catch (Exception) { s.reel = null; } }
                    State = "pulling: " + (s.way.Count > 0 ? (s.way[s.way.Count - 1] - pc.rb.position).magnitude.ToString("0.0") : "?") + " m to go, " + s.speed.ToString("0") + " m/s";
                }
                else if (Phase == 3)
                {
                    if (Time.time < s.holdUntil) { Place(s, hand, s.headAt, false); State = "beam fading"; return; }
                    Vector3 to = hand - s.headAt;
                    float step = RetractSpeed * dt;
                    if (to.magnitude <= step) { Free(s); shot = null; Phase = 0; State = "beam gone"; return; }
                    s.headAt += to.normalized * step;
                    Place(s, hand, s.headAt, false);
                    State = "beam going";
                }
            }
            catch (Exception e)
            {
                if (State.StartsWith("stopped")) return;
                State = "stopped: " + e.GetType().Name + ": " + e.Message;
                Plugin.L.LogWarning("Winter Walk: hookshot stopped: " + e.GetType().Name + ": " + e.Message + " " + e.StackTrace);
                try { End("error", false); } catch (Exception) { }
            }
        }

        // ---- the pull, in the physics step ----
        void FixedUpdate()
        {
            if (Phase != 2 || shot == null) return;
            using var diag = Diag.Time("hookshot");
            try
            {
                Mirror.NetworkIdentity me = Mirror.NetworkClient.localPlayer;
                PlayerCharacter pc = me != null ? me.GetComponent<PlayerCharacter>() : null;
                if (pc == null || pc.rb == null) { End("no body", false); return; }
                Shot s = shot;
                Rigidbody body = pc.rb;
                float dt = Time.fixedDeltaTime;
                Vector3 pos = body.position;
                Vector3 target = s.way[s.index];
                Vector3 toTarget = target - pos;
                float dist = toTarget.magnitude;
                bool last = s.index == s.way.Count - 1;
                if (dist < (last ? 0.5f : 0.7f))
                {
                    if (last) { End("arrived", false); return; }
                    s.index++; target = s.way[s.index]; toTarget = target - pos; dist = toTarget.magnitude; last = s.index == s.way.Count - 1;
                    if (dist < 0.05f) return;
                }
                Vector3 dir = toTarget / dist;
                s.speed = Mathf.Min(PullSpeed, s.speed + PullAccel * dt);
                s.vel = dir * s.speed;      // (the speed of the pull, not of the last metres' slowing: what a boost is taken from)
                float v = s.speed;
                if (last) v = Mathf.Min(v, 7f + dist * 7f);      // the last few metres are a landing
                float step = v * dt;
                if (Blocked(pos, dir, Mathf.Min(step, dist) + 0.12f, pc))
                {
                    s.blocked++;
                    if (s.blocked >= 3) { End("blocked at " + pos.ToString("0.0"), false); return; }
                    v *= 0.3f;
                }
                else s.blocked = 0;
                Driven.Take(pc, "hookshot", false);
                Diag.Touched("hookshot");
                body.linearVelocity = dir * v;
                body.angularVelocity = Vector3.zero;
                // no headway for a quarter second (wedged on something the rays missed): let go
                if (Time.time - s.lastCheckT >= 0.3f)
                {
                    float left = (s.way[s.way.Count - 1] - pos).magnitude;
                    if (s.lastCheckDist - left < v * 0.3f * 0.15f && Time.time - s.pullSince > 0.5f) { End("no headway at " + pos.ToString("0.0"), false); return; }
                    s.lastCheckT = Time.time; s.lastCheckDist = left;
                }
                if (Time.time - s.pullSince > MaxPullSeconds) End("took too long", false);
            }
            catch (Exception e)
            {
                Plugin.L.LogWarning("Winter Walk: hookshot pull: " + e.GetType().Name + ": " + e.Message);
                try { End("error", false); } catch (Exception) { }
            }
        }

        // anything fixed in the way within len: rays from the middle and from four points round the body
        static bool Blocked(Vector3 p, Vector3 dir, float len, PlayerCharacter pc)
        {
            Vector3 side = Vector3.Cross(dir, Vector3.up);
            if (side.sqrMagnitude < 0.01f) side = Vector3.right;
            side.Normalize();
            Vector3 up = Vector3.Cross(side, dir).normalized;
            for (int i = 0; i < 4; i++)      // (the middle and either side, and over the head: not underfoot, where the ground a rider skims is)
            {
                Vector3 o = i == 0 ? Vector3.zero : i == 1 ? side * BodyRadius : i == 2 ? -side * BodyRadius : up * BodyRadius;
                if (Physics.Raycast(p + o, dir, out RaycastHit hit, len, Mask, QueryTriggerInteraction.Ignore) && !Mine(hit, pc)) return true;
            }
            return false;
        }

        // ---- the end of a pull ----
        void End(string why, bool keepSpeed)
        {
            Shot s = shot;
            bool wasPulling = Phase == 2;
            Pulling = false;
            if (s != null) s.outcome = why;
            Mirror.NetworkIdentity me = Mirror.NetworkClient.localPlayer;
            PlayerCharacter pc = me != null ? me.GetComponent<PlayerCharacter>() : null;
            if (wasPulling && pc != null && pc.rb != null)
            {
                Vector3 v = pc.rb.linearVelocity;
                try
                {
                    PlayerMover mover = pc.mover;
                    if (keepSpeed) { if (mover != null) mover.airbourneVelocity = new Vector3(v.x, 0f, v.z); }
                    else
                    {
                        // arriving on a floor, over a lip or in a blocked place: they stop. At a wall, a ceiling or a slope they
                        // keep Keep of the speed along it (the boost: "reel into walls, and launch across distances")
                        Vector3 carry = Vector3.zero;
                        if (why == "arrived" && s != null && s.hit && !s.floor && s.way.Count == 1) carry = Vector3.ProjectOnPlane(s.vel, s.normal) * Keep;
                        pc.rb.linearVelocity = carry;
                        if (mover != null) mover.airbourneVelocity = new Vector3(carry.x, 0f, carry.z);
                        if (carry.sqrMagnitude > 1f) Diag.Event("hookshot: boost: kept " + carry.magnitude.ToString("0.0") + " m/s along the surface");
                    }
                }
                catch (Exception) { }
                if (s != null && s.reel != null) { try { Destroy(s.reel.gameObject); } catch (Exception) { } s.reel = null; }
                HookSound.Play("Land", pc.rb.position, false, 1f, 1f);
                Driven.Give("hookshot");
                protectUntil = Time.time + ProtectSeconds; landedSince = -1f;
                Last = "pull ended: " + why + " at " + pc.rb.position.ToString("0.0") + (s != null ? " after " + (Time.time - s.pullSince).ToString("0.0") + " s" : "");
                Diag.Event("hookshot: " + Last);
            }
            if (shot != null && s != null) { s.headAt = s.point; Phase = 3; }
            else Phase = 0;
            DinoDriver.HookEnded(pc);
        }

        // the game's fall daze (it drops what is held) stays off from a shot until the player has landed; the
        // switch itself is Falls', which the jetpack, the skis and the dismounts share
        void Protect(PlayerCharacter pc)
        {
            PlayerFaller faller = pc != null ? pc.faller : null;
            if (faller == null) return;
            try
            {
                if (!Pulling && Time.time < protectUntil)
                {
                    bool grounded = pc.ground != null && pc.ground.isGrounded;
                    if (grounded) { if (landedSince < 0f) landedSince = Time.time; else if (Time.time - landedSince > 0.6f) protectUntil = 0f; }
                    else landedSince = -1f;
                }
                Falls.Spare(pc, "hookshot", Pulling || Time.time < protectUntil);
            }
            catch (Exception) { }
        }

        // ---- other players' hooks (DinoDriver.Hook.cs hands them here) ----
        sealed class Seen { public Shot s = new Shot(); public uint who; public float until; }
        readonly List<Seen> seen = new List<Seen>();

        internal void ShowOther(uint who, Vector3 point, bool hit, double ageSeconds)
        {
            if (Off) return;
            var o = new Seen { who = who };
            o.s.point = point; o.s.hit = hit; o.s.startedAt = Time.time - (float)ageSeconds;
            o.s.hand = point;
            MakeVisual(o.s);
            o.until = Time.time + 12f - (float)ageSeconds;
            seen.Add(o);
            while (seen.Count > 12) { Free(seen[0].s); seen.RemoveAt(0); }
        }

        internal void EndOther(uint who)
        {
            for (int i = 0; i < seen.Count; i++) if (seen[i].who == who && seen[i].s.outcome == "") seen[i].s.outcome = "done";
        }

        void LateUpdate()
        {
            if (seen.Count == 0) return;
            try
            {
                var players = PlayerCharacter.allPlayerCharacters;
                for (int i = seen.Count - 1; i >= 0; i--)
                {
                    Seen o = seen[i];
                    PlayerCharacter pc = null;
                    if (players != null) for (int k = 0; k < players.Count; k++) { PlayerCharacter c = players[k]; if (c != null && DinoDriver.IdOf(c) == o.who) { pc = c; break; } }
                    if (pc == null || pc.cameraTransform == null || Time.time > o.until) { Free(o.s); seen.RemoveAt(i); continue; }
                    Vector3 hand = HandOf(pc.cameraTransform);
                    Shot s = o.s;
                    if (!s.sounded) { s.sounded = true; HookSound.Play("Fire", hand, false, 0.85f, 1f); }
                    Vector3 to = s.point - hand;
                    float flown = (Time.time - s.startedAt) * ExtendSpeed;
                    bool arrived = flown >= to.magnitude;
                    if (s.outcome == "" && arrived)
                    {
                        if (s.hit && to.magnitude < 2.4f) s.outcome = "done";      // the player has arrived
                        else if (!s.hit) { if (s.holdUntil == 0f) s.holdUntil = Time.time + 0.14f; if (Time.time >= s.holdUntil) s.outcome = "done"; }      // out, and missed
                    }
                    if (s.hit && arrived && s.outcome == "")
                    {
                        if (s.reel == null) s.reel = HookSound.Play("Reel", hand, true, 0.75f, 1f);
                        if (s.reel != null) { try { s.reel.transform.position = hand; s.reel.pitch = 1.05f; } catch (Exception) { s.reel = null; } }
                    }
                    if (s.outcome != "")
                    {
                        if (s.reel != null) { try { Destroy(s.reel.gameObject); } catch (Exception) { } s.reel = null; }
                        if (s.hit && !s.landed) { s.landed = true; HookSound.Play("Land", hand, false, 0.7f, 1f); }
                        // the beam goes
                        if (s.headAt == Vector3.zero) s.headAt = s.point;
                        s.headAt = Vector3.MoveTowards(s.headAt, hand, RetractSpeed * Time.deltaTime);
                        if ((s.headAt - hand).sqrMagnitude < 0.25f) { Free(s); seen.RemoveAt(i); continue; }
                        Place(s, hand, s.headAt, false);
                        continue;
                    }
                    Vector3 at = arrived ? s.point : hand + to.normalized * flown;
                    s.headAt = at;
                    Place(s, hand, at, s.hit && arrived);
                }
            }
            catch (Exception) { }
        }
    }

    // The hookshot's sounds (tools\hooksound.py): copies of the pack's switched-off "Hook Sound Fire / Reel / Land" sources,
    // played at a place, at the level the game's Master and Sound Effects sliders give (the SDK leaves the product on the
    // pack's own sources, read once a second) times config HookshotVolume. Their distances are ours (the SDK's checks fail a
    // pack's sound that carries over 500 m).
    internal static class HookSound
    {
        public static float Volume = 1f;
        public static float FireLevel = 0.55f, ReelLevel = 0.34f, LandLevel = 0.45f;      // each sound's own share, from what the meter read on 2026-12-09: at 1 the shooter's zap was -16 dB in the listener's mix, the reel -21 and the landing -15 (the isle's ambience is -37 to -40, the monster's breath from 70 m -20 to -25); at these the zap is about -25 and the reel -30
        public static bool TestMeter;      // for tests (nobody here can listen): Meter says what the listener's whole mix and each sounding source put out, PeakDb the loudest the mix got
        public static string Meter = "";
        public static float PeakDb = -99f;
        public static int Plays;
        public static string Last = "";
        static Transform store;
        static AudioSource sliders;
        static float gain = 1f, nextGain, nextMeter;
        static readonly List<AudioSource> sounding = new List<AudioSource>();
        static Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<float> meterBuffer;

        internal static void Use(Transform models)
        {
            if (store != null && store.Pointer == models.Pointer) return;
            store = models;
            Transform first = models.Find("Hook Sound Fire");
            sliders = first != null ? first.GetComponent<AudioSource>() : null;
            Plugin.L.LogInfo("Winter Walk: hookshot sounds: " + (sliders != null ? "ready" : "the pack has none (an older Island Gear pack)"));
        }


        static double DbOf(Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<float> samples)
        {
            double sum = 0; int n = samples.Length;
            for (int i = 0; i < n; i++) { float v = samples[i]; sum += v * v; }
            double rms = Math.Sqrt(sum / Math.Max(1, n));
            return rms < 1e-6 ? -99.0 : 20.0 * Math.Log10(rms);
        }

        // every frame (HookshotDriver.Update): while testing, the listener's whole mix and each of our sounding sources, in dB
        internal static void Meters()
        {
            if (!TestMeter || Time.unscaledTime < nextMeter) return;
            nextMeter = Time.unscaledTime + 0.1f;
            try
            {
                if (meterBuffer == null) meterBuffer = new Il2CppInterop.Runtime.InteropTypes.Arrays.Il2CppStructArray<float>(1024);
                var sb = new System.Text.StringBuilder();
                for (int i = sounding.Count - 1; i >= 0; i--)
                {
                    AudioSource a = sounding[i];
                    if (a == null) { sounding.RemoveAt(i); continue; }
                    if (!a.isPlaying) continue;
                    a.GetOutputData(meterBuffer, 0);
                    sb.Append(a.gameObject.name.Replace("Hook Voice ", "")).Append(' ').Append(DbOf(meterBuffer).ToString("0.0")).Append(" dB at vol ").Append(a.volume.ToString("0.00")).Append("; ");
                }
                AudioListener.GetOutputData(meterBuffer, 0);
                double mix = DbOf(meterBuffer);
                if (mix > PeakDb) PeakDb = (float)mix;
                sb.Append("listener ").Append(mix.ToString("0.0")).Append(" dB");
                Meter = sb.ToString();
            }
            catch (Exception) { TestMeter = false; Meter = "the meter failed"; }
        }

        // plays a sound at a place; a loop is returned to be moved and stopped by its owner, a one-shot looks after itself
        internal static AudioSource Play(string name, Vector3 at, bool loop, float level, float pitch)
        {
            try
            {
                if (store == null) return null;
                Transform proto = store.Find("Hook Sound " + name);
                if (proto == null) return null;
                float now = Time.realtimeSinceStartup;
                if (now >= nextGain) { nextGain = now + 1f; gain = sliders != null ? Mathf.Clamp01(sliders.volume) : 1f; }
                GameObject copy = UnityEngine.Object.Instantiate((UnityEngine.Object)proto.gameObject).Cast<GameObject>();
                copy.name = "Hook Voice " + name; copy.SetActive(true);
                copy.transform.position = at;
                AudioSource source = copy.GetComponent<AudioSource>();
                if (source == null) { UnityEngine.Object.Destroy(copy); return null; }
                source.playOnAwake = false; source.loop = loop; source.pitch = pitch;
                source.spatialBlend = 1f; source.dopplerLevel = 0f;
                source.rolloffMode = AudioRolloffMode.Logarithmic; source.minDistance = 10f; source.maxDistance = 260f;
                float own = name == "Fire" ? FireLevel : name == "Reel" ? ReelLevel : LandLevel;
                source.volume = Mathf.Clamp01(level * own * gain * Volume);
                source.Play();
                if (TestMeter) { sounding.Add(source); if (sounding.Count > 24) sounding.RemoveAt(0); }
                Plays++; Last = name + " at " + at.ToString("0") + ", volume " + source.volume.ToString("0.00") + (loop ? ", loop" : "");
                if (!loop) UnityEngine.Object.Destroy(copy, (source.clip != null ? source.clip.length : 1f) / Mathf.Max(0.3f, pitch) + 0.25f);
                return loop ? source : null;
            }
            catch (Exception) { return null; }
        }
    }
}
