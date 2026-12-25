// Winter Walk: skiing and snowboarding on the great mountain's pistes.
//
// The game moves its players itself, so a slippery surface does nothing. This glides this PC's own player
// instead. Picking up a pair of skis or a board (items named "Skis n" / "Snowboard n", on stands by the lifts and the
// huts and at the summit) puts them on: a model from the island's pack ("Gear Models") is hung under the player for
// as long as they hold it. On a piste (the unseen "Piste Sheet" from the pack) a player with gear on runs downhill:
// gravity along the slope speeds them up, they steer by where they look, turning across the fall line scrubs speed,
// and looking uphill brakes. Skis turn faster and run faster; a board carves wider.
//
// Only this player is driven, through its own Rigidbody; the game's own networking shows the movement to the
// others. Other players' gear is drawn on them by OtherGear.
using System;
using UnityEngine;

namespace WinterWalk
{
    public class SkiDriver : MonoBehaviour
    {
        public SkiDriver(IntPtr ptr) : base(ptr) { }

        public static int Gear;                 // 0 none, 1 skis, 2 snowboard (the companion can set it: set?path=WinterWalk.SkiDriver.Gear&value=1)
        public static string State = "not loaded";
        public static float Speed;              // metres a second, for reading
        public static float OffPisteSeconds = 20f;      // gear comes off this long after leaving a piste (or a rack)
        public static bool Straight;           // for testing without a hand on the camera: steer straight down the fall line
        public static float PoleSpeed = 4f, PoleAccel = 3f;     // pushing the stick forward poles along the way the player looks, up to this speed
        public static float TestPush;          // for testing: the stick (1 forward)
        public static float TestWeave;         // for testing: carve turns, this many degrees either side of the fall line, one each way in TestWeavePeriod seconds
        public static float TestWeavePeriod = 3.4f;
        public static float TestToX, TestToZ;  // for testing: steer towards this point (0, 0: off)
        public static bool TestJump;           // for testing: as if jump were pressed this step
        public static float TestHop;           // for testing landings: the skier is thrown up at this many m/s, once
        float hopUntil, nextDisplay;

        const float BodyHeight = 0.75f;         // a standing player's origin above the ground
        int wornGear, wornColour;
        float offPisteSince = -1f;
        Vector3 velocity;
        static bool wasOn, airborne;            // (one of these a game: static so that Riding can be asked from anywhere)
        // Nothing knocks a rider off their skis or board (2026-12-24, the user: "make it impossible to get knocked out of the
        // skis/snowboards while riding them (currently you can get knocked out and bounce down the mountain indefinitely)").
        // The game counts a fall from where a player last stood, and a jump down a steep run lands more than its 4 m lower:
        // it sat the rider down and took the gear out of their hand, and each bounce of the seated player down the slope was
        // a new fall (that night's log: off the board at 573 m, still seated and off the ground at 461 m ten seconds later).
        // So no fall counts while gear is worn (Falls), and a light gun's stun, the monster's fire and feet, Mothra's scales
        // and the dinosaurs pass a rider by (DinoDriver asks Riding). Their own drop button still takes the gear off.
        public static bool Riding => Gear != 0 && (wasOn || airborne);
        // Skis and boards that are things (the summit's stand: items named "Skis n" and "Snowboard n", the user,
        // 2026-11-24: "intuitive to use as is most of the equipment in the base game"): pick a pair up and they are on
        // your feet for as long as you hold them, anywhere; put them down and they are off. In the hand they are not
        // drawn on this PC (the pair on the feet is).
        // (the gear items are found by GearItems, in OtherGear.cs, which the jetpacks and other players' gear share)
        float nextCarryCheck;
        bool fromItem;
        Prop hidden;

