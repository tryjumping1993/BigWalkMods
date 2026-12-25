// Winter Walk: the monster (the Dinosaurs pack's "Monster", DinosaursPuzzle.Monster.cs; the user, 2026-12-07: "a
// gigantic (~40m tall), Godzilla esque creature that roams the winter isle, breathing fire, lighting trees aflame,
// melting snow, and wreaking general havoc in the area it is in").
//
// Only the host decides. It keeps the monster away for MonsterFirstMinutes of a walk, then brings it up out of the sea
// west of the mountain (the far side from the lowlands), wades it round the north-west coast and ashore on the north
// lowland, and from there walks it step by step about the lowlands (ground under 50 m, never over ground above 75 m):
// towards a goal that is a player on the island (whoever shot it last, else one at random) or a place at random. Between
// steps it stands and breathes fire, at a player in range or at the ground ahead: it draws breath for KCharge seconds
// (its back plates alight, flames at its jaws: the time to run), then the fire sweeps across the place for KBurn. The
// host publishes all of it as one text through the pack's DinoControl ("monster orders": the step it is on, the fire,
// its life, and the fires of the last minutes), and every PC places and moves the monster from that and the network
// clock, burns the same trees (Dresser.Fire.cs), melts the same snow (SnowClimate.Scorch) and draws the fire itself
// (MonsterFire.cs).
//
// 2026-12-21 (the fire's review; the user: "the snow and fire effects can be made much more striking and believable"): the
// fire's lights are FireLights' (the jaws' and the strike's were two real lights of their own, as strong by day as by
// night; every fire is lit now, a quarter as strong by day); its tick is FireDriver's, so fire no longer stops with the
// monster; each burn is told to FireDriver as a scorch mark (the ground shader chars it and melts the snow outward; the
// snowpack's own map follows four seconds on); a fire on snow steams while it is young and its ground for a while after;
// the back plates light in turn from the tail to the neck as he draws breath, and go out the same way.
//  - Trees in a fire burn, char and grow back in about twelve minutes; trees it walks through are trodden down.
//  - The snow where a fire struck is gone (the ground bare and wet, roofs and drifts too) and comes back in minutes.
//  - Its feet leave pits in the snow (SnowTrails.Pit).
//  - Dinosaurs it treads on or burns are knocked out (mode 4: on their side for KnockSeconds, then they walk home).
//  - A player in its fire or under its feet is caught as a dinosaur catches one (drops everything, wakes at the last
//    tower visited); each PC judges its own player. A roof overhead keeps the fire off; flying a plane keeps both off.
//  - Crossbow bolts hurt it (1 a bolt, 3 in the head, from up to KBoltRange 150 m: FireCrossbow asks MonsterBolt). It has
//    MonsterMaxHP 600 and heals KRegen a second once nobody has hit it for KRegenAfter 20 s, so one bow cannot wear it
//    down. At nothing it falls, lies, sinks away, and comes back out of the sea MonsterReturnMinutes later.
// Config "Monster" (the host's) false keeps it away.
// Tests (host): MonsterTestArrive (comes out of the sea now), MonsterTestAshore (stands by the plaza now),
// MonsterTestFire (breathes at its next chance), MonsterTestHit (that much damage), MonsterTestGotoX and Z (walks there),
// MonsterOff; MonsterState, MonsterLast, MonsterHP.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace WinterWalk
{
    public partial class DinoDriver
    {
        public static string MonsterState = "not found";
        public static string MonsterLast = "";
        public static bool MonsterOff;                      // (host) keeps it away, as the config does
        public static float MonsterMaxHP = 600f;
        public static float MonsterFirstMinutes = 6f;       // into a walk before it first comes
        // His timetable (the user, 2026-12-08): he roams MonsterRoamMinutes, walks into the nearest sea and is away
        // MonsterReturnMinutes; defeated, he stays away MonsterDefeatMinutes.
        public static float MonsterRoamMinutes = 15f, MonsterReturnMinutes = 15f, MonsterDefeatMinutes = 30f;
        public static float MonsterHears = 50f;             // a player's noise within this of him provokes him (as does a hit)
        public static float MonsterSees = 150f;             // a player he (or Mothra) can see within this is hunted (the user, 2026-12-09: "too passive"); 0: noise and hits only
        public static float MonsterProvoked = 40f;          // seconds he goes for whoever provoked him, after their last noise or hit
        public static float MonsterGunHit = 4f, MonsterGunHead = 12f, MonsterMissileShare = 0.15f;      // a light gun's hit; a plane's missile, of his whole life
        public static bool MonsterTestArrive, MonsterTestAshore, MonsterTestFire, MonsterTestFly, MonsterTestLeave;
        // (live, for looking at the flying pose)
        public static float KLeanFly = 50f, KNeckFly = -46f, KLegFly = 62f, KShinFly = 48f, KTailFly = -17f, KFold = 80f, KFoldMid = -150f, KFoldTip = 150f;
        public static float MonsterTestHit;
        public static float MonsterTestGotoX, MonsterTestGotoZ;      // (host) both set: it walks there now
        public static float MonsterHP;                      // read-only
        public static float KnockSeconds = 60f;             // a dinosaur it knocks out lies this long

        const float KWalk = 4.5f, KSea = 8f, KCharge = 2.4f, KBurn = 3.2f, KFireReach = 8f, KStomp = 7.5f, KBoltRange = 150f, KRegenAfter = 20f, KRegen = 2f;
        const float KBurnRadius = 13f, KScorchSeconds = 540f, KLowland = 50f, KTooHigh = 75f, KDying = 42f;
        const float KFlySpeed = 22f;
        const float KLinger = 26f;      // each place the breath struck burns on as a bonfire this long, dying down (as long as a tree burns)
        const float KSteamAfter = 50f;  // ...and where it burnt on snow, the ground steams thinly this long after
        // out of the sea west of the mountain, round the north-west coast, ashore on the north lowland's west end
        static readonly Vector2[] Approach =
        {
            new Vector2(-2700f, -1450f), new Vector2(-2420f, -1250f), new Vector2(-2300f, -960f), new Vector2(-2080f, -770f), new Vector2(-1790f, -812f),      // (the last is on the beach: until 2026-12-07 it was (-2010, -820), 200 m out at sea)
        };

        struct KBurnt { public double t; public float x, z, r; }
        sealed class Kaiju
        {
            public Transform root, neck, head, jaw, glow, eyes;
            public readonly Transform[] tail = new Transform[5], leg = new Transform[2], shin = new Transform[2], arm = new Transform[2];
            public readonly Transform[] foot = new Transform[2], forearm = new Transform[2], hand = new Transform[2];      // (since 2026-12-10's skinned body)
            public readonly Transform[] wing = new Transform[2], wingMid = new Transform[2], wingTip = new Transform[2];
            // flight (the user, 2026-12-08: "give godzilla wings and have him fly around all heights of the map/mountain"):
            // a segment's mode is 0 on the ground, 1 in the air with ya and yb the heights over the ground under him at its
            // two ends (0 at a take-off's start and a landing's end), 2 sinking into the sea where he stands
            public int mode; public float ya, yb;
            public float fly, flap, lastHeading, bank; public bool wasAir;
            public readonly List<(Transform part, Bounds bounds, bool head)> targets = new List<(Transform, Bounds, bool)>();
            public Material glowMaterial;
            // the host's orders
            public int phase;                 // 0 away, 1 about, 2 dying
            public double t0; public Vector2 a, b; public float dur;
            public double fireAt; public Vector3 fireTo; public Vector2 sweep;
            public float hp; public double hitAt = -1e9, arriveAt;
            public readonly List<KBurnt> burns = new List<KBurnt>();
            // as shown here
            public Vector2 shown; public float y, heading, stride, roll, lift; public bool placed;
            public float nextGround, nextTread, nextCatch; public int steps;
            public readonly HashSet<long> applied = new HashSet<long>();
            public readonly Dictionary<long, float> burnGround = new Dictionary<long, float>();      // (the ground's height at each fire)
            public readonly Dictionary<long, bool> burnSnow = new Dictionary<long, bool>();          // (whether each fire found snow to boil off: asked before anything of it was scorched)
            public Transform[] plates = new Transform[0]; public bool[] plateOn = new bool[0];      // "Plates Glow"'s pieces, tail to neck (packs since 2026-12-21; none: the whole of it at once)
            public double glowEnd = -1e9;
        }
        Kaiju kaiju;
        // the host's plan
        readonly System.Random kRandom = new System.Random();
        double kNextLook;
        bool kHostInit, kDirty; int kRoute; double kNextFire; uint kAggro; double kAggroUntil; Vector2 kGoal; int kGoalSteps; uint kGoalPlayer;
        double kLeaveAt, kNextFlight, kNoiseFade; int kLegs; float kAgl; bool kLeaving, kSeaKnown; Vector2 kSea;
        float kNextPublish, kNextHost; string kPublished = ""; int kSeenVersion = -1;
        float kNextState; bool kWarned;
        LineRenderer kBarBack, kBarFill;
        // The breath's core (2026-12-21; packs since then have "Monster Breath" in the store): a faint streaming cone inside the
        // ragged sheath of particles, from the jaws as far as the jet has flown, so the breath reads as one focused thing with
        // a direction. BreathCore scales its width live (0: none)
        public static float BreathCore = 1f;
        GameObject kCore; bool kCoreOn;
        static FieldInfo ctlMonster, ctlMonsterVersion; static MethodInfo ctlPublishMonster;

        float KR(float a, float b) => a + (b - a) * (float)kRandom.NextDouble();

        void FindMonster()
        {
            kaiju = null; kHostInit = false; kSeenVersion = -1; kPublished = "";
            Transform root = packRoot != null ? packRoot.transform.Find("Monster") : null;
            if (root == null) { MonsterState = "no Monster in the Dinosaurs pack"; return; }
            // (since 2026-12-10 one skinned body: the parts are its bones, nested under "Body", found by name at any depth)
            var k = new Kaiju { root = root, neck = Deep(root, "Neck"), glow = root.Find("Plates Glow") };
            k.head = k.neck != null ? Deep(k.neck, "Head") : null;
            k.jaw = k.head != null ? Deep(k.head, "Jaw") : null;
            k.eyes = k.head != null ? k.head.Find("Eyes") : null;
            for (int i = 0; i < 5; i++) k.tail[i] = Deep(root, "Tail " + (i + 1));
            string[] sides = { "L", "R" };
            for (int i = 0; i < 2; i++)
            {
                k.leg[i] = Deep(root, "Leg " + sides[i]);
                k.shin[i] = Deep(root, "Shin " + sides[i]);
                k.foot[i] = Deep(root, "Foot " + sides[i]);
                k.arm[i] = Deep(root, "Arm " + sides[i]);
                k.forearm[i] = Deep(root, "Forearm " + sides[i]);
                k.hand[i] = Deep(root, "Hand " + sides[i]);
                k.wing[i] = Deep(root, "Wing " + sides[i]);
                k.wingMid[i] = Deep(root, "Wing Mid " + sides[i]);
                k.wingTip[i] = Deep(root, "Wing Tip " + sides[i]);
            }
            if (k.neck == null || k.head == null || k.leg[0] == null || k.leg[1] == null) { MonsterState = "the pack's Monster lacks parts"; return; }
            CollectBoxes(root, k.targets);
            if (k.targets.Count == 0) Plugin.L.LogWarning("Winter Walk: the monster has no hit boxes (\"Hit ...\"): nothing will hurt it");
            MeshRenderer eyes = k.eyes != null ? k.eyes.GetComponent<MeshRenderer>() : null;
            k.glowMaterial = eyes != null ? eyes.sharedMaterial : null;
            // (what the fire is drawn and heard with, the pack's "Monster Store", is FireDriver's to find since 2026-12-21: fire
            // does not wait on the monster's parts)
            try
            {
                if (kCore != null) Destroy(kCore);
                kCore = null; kCoreOn = false;
                Transform storeT = packRoot.transform.Find("Monster Store"), breathT = storeT != null ? storeT.Find("Monster Breath") : null;
                if (breathT != null)
                {
                    kCore = UnityEngine.Object.Instantiate((UnityEngine.Object)breathT.gameObject).Cast<GameObject>();
                    kCore.name = "Winter Walk monster's breath";
                    kCore.SetActive(false);
                }
            }
            catch (Exception e) { kCore = null; WalkRuntime.Warn("the breath's core", e); }
            if (k.glow != null && k.glow.childCount > 0)
            {
                // the plates in pieces, to light in turn: "Plates Glow 0" at the tail .. the last at the neck
                var pieces = new List<Transform>();
                for (int i = 0; i < 16; i++) { Transform piece = k.glow.Find("Plates Glow " + i); if (piece == null) break; pieces.Add(piece); }
                k.plates = pieces.ToArray(); k.plateOn = new bool[k.plates.Length];
                for (int i = 0; i < k.plates.Length; i++) k.plateOn[i] = k.plates[i].gameObject.activeSelf;
            }
            k.shown = Approach[0]; k.y = -70f;
            root.gameObject.SetActive(false);
            kaiju = k;
            MonsterState = "found; away";
        }

        static bool BindMonster()
        {
            if (ctlPublishMonster != null) return true;
            if (ctlReport == null) return false;
            Type t = ctlReport.DeclaringType;
            ctlMonster = t.GetField("Monster"); ctlMonsterVersion = t.GetField("MonsterVersion"); ctlPublishMonster = t.GetMethod("PublishMonster");
            return ctlPublishMonster != null;
        }

        // ---- where it is by its orders ----
        static Vector2 KPos(Kaiju k, double now)
        {
            if (k.dur <= 0.01f) return k.b;
            float f = (float)((now - k.t0) / k.dur);
            return Vector2.Lerp(k.a, k.b, f < 0f ? 0f : f > 1f ? 1f : f);
        }
        // seconds the breath takes from the mouth to where it lands
        static double KFlight(Vector3 mouth, Vector3 strike) => (strike - mouth).magnitude / 62.0;
        static Vector3 KSweep(Kaiju k, double now)
        {
            float u = Mathf.Clamp01((float)((now - k.fireAt) / KBurn)) * 2f - 1f;
            return new Vector3(k.fireTo.x + k.sweep.x * u, k.fireTo.y, k.fireTo.z + k.sweep.y * u);
        }

        // the ground it stands on: the island's, or the sea's floor as it has it (wading at the coast, under water far out)
        static float KGround(Vector2 p, float from)
        {
            float land = SnowClimate.ElevAt(p.x, p.y);
            if (land >= 0f) return GroundAt(p, Mathf.Max(from, land), out float y) && y > -3f ? y : land;
            float ox = Mathf.Max(0f, Mathf.Max(Dresser.X0 - p.x, p.x - Dresser.X1)), oz = Mathf.Max(0f, Mathf.Max(Dresser.Z0 - p.y, p.y - Dresser.Z1));
            float outside = Mathf.Sqrt(ox * ox + oz * oz);
            return -10f - 34f * Mathf.Clamp01((outside - 140f) / 260f);
        }

        // ---- the orders' text ----
        string EncodeMonster(Kaiju k)
        {
            var sb = new StringBuilder("K3|");
            sb.Append(k.phase).Append('|').Append(F(k.t0)).Append('|').Append(F(k.a.x)).Append('|').Append(F(k.a.y)).Append('|').Append(F(k.b.x)).Append('|').Append(F(k.b.y)).Append('|').Append(F(k.dur)).Append('|')
              .Append(k.mode).Append('|').Append(F(k.ya)).Append('|').Append(F(k.yb)).Append('|')
              .Append(F(k.fireAt)).Append('|').Append(F(k.fireTo.x)).Append('|').Append(F(k.fireTo.y)).Append('|').Append(F(k.fireTo.z)).Append('|').Append(F(k.sweep.x)).Append('|').Append(F(k.sweep.y)).Append('|')
              .Append(F(Mathf.Ceil(k.hp))).Append('|').Append(F(k.hitAt < 0 ? 0 : k.hitAt)).Append('|').Append(F(k.arriveAt)).Append('|');
            for (int i = 0; i < k.burns.Count; i++)
            {
                if (i > 0) sb.Append(';');
                sb.Append(F(k.burns[i].t)).Append(',').Append(F(k.burns[i].x)).Append(',').Append(F(k.burns[i].z)).Append(',').Append(F(k.burns[i].r));
            }
            return sb.ToString();
        }

        static bool DecodeMonster(Kaiju k, string text)
        {
            if (string.IsNullOrEmpty(text) || !text.StartsWith("K3|", StringComparison.Ordinal)) return false;
            string[] f = text.Split('|');
            if (f.Length < 21) return false;
            double D(string s) => double.Parse(s, CultureInfo.InvariantCulture);
            k.phase = int.Parse(f[1], CultureInfo.InvariantCulture);
            k.t0 = D(f[2]); k.a = new Vector2(P(f[3]), P(f[4])); k.b = new Vector2(P(f[5]), P(f[6])); k.dur = P(f[7]);
            k.mode = int.Parse(f[8], CultureInfo.InvariantCulture); k.ya = P(f[9]); k.yb = P(f[10]);
            k.fireAt = D(f[11]); k.fireTo = new Vector3(P(f[12]), P(f[13]), P(f[14])); k.sweep = new Vector2(P(f[15]), P(f[16]));
            k.hp = P(f[17]); double hit = D(f[18]); k.hitAt = hit <= 0 ? -1e9 : hit; k.arriveAt = D(f[19]);
            k.burns.Clear();
            if (f[20].Length > 0)
                foreach (string one in f[20].Split(';'))
                {
                    string[] w = one.Split(',');
                    if (w.Length >= 4) k.burns.Add(new KBurnt { t = D(w[0]), x = P(w[1]), z = P(w[2]), r = P(w[3]) });
                }
            return true;
        }

        // ---- the host ----
        void KSegment(Kaiju k, double now, Vector2 from, Vector2 to, float speed)
        {
            k.t0 = now; k.a = from; k.b = to; k.dur = Mathf.Max(0.1f, (to - from).magnitude / speed);
            k.mode = 0; k.ya = k.yb = 0f;
            kDirty = true;
        }
        // (agl over 0: hovering that high)
        void KStand(Kaiju k, double now, Vector2 at, float seconds, float agl = 0f) { k.t0 = now; k.a = at; k.b = at; k.dur = seconds; k.mode = agl > 0f ? 1 : 0; k.ya = k.yb = agl; kDirty = true; }
        void KFly(Kaiju k, double now, Vector2 from, Vector2 to, float aglFrom, float aglTo)
        {
            k.t0 = now; k.a = from; k.b = to; k.dur = Mathf.Max(3.5f, (to - from).magnitude / KFlySpeed);
            k.mode = 1; k.ya = aglFrom; k.yb = aglTo; kAgl = aglTo;
            kDirty = true;
        }
        // where a flight goes next: whoever provoked him; else, one time in three, the mountain's top; else anywhere over
        // the isle and the sea round it. Never more than 650 m in one leg.
        Vector2 PickFlight(double now, Vector2 pos)
        {
            Vector2 to;
            PlayerCharacter hunted = kAggro != 0 && now < kAggroUntil ? PlayerById(kAggro) : null;
            if (hunted != null) to = new Vector2(hunted.transform.position.x, hunted.transform.position.z) + new Vector2(KR(-50f, 50f), KR(-50f, 50f));
            else if (kRandom.NextDouble() < 0.33) to = new Vector2(-1800f, -1490f) + new Vector2(KR(-160f, 160f), KR(-160f, 160f));
            else to = new Vector2(KR(Dresser.X0 - 120f, Dresser.X1 + 120f), KR(Dresser.Z0 - 120f, Dresser.Z1 + 120f));
            Vector2 d = to - pos;
            if (d.magnitude > 650f) to = pos + d.normalized * 650f;
            if (d.magnitude < 120f) to = pos + (d.sqrMagnitude > 1f ? d.normalized : Vector2.right) * 120f;
            return to;
        }
        // The nearest open sea to walk into: along 24 bearings, the first water that goes on for 260 m (the lake and the
        // creek do not: the first version walked him into the lake, where he paced from bank to bank), and 150 m out into it.
        static bool OpenSea(Vector2 from, Vector2 dir, float r)
        {
            for (float more = 0f; more <= 260f; more += 26f) { Vector2 q = from + dir * (r + more); if (SnowClimate.ElevAt(q.x, q.y) >= 0f) return false; }
            return true;
        }
        static Vector2 TowardSea(Vector2 pos)
        {
            float best = 1e9f; Vector2 pick = pos + new Vector2(0f, 600f);
            for (int a = 0; a < 24; a++)
            {
                Vector2 dir = new Vector2(Mathf.Cos(a * Mathf.PI / 12f), Mathf.Sin(a * Mathf.PI / 12f));
                for (float r = 0f; r < 1400f && r < best; r += 20f)
                {
                    Vector2 q = pos + dir * r;
                    if (SnowClimate.ElevAt(q.x, q.y) >= 0f || !OpenSea(pos, dir, r)) continue;
                    best = r; pick = q + dir * 150f;
                    break;
                }
            }
            return pick;
        }
        // Host: a player's noise near him provokes him (DinoDriver.HearReports hands every report on)
        readonly Dictionary<uint, float> kNoise = new Dictionary<uint, float>();
        void MonsterNoise(uint id, Vector3 at, float amount, double now)
        {
            Kaiju k = kaiju;
            if (k == null || k.phase != 1 || amount <= 0f) return;
            float dx = at.x - k.shown.x, dz = at.z - k.shown.y, dist = Mathf.Sqrt(dx * dx + dz * dz);
            if (dist > MonsterHears || Mathf.Abs(at.y - k.root.position.y) > 140f) return;
            kNoise.TryGetValue(id, out float had);
            had += amount * (1f - 0.5f * dist / MonsterHears);
            kNoise[id] = had;
            if (had < Threshold) return;
            if (kAggro != id || now > kAggroUntil) { MonsterLast = "the monster heard player " + id + " " + dist.ToString("0") + " m off and turns on them"; Diag.Event(MonsterLast); }
            kAggro = id; kAggroUntil = now + MonsterProvoked; kNoise[id] = Threshold * 0.6f;
        }

        // Host: who of the players can be seen from 'eye' within MonsterSees: the one hunted already if still in sight, else
        // the nearest. Seen means nothing solid lies between (players, carried things, triggers and the sea's swim floor
        // do not hide anyone; the ground, cabins and the mine's rock do).
        public static float SpareSeconds = 45f;      // a player just caught (waking at a tower) is not hunted by sight for this long
        static readonly Dictionary<uint, double> Spared = new Dictionary<uint, double>();
        static uint Sighted(Vector3 eye, uint keep, double now)
        {
            if (MonsterSees <= 0f) return 0;
            uint best = 0; float bestD = 1e9f;
            try
            {
                var all = PlayerCharacter.allPlayerCharacters;
                for (int i = 0; all != null && i < all.Count; i++)
                {
                    PlayerCharacter pc = all[i];
                    if (pc == null || (pc.playerNetworking != null && pc.playerNetworking.isGhost)) continue;
                    Vector3 pp = pc.transform.position;
                    float dx = pp.x - eye.x, dy = pp.y - eye.y, dz = pp.z - eye.z, d = Mathf.Sqrt(dx * dx + dy * dy + dz * dz);
                    if (d > MonsterSees || d < 1f) continue;
                    uint id = NetId(pc);
                    if (Spared.TryGetValue(id, out double until) && now < until) continue;
                    if (!InSight(eye, pp, d)) continue;
                    if (id == keep) return id;
                    if (d < bestD) { bestD = d; best = id; }
                }
            }
            catch (Exception) { }
            return best;
        }
        static bool InSight(Vector3 eye, Vector3 to, float d)
        {
            Vector3 dir = new Vector3((to.x - eye.x) / d, (to.y - eye.y) / d, (to.z - eye.z) / d);
            foreach (RaycastHit hit in Physics.RaycastAll(eye, dir, d - 0.8f, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.rigidbody != null) continue;      // players, carried things
                Collider c = hit.collider;
                if (c != null && c.name == "FloatFloorCollider") continue;
                return false;
            }
            return true;
        }

        void Knock(Dino d, double now)
        {
            if (d.mode == 4) return;
            d.mode = 4; d.t0 = now; d.p0 = d.pos; d.v0 = Vector2.zero; d.target = 0; d.annoyed = 0f; d.loudest = 0; d.loudestAmount = 0f;
            nextPublish = 0f;
            MonsterLast = "the monster knocked out a dinosaur at " + d.pos;
            Diag.Event(MonsterLast);
        }

        static bool OnIsland(Vector3 p) => SnowClimate.ElevAt(p.x, p.z) >= 0f;

        // can it walk straight from a to b: never over ground above KTooHigh (the sea and the lake are no bar)
        static bool KLine(Vector2 a, Vector2 b)
        {
            float length = (b - a).magnitude;
            int n = Mathf.Max(2, (int)(length / 12f));
            for (int s = 1; s <= n; s++)
            {
                Vector2 q = Vector2.Lerp(a, b, s / (float)n);
                if (SnowClimate.ElevAt(q.x, q.y) > KTooHigh) return false;
            }
            return true;
        }
        static bool KIsLowland(Vector2 p)
        {
            float e = SnowClimate.ElevAt(p.x, p.y);
            return e >= 2f && e < KLowland && SnowClimate.SlopeAt(p.x, p.y) < 24 && (SnowClimate.FlagsAt(p.x, p.y) & 4) == 0;
        }

        Vector2 PickStep(Kaiju k, double now, Vector2 pos)
        {
            // the goal: whoever shot it lately, a player on the island, or a place on the lowland
            PlayerCharacter hunted = kAggro != 0 && now < kAggroUntil ? PlayerById(kAggro) : null;
            if (hunted != null && OnIsland(hunted.transform.position)) { kGoalPlayer = kAggro; kGoalSteps = 2; }
            else if (kGoalSteps <= 0 || (kGoal - pos).magnitude < 60f)
            {
                // (until 2026-12-08 half his walks made for a player on the isle. The user: "they should have to provoke
                // him by making noise within 50m or by damaging him, otherwise he just roams randomly destroying things")
                kGoalPlayer = 0; kGoalSteps = 6;
                if (kGoalPlayer == 0 && SnowClimate.RandomLand(kRandom, KLowland - 5f, 20, out float gx, out float gz)) kGoal = new Vector2(gx, gz);
            }
            if (kGoalPlayer != 0)
            {
                PlayerCharacter pc = PlayerById(kGoalPlayer);
                if (pc != null) kGoal = new Vector2(pc.transform.position.x, pc.transform.position.z); else kGoalSteps = 0;
            }
            kGoalSteps--;
            Vector2 ahead = new Vector2(Mathf.Sin(k.heading * Mathf.Deg2Rad), Mathf.Cos(k.heading * Mathf.Deg2Rad));
            float best = 1e9f; Vector2 pick = pos; bool found = false;
            for (int i = 0; i < 32; i++)
            {
                float a = KR(0f, Mathf.PI * 2f), r = KR(45f, 105f);
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a)), p = pos + dir * r;
                if (!KIsLowland(p) || !KLine(pos, p)) continue;
                float score = (p - kGoal).magnitude + (Vector2.Dot(dir, ahead) < -0.35f ? 50f : 0f) + KR(0f, 25f);
                if (score < best) { best = score; pick = p; found = true; }
            }
            if (found) return pick;
            // nowhere near: make for the nearest dinosaur's home (known good lowland), wading if it must
            float nearest = 1e9f;
            foreach (Dino d in dinos) { float dd = (d.home - pos).magnitude; if (dd > 30f && dd < nearest) { nearest = dd; pick = d.home; } }
            if (nearest > 1e8f) pick = Approach[Approach.Length - 1];
            if ((pick - pos).magnitude > 110f) pick = pos + (pick - pos).normalized * 110f;
            kGoalSteps = 0;
            return pick;
        }

        bool PlanFire(Kaiju k, double now, Vector2 pos, float agl = 0f)
        {
            Vector3 target = Vector3.zero; bool have = false;
            try
            {
                var all = PlayerCharacter.allPlayerCharacters;
                PlayerCharacter pick = null; float nearest = 95f;
                for (int i = 0; all != null && i < all.Count; i++)
                {
                    PlayerCharacter pc = all[i];
                    if (pc == null || (pc.playerNetworking != null && pc.playerNetworking.isGhost)) continue;
                    Vector3 pp = pc.transform.position;
                    float d = (new Vector2(pp.x, pp.z) - pos).magnitude;
                    if (d < 12f || d > (agl > 0f ? 125f : 95f) || Mathf.Abs(pp.y - k.root.position.y) > (agl > 0f ? 170f : 30f)) continue;
                    if (NetId(pc) == kAggro && now < kAggroUntil) { pick = pc; break; }      // (only whoever provoked him)
                }
                if (pick != null && kRandom.NextDouble() < 0.85) { Vector3 pp = pick.transform.position; target = new Vector3(pp.x, pp.y - 0.75f, pp.z); have = true; }
            }
            catch (Exception) { }
            for (int attempt = 0; attempt < 10 && !have; attempt++)
            {
                float a = (k.heading + KR(-65f, 65f)) * Mathf.Deg2Rad, r = KR(38f, 85f);
                Vector2 p = pos + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * r;
                float e = SnowClimate.ElevAt(p.x, p.y);
                if (e < 0f) continue;
                target = new Vector3(p.x, GroundAt(p, e, out float gy) ? gy : e, p.y); have = true;
            }
            if (!have) return false;
            Vector2 to = new Vector2(target.x - pos.x, target.z - pos.y);
            Vector2 across = to.sqrMagnitude > 1f ? new Vector2(-to.y, to.x).normalized : Vector2.right;
            k.fireAt = now + KCharge; k.fireTo = target; k.sweep = across * (kRandom.Next(2) == 0 ? 11f : -11f);
            KStand(k, now, pos, KCharge + KBurn + 0.9f, agl);
            float high = agl + 30f;
            for (int i = k.burns.Count - 1; i >= 0; i--) if (now - k.burns[i].t > Dresser.RegrowSeconds) k.burns.RemoveAt(i);
            foreach (float u in new[] { -0.66f, 0f, 0.66f })
            {
                var burnt = new KBurnt { t = k.fireAt + 0.1 + Math.Sqrt((target.x - pos.x) * (target.x - pos.x) + (target.z - pos.y) * (target.z - pos.y) + high * high) / 62.0 + KBurn * (u + 1f) * 0.5f * 0.8f, x = target.x + k.sweep.x * u, z = target.z + k.sweep.y * u, r = KBurnRadius };
                k.burns.Add(burnt);      // (dinosaurs there are knocked out when the fire reaches the place: KnockBurnt)
            }
            while (k.burns.Count > 36) k.burns.RemoveAt(0);
            MonsterLast = "the monster breathes fire at " + target;
            Diag.Event(MonsterLast);
            return true;
        }

        // Host: a dinosaur is knocked out when the fire reaches where it stands. Until 2026-12-08 every dinosaur along
        // the sweep fell the moment the breath was planned, the 2.4 s of drawing breath before any flame.
        readonly HashSet<double> kKnocked = new HashSet<double>();
        void KnockBurnt(Kaiju k, double now)
        {
            if (kKnocked.Count > 200) kKnocked.Clear();
            for (int i = 0; i < k.burns.Count; i++)
            {
                KBurnt burnt = k.burns[i];
                if (now < burnt.t || now > burnt.t + 3.0 || !kKnocked.Add(burnt.t)) continue;
                foreach (Dino d in dinos) if (d.root.gameObject.activeSelf && (d.pos - new Vector2(burnt.x, burnt.z)).magnitude < KBurnRadius + 2f) Knock(d, now);
            }
        }

        void MonsterHost(Kaiju k, double now, float dt)
        {
            KnockBurnt(k, now);
            bool allowed = !MonsterOff && (Plugin.MonsterOn == null || Plugin.MonsterOn.Value);
            if (!kHostInit)
            {
                kHostInit = true;
                // (the pack loaded again in a walk: carry on from what was published)
                string had = ctlMonster != null ? (string)ctlMonster.GetValue(null) : "";
                if (!DecodeMonster(k, had)) { k.phase = 0; k.arriveAt = now + MonsterFirstMinutes * 60.0; k.hp = MonsterMaxHP; }
                kRoute = Approach.Length - 1; kNextFire = now + 20.0; kDirty = true;
            }
            if (MonsterTestAshore)
            {
                MonsterTestAshore = false;
                k.phase = 1; k.hp = MonsterMaxHP; k.hitAt = -1e9; k.fireAt = 0; kRoute = Approach.Length - 1; kNextFire = now + 8.0; kGoalSteps = 0;
                kLeaveAt = now + MonsterRoamMinutes * 60.0; kNextFlight = now + KR(70f, 130f); kLeaving = false; kLegs = 0; kAgl = 0f; kAggro = 0;
                KStand(k, now, new Vector2(-760f, -930f), 1.5f);
            }
            if (MonsterTestGotoX != 0f && MonsterTestGotoZ != 0f && k.phase == 1)
            {
                if (k.mode == 1 && kAgl > 1f) KFly(k, now, KPos(k, now), new Vector2(MonsterTestGotoX, MonsterTestGotoZ), kAgl, kAgl);
                else KSegment(k, now, KPos(k, now), new Vector2(MonsterTestGotoX, MonsterTestGotoZ), KWalk);
                k.fireAt = 0; kNextFire = now + k.dur + 4.0; MonsterTestGotoX = MonsterTestGotoZ = 0f;
            }
            Vector2 pos = KPos(k, now);
            switch (k.phase)
            {
                case 0:
                    MonsterTestHit = 0f;
                    if (allowed && (now >= k.arriveAt || MonsterTestArrive))
                    {
                        MonsterTestArrive = false;
                        k.phase = 1; k.hp = MonsterMaxHP; k.hitAt = -1e9; k.fireAt = 0; kRoute = 1; kNextFire = now + 40.0; kGoalSteps = 0; kAggro = 0;
                        kLeaveAt = now + MonsterRoamMinutes * 60.0; kNextFlight = now + KR(150f, 230f); kLeaving = false; kLegs = 0; kAgl = 0f;
                        KSegment(k, now, Approach[0], Approach[1], KSea);
                        MonsterLast = "the monster rises from the sea west of the mountain";
                        Plugin.L.LogInfo("Winter Walk: " + MonsterLast);
                        Diag.Event(MonsterLast);
                    }
                    break;
                case 1:
                    if (!allowed) { k.phase = 0; k.arriveAt = now + 60.0; kDirty = true; break; }
                    if (MonsterTestHit > 0f) { k.hp -= MonsterTestHit; MonsterTestHit = 0f; k.hitAt = now; kDirty = true; }
                    if (k.hp <= 0f)
                    {
                        k.hp = 0f; k.phase = 2; k.fireAt = 0;
                        KStand(k, now, pos, KDying, k.mode == 1 ? Mathf.Lerp(k.ya, k.yb, Mathf.Clamp01((float)((now - k.t0) / Mathf.Max(0.1f, k.dur)))) : 0f);      // (shot down in flight: he falls from there)
                        kLeaving = false; kLegs = 0; kAgl = 0f;
                        MonsterLast = "the monster is defeated at " + pos;
                        Plugin.L.LogInfo("Winter Walk: " + MonsterLast);
                        Diag.Event(MonsterLast);
                        break;
                    }
                    if (FightOn) break;      // (the fight moves him: DinoDriver.Fight.cs)
                    if (now - k.hitAt > KRegenAfter && k.hp < MonsterMaxHP) k.hp = Mathf.Min(MonsterMaxHP, k.hp + KRegen * dt);
                    if (now > kNoiseFade) { kNoiseFade = now + 1.0; if (kNoise.Count > 0) foreach (uint id in new List<uint>(kNoise.Keys)) { float left = kNoise[id] - 0.2f; if (left <= 0f) kNoise.Remove(id); else kNoise[id] = left; } }
                    if (k.mode != 1 && SnowClimate.ElevAt(pos.x, pos.y) >= 0f)
                        foreach (Dino d in dinos) if (d.root.gameObject.activeSelf && (d.pos - pos).magnitude < 11f) Knock(d, now);
                    if (!kLeaving && kRoute >= Approach.Length - 1 && now >= kNextLook && k.head != null)
                    {
                        kNextLook = now + 0.5;
                        uint seen = Sighted(k.head.position, now < kAggroUntil ? kAggro : 0, now);
                        if (seen != 0)
                        {
                            bool fresh = kAggro != seen || now > kAggroUntil;
                            kAggro = seen; kAggroUntil = now + MonsterProvoked;
                            if (fresh)
                            {
                                PlayerCharacter pc = PlayerById(seen);
                                MonsterLast = "the monster sees player " + seen + (pc != null ? " " + (new Vector2(pc.transform.position.x, pc.transform.position.z) - pos).magnitude.ToString("0") + " m off" : "") + " and goes for them";
                                Diag.Event(MonsterLast);
                                // a calm walk is cut short where he stands: the next step makes for them
                                if (k.mode == 0 && now < k.t0 + k.dur && (k.b - k.a).sqrMagnitude > 1f) { KStand(k, now, pos, 0.2f); kGoalSteps = 0; }
                                kNextFire = Math.Min(kNextFire, now + 3.0);
                            }
                        }
                    }
                    if (now < k.t0 + k.dur && !(MonsterTestFire && kRoute >= Approach.Length - 1 && now > k.fireAt + KBurn)) break;
                    if (kRoute < Approach.Length - 1) { kRoute++; KSegment(k, now, pos, Approach[kRoute], KSea); break; }
                    {
                        bool air = k.mode == 1 && kAgl > 1f;
                        if (now >= kLeaveAt || MonsterTestLeave) { MonsterTestLeave = false; if (!kLeaving) { kLeaving = true; kSeaKnown = false; MonsterLast = "the monster makes for the sea"; Diag.Event(MonsterLast); } }
                        if (k.mode == 2)
                        {
                            // under: away for the quarter of an hour
                            k.phase = 0; k.mode = 0; k.arriveAt = now + MonsterReturnMinutes * 60.0; kLeaving = false; kDirty = true;
                            MonsterLast = "the monster is back in the sea; he returns in " + MonsterReturnMinutes.ToString("0") + " min";
                            Plugin.L.LogInfo("Winter Walk: " + MonsterLast);
                            Diag.Event(MonsterLast);
                            break;
                        }
                        if (air)
                        {
                            if (!kLeaving && kLegs > 0 && (now >= kNextFire || MonsterTestFire) && PlanFire(k, now, pos, kAgl)) { MonsterTestFire = false; kNextFire = now + KCharge + KBurn + (now < kAggroUntil ? KR(5f, 10f) : KR(9f, 22f)); break; }
                            if (!kLeaving && kLegs > 0) { kLegs--; KFly(k, now, pos, PickFlight(now, pos), kAgl, KR(35f, 120f)); break; }
                            // down: onto lowland within reach, or where he is if there is none (the sea included: he wades)
                            Vector2 spot = pos; bool found = false;
                            for (int i = 0; i < 40 && !found; i++)
                            {
                                float a = KR(0f, Mathf.PI * 2f), r = KR(120f, 420f);
                                Vector2 q = pos + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r;
                                if (KIsLowland(q)) { spot = q; found = true; }
                            }
                            if (!found && SnowClimate.RandomLand(kRandom, KLowland - 5f, 20, out float lx, out float lz)) { spot = new Vector2(lx, lz); Vector2 d = spot - pos; if (d.magnitude > 700f) spot = pos + d.normalized * 700f; }
                            KFly(k, now, pos, spot, kAgl, 0f);
                            kNextFlight = now + k.dur + KR(70f, 140f); kGoalSteps = 0;
                            break;
                        }
                        if (kLeaving)
                        {
                            bool wet = SnowClimate.ElevAt(pos.x, pos.y) < 0f;
                            if (!kSeaKnown) { kSea = TowardSea(pos); kSeaKnown = true; }      // (one place, chosen once)
                            Vector2 step = kSea - pos;
                            if (step.magnitude < 12f) { KStand(k, now, pos, 14f); k.mode = 2; kSeaKnown = false; break; }      // (he sinks where he stands)
                            Vector2 next = step.magnitude > 110f ? pos + step.normalized * 110f : kSea;
                            KSegment(k, now, pos, next, wet ? KSea : KWalk);
                            break;
                        }
                        if (now >= kNextFlight || MonsterTestFly)
                        {
                            MonsterTestFly = false;
                            kLegs = kRandom.Next(2, 6);
                            KFly(k, now, pos, PickFlight(now, pos), 0f, KR(45f, 100f));
                            MonsterLast = "the monster takes off at " + pos;
                            Diag.Event(MonsterLast);
                            break;
                        }
                    }
                    if ((now >= kNextFire || MonsterTestFire) && PlanFire(k, now, pos)) { MonsterTestFire = false; kNextFire = now + KCharge + KBurn + (now < kAggroUntil ? KR(5f, 10f) : KR(9f, 22f)); break; }
                    KSegment(k, now, pos, PickStep(k, now, pos), KWalk);
                    break;
                default:
                    if (now - k.t0 > KDying)
                    {
                        k.phase = 0; k.mode = 0; k.arriveAt = now + MonsterDefeatMinutes * 60.0; kDirty = true;
                        MonsterLast = "the monster is gone; back in " + MonsterDefeatMinutes.ToString("0") + " min";
                        Plugin.L.LogInfo("Winter Walk: " + MonsterLast);
                    }
                    break;
            }
            if (!kDirty && Time.unscaledTime < kNextPublish) return;
            string text = EncodeMonster(k);
            kNextPublish = Time.unscaledTime + 0.5f;      // (its life, as it changes)
            if (text == kPublished) { kDirty = false; return; }
            kDirty = false; kPublished = text;
            var check = new Kaiju();
            OrdersCheck.Sent("the monster", text, DecodeMonster(check, text) && EncodeMonster(check) == text);      // (read back and written again: the same text)
            try { ctlPublishMonster.Invoke(null, new object[] { text }); } catch (Exception) { }
        }

        // the hit boxes under a giant: every empty named "Hit ..." (a unit cube in its own scaled space), "Head" in the name a head
        static void CollectBoxes(Transform t, List<(Transform part, Bounds bounds, bool head)> into)
        {
            if (t.name.StartsWith("Hit ", StringComparison.Ordinal)) { into.Add((t, UnitBox, t.name.Contains("Head"))); return; }
            for (int i = 0; i < t.childCount; i++) CollectBoxes(t.GetChild(i), into);
        }

        // a ray from 'from' along 'dir' (unit length) against a hit box: how far, in metres (a box is scaled, so the ray is taken
        // into its space whole, not only turned: with the direction only turned, shots passed through a lying dinosaur)
        static bool BoxHit(Transform part, Bounds box, Vector3 from, Vector3 dir, out float metres)
        {
            metres = 0f;
            var ray = new Ray(part.InverseTransformPoint(from), part.InverseTransformVector(dir));
            if (!box.IntersectRay(ray, out float d) || d <= 0f) return false;
            metres = (part.TransformPoint(ray.GetPoint(d)) - from).magnitude;
            return metres > 0f;
        }

        // A crossbow's bolt (FireCrossbow, on the host): does it strike the monster before 'blockedAt'?
        bool MonsterBolt(Vector3 from, Vector3 aim, float blockedAt, uint shooter, double now, out float impact, out bool headHit)
        {
            impact = 0f; headHit = false;
            Kaiju k = kaiju;
            if (k == null || k.phase != 1 || !k.root.gameObject.activeInHierarchy) return false;
            if ((k.root.position - from).sqrMagnitude > (KBoltRange + 60f) * (KBoltRange + 60f)) return false;
            float best = Mathf.Min(blockedAt, KBoltRange);
            bool hit = false;
            foreach (var (part, bounds, isHead) in k.targets)
            {
                if (!BoxHit(part, bounds, from, aim, out float d) || d >= best) continue;
                best = d; headHit = isHead; hit = true;
            }
            if (!hit) return false;
            impact = best;
            k.hp -= headHit ? MonsterGunHead : MonsterGunHit;
            k.hitAt = now; kAggro = shooter; kAggroUntil = now + MonsterProvoked; kDirty = true;
            return true;
        }

        // ---- every PC: placing it, its fire, what it burns, whom it catches ----
        void CaughtByMonster(PlayerCharacter pc, string how)
        {
            if (SkiDriver.Riding) return;      // (nothing knocks a rider off their skis: SkiDriver.Riding)
            caughtUntil = Time.unscaledTime + 10f;
            dropAt = Time.unscaledTime;
            teleportAt = Time.unscaledTime + 0.6f;
            wakeAt = WakePlace();
            Last = "caught by the monster (" + how + ") at " + pc.transform.position + "; waking at " + Tower;
            Plugin.L.LogInfo("Winter Walk: " + Last);
            Report("caught " + NetId(pc) + " -1");
        }

        void ApplyBurns(Kaiju k, double now)
        {
            for (int i = 0; i < k.burns.Count; i++)
            {
                KBurnt burnt = k.burns[i];
                long key = (long)(burnt.t * 100.0) * 31 + (long)(burnt.x * 10f);
                if (now < burnt.t || k.applied.Contains(key)) continue;
                double age = now - burnt.t;
                if (age < Dresser.RegrowSeconds && Dresser.Fire(burnt.x, burnt.z, burnt.r, burnt.t, now, false) < 0) continue;      // (the dressing is not there yet: again later)
                if (age < BuildingFire.RepairSeconds && !BuildingFire.Ignite(burnt.x, burnt.z, burnt.r, burnt.t, now)) continue;      // (the buildings are not found yet: again later; trees already alight are not set alight twice)
                // What the fire finds there, asked before anything of it is scorched: snow to boil off, or ground an earlier
                // fire burnt bare (no steam the second time). Then the mark itself: the ground shader chars it and melts the
                // snow outward from its middle, and FireDriver hands it to the snowpack's map four seconds on
                // (SnowClimate.Scorch, which was called here: 19 m of snow went in one step under the flames)
                if (k.burnSnow.Count > 200) k.burnSnow.Clear();
                k.burnSnow[key] = age < 60.0 && SnowClimate.PackAt(burnt.x, burnt.z) >= 4f && SnowClimate.ScorchAt(burnt.x, burnt.z) < 0.5f;
                if (age < KScorchSeconds) FireDriver.Scorched(burnt.x, burnt.z, burnt.r, burnt.t, KScorchSeconds, KLinger);
                if (k.applied.Count > 400) k.applied.Clear();
                k.applied.Add(key);
            }
        }

        void MonsterBar(Kaiju k, double now, Camera cam, bool show)
        {
            if (!show || k.glowMaterial == null || cam == null)
            {
                if (kBarBack != null && kBarBack.enabled) { kBarBack.enabled = false; kBarFill.enabled = false; }
                return;
            }
            if (kBarBack == null)
            {
                LineRenderer Make(string name, float width)
                {
                    var go = new GameObject(name);
                    LineRenderer line = go.AddComponent<LineRenderer>();
                    line.sharedMaterial = k.glowMaterial; line.widthMultiplier = width; line.positionCount = 2;
                    return line;
                }
                kBarBack = Make("Monster Life Back", 2.2f); kBarFill = Make("Monster Life", 1.4f);
                try { kBarBack.startColor = kBarBack.endColor = new Color(0.1f, 0.02f, 0.02f); } catch (Exception) { }
            }
            kBarBack.enabled = true; kBarFill.enabled = true;
            Vector3 centre = k.root.position + Vector3.up * 47f, right = cam.transform.right;
            float share = Mathf.Clamp01(k.hp / Mathf.Max(1f, MonsterMaxHP));
            Vector3 behind = centre + cam.transform.forward * 0.6f; kBarBack.SetPosition(0, behind - right * 9.3f); kBarBack.SetPosition(1, behind + right * 9.3f);
            kBarFill.SetPosition(0, centre - right * 9f); kBarFill.SetPosition(1, centre - right * 9f + right * (18f * share));
            try { kBarFill.startColor = kBarFill.endColor = share > 0.5f ? new Color(0.3f, 1f, 0.3f) : share > 0.2f ? new Color(1f, 0.8f, 0.2f) : new Color(1f, 0.2f, 0.15f); } catch (Exception) { }
        }

        void MonsterShow(Kaiju k, double now, float dt, PlayerCharacter me, bool host, Camera cam)
        {
            bool present = k.phase != 0;
            if (k.root.gameObject.activeSelf != present) { k.root.gameObject.SetActive(present); k.placed = false; }
            if (!present)
            {
                if (kCoreOn) { kCoreOn = false; if (kCore != null) kCore.SetActive(false); }
                MonsterBar(k, now, cam, false);
                return;
            }
            Vector2 target = KPos(k, now);
            bool moving = k.phase == 1 && now < k.t0 + k.dur && (k.b - k.a).sqrMagnitude > 1f;
            bool charging = k.phase == 1 && k.fireAt > 0 && now >= k.fireAt - KCharge && now < k.fireAt, firing = k.phase == 1 && k.fireAt > 0 && now >= k.fireAt && now <= k.fireAt + KBurn;
            Vector2 before = k.shown;
            if (!k.placed || (k.shown - target).sqrMagnitude > 80f * 80f)
            {
                k.shown = target; k.y = KGround(target, 200f); k.placed = true;
                Vector2 d0 = k.b - k.a;
                if (d0.sqrMagnitude > 1f) k.heading = Mathf.Atan2(d0.x, d0.y) * Mathf.Rad2Deg;
                before = k.shown;
            }
            else k.shown = Vector2.Lerp(k.shown, target, Mathf.Clamp01(dt * 4f));
            float travelled = (k.shown - before).magnitude;
            // in the air: so high over the ground under him and ahead of him (the island's height map: he climbs the
            // mountain's faces and clears its ridges rather than flying through them); over the sea, over the water
            float segment = k.dur > 0.01f ? Mathf.Clamp01((float)((now - k.t0) / k.dur)) : 1f;
            float agl = k.mode == 1 ? Mathf.Lerp(k.ya, k.yb, segment * segment * (3f - 2f * segment)) : 0f;
            if (k.phase == 2 && k.mode == 1) { float fall = Mathf.Clamp01((float)(now - k.t0) / 2.4f); agl = k.ya * (1f - fall * fall); }      // (shot down: he falls)
            bool air = k.mode == 1 && agl > 2.5f;
            if (Time.unscaledTime >= k.nextGround)
            {
                k.nextGround = Time.unscaledTime + 0.2f;
                if (k.mode == 1)
                {
                    Vector2 dir = k.b - k.a;
                    Vector2 aheadOf = dir.sqrMagnitude > 1f ? k.shown + dir.normalized * 70f : k.shown;
                    float under = Mathf.Max(0f, Mathf.Max(SnowClimate.ElevAt(k.shown.x, k.shown.y), agl > 20f ? SnowClimate.ElevAt(aheadOf.x, aheadOf.y) : -1f));
                    k.lift = (agl < 12f ? Mathf.Max(under, KGround(k.shown, under + 60f)) : under) + agl;
                }
                else k.lift = KGround(k.shown, k.y + 60f);
            }
            k.y = Mathf.Lerp(k.y, k.lift, Mathf.Clamp01(dt * (k.mode == 1 ? 1.1f : 1.6f)));
            bool ashore = k.y > -4f;
            k.fly = Mathf.MoveTowards(k.fly, air ? 1f : 0f, dt / 1.3f);
            // (he comes down hard: the snow takes it, and what stood there is flattened)
            if (k.wasAir && !air && k.phase == 1 && ashore) { Dresser.Fire(k.shown.x, k.shown.y, 9f, now, now, true); k.steps = -99; }
            k.wasAir = air;

            // the way it faces: the way it walks, or the fire's mark
            Vector3 mark = firing ? KSweep(k, now) : k.fireTo;
            float want = k.heading;
            if (moving) { Vector2 d1 = k.b - k.a; want = Mathf.Atan2(d1.x, d1.y) * Mathf.Rad2Deg; }
            else if (charging || firing) want = Mathf.Atan2(k.fireTo.x - k.shown.x, k.fireTo.z - k.shown.y) * Mathf.Rad2Deg;
            else if (FightOn) want = Mathf.Atan2(moth.root.position.x - k.shown.x, moth.root.position.z - k.shown.y) * Mathf.Rad2Deg;      // (he keeps his face to Mothra)
            k.heading = Mathf.MoveTowardsAngle(k.heading, want, (moving ? 30f : FightOn ? 70f : 50f) * dt);
            // he banks into his turns in the air
            float turned = dt > 1e-4f ? Mathf.DeltaAngle(k.lastHeading, k.heading) / dt : 0f;
            k.lastHeading = k.heading;
            k.bank = Mathf.Lerp(k.bank, Mathf.Clamp(-turned * 1.1f, -28f, 28f) * k.fly, Mathf.Clamp01(dt * 2f));

            // dying: it staggers, falls on its side, lies, and sinks away
            float sink = 0f, lean = moving ? 4f : firing ? 9f : 0f, wantRoll = 0f;
            float t = (float)now;
            if (k.phase == 2)
            {
                float since = (float)(now - k.t0);
                wantRoll = since < 2f ? Mathf.Sin(since * 7f) * 5f : 86f * Mathf.Clamp01((since - 2f) / 3.2f) * Mathf.Clamp01((since - 2f) / 3.2f);
                sink = (since > 2f ? 6.5f * Mathf.Clamp01((since - 2f) / 3.2f) : 0f) - 36f * Mathf.Clamp01((since - 26f) / (KDying - 27f));
                k.roll = wantRoll;
                if (k.eyes != null && k.eyes.gameObject.activeSelf != since < 5f) k.eyes.gameObject.SetActive(since < 5f);
            }
            else
            {
                k.roll = Mathf.Lerp(k.roll, Mathf.Sin(k.stride) * 2.2f, Mathf.Clamp01(dt * 4f));
                if (k.eyes != null && !k.eyes.gameObject.activeSelf) k.eyes.gameObject.SetActive(true);
                // struck in the fight: he staggers back and sways
                float struck = (float)(now - k.hitAt);
                if (FightOn && struck >= 0f && struck < 1.4f) { float fade = 1f - struck / 1.4f; k.roll += Mathf.Sin(struck * 11f) * 8f * fade; lean -= 10f * fade; }
            }
            k.stride += travelled / 15f * Mathf.PI;
            float bob = Mathf.Abs(Mathf.Sin(k.stride)) * 0.7f;
            if (k.mode == 2 && k.phase == 1) sink -= 50f * segment;      // (back into the sea: he goes under where he stands)
            float beat = k.fly > 0.01f ? Mathf.Sin(k.flap) * -1.6f * k.fly : 0f;      // (the body rises on each down-stroke)
            k.root.position = new Vector3(k.shown.x, k.y + sink + (moving && !air ? bob : 0f) + beat, k.shown.y);
            k.root.rotation = Quaternion.Euler(Mathf.Lerp(lean, KLeanFly, k.fly), k.heading, k.roll * (1f - k.fly) + k.bank);

            // legs: the thigh swings, the knee bends as the leg comes forward; arms and tail sway (and in the fight, up at
            // Mothra as she comes close)
            float ease = Mathf.Clamp01(dt * 6f);
            bool mothClose = FightOn && (moth.root.position - (k.root.position + Vector3.up * 30f)).sqrMagnitude < 34f * 34f;
            for (int s = 0; s < 2; s++)
            {
                float ph = k.stride + (s == 0 ? 0f : Mathf.PI);
                float swing = moving && !air ? Mathf.Sin(ph) * 24f : 0f, knee = moving && !air ? Mathf.Max(0f, Mathf.Cos(ph)) * 34f : 0f;
                // (in the air the legs trail behind him, the knees bent)
                k.leg[s].localRotation = Quaternion.Slerp(k.leg[s].localRotation, Quaternion.Euler(swing - knee * 0.4f + KLegFly * k.fly, 0f, 0f), ease);
                if (k.shin[s] != null) k.shin[s].localRotation = Quaternion.Slerp(k.shin[s].localRotation, Quaternion.Euler(knee + KShinFly * k.fly, 0f, 0f), ease);
                if (k.arm[s] != null) k.arm[s].localRotation = Quaternion.Slerp(k.arm[s].localRotation, Quaternion.Euler((moving && !air ? -Mathf.Sin(ph) * 12f : 0f) + (charging || firing ? -25f : 0f) + 30f * k.fly + (mothClose ? -75f + Mathf.Sin(t * 3f + s) * 15f : 0f), mothClose ? (s == 0 ? -1f : 1f) * -20f : 0f, 0f), ease);
                // (the skinned body's new joints: the foot kept flat on the ground through the stride and pointed in the air, the
                // elbow bending as the arm swings and reaching at Mothra, the claws flexing; dying, all go limp)
                bool limp = k.phase == 2;
                if (k.foot[s] != null) k.foot[s].localRotation = Quaternion.Slerp(k.foot[s].localRotation, Quaternion.Euler(limp ? 10f : -(swing - knee * 0.4f + knee) * (1f - k.fly) + 38f * k.fly, 0f, 0f), ease);
                if (k.forearm[s] != null) k.forearm[s].localRotation = Quaternion.Slerp(k.forearm[s].localRotation, Quaternion.Euler(limp ? 0f : (moving && !air ? -Mathf.Max(0f, Mathf.Sin(ph)) * 18f : 0f) + (mothClose ? 30f : charging || firing ? -20f : -6f + Mathf.Sin(t * 0.7f + s * 2f) * 4f) + 25f * k.fly, 0f, 0f), ease);
                if (k.hand[s] != null) k.hand[s].localRotation = Quaternion.Slerp(k.hand[s].localRotation, Quaternion.Euler(limp ? 20f : mothClose ? -20f + Mathf.Sin(t * 5f + s) * 25f : charging || firing ? 35f : 12f + Mathf.Sin(t * 0.9f + s) * 6f, 0f, 0f), ease);
                // wings: folded back along the body on the ground; spread and beating in the air, each joint a little
                // behind the one before, so the stroke runs out along the wing
                if (k.wing[s] != null)
                {
                    float side = s == 0 ? -1f : 1f;
                    float stroke = Mathf.Sin(k.flap), mid = Mathf.Sin(k.flap - 0.7f), tip = Mathf.Sin(k.flap - 1.4f);
                    Quaternion spread = Quaternion.Euler(0f, side * -8f, side * (10f + 30f * stroke)), folded = Quaternion.Euler(0f, side * KFold, side * -12f);
                    k.wing[s].localRotation = Quaternion.Slerp(folded, spread, k.fly);
                    if (k.wingMid[s] != null) k.wingMid[s].localRotation = Quaternion.Slerp(Quaternion.Euler(0f, side * KFoldMid, 0f), Quaternion.Euler(0f, side * 6f, side * (6f + 20f * mid)), k.fly);
                    if (k.wingTip[s] != null) k.wingTip[s].localRotation = Quaternion.Slerp(Quaternion.Euler(0f, side * KFoldTip, 0f), Quaternion.Euler(0f, side * 10f, side * (4f + 24f * tip)), k.fly);
                }
            }
            if (k.fly > 0.01f) k.flap += dt * Mathf.PI * 2f * 0.55f;
            // the tail: a slow wave running out along it, each length behind the one before and swinging further (the last two
            // lengths since the skinned body); in the air held out straight behind, its tip flicking
            for (int i = 0; i < 5; i++)
                if (k.tail[i] != null) k.tail[i].localRotation = Quaternion.Euler((k.phase == 2 ? 0f : Mathf.Sin(t * 0.45f + i * 1.1f) * (2.5f + i)) + KTailFly * k.fly * (i < 3 ? 1f : 0.3f), k.phase == 2 ? 0f : Mathf.Sin(t * 0.6f - i * 0.9f) * (7f + 3f * i) * (1f - 0.6f * k.fly) + (moving && !air ? Mathf.Sin(k.stride - i * 0.6f) * 4f : 0f), 0f);

            // neck and jaw: at the fire's mark while it draws breath and breathes; else looking slowly about
            Quaternion neckTo = Quaternion.Euler(Mathf.Sin(t * 0.23f) * 4f + KNeckFly * k.fly, k.phase == 2 ? 0f : Mathf.Sin(t * 0.31f) * 16f, 0f);      // (in the air the head is held up, looking where he goes)
            float jawTo = k.phase == 2 ? ((float)(now - k.t0) < 2f ? 26f : 8f) : now - k.hitAt < 0.5 ? 16f : 2f + Mathf.Sin(t * 0.8f) * 2f;
            if (FightOn && !charging && !firing)
            {
                Vector3 local = k.root.InverseTransformPoint(moth.root.position) - k.neck.localPosition - new Vector3(0f, 4.5f, 0f);
                neckTo = Quaternion.Euler(Mathf.Clamp(Mathf.Atan2(-local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg * 0.85f, -60f, 40f), Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -75f, 75f), 0f);
                if (mothClose || now - k.hitAt < 0.8 && now >= k.hitAt) jawTo = 30f;      // (a roar at her)
            }
            if (charging || firing)
            {
                Vector3 local = k.root.InverseTransformPoint(mark) - k.neck.localPosition - new Vector3(0f, 4.5f, 0f);
                float yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -75f, 75f);
                float pitch = Mathf.Clamp(Mathf.Atan2(-local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg * 0.85f, -15f - 45f * k.fly, 58f);
                neckTo = Quaternion.Euler(pitch, yaw, 0f);
                jawTo = firing ? 32f : 10f * Mathf.Clamp01((float)(now - (k.fireAt - KCharge)) / KCharge);
            }
            k.neck.localRotation = Quaternion.Slerp(k.neck.localRotation, neckTo, Mathf.Clamp01(dt * 2.5f));
            if (k.jaw != null) k.jaw.localRotation = Quaternion.Slerp(k.jaw.localRotation, Quaternion.Euler(jawTo, 0f, 0f), Mathf.Clamp01(dt * 7f));
            // the back plates: alight while he draws breath and breathes. In pieces (packs since 2026-12-21) they light in turn
            // from the tail to the neck over the charge, the monster's tell from across the island, and go out the same way
            // over half a second after; whole, they switch as they did
            if (k.glow != null)
            {
                bool lit = charging || firing;
                if (lit) k.glowEnd = k.fireAt + KBurn;
                if (k.plates.Length == 0) { if (k.glow.gameObject.activeSelf != lit) k.glow.gameObject.SetActive(lit); }
                else
                {
                    float after = (float)(now - k.glowEnd), per = 1f / k.plates.Length;
                    bool any = lit || (after >= 0f && after < 0.5f);
                    if (k.glow.gameObject.activeSelf != any) k.glow.gameObject.SetActive(any);
                    if (any)
                    {
                        float risen = firing ? 1f : Mathf.Clamp01((float)(now - (k.fireAt - KCharge)) / KCharge);
                        for (int i = 0; i < k.plates.Length; i++)
                        {
                            bool on = lit ? risen >= i * per : after < 0.5f * (i + 1) * per;
                            if (k.plateOn[i] != on) { k.plateOn[i] = on; k.plates[i].gameObject.SetActive(on); }
                        }
                    }
                }
            }

            // the fire (its light is FireLights': the jaws' moves with them, the strike's is the ground fire's own)
            Vector3 mouth = k.head.TransformPoint(new Vector3(0f, -0.5f, 7.2f));
            if (charging)
            {
                float rise = Mathf.Clamp01((float)(now - (k.fireAt - KCharge)) / KCharge);
                MonsterFire.Kindle(mouth, dt, rise, 1);
            }
            else if (firing)
            {
                Vector3 strike = KSweep(k, now);
                MonsterFire.Breath(mouth, strike, dt, 1);
                // (the flames land, and catch, only once the jet has flown there: 62 m/s over as much as 95 m. Until
                // 2026-12-08 the ground burned and players were caught from the breath's first moment)
                bool landed = now >= k.fireAt + KFlight(mouth, strike);
                if (landed) MonsterFire.Ground(strike, 7f, dt);
            }
            if (kCore != null)
            {
                bool coreShow = false;
                if (firing && BreathCore > 0f)
                {
                    Vector3 strikeAt = KSweep(k, now), towards = strikeAt - mouth;
                    float reachTo = towards.magnitude;
                    // (its head flies out with the jet, 62 m/s; at the breath's end it draws in to nothing over a quarter of a second)
                    float flown = Mathf.Min(reachTo, 62f * (float)(now - k.fireAt)), ending = Mathf.Clamp01((float)(k.fireAt + KBurn - now) / 0.25f);
                    float wide = (0.9f + 0.05f * flown) * ending * BreathCore;
                    if (reachTo > 1f && flown > 0.5f && wide > 0.01f)
                    {
                        Transform ct = kCore.transform;
                        ct.position = mouth;
                        ct.rotation = Quaternion.FromToRotation(Vector3.down, towards / reachTo);
                        ct.localScale = new Vector3(wide, flown, wide);
                        coreShow = true;
                    }
                }
                if (kCoreOn != coreShow) { kCoreOn = coreShow; kCore.SetActive(coreShow); }
            }

            ApplyBurns(k, now);

            // the fires it leaves: each place the breath struck burns on as a bonfire, dying down
            for (int i = 0; i < k.burns.Count; i++)
            {
                KBurnt burnt = k.burns[i];
                double since = now - burnt.t;
                if (since < 0.0 || since > KLinger + KSteamAfter || !MonsterFire.Near(burnt.x, burnt.z, 420f)) continue;
                long key = (long)(burnt.t * 100.0) * 31 + (long)(burnt.x * 10f);
                if (!k.burnGround.TryGetValue(key, out float ground))
                {
                    if (k.burnGround.Count > 200) k.burnGround.Clear();
                    ground = KGround(new Vector2(burnt.x, burnt.z), 0f);
                    k.burnGround[key] = ground;
                }
                if (ground < -1f) continue;      // (in the sea)
                bool snow = k.burnSnow.TryGetValue(key, out bool had) && had;
                if (since > KLinger)
                {
                    // (the fire is out: where it burnt on snow the ground steams thinly for a while)
                    if (snow) MonsterFire.Steam(burnt.x, ground, burnt.z, 4f, 1.5f * (1f - (float)((since - KLinger) / KSteamAfter)), dt, 0.4f);
                    continue;
                }
                float f = (float)(since / KLinger);
                // (each throws its own light now, the strike's beside them; a young one on snow boils it off round its rim)
                MonsterFire.Bonfire(burnt.x, ground, burnt.z, 3.6f - 1.8f * f, Mathf.Min(1f, (float)since / 0.6f) * (1f - f * f), dt, true, snow ? Mathf.Clamp01(1f - (float)since / 8f) : 0f);
            }

            // what it treads on: trees go down, and each foot that lands leaves its pit in the snow
            if (moving && ashore && !air && Time.unscaledTime >= k.nextTread)
            {
                k.nextTread = Time.unscaledTime + 0.4f;
                Dresser.Fire(k.shown.x, k.shown.y, 6.5f, now, now, true);
            }
            int steps = (int)Mathf.Floor(k.stride / Mathf.PI);
            if (steps != k.steps)
            {
                int foot = steps & 1;
                k.steps = steps;
                if (moving && ashore && !air && k.shin[foot] != null && (host || MonsterFire.Near(k.shown.x, k.shown.y, 260f)))
                {
                    Vector3 sole = k.shin[foot].TransformPoint(new Vector3(0f, -9f, 1f));
                    foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(sole.x, sole.y + 30f, sole.z), Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (hit.collider == null || !SnowTrails.IsSnowCollider(hit.collider)) continue;
                        SnowTrails.Pit(sole.x, sole.z, 2.3f, 3.5f, 230f, 70f, hit.collider);
                        SnowSpray.Thump(sole.x, hit.point.y, sole.z, 2.3f, 1f);      // (snow-air) the wall of snow a footfall throws, seen from where he is watched
                        break;
                    }
                }
            }

            // this PC's player: in the fire, or underfoot
            if (me != null && k.phase == 1 && Time.unscaledTime >= caughtUntil && Time.unscaledTime >= k.nextCatch)
            {
                k.nextCatch = Time.unscaledTime + 0.1f;
                Vector3 mp = me.transform.position;
                bool ghost = false;
                try { ghost = me.playerNetworking != null && me.playerNetworking.isGhost; } catch (Exception) { }
                if (!ghost && !PlaneDriver.Flying)
                {
                    Vector3 strike = firing ? KSweep(k, now) : Vector3.zero;
                    if (firing && now >= k.fireAt + KFlight(k.head.TransformPoint(new Vector3(0f, -0.5f, 7.2f)), strike) + 0.15 && !MineDriver.Sheltered)
                    {
                        float dx = mp.x - strike.x, dz = mp.z - strike.z;
                        if (dx * dx + dz * dz < KFireReach * KFireReach && Mathf.Abs(mp.y - strike.y) < 14f) CaughtByMonster(me, "fire");
                    }
                    if (moving && ashore && !air && !MineDriver.Underground && Time.unscaledTime >= caughtUntil)
                    {
                        float dx = mp.x - k.shown.x, dz = mp.z - k.shown.y;
                        if (dx * dx + dz * dz < KStomp * KStomp && mp.y - k.y > -3f && mp.y - k.y < 12f) CaughtByMonster(me, "trodden on");
                    }
                }
            }
            bool near = cam != null && (cam.transform.position - k.root.position).sqrMagnitude < 450f * 450f;
            MonsterBar(k, now, cam, k.phase == 1 && near && now - k.hitAt < 25.0);
        }

        void MonsterUpdate(PlayerCharacter me, bool host, double now, float dt)
        {
            Kaiju k = kaiju;
            if (k == null) return;
            try
            {
                if (k.root == null) { kaiju = null; return; }
                Camera cam = Camera.main;
                if (BindMonster())
                {
                    if (host)
                    {
                        if (Time.unscaledTime >= kNextHost || kDirty) { float step = Mathf.Min(0.5f, Time.unscaledTime - (kNextHost - 0.1f)); kNextHost = Time.unscaledTime + 0.1f; MonsterHost(k, now, Mathf.Max(step, dt)); }
                    }
                    else
                    {
                        int version = ctlMonsterVersion != null ? (int)ctlMonsterVersion.GetValue(null) : 0;
                        if (version != kSeenVersion) { kSeenVersion = version; DecodeMonster(k, (string)ctlMonster.GetValue(null)); }
                    }
                }
                MonsterShow(k, now, dt, me, host, cam);
                MonsterHP = k.hp;      // (the fire's own tick is FireDriver's, last in the frame, monster or none)
                if (Time.unscaledTime < kNextState) return;
                kNextState = Time.unscaledTime + 0.5f;
                Vector2 p = k.shown;
                MonsterState = k.phase == 0 ? "away" + (host ? "; comes in " + Math.Max(0.0, (k.arriveAt - now) / 60.0).ToString("0.0") + " min" + (MonsterOff || (Plugin.MonsterOn != null && !Plugin.MonsterOn.Value) ? " (kept away)" : "") : "")
                    : (k.phase == 2 ? "defeated, " : "") + "at " + p.x.ToString("0") + ", " + k.y.ToString("0") + ", " + p.y.ToString("0") + (k.y < -4f ? " (in the sea)" : "") + (k.mode == 1 ? " (flying)" : k.mode == 2 ? " (going under)" : "") + (host && kLeaving ? " (making for the sea)" : "") + (host && k.phase == 1 ? "; " + (kAggro != 0 && now < kAggroUntil ? "provoked by player " + kAggro : "minding his own business") + ", leaves in " + Math.Max(0.0, (kLeaveAt - now) / 60.0).ToString("0.0") + " min" : "") + "; life " + k.hp.ToString("0") + " of " + MonsterMaxHP.ToString("0")
                      + (k.fireAt > 0 && now < k.fireAt + KBurn && now >= k.fireAt - KCharge ? (now < k.fireAt ? "; drawing breath" : "; breathing fire") : "") + "; " + Dresser.FireState + "; " + k.burns.Count + " fires lately"
                      + (ctlPublishMonster == null ? " (no monster orders in this DinoControl: the pack is older than the plugin)" : "");
            }
            catch (Exception e)
            {
                MonsterState = "stopped: " + e.GetType().Name + ": " + e.Message;
                if (!kWarned) { kWarned = true; Plugin.L.LogWarning("Winter Walk: the monster stopped: " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
                try { if (k.root != null) k.root.gameObject.SetActive(false); } catch (Exception) { }
                kaiju = null;
            }
        }
    }
}
