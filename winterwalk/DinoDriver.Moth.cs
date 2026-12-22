// Winter Walk: Mothra (the Dinosaurs pack's "Moth", DinosaursPuzzle.Moth.cs; the user, 2026-12-09: "a monster similar to
// Godzilla, aka Mothra, in an elf costume, who comes through at a five minute offset from godzilla and flies similar
// patterns. If it encounters godzilla, they fight to the death with breathtaking animations. Mothra also targets players in
// the same way as godzilla").
//
// Only the host decides, as for the monster, and publishes one line of orders through the pack's DinoControl ("moth
// orders"); every PC places and animates her from that and the network clock. She comes MothOffsetMinutes after the monster
// each time he comes (her own defeat keeps her away longer), flies in from the sea south of the isle, and roams it in the
// air as he does when he flies: legs of 120 to 600 m to anywhere over the isle, the summit one in three, 40 to 110 m over
// the ground, now and then towards the monster if he is about. Every 12 to 25 s she stops, hovers, her eyespots light
// (MCharge) and she throws a storm of glittering scales (MStorm) at a player who provoked her or at the ground ahead: a
// player in it, not under a roof, is caught as by the monster's fire, a dinosaur is knocked out; nothing burns. She is
// provoked as he is: noise within MonsterHears 50 m, or a hit. Light guns and missiles hurt her (MothMaxHP; she heals as
// he does). After MonsterRoamMinutes she flies out to sea and is gone; defeated, she falls, lies and sinks away, and stays
// away MonsterDefeatMinutes. The fight with the monster is DinoDriver.Fight.cs.
// Config "Monster" (the host's) keeps both away.
// Tests (host): MothTestArrive (now, from the sea), MothTestHere (over the plaza now), MothTestAttack, MothTestHit,
// MothTestLeave, MothOff; MothState, MothLast, MothHP.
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
        public static string MothState = "not found", MothLast = "";
        public static bool MothOff;
        public static float MothMaxHP = 520f, MothOffsetMinutes = 5f;
        public static bool MothTestArrive, MothTestHere, MothTestAttack, MothTestLeave;
        public static float MothTestHit;
        public static float MothHP;      // read-only

        const float MFly = 24f, MDive = 44f, MCharge = 1.8f, MStorm = 3.0f, MReach = 9f, MDying = 30f, MScaleSpeed = 38f;
        static readonly Vector2 MothStart = new Vector2(-1250f, -2650f);      // the sea south of the isle (DinosaursPuzzle.Moth.cs has the same)

        sealed class Moth
        {
            public Transform root, head, legs, eyes;
            public readonly Transform[] wing = new Transform[4];
            public readonly GameObject[] glow = new GameObject[4];
            // (since 2026-12-10's skinned body: each wing's middle and tip, the lesser eyespot's glow, the abdomen in four, each
            // leg's hip, knee and foot, the antennae)
            public readonly Transform[] mid = new Transform[4], tip = new Transform[4], abdomen = new Transform[4];
            public readonly GameObject[] glow2 = new GameObject[4];
            public readonly Transform[] legHip = new Transform[6], legKnee = new Transform[6], legFoot = new Transform[6];
            public readonly Transform[] antenna = new Transform[2], antennaTip = new Transform[2];
            public readonly List<(Transform part, Bounds bounds, bool head)> targets = new List<(Transform, Bounds, bool)>();
            public Material glowMaterial;
            // the host's orders
            public int phase;                                   // 0 away, 1 about, 2 dying
            public double t0; public Vector2 a, b; public float dur, ya, yb;
            public int dive;                                    // 1: this segment is a dive (wings swept back, legs forward)
            public double atkAt; public Vector3 atkTo;
            public float hp; public double hitAt = -1e9, arriveAt;
            public int fight;                                   // 1 while she fights the monster
            // as shown here
            public Vector2 shown; public float y, lift, heading, lastHeading, bank, flap, roll; public bool placed;
            public float nextGround, nextCatch; public double burnUntil, boomed;
        }
        Moth moth;
        double mNextLook;
        bool mHostInit, mDirty, mLeaving; double mNextAtk, mLeaveAt, mAggroUntil, mNoiseFade, mGodArrived = -1, mDefeatedUntil; uint mAggro; float mAgl = 60f; Vector2 mExit;
        float mNextPublish, mNextHost, mNextState; string mPublished = ""; int mSeenVersion = -1; bool mWarned;
        readonly Dictionary<uint, float> mNoise = new Dictionary<uint, float>();
        readonly List<(double at, Vector3 where)> mKnocks = new List<(double, Vector3)>();
        LineRenderer mBarBack, mBarFill;
        static FieldInfo ctlMoth, ctlMothVersion; static MethodInfo ctlPublishMoth;

        void FindMoth()
        {
            moth = null; mHostInit = false; mSeenVersion = -1; mPublished = "";
            Transform root = packRoot != null ? packRoot.transform.Find("Moth") : null;
            if (root == null) { MothState = "no Moth in the Dinosaurs pack"; return; }
            // (since 2026-12-10 one skinned body: the parts are its bones, nested under "Body", found by name at any depth)
            var m = new Moth { root = root, head = Deep(root, "Head"), legs = Deep(root, "Legs") };
            m.eyes = m.head != null ? m.head.Find("Eyes") : null;
            string[] names = { "Wing FL", "Wing FR", "Wing BL", "Wing BR" };
            for (int i = 0; i < 4; i++)
            {
                m.wing[i] = Deep(root, names[i]);
                m.mid[i] = Deep(root, names[i] + " Mid");
                m.tip[i] = Deep(root, names[i] + " Tip");
                Transform g = m.mid[i] != null ? m.mid[i].Find("Glow") : null, g2 = m.wing[i] != null ? m.wing[i].Find("Glow 2") : null;
                m.glow[i] = g != null ? g.gameObject : null;
                m.glow2[i] = g2 != null ? g2.gameObject : null;
                m.abdomen[i] = Deep(root, "Abdomen " + (i + 1));
            }
            for (int j = 0; j < 6; j++)
            {
                string tag = (j / 2 + 1) + (j % 2 == 0 ? "L" : "R");
                m.legHip[j] = Deep(root, "Leg " + tag); m.legKnee[j] = Deep(root, "Knee " + tag); m.legFoot[j] = Deep(root, "Foot " + tag);
            }
            m.antenna[0] = Deep(root, "Antenna L"); m.antenna[1] = Deep(root, "Antenna R");
            m.antennaTip[0] = Deep(root, "Antenna Tip L"); m.antennaTip[1] = Deep(root, "Antenna Tip R");
            if (m.head == null || m.wing[0] == null || m.wing[1] == null) { MothState = "the pack's Moth lacks parts"; return; }
            CollectBoxes(root, m.targets);
            if (m.targets.Count == 0) Plugin.L.LogWarning("Winter Walk: Mothra has no hit boxes (\"Hit ...\"): nothing will hurt her");
            MeshRenderer eyes = m.eyes != null ? m.eyes.GetComponent<MeshRenderer>() : null;
            m.glowMaterial = eyes != null ? eyes.sharedMaterial : null;
            m.shown = MothStart; m.y = -70f;
            root.gameObject.SetActive(false);
            moth = m;
            MothState = "found; away";
        }

        static bool BindMoth()
        {
            if (ctlPublishMoth != null) return true;
            if (ctlReport == null) return false;
            Type t = ctlReport.DeclaringType;
            ctlMoth = t.GetField("Moth"); ctlMothVersion = t.GetField("MothVersion"); ctlPublishMoth = t.GetMethod("PublishMoth");
            return ctlPublishMoth != null;
        }

        static Vector2 MPos(Moth m, double now)
        {
            if (m.dur <= 0.01f) return m.b;
            float f = (float)((now - m.t0) / m.dur);
            return Vector2.Lerp(m.a, m.b, f < 0f ? 0f : f > 1f ? 1f : f);
        }
        static float MAgl(Moth m, double now)
        {
            float s = m.dur > 0.01f ? Mathf.Clamp01((float)((now - m.t0) / m.dur)) : 1f;
            return Mathf.Lerp(m.ya, m.yb, m.dive == 1 ? s * s : s * s * (3f - 2f * s));
        }
        // the ground (or the sea) under a point, as her height over the ground is measured from it
        static float MUnder(Vector2 p) => Mathf.Max(0f, SnowClimate.ElevAt(p.x, p.y));
        // where she is by her orders, in the world (the host aims at this, not at what it shows)
        static Vector3 MWorld(Moth m, double now) { Vector2 p = MPos(m, now); return new Vector3(p.x, MUnder(p) + MAgl(m, now), p.y); }

        // ---- the orders' text ----
        static string EncodeMoth(Moth m)
        {
            var sb = new StringBuilder("M1|");
            sb.Append(m.phase).Append('|').Append(F(m.t0)).Append('|').Append(F(m.a.x)).Append('|').Append(F(m.a.y)).Append('|').Append(F(m.b.x)).Append('|').Append(F(m.b.y)).Append('|')
              .Append(F(m.dur)).Append('|').Append(F(m.ya)).Append('|').Append(F(m.yb)).Append('|').Append(m.dive).Append('|')
              .Append(F(m.atkAt)).Append('|').Append(F(m.atkTo.x)).Append('|').Append(F(m.atkTo.y)).Append('|').Append(F(m.atkTo.z)).Append('|')
              .Append(F(Mathf.Ceil(m.hp))).Append('|').Append(F(m.hitAt < 0 ? 0 : m.hitAt)).Append('|').Append(F(m.arriveAt)).Append('|').Append(m.fight);
            return sb.ToString();
        }

        static bool DecodeMoth(Moth m, string text)
        {
            if (string.IsNullOrEmpty(text) || !text.StartsWith("M1|", StringComparison.Ordinal)) return false;
            string[] f = text.Split('|');
            if (f.Length < 19) return false;      // ("M1" and 18 values: until 2026-12-09 it wanted 20, and no joiner ever saw her)
            double D(string s) => double.Parse(s, CultureInfo.InvariantCulture);
            int I(string s) => int.Parse(s, CultureInfo.InvariantCulture);
            m.phase = I(f[1]); m.t0 = D(f[2]); m.a = new Vector2(P(f[3]), P(f[4])); m.b = new Vector2(P(f[5]), P(f[6]));
            m.dur = P(f[7]); m.ya = P(f[8]); m.yb = P(f[9]); m.dive = I(f[10]);
            m.atkAt = D(f[11]); m.atkTo = new Vector3(P(f[12]), P(f[13]), P(f[14]));
            m.hp = P(f[15]); double hit = D(f[16]); m.hitAt = hit <= 0 ? -1e9 : hit; m.arriveAt = D(f[17]); m.fight = I(f[18]);
            return true;
        }

        // ---- the host ----
        void MFlyTo(Moth m, double now, Vector2 from, Vector2 to, float aglFrom, float aglTo, float speed, bool dive = false)
        {
            m.t0 = now; m.a = from; m.b = to; m.dur = Mathf.Max(dive ? 0.8f : 2.5f, (to - from).magnitude / speed);
            m.ya = aglFrom; m.yb = aglTo; m.dive = dive ? 1 : 0;
            if (!dive) mAgl = aglTo;
            mDirty = true;
        }
        void MStand(Moth m, double now, Vector2 at, float seconds, float agl) { m.t0 = now; m.a = at; m.b = at; m.dur = seconds; m.ya = m.yb = agl; m.dive = 0; mAgl = agl; mDirty = true; }

        Vector2 PickMothFlight(double now, Vector2 pos)
        {
            Vector2 to;
            PlayerCharacter hunted = mAggro != 0 && now < mAggroUntil ? PlayerById(mAggro) : null;
            Kaiju g = kaiju;
            if (hunted != null) to = new Vector2(hunted.transform.position.x, hunted.transform.position.z) + new Vector2(KR(-40f, 40f), KR(-40f, 40f));
            else if (g != null && g.phase == 1 && kRandom.NextDouble() < 0.35) to = g.shown + new Vector2(KR(-90f, 90f), KR(-90f, 90f));      // (she is drawn to him)
            else if (kRandom.NextDouble() < 0.33) to = new Vector2(-1800f, -1490f) + new Vector2(KR(-160f, 160f), KR(-160f, 160f));
            else to = new Vector2(KR(Dresser.X0 + 60f, Dresser.X1 - 60f), KR(Dresser.Z0 + 60f, Dresser.Z1 - 60f));
            Vector2 d = to - pos;
            if (d.magnitude > 600f) to = pos + d.normalized * 600f;
            if (d.magnitude < 120f) to = pos + (d.sqrMagnitude > 1f ? d.normalized : Vector2.right) * 120f;
            return to;
        }

        // Host: a player's noise near her provokes her (DinoDriver.HearReports hands every report on)
        void MothNoise(uint id, Vector3 at, float amount, double now)
        {
            Moth m = moth;
            if (m == null || m.phase != 1 || amount <= 0f) return;
            float dx = at.x - m.shown.x, dz = at.z - m.shown.y, dist = Mathf.Sqrt(dx * dx + dz * dz);
            if (dist > MonsterHears || Mathf.Abs(at.y - m.y) > 160f) return;
            mNoise.TryGetValue(id, out float had);
            had += amount * (1f - 0.5f * dist / MonsterHears);
            mNoise[id] = had;
            if (had < Threshold) return;
            if (mAggro != id || now > mAggroUntil) { MothLast = "Mothra heard player " + id + " " + dist.ToString("0") + " m off and turns on them"; Diag.Event(MothLast); }
            mAggro = id; mAggroUntil = now + MonsterProvoked; mNoise[id] = Threshold * 0.6f;
        }

        // the storm of scales: at whoever provoked her within reach, else at the ground ahead
        bool PlanStorm(Moth m, double now, Vector2 pos)
        {
            float agl = MAgl(m, now), here = MUnder(pos) + agl;
            Vector3 target = Vector3.zero; bool have = false;
            PlayerCharacter hunted = mAggro != 0 && now < mAggroUntil ? PlayerById(mAggro) : null;
            if (hunted != null)
            {
                Vector3 pp = hunted.transform.position;
                float d = (new Vector2(pp.x, pp.z) - pos).magnitude;
                if (d < 130f && Mathf.Abs(pp.y - here) < 170f && kRandom.NextDouble() < 0.85) { target = new Vector3(pp.x, pp.y - 0.75f, pp.z); have = true; }
            }
            for (int attempt = 0; attempt < 10 && !have; attempt++)
            {
                float a = (m.heading + KR(-60f, 60f)) * Mathf.Deg2Rad, r = KR(30f, 75f);
                Vector2 p = pos + new Vector2(Mathf.Sin(a), Mathf.Cos(a)) * r;
                float e = SnowClimate.ElevAt(p.x, p.y);
                if (e < 0f) continue;
                target = new Vector3(p.x, GroundAt(p, e, out float gy) ? gy : e, p.y); have = true;
            }
            if (!have) return false;
            m.atkAt = now + MCharge; m.atkTo = target;
            MStand(m, now, pos, MCharge + MStorm + 0.8f, agl);
            mKnocks.Add((m.atkAt + (target - new Vector3(pos.x, here, pos.y)).magnitude / MScaleSpeed + 0.4, target));
            MothLast = "Mothra throws her scales at " + target;
            Diag.Event(MothLast);
            return true;
        }

        void MothHost(Moth m, double now, float dt)
        {
            bool allowed = !MothOff && !MonsterOff && (Plugin.MonsterOn == null || Plugin.MonsterOn.Value);
            if (!mHostInit)
            {
                mHostInit = true;
                string had = ctlMoth != null ? (string)ctlMoth.GetValue(null) : "";
                if (!DecodeMoth(m, had)) { m.phase = 0; m.hp = MothMaxHP; m.arriveAt = (kaiju != null && kaiju.phase == 0 ? kaiju.arriveAt : now + MonsterFirstMinutes * 60.0) + MothOffsetMinutes * 60.0; }
                mDirty = true;
            }
            // she comes MothOffsetMinutes after him, each time he comes (unless her own defeat keeps her away longer)
            Kaiju g = kaiju;
            if (g != null && g.phase == 1 && mGodArrived < 0)
            {
                mGodArrived = now;
                if (m.phase == 0) { m.arriveAt = Math.Max(now + MothOffsetMinutes * 60.0, mDefeatedUntil); mDirty = true; }
            }
            if (g == null || g.phase != 1) mGodArrived = -1;
            if (MothTestHere)
            {
                MothTestHere = false;
                m.phase = 1; m.hp = MothMaxHP; m.hitAt = -1e9; m.atkAt = 0; m.fight = 0; mAggro = 0; mLeaving = false;
                mLeaveAt = now + MonsterRoamMinutes * 60.0; mNextAtk = now + 30.0;
                MStand(m, now, new Vector2(-760f, -900f), 25f, 55f);      // (she hangs there a while, to be looked at and shot)
            }
            for (int i = mKnocks.Count - 1; i >= 0; i--)
            {
                if (now < mKnocks[i].at) continue;
                Vector3 w = mKnocks[i].where;
                foreach (Dino d in dinos) if (d.root.gameObject.activeSelf && (d.pos - new Vector2(w.x, w.z)).magnitude < MReach + 4f) Knock(d, now);
                mKnocks.RemoveAt(i);
            }
            Vector2 pos = MPos(m, now);
            switch (m.phase)
            {
                case 0:
                    MothTestHit = 0f;
                    if (allowed && (now >= m.arriveAt || MothTestArrive))
                    {
                        MothTestArrive = false;
                        m.phase = 1; m.hp = MothMaxHP; m.hitAt = -1e9; m.atkAt = 0; m.fight = 0; mAggro = 0; mLeaving = false;
                        mLeaveAt = now + MonsterRoamMinutes * 60.0; mNextAtk = now + 30.0;
                        Vector2 into = SnowClimate.RandomLand(kRandom, KLowland - 5f, 20, out float lx, out float lz) ? new Vector2(lx, lz) : new Vector2(-1100f, -1300f);
                        Vector2 d = into - MothStart;
                        MFlyTo(m, now, MothStart, MothStart + d.normalized * Mathf.Min(d.magnitude, 900f), 70f, KR(45f, 90f), MFly);
                        MothLast = "Mothra flies in from the sea south of the isle";
                        Plugin.L.LogInfo("Winter Walk: " + MothLast);
                        Diag.Event(MothLast);
                    }
                    break;
                case 1:
                    if (!allowed) { m.phase = 0; m.arriveAt = now + 60.0; m.fight = 0; mDirty = true; break; }
                    if (MothTestHit > 0f) { m.hp -= MothTestHit; MothTestHit = 0f; m.hitAt = now; mDirty = true; }
                    if (m.hp <= 0f)
                    {
                        m.hp = 0f; m.phase = 2; m.atkAt = 0;
                        MStand(m, now, pos, MDying, MAgl(m, now));      // (she falls from where she was: MothShow)
                        mLeaving = false;
                        MothLast = "Mothra is defeated at " + pos;
                        Plugin.L.LogInfo("Winter Walk: " + MothLast);
                        Diag.Event(MothLast);
                        break;
                    }
                    if (m.fight == 1) break;      // (the fight moves her: DinoDriver.Fight.cs)
                    if (now - m.hitAt > KRegenAfter && m.hp < MothMaxHP) m.hp = Mathf.Min(MothMaxHP, m.hp + KRegen * dt);
                    if (now > mNoiseFade) { mNoiseFade = now + 1.0; if (mNoise.Count > 0) foreach (uint id in new List<uint>(mNoise.Keys)) { float left = mNoise[id] - 0.2f; if (left <= 0f) mNoise.Remove(id); else mNoise[id] = left; } }
                    if (!mLeaving && now >= mNextLook)
                    {
                        mNextLook = now + 0.5;
                        uint seen = Sighted(MWorld(m, now), now < mAggroUntil ? mAggro : 0, now);
                        if (seen != 0)
                        {
                            bool fresh = mAggro != seen || now > mAggroUntil;
                            mAggro = seen; mAggroUntil = now + MonsterProvoked;
                            if (fresh)
                            {
                                PlayerCharacter pc = PlayerById(seen);
                                MothLast = "Mothra sees player " + seen + " and goes for them";
                                Diag.Event(MothLast);
                                // a calm flight turns for them at once (not a hover before her storm, nor a dive)
                                bool storming = m.atkAt > 0 && now < m.atkAt + MStorm;
                                if (!storming && m.dive == 0 && now < m.t0 + m.dur && (m.b - m.a).sqrMagnitude > 1f && pc != null)
                                    MFlyTo(m, now, pos, PickMothFlight(now, pos), MAgl(m, now), KR(40f, 90f), MFly);
                                mNextAtk = Math.Min(mNextAtk, now + 4.0);
                            }
                        }
                    }
                    if (now < m.t0 + m.dur && !(MothTestAttack && now > m.atkAt + MStorm)) break;
                    if (mLeaving)
                    {
                        if ((pos - mExit).magnitude < 20f)
                        {
                            m.phase = 0; m.arriveAt = now + MonsterReturnMinutes * 60.0; mLeaving = false; mDirty = true;
                            MothLast = "Mothra is gone out to sea";
                            Plugin.L.LogInfo("Winter Walk: " + MothLast);
                            Diag.Event(MothLast);
                            break;
                        }
                        MFlyTo(m, now, pos, mExit, mAgl, 160f, MFly);
                        break;
                    }
                    if (now >= mLeaveAt || MothTestLeave)
                    {
                        MothTestLeave = false; mLeaving = true;
                        // out over the nearest edge of the isle's box, 650 m beyond it
                        float toW = pos.x - Dresser.X0, toE = Dresser.X1 - pos.x, toS = pos.y - Dresser.Z0, toN = Dresser.Z1 - pos.y, least = Mathf.Min(Mathf.Min(toW, toE), Mathf.Min(toS, toN));
                        mExit = least == toW ? new Vector2(Dresser.X0 - 650f, pos.y) : least == toE ? new Vector2(Dresser.X1 + 650f, pos.y) : least == toS ? new Vector2(pos.x, Dresser.Z0 - 650f) : new Vector2(pos.x, Dresser.Z1 + 650f);
                        MFlyTo(m, now, pos, pos + (mExit - pos).normalized * Mathf.Min(600f, (mExit - pos).magnitude), mAgl, 120f, MFly);
                        MothLast = "Mothra makes for the sea";
                        Diag.Event(MothLast);
                        break;
                    }
                    if ((now >= mNextAtk || MothTestAttack) && PlanStorm(m, now, pos)) { MothTestAttack = false; mNextAtk = now + MCharge + MStorm + (now < mAggroUntil ? KR(6f, 12f) : KR(12f, 25f)); break; }
                    MFlyTo(m, now, pos, PickMothFlight(now, pos), mAgl, KR(40f, 110f), MFly);
                    break;
                default:
                    if (now - m.t0 > MDying)
                    {
                        m.phase = 0; m.arriveAt = mDefeatedUntil = now + MonsterDefeatMinutes * 60.0; m.fight = 0; mDirty = true;
                        MothLast = "Mothra is gone; back in " + MonsterDefeatMinutes.ToString("0") + " min at the soonest";
                        Plugin.L.LogInfo("Winter Walk: " + MothLast);
                    }
                    break;
            }
            if (!mDirty && Time.unscaledTime < mNextPublish) return;
            string text = EncodeMoth(m);
            mNextPublish = Time.unscaledTime + 0.5f;
            if (text == mPublished) { mDirty = false; return; }
            mDirty = false; mPublished = text;
            var check = new Moth();
            OrdersCheck.Sent("Mothra", text, DecodeMoth(check, text) && EncodeMoth(check) == text);      // (read back and written again: the same text)
            try { ctlPublishMoth.Invoke(null, new object[] { text }); } catch (Exception) { }
        }

        // A light gun's beam (FireCrossbow, on the host): does it strike her before 'blockedAt'?
        bool MothBolt(Vector3 from, Vector3 aim, float blockedAt, uint shooter, double now, out float impact, out bool headHit)
        {
            impact = 0f; headHit = false;
            if (!MothRay(from, aim, Mathf.Min(blockedAt, KBoltRange), out impact, out headHit)) return false;
            Moth m = moth;
            m.hp -= headHit ? MonsterGunHead : MonsterGunHit;
            m.hitAt = now; mAggro = shooter; mAggroUntil = now + MonsterProvoked; mDirty = true;
            return true;
        }

        // does a ray from 'from' along 'aim' meet her within 'within'?
        bool MothRay(Vector3 from, Vector3 aim, float within, out float impact, out bool headHit)
        {
            impact = 0f; headHit = false;
            Moth m = moth;
            if (m == null || m.phase != 1 || !m.root.gameObject.activeInHierarchy) return false;
            if ((m.root.position - from).sqrMagnitude > (within + 60f) * (within + 60f)) return false;
            float best = within; bool hit = false;
            foreach (var (part, bounds, isHead) in m.targets)
            {
                if (!BoxHit(part, bounds, from, aim, out float d) || d >= best) continue;
                best = d; headHit = isHead; hit = true;
            }
            if (!hit) return false;
            impact = best;
            return true;
        }

        // ---- every PC: placing and animating her, her scales, whom they catch ----
        void MothBar(Moth m, Camera cam, bool show)
        {
            if (!show || m.glowMaterial == null || cam == null)
            {
                if (mBarBack != null && mBarBack.enabled) { mBarBack.enabled = false; mBarFill.enabled = false; }
                return;
            }
            if (mBarBack == null)
            {
                LineRenderer Make(string name, float width)
                {
                    var go = new GameObject(name);
                    LineRenderer line = go.AddComponent<LineRenderer>();
                    line.sharedMaterial = m.glowMaterial; line.widthMultiplier = width; line.positionCount = 2;
                    return line;
                }
                mBarBack = Make("Mothra Life Back", 2.2f); mBarFill = Make("Mothra Life", 1.4f);
                try { mBarBack.startColor = mBarBack.endColor = new Color(0.1f, 0.02f, 0.02f); } catch (Exception) { }
            }
            mBarBack.enabled = true; mBarFill.enabled = true;
            Vector3 centre = m.root.position + Vector3.up * 16f, right = cam.transform.right;
            float share = Mathf.Clamp01(m.hp / Mathf.Max(1f, MothMaxHP));
            Vector3 behind = centre + cam.transform.forward * 0.6f; mBarBack.SetPosition(0, behind - right * 9.3f); mBarBack.SetPosition(1, behind + right * 9.3f);
            mBarFill.SetPosition(0, centre - right * 9f); mBarFill.SetPosition(1, centre - right * 9f + right * (18f * share));
            try { mBarFill.startColor = mBarFill.endColor = share > 0.5f ? new Color(0.45f, 0.85f, 1f) : share > 0.2f ? new Color(1f, 0.8f, 0.2f) : new Color(1f, 0.2f, 0.15f); } catch (Exception) { }
        }

        void MothShow(Moth m, double now, float dt, PlayerCharacter me, Camera cam)
        {
            bool present = m.phase != 0;
            if (m.root.gameObject.activeSelf != present) { m.root.gameObject.SetActive(present); m.placed = false; }
            if (!present) { MothBar(m, cam, false); return; }
            Vector2 target = MPos(m, now);
            bool moving = now < m.t0 + m.dur && (m.b - m.a).sqrMagnitude > 1f;
            bool charging = m.phase == 1 && m.atkAt > 0 && now >= m.atkAt - MCharge && now < m.atkAt, storming = m.phase == 1 && m.atkAt > 0 && now >= m.atkAt && now <= m.atkAt + MStorm;
            bool diving = m.phase == 1 && m.dive == 1 && moving;
            if (!m.placed || (m.shown - target).sqrMagnitude > 90f * 90f) { m.shown = target; m.y = MUnder(target) + MAgl(m, now); m.placed = true; Vector2 d0 = m.b - m.a; if (d0.sqrMagnitude > 1f) m.heading = Mathf.Atan2(d0.x, d0.y) * Mathf.Rad2Deg; }
            else m.shown = Vector2.Lerp(m.shown, target, Mathf.Clamp01(dt * (diving ? 14f : 6f)));      // (tight: a dive must land where its hit counts)
            float agl = MAgl(m, now);
            float since = (float)(now - m.t0);
            if (m.phase == 2) { float fall = Mathf.Clamp01(since / 3.2f); agl = m.ya * (1f - fall * fall); }      // (defeated: she falls)
            if (Time.unscaledTime >= m.nextGround || diving)
            {
                m.nextGround = Time.unscaledTime + 0.2f;
                Vector2 dir = m.b - m.a;
                Vector2 ahead = dir.sqrMagnitude > 1f ? m.shown + dir.normalized * 60f : m.shown;
                float under = MUnder(m.shown);
                if (agl > 20f && !diving) under = Mathf.Max(under, MUnder(ahead) - 10f);
                m.lift = under + agl;
            }
            m.y = Mathf.Lerp(m.y, m.lift, Mathf.Clamp01(dt * (diving || m.phase == 2 ? 8f : 1.4f)));

            // the way she faces: the way she flies, at what she throws her scales at, or at the monster while they fight
            float want = m.heading;
            Kaiju g = kaiju;
            if (charging || storming) want = Mathf.Atan2(m.atkTo.x - m.shown.x, m.atkTo.z - m.shown.y) * Mathf.Rad2Deg;
            else if (m.fight == 1 && g != null && g.phase != 0 && !diving) want = Mathf.Atan2(g.shown.x - m.shown.x, g.shown.y - m.shown.y) * Mathf.Rad2Deg;
            else if (moving) { Vector2 d1 = m.b - m.a; want = Mathf.Atan2(d1.x, d1.y) * Mathf.Rad2Deg; }
            m.heading = Mathf.MoveTowardsAngle(m.heading, want, (diving ? 160f : 45f) * dt);
            float turned = dt > 1e-4f ? Mathf.DeltaAngle(m.lastHeading, m.heading) / dt : 0f;
            m.lastHeading = m.heading;
            m.bank = Mathf.Lerp(m.bank, Mathf.Clamp(-turned * 0.9f, -35f, 35f), Mathf.Clamp01(dt * 2f));

            // hit: she tumbles and rights herself; defeated: she falls on her side, lies and sinks away
            float hitSince = (float)(now - m.hitAt), sink = 0f;
            float wantRoll = hitSince >= 0f && hitSince < 1.8f ? 38f * Mathf.Sin(hitSince * 9f) * Mathf.Exp(-hitSince * 2f) : 0f;
            if (m.phase == 2)
            {
                wantRoll = since < 3.2f ? Mathf.Sin(since * 5f) * 30f + since * 18f : 75f;
                sink = -18f * Mathf.Clamp01((since - 18f) / (MDying - 19f));
                if (m.eyes != null && m.eyes.gameObject.activeSelf != since < 6f) m.eyes.gameObject.SetActive(since < 6f);
            }
            else if (m.eyes != null && !m.eyes.gameObject.activeSelf) m.eyes.gameObject.SetActive(true);
            m.roll = Mathf.Lerp(m.roll, wantRoll, Mathf.Clamp01(dt * (m.phase == 2 ? 3f : 8f)));
            // nose up to hover and to throw, down in a dive, level when she flies
            float pitch = charging || storming || (!moving && m.phase == 1) ? -22f : diving ? 28f : 4f;
            if (m.phase == 2) pitch = since < 3.2f ? 20f : 0f;
            // wings: slow deep strokes as she flies, quick ones as she hovers and throws, swept back in a dive; the hind wings a
            // little behind the fore
            float rate = m.phase == 2 ? (since < 3.2f ? 1.6f : 0f) : diving ? 0f : charging || storming || !moving ? 0.95f : 0.45f;
            m.flap += dt * Mathf.PI * 2f * rate;
            float beat = m.phase == 2 && since >= 3.2f ? 0f : Mathf.Sin(m.flap) * -1.4f;
            m.root.position = new Vector3(m.shown.x, m.y + beat + sink, m.shown.y);
            m.root.rotation = Quaternion.Euler(pitch, m.heading, m.bank + m.roll);
            for (int i = 0; i < 4; i++)
            {
                if (m.wing[i] == null) continue;
                float side = i % 2 == 0 ? -1f : 1f, hind = i >= 2 ? 1f : 0f;
                float stroke = Mathf.Sin(m.flap - 0.5f * hind), amp = (hind > 0f ? 30f : 38f) * (charging || storming ? 1.15f : 1f);
                Quaternion want2 = diving ? Quaternion.Euler(0f, side * -55f, side * 12f)
                    : m.phase == 2 && since >= 3.2f ? Quaternion.Euler(0f, 0f, side * -6f)
                    : Quaternion.Euler(0f, side * (hind > 0f ? 6f : -4f), side * (8f + amp * stroke));
                m.wing[i].localRotation = Quaternion.Slerp(m.wing[i].localRotation, want2, Mathf.Clamp01(dt * (diving ? 6f : 12f)));
                // the stroke runs out along the wing: its middle and its tip each a little behind, bending further (a flexible
                // wing, not a board); swept and folded in a dive; limp when she is down
                bool still = m.phase == 2 && since >= 3.2f;
                float midStroke = Mathf.Sin(m.flap - 0.5f * hind - 0.6f), tipStroke = Mathf.Sin(m.flap - 0.5f * hind - 1.2f);
                Quaternion midTo = diving ? Quaternion.Euler(0f, side * -18f, side * -6f) : still ? Quaternion.Euler(0f, 0f, side * -10f) : Quaternion.Euler(0f, side * 2f * midStroke, side * amp * 0.32f * midStroke);
                Quaternion tipTo = diving ? Quaternion.Euler(0f, side * -14f, side * -8f) : still ? Quaternion.Euler(0f, 0f, side * -14f) : Quaternion.Euler(0f, side * 3f * tipStroke, side * amp * 0.3f * tipStroke);
                if (m.mid[i] != null) m.mid[i].localRotation = Quaternion.Slerp(m.mid[i].localRotation, midTo, Mathf.Clamp01(dt * 14f));
                if (m.tip[i] != null) m.tip[i].localRotation = Quaternion.Slerp(m.tip[i].localRotation, tipTo, Mathf.Clamp01(dt * 16f));
                bool lit = charging || storming || diving;
                if (m.glow[i] != null && m.glow[i].activeSelf != lit) m.glow[i].SetActive(lit);
                if (m.glow2[i] != null && m.glow2[i].activeSelf != lit) m.glow2[i].SetActive(lit);
            }
            float tt = (float)now;
            if (m.legs != null) m.legs.localRotation = Quaternion.Slerp(m.legs.localRotation, Quaternion.Euler(diving ? -55f : 18f, 0f, 0f), Mathf.Clamp01(dt * 5f));
            if (m.head != null) m.head.localRotation = Quaternion.Euler(Mathf.Sin(tt * 0.4f) * 4f + (diving ? 10f : 0f), Mathf.Sin(tt * 0.27f) * 8f, 0f);
            // the abdomen sways with each stroke and into her turns, curling under as she hovers and throws, held straight in a
            // dive; the legs dangle and paddle, reaching forward in a dive, curled up when she is down; the antennae sway
            bool down = m.phase == 2 && since >= 3.2f;
            for (int i = 0; i < 4; i++)
                if (m.abdomen[i] != null)
                {
                    float curl = down ? 6f : diving ? -3f : charging || storming || !moving ? 5f : 1.5f;
                    m.abdomen[i].localRotation = Quaternion.Slerp(m.abdomen[i].localRotation,
                        Quaternion.Euler(curl + (down ? 0f : Mathf.Sin(m.flap - 1.1f - 0.55f * i) * 2.6f), (down ? 0f : Mathf.Sin(tt * 0.5f - 0.8f * i) * 2.5f) - m.bank * 0.12f, 0f), Mathf.Clamp01(dt * 6f));
                }
            for (int j = 0; j < 6; j++)
            {
                float pj = tt * 1.3f + j * 1.7f, sideJ = j % 2 == 0 ? -1f : 1f;
                if (m.legHip[j] != null) m.legHip[j].localRotation = Quaternion.Slerp(m.legHip[j].localRotation, Quaternion.Euler(down ? -30f : diving ? -35f : Mathf.Sin(pj) * 7f, 0f, sideJ * (down ? 25f : Mathf.Sin(pj * 0.7f) * 4f)), Mathf.Clamp01(dt * 5f));
                if (m.legKnee[j] != null) m.legKnee[j].localRotation = Quaternion.Slerp(m.legKnee[j].localRotation, Quaternion.Euler(down ? 70f : diving ? -25f : 8f + Mathf.Sin(pj - 0.8f) * 10f, 0f, 0f), Mathf.Clamp01(dt * 5f));
                if (m.legFoot[j] != null) m.legFoot[j].localRotation = Quaternion.Slerp(m.legFoot[j].localRotation, Quaternion.Euler(down ? 40f : 10f + Mathf.Sin(pj - 1.5f) * 12f, 0f, 0f), Mathf.Clamp01(dt * 5f));
            }
            for (int s2 = 0; s2 < 2; s2++)
            {
                float sideA = s2 == 0 ? -1f : 1f;
                if (m.antenna[s2] != null) m.antenna[s2].localRotation = Quaternion.Slerp(m.antenna[s2].localRotation, Quaternion.Euler((diving ? 28f : 0f) + Mathf.Sin(tt * 0.9f + s2) * 6f, sideA * Mathf.Sin(tt * 0.6f + s2 * 2f) * 5f, 0f), Mathf.Clamp01(dt * 4f));
                if (m.antennaTip[s2] != null) m.antennaTip[s2].localRotation = Quaternion.Slerp(m.antennaTip[s2].localRotation, Quaternion.Euler((diving ? 20f : 0f) + Mathf.Sin(tt * 0.9f + s2 - 0.7f) * 9f, sideA * Mathf.Sin(tt * 0.6f + s2 * 2f - 0.7f) * 7f, 0f), Mathf.Clamp01(dt * 4f));
            }

            // her scales
            Vector3 wingL = m.wing[0].TransformPoint(new Vector3(-16f, 1f, -6f)), wingR = m.wing[1].TransformPoint(new Vector3(16f, 1f, -6f));
            if (charging)
            {
                float rise = Mathf.Clamp01((float)(now - (m.atkAt - MCharge)) / MCharge);
                MonsterFire.Scales(wingL, wingL + Vector3.up * 3f, 4f, dt, 0.25f * rise);
                MonsterFire.Scales(wingR, wingR + Vector3.up * 3f, 4f, dt, 0.25f * rise);
            }
            else if (storming)
            {
                MonsterFire.Scales(wingL, m.atkTo, 3f, dt, 1f);
                MonsterFire.Scales(wingR, m.atkTo, 3f, dt, 1f);
            }
            // alight where the monster's fire struck her (DinoDriver.Fight.cs aims it at her): she burns a few seconds
            if (g != null && g.phase == 1 && g.fireAt > 0 && now >= g.fireAt && now <= g.fireAt + KBurn)
            {
                Vector3 strike = KSweep(g, now);
                if ((strike - m.root.position).sqrMagnitude < 14f * 14f && now >= g.fireAt + KFlight(g.head.TransformPoint(new Vector3(0f, -0.5f, 7.2f)), strike)) m.burnUntil = now + 4.0;
            }
            if (now < m.burnUntil || (m.phase == 2 && since < 5f))
            {
                MonsterFire.Kindle(wingL, dt, 0.8f, 200); MonsterFire.Kindle(wingR, dt, 0.8f, 201); MonsterFire.Kindle(m.root.position, dt, 0.6f, 202);      // (each fire's light moves with her: FireLights)
            }
            // a dive striking home: a thump at its end
            if (m.dive == 1 && now >= m.t0 + m.dur && m.boomed != m.t0) { m.boomed = m.t0; FireSound.Hit(new Vector3(m.b.x, m.y, m.b.y)); }

            // this PC's player: in her storm
            if (me != null && m.phase == 1 && storming && Time.unscaledTime >= caughtUntil && Time.unscaledTime >= m.nextCatch)
            {
                m.nextCatch = Time.unscaledTime + 0.1f;
                bool ghost = false;
                try { ghost = me.playerNetworking != null && me.playerNetworking.isGhost; } catch (Exception) { }
                bool landed = now >= m.atkAt + (m.atkTo - m.root.position).magnitude / MScaleSpeed + 0.15;
                Vector3 mp = me.transform.position;
                float dx = mp.x - m.atkTo.x, dz = mp.z - m.atkTo.z;
                if (landed && !ghost && !PlaneDriver.Flying && !MineDriver.Sheltered && dx * dx + dz * dz < MReach * MReach && Mathf.Abs(mp.y - m.atkTo.y) < 14f) CaughtByMonster(me, "Mothra's scales");
            }
            bool near = cam != null && (cam.transform.position - m.root.position).sqrMagnitude < 450f * 450f;
            MothBar(m, cam, m.phase == 1 && near && (now - m.hitAt < 25.0 || m.fight == 1));
        }

        void MothUpdate(PlayerCharacter me, bool host, double now, float dt)
        {
            Moth m = moth;
            if (m == null) return;
            try
            {
                if (m.root == null) { moth = null; return; }
                Camera cam = Camera.main;
                if (BindMoth())
                {
                    if (host)
                    {
                        if (Time.unscaledTime >= mNextHost || mDirty)
                        {
                            float step = Mathf.Min(0.5f, Time.unscaledTime - (mNextHost - 0.1f)); mNextHost = Time.unscaledTime + 0.1f;
                            MothHost(m, now, Mathf.Max(step, dt));
                            FightHost(now);
                        }
                    }
                    else
                    {
                        int version = ctlMothVersion != null ? (int)ctlMothVersion.GetValue(null) : 0;
                        if (version != mSeenVersion) { mSeenVersion = version; DecodeMoth(m, (string)ctlMoth.GetValue(null)); }
                    }
                }
                MothShow(m, now, dt, me, cam);
                MothHP = m.hp;
                if (Time.unscaledTime < mNextState) return;
                mNextState = Time.unscaledTime + 0.5f;
                Vector2 p = m.shown;
                MothState = m.phase == 0 ? "away" + (host ? "; comes in " + Math.Max(0.0, (m.arriveAt - now) / 60.0).ToString("0.0") + " min" : "")
                    : (m.phase == 2 ? "defeated, " : "") + "at " + p.x.ToString("0") + ", " + m.y.ToString("0") + ", " + p.y.ToString("0") + (m.fight == 1 ? " (fighting the monster)" : "") + (host && mLeaving ? " (making for the sea)" : "")
                      + (host && m.phase == 1 ? "; " + (mAggro != 0 && now < mAggroUntil ? "provoked by player " + mAggro : "minding her own business") + ", leaves in " + Math.Max(0.0, (mLeaveAt - now) / 60.0).ToString("0.0") + " min" : "")
                      + "; life " + m.hp.ToString("0") + " of " + MothMaxHP.ToString("0")
                      + (m.atkAt > 0 && now < m.atkAt + MStorm && now >= m.atkAt - MCharge ? (now < m.atkAt ? "; gathering her scales" : "; throwing her scales") : "")
                      + (ctlPublishMoth == null ? " (no moth orders in this DinoControl: the pack is older than the plugin)" : "");
            }
            catch (Exception e)
            {
                MothState = "stopped: " + e.GetType().Name + ": " + e.Message;
                if (!mWarned) { mWarned = true; Plugin.L.LogWarning("Winter Walk: Mothra stopped: " + e.GetType().Name + ": " + e.Message + "\n" + e.StackTrace); }
                try { if (m.root != null) m.root.gameObject.SetActive(false); } catch (Exception) { }
                moth = null;
            }
        }
    }
}