        // which gear this PC's player has in the hand (0 none, 1 skis, 2 a board)
        int Carried(Mirror.NetworkIdentity me)
        {
            PlayerCharacter pc = me.GetComponent<PlayerCharacter>();
            Prop held = pc != null && pc.hands != null ? pc.hands.heldProp : null;
            int kind = GearItems.Kind(held);
            if (!Unlocks.Skis && kind != 3) kind = 0;      // (The Tree complete: Unlocks.cs)
            if (kind == 3) kind = 0;      // (a jetpack: JetpackDriver's)
            Prop want = kind != 0 ? held : null;
            if ((want != null ? want.Pointer : IntPtr.Zero) != (hidden != null ? hidden.Pointer : IntPtr.Zero))
            {
                try { GearItems.Show(hidden, true); } catch (Exception) { }
                hidden = want;
                GearItems.Show(hidden, false);
            }
            return kind;
        }
        float airSince;
        public static float Grip = 14f, BoardGrip = 11f;        // m/s2 the edges hold across the skis (a board: looser); at 9 a rider at 27 m/s could not hold the runs' bends
        public static float SkiTurn = 3.1f, BoardTurn = 2.4f;   // radians a second the skis (the board) turn towards the look
        public static float Mu = 0.05f, MuBoard = 0.06f, MuLoose = 0.09f, Plough = 0.3f;      // snow friction: piste, board, loose snow; the plough adds
        public static float AirK = 0.004f, MaxSpeed = 40f;
        public static float SquareMax = 95f;                    // degrees the skis may turn from the way the rider runs      // air drag per metre (a rider's CdA 0.45 m2 over 70 kg), a safety cap
        public static string Speeds = "";                        // slope, speed, the pull across, the skid (for reading)
        Vector3 skiDir; bool skiKnown; float lateral, skid;
        public static float LooseStop = 1.5f, LooseDrag = 0.3f, JumpSpeed = 4.5f;      // off the sheet: walk again below this speed; its drag; a jump's speed up
        bool wasJump, lastPlaceKnown; Vector3 lastPlace; int blocked;
        // for tests: a map of where the sheet is (set TestMap; written to Z:\Temp\claude\BigWalkMods\sheet.txt: one row a
        // 10 m of z from -1750 to -1050, one character a 10 m of x from -1850 to -850, '#' sheet, '.' none)
        public static bool TestMap;
        static void WriteMap()
        {
            var sb = new System.Text.StringBuilder();
            for (int z = -1750; z <= -1050; z += 10)
            {
                for (int x = -1850; x <= -850; x += 10)
                {
                    bool sheet = false;
                    foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(x, 700f, z), Vector3.down, 720f, ~0, QueryTriggerInteraction.Ignore))
                        if (hit.collider != null && hit.collider.name == "Piste Sheet") { sheet = true; break; }
                    sb.Append(sheet ? '#' : '.');
                }
                sb.Append((char)10);
            }
            System.IO.File.WriteAllText(@"Z:\Temp\claude\BigWalkMods\sheet.txt", sb.ToString());
        }
        int jumpAction = -2;
        bool JumpHeld()
        {
            if (TestJump) { TestJump = false; return true; }
            try
            {
                if (jumpAction == -2)
                {
                    jumpAction = -1;
                    for (int id = 0; id < 256 && jumpAction < 0; id++)
                    {
                        Rewired.InputAction a = Rewired.ReInput.mapping.GetAction(id);
                        if (a != null && a.name != null && a.name.ToLowerInvariant().Contains("jump")) jumpAction = a.id;
                    }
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

        // (Walking up to a rack put gear on until 2026-11-29; the user: "walk-up pickup should also be removed for skis
        // and jetpacks". The racks are stands of skis and boards to pick up now, as the summit's always was.)
        // what is drawn on the player's feet, and the poles in their hands, is GearFit's (2026-12-16)
        void Wear(PlayerCharacter pc)
        {
            int colour = 0;
            if (Gear != 0 && hidden != null)
            {
                IntPtr id = hidden.Pointer;
                for (int i = 0; i < GearItems.Props.Count; i++) if (GearItems.Props[i] != null && GearItems.Props[i].Pointer == id) { colour = GearFit.ColourOf(GearItems.Names[i], Gear); break; }
            }
            if (wornGear == Gear && wornColour == colour && Gear == 0) return;
            wornGear = Gear; wornColour = colour;
            GearFit.SetFeet(pc, Gear, colour);      // (asked every step: it keeps what is on, and tries again until the packs' models are there)
        }

        public static bool Prototype;
        public static float Edge, Slip, Impact, Airtime, Acceleration, Radius;
        public static int Landings;
        public static string Sample = "";
        void SampleRide()
        {
            Sample = string.Format(System.Globalization.CultureInfo.InvariantCulture,
                "{0:F2},{1:F2},{2:F2},{3:F3},{4:F2},{5:F2},{6},{7:F2},{8:F2}",
                Speed, Acceleration, Radius, Slip, Airtime, Impact, Landings, lateral, skid);
        }
        internal static IntPtr LocalRider;
        internal static float Cut;
        readonly RideAudio audio = new RideAudio();
        RideModel model;
        float brakeSide = 1f;
        int generation = -1;
        bool lastPrototype;
        int ridingGear;

        // Sample both ends only while supported. Never smooth across a lip or onto an obstacle.
        static Vector3 Contact(Vector3 p, Vector3 n, Vector3 dir, float gap, bool loose)
        {
            Vector3 sum = n * 2f;
            for (int i = -1; i <= 1; i += 2)
            {
                Vector3 probe = p + dir * (i * .42f) + Vector3.up * .5f;
                if (!Physics.Raycast(probe, Vector3.down, out var hit, 2f, ~((1<<11)|(1<<15)), QueryTriggerInteraction.Ignore)) continue;
                if (hit.collider == null || Mathf.Abs(hit.distance - (.5f + BodyHeight + gap)) > .15f ||
                    Vector3.Dot(hit.normal,n) < .985f) continue;
                string name = hit.collider.name;
                if (loose ? name.StartsWith("Island ", StringComparison.Ordinal) : name == "Piste Sheet") sum += hit.normal;
            }
            return sum.normalized;
        }

        void ClearModel()
        {
            LocalRider = IntPtr.Zero;
            Cut = Edge = Slip = Acceleration = Radius = Impact = Airtime = 0;
            Landings = 0;
            model = default;
            audio.Stop();
        }

        void ResetRide()
        {
            Driven.Give("ski");
            airborne = wasOn = wasJump = skiKnown = lastPlaceKnown = false;
            if (ridingGear != 0) ClearModel();
            ridingGear = 0;
            Speed = 0; Sample = ""; blocked = 0; velocity = Vector3.zero;
        }

        void FixedUpdate()
        {
            using var diag = Diag.Time("ski");
            try
            {
                Mirror.NetworkIdentity me = Mirror.NetworkClient.localPlayer;
                if (generation != WalkRuntime.Generation)
                {
                    generation = WalkRuntime.Generation;
                    ResetRide();
                    if (hidden != null) GearItems.Show(hidden, true);
                    hidden = null;
                    nextCarryCheck = 0;
                    Gear = wornGear = 0; fromItem = false;
                }
                if (me == null) { State = "no player"; return; }
                Transform t = me.transform;
                Vector3 p = t.position;
                // gear that is a thing: in the hand, it is on
                float nowT = Time.unscaledTime;
                GearItems.Keep(nowT);
                if (GearItems.Props.Count > 0 && nowT >= nextCarryCheck)
                {
                    nextCarryCheck = nowT + 0.1f;
                    int kind = Carried(me);
                    if (kind != 0) { if (!fromItem || Gear != kind) Diag.Event("ski gear: picked up " + (kind == 1 ? "skis" : "a snowboard")); Gear = kind; fromItem = true; }
                    else if (fromItem) { fromItem = false; Gear = 0; Diag.Event("ski gear: put down"); }
                }
                if (fromItem) offPisteSince = -1f;
                if (TestMap) { TestMap = false; WriteMap(); }
                PlayerCharacter wearer = me.GetComponent<PlayerCharacter>();
                Wear(wearer);
                Falls.Spare(wearer, "ski", Gear != 0, true);
                if (Gear == 0 || !Driven.Available("ski")) { ResetRide(); State = Gear == 0 ? "no gear" : "another driver active"; return; }

                if (lastPrototype != Prototype || ridingGear != Gear)
                {
                    ClearModel(); lastPrototype = Prototype; ridingGear = Gear;
                }
                // on a piste? (the nearest sheet below; far down it only counts while flying off a jump)
                bool on = false;
                Vector3 normal = Vector3.up;
                float gap = 0f, nearest = float.MaxValue;
                bool ground = false; Vector3 groundNormal = Vector3.up; float groundAt = float.MaxValue;
                foreach (RaycastHit hit in Physics.RaycastAll(p + Vector3.up * 0.5f, Vector3.down, 14f, ~0, QueryTriggerInteraction.Ignore))
                {
                    if (hit.collider == null) continue;
                    string hitName = hit.collider.name;
                    if (hitName == "Piste Sheet") { if (hit.distance < nearest) { nearest = hit.distance; on = true; normal = hit.normal; gap = hit.distance - 0.5f - BodyHeight; } }
                    else if (hitName.StartsWith("Island ", StringComparison.Ordinal) && hit.distance < groundAt) { groundAt = hit.distance; ground = true; groundNormal = hit.normal; }
                }
                if (on && gap > 2.7f && !wasOn && !airborne) on = false;      // (a sheet far below someone walking: not riding)
                // Off the sheet with speed in hand (a run's flat foot, a gap between sheets, a landing beside the run):
                // the rider glides on over the island's own snow, slowing in the loose snow, until they are down to
                // LooseStop; only then do they walk. Until 2026-12-08 the sheet's edge stopped a rider dead (the user:
                // "not come to an immediate stop when they hit a flat region"). Nobody starts sliding off a piste: only
                // speed brought from one carries on.
                bool loose = false;
                if (!on && ground && (airborne || (wasOn && velocity.magnitude > LooseStop)))
                { on = true; loose = true; normal = groundNormal; gap = groundAt - 0.5f - BodyHeight; }
                if (Prototype && on && !airborne && skiKnown && gap < .3f)
                    normal = Contact(p, normal, skiDir, gap, loose);
                // a jetpack fired in the air takes over
                if (JetpackDriver.Firing && (airborne || wasOn)) { Driven.Give("ski"); airborne = false; wasOn = false; State = "jetpack"; return; }
                // jump: off the snow with all the speed there is (the user, 2026-12-08: "jump on the skis and snowboard
                // while maintaining momentum"); the air phase below is the one a kicker's lip gives
                bool jump = JumpHeld();
                if (jump && !wasJump && on && wasOn && !airborne && gap < 0.4f) { velocity += (Prototype ? Vector3.Slerp(Vector3.up,normal,.38f) : Vector3.up) * JumpSpeed; airborne = true; airSince = Time.unscaledTime; hopUntil = Time.time + 0.2f; Diag.Event("ski: jumped at " + velocity.magnitude.ToString("0.0") + " m/s"); }
                wasJump = jump;
                // In the air: off a kicker's lip (or a roller taken fast) the snow falls away below. Keep the speed, let
                // gravity and the air's drag have it, until the snow comes back up to meet them (or four seconds pass)
                if (TestHop > 0f && on && wasOn && !airborne) { velocity += Vector3.up * TestHop; TestHop = 0f; airborne = true; airSince = Time.unscaledTime; hopUntil = Time.time + 0.2f; }
                PlayerCharacter flyer = (airborne || (wasOn && on && gap > 0.6f)) ? me.GetComponent<PlayerCharacter>() : null;
                if (flyer != null && flyer.rb != null && (!on || gap > 0.25f || Time.time < hopUntil) && (airborne ? Time.unscaledTime - airSince < 4f : true))
                {
                    if (!airborne) { airborne = true; airSince = Time.unscaledTime; }
                    Driven.Take(flyer, "ski", Driven.SkiSit);
                    // (gravity, and the air's drag and top speed as on the snow: see RideModel.Fly)
                    float fx = velocity.x, fy = velocity.y, fz = velocity.z;
                    RideModel.Fly(ref fx, ref fy, ref fz, AirK, MaxSpeed, Time.fixedDeltaTime);
                    velocity = new Vector3(fx, fy, fz);
                    Diag.Touched("ski");
                    flyer.rb.linearVelocity = velocity;
                    Speed = velocity.magnitude;
                    Airtime = Time.unscaledTime - airSince;
                    if (Time.unscaledTime >= nextDisplay) { SampleRide(); nextDisplay = Time.unscaledTime + .1f; }
                    LocalRider = IntPtr.Zero;
                    if (Prototype) audio.Update(t.gameObject, 0, 0);
                    State = (Gear == 2 ? "boarding" : "skiing") + ": in the air";
                    return;
                }
                if (airborne)
                {
                    airborne = false;
                    lastPlaceKnown = false;
                    if (on)
                    {
                        Impact = Mathf.Max(0f, -Vector3.Dot(velocity,normal));
                        Landings++;
                        velocity = Vector3.ProjectOnPlane(velocity, normal);
                        float alignment = Vector3.Dot(velocity.normalized, Vector3.ProjectOnPlane(skiDir, normal).normalized);
                        velocity *= Prototype ? model.Land(Impact, alignment) : .97f;
                    }
                }
                if (!on)
                {
                    Driven.Give("ski");      // off the piste the player walks as ever
                    if (offPisteSince < 0f) offPisteSince = Time.unscaledTime;
                    if (fromItem) State = "carrying " + (Gear == 1 ? "skis" : "a snowboard") + ", off the piste";
                    else if (Time.unscaledTime - offPisteSince > OffPisteSeconds)      // (gear set by a test, not held)
                    { Gear = 0; State = "gear off: left the piste"; Diag.Event("ski gear (set by a test) came off after " + OffPisteSeconds + " s off the piste"); }
                    else State = "off the piste (gear " + Gear + ", " + (OffPisteSeconds - (Time.unscaledTime - offPisteSince)).ToString("0") + " s left)";
                    wasOn = false; lastPlaceKnown = false;
                    if (LocalRider != IntPtr.Zero || Airtime > 0) ClearModel();
                    Speed = 0f; Sample = "";
                    return;
                }
                offPisteSince = -1f;
                PlayerCharacter pc = me.GetComponent<PlayerCharacter>();
                Rigidbody body = pc != null ? pc.rb : null;
                if (body == null) { ResetRide(); State = "no body"; return; }
                if (!wasOn) { velocity = Vector3.ProjectOnPlane(body.linearVelocity, normal); skiKnown = false; }
                wasOn = true;
                // The game's mover is held off while the gear runs (see Driven.cs): it sets a standing player's speed
                // itself every step, so the glide written below never moved anyone who had walked onto the piste.
                Driven.Take(pc, "ski", Driven.SkiSit);

                bool board = Gear == 2;
                float dt = Time.fixedDeltaTime;
                Vector3 fall = Vector3.ProjectOnPlane(Vector3.down, normal);      // down the slope, its length the sine of the slope
                velocity = Vector3.ProjectOnPlane(velocity, normal);
                // steer: turn what speed there is towards where the player looks, along the slope
                Camera cam = Camera.main;
                Vector3 look = cam != null && !Straight ? Vector3.ProjectOnPlane(cam.transform.forward, normal) : fall;
                // (for tests: towards a point, as a player looking down the run does)
                if (TestToX != 0f || TestToZ != 0f) { Vector3 to = new Vector3(TestToX - p.x, 0f, TestToZ - p.z); if (to.sqrMagnitude > 1f) look = Vector3.ProjectOnPlane(to, normal); }
                if (TestWeave > 0f) look = Quaternion.AngleAxis((float)Math.Sin(Time.time * 6.2832f / TestWeavePeriod) * TestWeave, normal) * fall;
                bool haveLook = look.sqrMagnitude > 1e-4f;
                if (haveLook) look.Normalize();
                // The motion (2026-12-09; the user: "skiing ... physics need a realistic overhaul"). The skis point where the
                // rider looks, turning at SkiTurn a second; the rider's speed follows them only as far as the edges grip:
                // each step the edges take away up to Grip m/s2 of the speed across the skis. Nearly in line, that bends the
                // path without costing speed (a carve, radius v2 / Grip); far out of line it scrubs the speed away (a
                // skid: looking hard across the hill at speed is a hockey stop). Gravity pulls down the fall line, and what
                // of it lies across the skis is held by the same edges, so a rider across a steep slope side-slips down it.
                // Snow friction is Mu times the weight on the snow, the air's drag k v2, so top speed comes from the slope
                // (about 27 m/s on 20 degrees), not a clamp. Until then the path itself turned with the camera at 86
                // degrees a second at any speed (4 g at 27 m/s), friction was a tenth of snow's, and 27 m/s was a wall.
                float cosSlope = Mathf.Clamp01(normal.y);
                if (!skiKnown || skiDir.sqrMagnitude < 0.5f) { skiDir = velocity.sqrMagnitude > 1f ? velocity.normalized : haveLook ? look : fall.normalized; skiKnown = true; }
                skiDir = Vector3.ProjectOnPlane(skiDir, normal);
                skiDir = skiDir.sqrMagnitude > 1e-6f ? skiDir.normalized : (haveLook ? look : Vector3.forward);
                float stick = TestPush != 0f ? TestPush : PlaneDriver.Stick();
                var profile = board ? RideProfile.Board : RideProfile.Skis;
                if (Prototype)
                {
                    float error = haveLook ? Mathf.Atan2(Vector3.Dot(Vector3.Cross(skiDir, look),normal),Vector3.Dot(skiDir,look)) : 0;
                    float yaw = model.Steer(profile,error,velocity.magnitude,stick,dt);
                    skiDir = Quaternion.AngleAxis(yaw*Mathf.Rad2Deg,normal)*skiDir;
                }
                else if (haveLook) skiDir = Vector3.RotateTowards(skiDir, look, (board ? BoardTurn : SkiTurn) * dt, 0f);
                // moving, the skis come round at most square across the way the rider runs (a look back up the hill is a
                // stop, not a ride backwards with the skis pointing uphill and the edges holding nothing)
                float vNow = velocity.magnitude;
                if (vNow > 2f)
                {
                    Vector3 run = velocity / vNow;
                    float off = Vector3.Angle(run, skiDir);
                    if (off > SquareMax) skiDir = Vector3.RotateTowards(run, skiDir, SquareMax * Mathf.Deg2Rad, 0f);
                }
                float speed;
                if (Prototype)
                {
                    Vector3 side = Vector3.Cross(normal,skiDir);
                    float forward = Vector3.Dot(velocity,skiDir), across = Vector3.Dot(velocity,side);
                    float fresh = SnowClimate.Loaded ? SnowClimate.FreshAt(p.x,p.z) : 0;
                    model.Step(profile,ref forward,ref across,9.81f*Vector3.Dot(fall,skiDir),
                        9.81f*Vector3.Dot(fall,side),cosSlope,stick,loose,fresh,dt);
                    velocity = skiDir*forward + side*across;
                    speed = velocity.magnitude;
                    lateral = model.Lateral;
                    skid = speed > .5f ? Vector3.Angle(velocity,skiDir) : 0;
                    Edge = model.Edge; Slip = model.Slip;
                    Cut = Mathf.Clamp01(Mathf.Abs(lateral)/18f + Slip*.65f + model.Brake*.35f);
                    LocalRider = pc.Pointer;
                }
                else
                {
                    // gravity
                    velocity += fall * (9.81f * dt);
                    // poling: with the mover off the stick walks nobody, so on the flat the stick pushed forward poles them along
                    if (stick > 0.3f && Vector3.Dot(velocity, skiDir) < PoleSpeed) velocity += skiDir * (PoleAccel * dt);
                    // the edges
                    Vector3 side = Vector3.Cross(normal, skiDir);
                    float across = Vector3.Dot(velocity, side);
                    float grip = (board ? BoardGrip : Grip) * Mathf.Max(0.4f, cosSlope) * dt;
                    float held = Mathf.Clamp(across, -grip, grip);
                    velocity -= side * held;
                    lateral = held / dt;
                    speed = velocity.magnitude;
                    skid = speed > 0.5f ? Vector3.Angle(velocity, skiDir) : 0f;
                    // friction and drag (and the snowplough or heel edge, the stick pulled back)
                    float mu = loose ? MuLoose : board ? MuBoard : Mu;
                    if (stick < -0.3f) mu += Plough;
                    speed = Mathf.Max(0f, speed - (mu * 9.81f * cosSlope + AirK * speed * speed) * dt);
                    speed = Mathf.Min(speed, MaxSpeed);
                    velocity = speed > 1e-4f ? velocity.normalized * speed : Vector3.zero;
                }
                if (Time.unscaledTime >= nextDisplay)
                {
                    SampleRide();
                    nextDisplay = Time.unscaledTime + .1f;
                    Speeds = "slope " + (Mathf.Acos(cosSlope) * Mathf.Rad2Deg).ToString("0") + " deg, " + speed.ToString("0.0") + " m/s, across " + (lateral / 9.81f).ToString("0.00") + " g, skid " + skid.ToString("0") + " deg" + (loose ? ", loose snow" : "");
                }
                // held up by something (a trunk, a fence, a wall): the speed is what is left, not a push kept up against it
                Vector3 went = lastPlaceKnown ? (p - lastPlace) / dt : velocity;
                lastPlace = p; lastPlaceKnown = true;
                if (speed > 3f && went.magnitude < speed * 0.35f)
                {
                    if (Prototype)
                    {
                        // (held back for two steps in a row, not one: a single step that went short, as at a seam between two
                        // sheets, cut a rider's speed to nothing; a trunk or a wall holds them every step and still stops them)
                        if (++blocked >= 2)
                        {
                            speed = Mathf.Min(speed, went.magnitude);
                            model.Edge = 0;
                        }
                    }
                    else if (++blocked >= 5)
                    {
                        blocked = 0;
                        // A lump of the mountain in the way (the runs cross rough ground in places: a 4 m crag stands in the
                        // Downhill course's red lane below its second gate, where a test rider sat for two minutes): the
                        // rider is popped over it with the speed they came with. Anything else (a trunk, a post, a wall)
                        // stops them.
                        Vector3 ahead = velocity.sqrMagnitude > 1e-4f ? velocity.normalized : look;
                        ahead.y = 0f;
                        float rise = -1f;
                        if (ahead.sqrMagnitude > 1e-4f)
                        {
                            ahead.Normalize();
                            for (float reach = 2f; reach <= 8f && rise < 0f; reach += 2f)
                                foreach (RaycastHit hit in Physics.RaycastAll(p + ahead * reach + Vector3.up * 9f, Vector3.down, 12f, ~0, QueryTriggerInteraction.Ignore))
                                {
                                    if (hit.collider == null) continue;
                                    string n2 = hit.collider.name;
                                    if (n2 != "Piste Sheet" && !n2.StartsWith("Island ", StringComparison.Ordinal)) continue;
                                    float up = hit.point.y - (p.y - BodyHeight);
                                    if (up > 0.3f && up > rise) rise = up;
                                }
                        }
                        if (rise > 0f && rise < 7f)
                        {
                            float keep = Mathf.Max(speed, 4f);      // (at least 9 m/s until 2026-12-09: it added speed)
                            velocity = ahead * keep + Vector3.up * Mathf.Sqrt(2f * 9.81f * (rise + 0.6f));
                            airborne = true; airSince = Time.unscaledTime; hopUntil = Time.time + 0.25f;
                            Diag.Event("ski: over a " + rise.ToString("0.0") + " m lump at " + keep.ToString("0.0") + " m/s");
                            Diag.Touched("ski");
                            body.linearVelocity = velocity;
                            Speed = keep;
                            State = (board ? "boarding" : "skiing") + ": over a lump";
                            return;
                        }
                        speed = went.magnitude;
                    }
                }
                else blocked = 0;
                if (speed < 0f) speed = 0f;
                velocity = velocity.sqrMagnitude > 1e-6f ? velocity.normalized * speed : Vector3.zero;
                Acceleration = (speed - Speed) / dt;
                Radius = Mathf.Abs(lateral) > .05f ? speed * speed / Mathf.Abs(lateral) : 0;
                Speed = speed;
                if (Prototype) audio.Update(t.gameObject, speed, Cut);
                // The skis point the way they run. They hung under the player at the body's own facing, so a skier who
                // looked across the slope went down it with the skis sideways (seen in the recording of 2026-11-28).
                // (pulled back, the new handling's edge brake turns them across the run, a board further: the side is the
                // last turn's, kept while the brake is on)
                if (Prototype && model.Brake < .05f) brakeSide = Edge >= 0f ? 1f : -1f;
                float braced = Prototype ? brakeSide * model.Brake * (board ? 70f : 48f) : 0f;
                if (skiDir.sqrMagnitude > 0.5f) GearFit.Told(pc, skiDir, normal, braced, Prototype ? Edge * (board ? 26f : 22f) : 0f);      // (the skis, not the path: a skid shows them across it)
                // keep to the snow: close the gap to the sheet a little each step
                Diag.Touched("ski");
                body.linearVelocity = velocity + Vector3.down * Mathf.Clamp(gap * 6f, -2f, 6f);
                State = (board ? "boarding " : "skiing ") + speed.ToString("0.0") + " m/s" + (loose ? ", off the sheet" : "") + (blocked > 0 ? ", held up" : "");
            }
            catch (Exception e)
            {
                ResetRide();
                if (State.StartsWith("stopped")) return;
                State = "stopped: " + e.GetType().Name + ": " + e.Message;
                Plugin.L.LogWarning("Winter Walk: skiing stopped: " + e.GetType().Name + ": " + e.Message);
            }
        }
    }
}
