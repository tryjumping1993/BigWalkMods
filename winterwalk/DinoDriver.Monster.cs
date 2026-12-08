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
        public static float MonsterReturnMinutes = 20f;     // after a defeat
        public static bool MonsterTestArrive, MonsterTestAshore, MonsterTestFire;
        public static float MonsterTestHit;
        public static float MonsterTestGotoX, MonsterTestGotoZ;      // (host) both set: it walks there now
        public static float MonsterHP;                      // read-only
        public static float KnockSeconds = 60f;             // a dinosaur it knocks out lies this long

        const float KWalk = 4.5f, KSea = 8f, KCharge = 2.4f, KBurn = 3.2f, KFireReach = 8f, KStomp = 7.5f, KBoltRange = 150f, KRegenAfter = 20f, KRegen = 2f;
        const float KBurnRadius = 13f, KScorchSeconds = 540f, KLowland = 50f, KTooHigh = 75f, KDying = 42f;
        const float KLinger = 26f;      // each place the breath struck burns on as a bonfire this long, dying down (as long as a tree burns)
        // out of the sea west of the mountain, round the north-west coast, ashore on the north lowland's west end
        static readonly Vector2[] Approach =
        {
            new Vector2(-2700f, -1450f), new Vector2(-2420f, -1250f), new Vector2(-2300f, -960f), new Vector2(-2080f, -770f), new Vector2(-1790f, -812f),      // (the last is on the beach: until 2026-12-07 it was (-2010, -820), 200 m out at sea)
        };

        struct KBurnt { public double t; public float x, z, r; }
        sealed class Kaiju
        {
            public Transform root, neck, head, jaw, glow, eyes;
            public readonly Transform[] tail = new Transform[3], leg = new Transform[2], shin = new Transform[2], arm = new Transform[2];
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
        }
        Kaiju kaiju;
        // the host's plan
        readonly System.Random kRandom = new System.Random();
        bool kHostInit, kDirty; int kRoute; double kNextFire; uint kAggro; double kAggroUntil; Vector2 kGoal; int kGoalSteps; uint kGoalPlayer;
        float kNextPublish, kNextHost; string kPublished = ""; int kSeenVersion = -1;
        float kNextState; bool kWarned;
        Light kLightStrike, kLightMouth; LineRenderer kBarBack, kBarFill;
        static FieldInfo ctlMonster, ctlMonsterVersion; static MethodInfo ctlPublishMonster;

        float KR(float a, float b) => a + (b - a) * (float)kRandom.NextDouble();

        void FindMonster()
        {
            kaiju = null; kHostInit = false; kSeenVersion = -1; kPublished = "";
            Transform root = packRoot != null ? packRoot.transform.Find("Monster") : null;
            if (root == null) { MonsterState = "no Monster in the Dinosaurs pack"; return; }
            var k = new Kaiju { root = root, neck = root.Find("Neck"), glow = root.Find("Plates Glow") };
            k.head = k.neck != null ? k.neck.Find("Head") : null;
            k.jaw = k.head != null ? k.head.Find("Jaw") : null;
            k.eyes = k.head != null ? k.head.Find("Eyes") : null;
            Transform tail = root;
            for (int i = 0; i < 3 && tail != null; i++) { tail = tail.Find("Tail " + (i + 1)); k.tail[i] = tail; }
            string[] sides = { "L", "R" };
            for (int i = 0; i < 2; i++)
            {
                k.leg[i] = root.Find("Leg " + sides[i]);
                k.shin[i] = k.leg[i] != null ? k.leg[i].Find("Shin " + sides[i]) : null;
                k.arm[i] = root.Find("Arm " + sides[i]);
            }
            if (k.neck == null || k.head == null || k.leg[0] == null || k.leg[1] == null) { MonsterState = "the pack's Monster lacks parts"; return; }
            var parts = new List<Transform> { root.Find("Body"), k.neck, k.head, k.jaw, k.tail[0], k.tail[1], k.tail[2], k.leg[0], k.leg[1], k.shin[0], k.shin[1], k.arm[0], k.arm[1] };
            foreach (Transform part in parts)
            {
                MeshFilter filter = part != null ? part.GetComponent<MeshFilter>() : null;
                if (filter != null && filter.sharedMesh != null) k.targets.Add((part, filter.sharedMesh.bounds, part == k.head || part == k.jaw));
            }
            MeshRenderer eyes = k.eyes != null ? k.eyes.GetComponent<MeshRenderer>() : null;
            k.glowMaterial = eyes != null ? eyes.sharedMaterial : null;
            Transform store = packRoot.transform.Find("Monster Store");
            Transform fire = store != null ? store.Find("Monster Fire") : null, snag = store != null ? store.Find("Burnt Tree") : null;
            if (fire != null) MonsterFire.Use(fire.GetComponent<MeshFilter>().sharedMesh, fire.GetComponent<MeshRenderer>().sharedMaterial);
            FireSound.Use(store, packRoot.transform);
            Dresser.SnagProto = snag != null ? snag.gameObject : null;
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
            var sb = new StringBuilder("K2|");
            sb.Append(k.phase).Append('|').Append(F(k.t0)).Append('|').Append(F(k.a.x)).Append('|').Append(F(k.a.y)).Append('|').Append(F(k.b.x)).Append('|').Append(F(k.b.y)).Append('|').Append(F(k.dur)).Append('|')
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
            if (string.IsNullOrEmpty(text) || !text.StartsWith("K2|", StringComparison.Ordinal)) return false;
            string[] f = text.Split('|');
            if (f.Length < 18) return false;
            double D(string s) => double.Parse(s, CultureInfo.InvariantCulture);
            k.phase = int.Parse(f[1], CultureInfo.InvariantCulture);
            k.t0 = D(f[2]); k.a = new Vector2(P(f[3]), P(f[4])); k.b = new Vector2(P(f[5]), P(f[6])); k.dur = P(f[7]);
            k.fireAt = D(f[8]); k.fireTo = new Vector3(P(f[9]), P(f[10]), P(f[11])); k.sweep = new Vector2(P(f[12]), P(f[13]));
            k.hp = P(f[14]); double hit = D(f[15]); k.hitAt = hit <= 0 ? -1e9 : hit; k.arriveAt = D(f[16]);
            k.burns.Clear();
            if (f[17].Length > 0)
                foreach (string one in f[17].Split(';'))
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
            kDirty = true;
        }
        void KStand(Kaiju k, double now, Vector2 at, float seconds) { k.t0 = now; k.a = at; k.b = at; k.dur = seconds; kDirty = true; }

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
                kGoalPlayer = 0; kGoalSteps = 6;
                try
                {
                    var all = PlayerCharacter.allPlayerCharacters;
                    var onIsle = new List<PlayerCharacter>();
                    for (int i = 0; all != null && i < all.Count; i++)
                    {
                        PlayerCharacter pc = all[i];
                        if (pc == null) continue;
                        Vector3 pp = pc.transform.position;
                        float e = SnowClimate.ElevAt(pp.x, pp.z);
                        if (e >= 0f && e < KTooHigh && pp.y > e - 6f) onIsle.Add(pc);
                    }
                    if (onIsle.Count > 0 && kRandom.NextDouble() < 0.5) kGoalPlayer = NetId(onIsle[kRandom.Next(onIsle.Count)]);
                }
                catch (Exception) { }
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

        bool PlanFire(Kaiju k, double now, Vector2 pos)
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
                    if (d < 12f || d > 95f || Mathf.Abs(pp.y - k.y) > 30f) continue;
                    if (NetId(pc) == kAggro && now < kAggroUntil) { pick = pc; break; }
                    if (d < nearest) { nearest = d; pick = pc; }
                }
                if (pick != null && kRandom.NextDouble() < 0.75) { Vector3 pp = pick.transform.position; target = new Vector3(pp.x, pp.y - 0.75f, pp.z); have = true; }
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
            KStand(k, now, pos, KCharge + KBurn + 0.9f);
            for (int i = k.burns.Count - 1; i >= 0; i--) if (now - k.burns[i].t > Dresser.RegrowSeconds) k.burns.RemoveAt(i);
            foreach (float u in new[] { -0.66f, 0f, 0.66f })
            {
                var burnt = new KBurnt { t = k.fireAt + 0.1 + Math.Sqrt((target.x - pos.x) * (target.x - pos.x) + (target.z - pos.y) * (target.z - pos.y) + 900.0) / 62.0 + KBurn * (u + 1f) * 0.5f * 0.8f, x = target.x + k.sweep.x * u, z = target.z + k.sweep.y * u, r = KBurnRadius };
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
                KStand(k, now, new Vector2(-760f, -930f), 1.5f);
            }
            if (MonsterTestGotoX != 0f && MonsterTestGotoZ != 0f && k.phase == 1)
            {
                KSegment(k, now, KPos(k, now), new Vector2(MonsterTestGotoX, MonsterTestGotoZ), KWalk);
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
                        KStand(k, now, pos, KDying);
                        MonsterLast = "the monster is defeated at " + pos;
                        Plugin.L.LogInfo("Winter Walk: " + MonsterLast);
                        Diag.Event(MonsterLast);
                        break;
                    }
                    if (now - k.hitAt > KRegenAfter && k.hp < MonsterMaxHP) k.hp = Mathf.Min(MonsterMaxHP, k.hp + KRegen * dt);
                    if (SnowClimate.ElevAt(pos.x, pos.y) >= 0f)
                        foreach (Dino d in dinos) if (d.root.gameObject.activeSelf && (d.pos - pos).magnitude < 11f) Knock(d, now);
                    if (now < k.t0 + k.dur && !(MonsterTestFire && kRoute >= Approach.Length - 1 && now > k.fireAt + KBurn)) break;
                    if (kRoute < Approach.Length - 1) { kRoute++; KSegment(k, now, pos, Approach[kRoute], KSea); break; }
                    if ((now >= kNextFire || MonsterTestFire) && PlanFire(k, now, pos)) { MonsterTestFire = false; kNextFire = now + KCharge + KBurn + KR(9f, 22f); break; }
                    KSegment(k, now, pos, PickStep(k, now, pos), KWalk);
                    break;
                default:
                    if (now - k.t0 > KDying)
                    {
                        k.phase = 0; k.arriveAt = now + MonsterReturnMinutes * 60.0; kDirty = true;
                        MonsterLast = "the monster is gone; back in " + MonsterReturnMinutes.ToString("0") + " min";
                        Plugin.L.LogInfo("Winter Walk: " + MonsterLast);
                    }
                    break;
            }
            if (!kDirty && Time.unscaledTime < kNextPublish) return;
            string text = EncodeMonster(k);
            kNextPublish = Time.unscaledTime + 0.5f;      // (its life, as it changes)
            if (text == kPublished) { kDirty = false; return; }
            kDirty = false; kPublished = text;
            try { ctlPublishMonster.Invoke(null, new object[] { text }); } catch (Exception) { }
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
                var ray = new Ray(part.InverseTransformPoint(from), part.InverseTransformDirection(aim));
                if (!bounds.IntersectRay(ray, out float d) || d <= 0f || d >= best) continue;
                best = d; headHit = isHead; hit = true;
            }
            if (!hit) return false;
            impact = best;
            k.hp -= headHit ? 3f : 1f;
            k.hitAt = now; kAggro = shooter; kAggroUntil = now + 60.0; kDirty = true;
            return true;
        }

        // ---- every PC: placing it, its fire, what it burns, whom it catches ----
        void CaughtByMonster(PlayerCharacter pc, string how)
        {
            caughtUntil = Time.unscaledTime + 10f;
            dropAt = Time.unscaledTime;
            teleportAt = Time.unscaledTime + 0.6f;
            wakeAt = WakePlace();
            Last = "caught by the monster (" + how + ") at " + pc.transform.position + "; waking at " + Tower;
            Plugin.L.LogInfo("Winter Walk: " + Last);
            Report("caught " + NetId(pc) + " -1");
        }

        static Light KLight(string name)
        {
            var go = new GameObject(name);
            Light light = go.AddComponent<Light>();
            light.type = LightType.Point; light.shadows = LightShadows.None; light.color = new Color(1f, 0.52f, 0.18f);
            light.enabled = false;
            return light;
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
                if (age < KScorchSeconds) SnowClimate.Scorch(burnt.x, burnt.z, burnt.r * 1.5f, KScorchSeconds - (float)age);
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
                if (kLightStrike != null) { kLightStrike.enabled = false; kLightMouth.enabled = false; }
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
            if (Time.unscaledTime >= k.nextGround) { k.nextGround = Time.unscaledTime + 0.2f; k.lift = KGround(k.shown, k.y + 60f); }
            k.y = Mathf.Lerp(k.y, k.lift, Mathf.Clamp01(dt * 1.6f));
            bool ashore = k.y > -4f;

            // the way it faces: the way it walks, or the fire's mark
            Vector3 mark = firing ? KSweep(k, now) : k.fireTo;
            float want = k.heading;
            if (moving) { Vector2 d1 = k.b - k.a; want = Mathf.Atan2(d1.x, d1.y) * Mathf.Rad2Deg; }
            else if (charging || firing) want = Mathf.Atan2(k.fireTo.x - k.shown.x, k.fireTo.z - k.shown.y) * Mathf.Rad2Deg;
            k.heading = Mathf.MoveTowardsAngle(k.heading, want, (moving ? 30f : 50f) * dt);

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
            }
            k.stride += travelled / 15f * Mathf.PI;
            float bob = Mathf.Abs(Mathf.Sin(k.stride)) * 0.7f;
            k.root.position = new Vector3(k.shown.x, k.y + sink + (moving ? bob : 0f), k.shown.y);
            k.root.rotation = Quaternion.Euler(lean, k.heading, k.roll);

            // legs: the thigh swings, the knee bends as the leg comes forward; arms and tail sway
            float ease = Mathf.Clamp01(dt * 6f);
            for (int s = 0; s < 2; s++)
            {
                float ph = k.stride + (s == 0 ? 0f : Mathf.PI);
                float swing = moving ? Mathf.Sin(ph) * 24f : 0f, knee = moving ? Mathf.Max(0f, Mathf.Cos(ph)) * 34f : 0f;
                k.leg[s].localRotation = Quaternion.Slerp(k.leg[s].localRotation, Quaternion.Euler(swing - knee * 0.4f, 0f, 0f), ease);
                if (k.shin[s] != null) k.shin[s].localRotation = Quaternion.Slerp(k.shin[s].localRotation, Quaternion.Euler(knee, 0f, 0f), ease);
                if (k.arm[s] != null) k.arm[s].localRotation = Quaternion.Slerp(k.arm[s].localRotation, Quaternion.Euler((moving ? -Mathf.Sin(ph) * 12f : 0f) + (charging || firing ? -25f : 0f), 0f, 0f), ease);
            }
            for (int i = 0; i < 3; i++)
                if (k.tail[i] != null) k.tail[i].localRotation = Quaternion.Euler(k.phase == 2 ? 0f : Mathf.Sin(t * 0.45f + i * 1.1f) * 2.5f, k.phase == 2 ? 0f : Mathf.Sin(t * 0.6f - i * 0.9f) * (7f + 3f * i), 0f);

            // neck and jaw: at the fire's mark while it draws breath and breathes; else looking slowly about
            Quaternion neckTo = Quaternion.Euler(Mathf.Sin(t * 0.23f) * 4f, k.phase == 2 ? 0f : Mathf.Sin(t * 0.31f) * 16f, 0f);
            float jawTo = k.phase == 2 ? ((float)(now - k.t0) < 2f ? 26f : 8f) : now - k.hitAt < 0.5 ? 16f : 2f + Mathf.Sin(t * 0.8f) * 2f;
            if (charging || firing)
            {
                Vector3 local = k.root.InverseTransformPoint(mark) - k.neck.localPosition - new Vector3(0f, 4.5f, 0f);
                float yaw = Mathf.Clamp(Mathf.Atan2(local.x, local.z) * Mathf.Rad2Deg, -75f, 75f);
                float pitch = Mathf.Clamp(Mathf.Atan2(-local.y, new Vector2(local.x, local.z).magnitude) * Mathf.Rad2Deg * 0.85f, -15f, 58f);
                neckTo = Quaternion.Euler(pitch, yaw, 0f);
                jawTo = firing ? 32f : 10f * Mathf.Clamp01((float)(now - (k.fireAt - KCharge)) / KCharge);
            }
            k.neck.localRotation = Quaternion.Slerp(k.neck.localRotation, neckTo, Mathf.Clamp01(dt * 2.5f));
            if (k.jaw != null) k.jaw.localRotation = Quaternion.Slerp(k.jaw.localRotation, Quaternion.Euler(jawTo, 0f, 0f), Mathf.Clamp01(dt * 7f));
            if (k.glow != null && k.glow.gameObject.activeSelf != (charging || firing)) k.glow.gameObject.SetActive(charging || firing);

            // the fire
            Vector3 mouth = k.head.TransformPoint(new Vector3(0f, -0.5f, 7.2f));
            if (kLightStrike == null) { kLightStrike = KLight("Winter Walk monster fire's light"); kLightMouth = KLight("Winter Walk monster's mouth light"); }
            if (charging)
            {
                float rise = Mathf.Clamp01((float)(now - (k.fireAt - KCharge)) / KCharge);
                MonsterFire.Kindle(mouth, dt, rise);
                kLightMouth.transform.position = mouth; kLightMouth.range = 45f; kLightMouth.intensity = 5f * rise; kLightMouth.enabled = true;
                kLightStrike.enabled = false;
            }
            else if (firing)
            {
                Vector3 strike = KSweep(k, now);
                MonsterFire.Breath(mouth, strike, dt);
                // (the flames land, and catch, only once the jet has flown there: 62 m/s over as much as 95 m. Until
                // 2026-12-08 the ground burned and players were caught from the breath's first moment)
                bool landed = now >= k.fireAt + KFlight(mouth, strike);
                if (landed) MonsterFire.Ground(strike, 7f, dt);
                float flicker = 1f + 0.12f * Mathf.Sin(t * 13f) * Mathf.Sin(t * 7f);      // (0.25 at 31 and 17: the snow for 60 m round flashed)
                kLightMouth.transform.position = mouth; kLightMouth.range = 55f; kLightMouth.intensity = 7f * flicker; kLightMouth.enabled = true;
                kLightStrike.transform.position = strike + Vector3.up * 4f; kLightStrike.range = 60f; kLightStrike.intensity = 9f * flicker; kLightStrike.enabled = landed;
            }
            else if (kLightMouth.enabled || kLightStrike.enabled) { kLightMouth.enabled = false; kLightStrike.enabled = false; }

            ApplyBurns(k, now);

            // the fires it leaves: each place the breath struck burns on as a bonfire, dying down
            for (int i = 0; i < k.burns.Count; i++)
            {
                KBurnt burnt = k.burns[i];
                double since = now - burnt.t;
                if (since < 0.0 || since > KLinger || !MonsterFire.Near(burnt.x, burnt.z, 420f)) continue;
                long key = (long)(burnt.t * 100.0) * 31 + (long)(burnt.x * 10f);
                if (!k.burnGround.TryGetValue(key, out float ground))
                {
                    if (k.burnGround.Count > 200) k.burnGround.Clear();
                    ground = KGround(new Vector2(burnt.x, burnt.z), 0f);
                    k.burnGround[key] = ground;
                }
                if (ground < -1f) continue;      // (in the sea)
                float f = (float)(since / KLinger);
                MonsterFire.Bonfire(burnt.x, ground, burnt.z, 3.6f - 1.8f * f, Mathf.Min(1f, (float)since / 0.6f) * (1f - f * f), dt, !firing);
            }

            // what it treads on: trees go down, and each foot that lands leaves its pit in the snow
            if (moving && ashore && Time.unscaledTime >= k.nextTread)
            {
                k.nextTread = Time.unscaledTime + 0.4f;
                Dresser.Fire(k.shown.x, k.shown.y, 6.5f, now, now, true);
            }
            int steps = (int)Mathf.Floor(k.stride / Mathf.PI);
            if (steps != k.steps)
            {
                int foot = steps & 1;
                k.steps = steps;
                if (moving && ashore && k.shin[foot] != null && (host || MonsterFire.Near(k.shown.x, k.shown.y, 260f)))
                {
                    Vector3 sole = k.shin[foot].TransformPoint(new Vector3(0f, -9f, 1f));
                    foreach (RaycastHit hit in Physics.RaycastAll(new Vector3(sole.x, sole.y + 30f, sole.z), Vector3.down, 80f, ~0, QueryTriggerInteraction.Ignore))
                    {
                        if (hit.collider == null || !SnowTrails.IsSnowCollider(hit.collider)) continue;
                        SnowTrails.Pit(sole.x, sole.z, 2.3f, 3.5f, 230f, 70f, hit.collider);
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
                    if (moving && ashore && !MineDriver.Underground && Time.unscaledTime >= caughtUntil)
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
                MonsterFire.Tick(cam, now, dt);
                MonsterHP = k.hp;
                if (Time.unscaledTime < kNextState) return;
                kNextState = Time.unscaledTime + 0.5f;
                Vector2 p = k.shown;
                MonsterState = k.phase == 0 ? "away" + (host ? "; comes in " + Math.Max(0.0, (k.arriveAt - now) / 60.0).ToString("0.0") + " min" + (MonsterOff || (Plugin.MonsterOn != null && !Plugin.MonsterOn.Value) ? " (kept away)" : "") : "")
                    : (k.phase == 2 ? "defeated, " : "") + "at " + p.x.ToString("0") + ", " + k.y.ToString("0") + ", " + p.y.ToString("0") + (k.y < -4f ? " (in the sea)" : "") + "; life " + k.hp.ToString("0") + " of " + MonsterMaxHP.ToString("0")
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
