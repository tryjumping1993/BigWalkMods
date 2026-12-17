// Winter Walk: a procedural animator for the four-legged creatures built by the packs' Bwm.Creature (2026-12-10; the user:
// "Give the animals fluid animations for walking around and interacting"). Until then a dinosaur's legs were rigid posts
// swung at the hip and its neck and tail stiff sticks turned at one pivot.
//
// Given where the creature goes (its root is placed by its driver: DinoDriver, FightClub) and what it is doing (a Drive),
// each frame it:
//  - walks: a gait whose phase runs with the distance covered, a walk (each foot in turn) blending into a trot (diagonal
//    pairs) with speed, each foot planted while it carries weight and swung forward in an arc; two-bone IK (hip or shoulder,
//    knee or elbow, ankle) puts each ankle on its target, on the ground where it is (one ray a foot, near the camera);
//  - carries the body: a bob twice a stride, a sway onto the feet that carry it, a tilt to the slope under the feet, the
//    spine bending into turns, breathing;
//  - turns the head: towards what it looks at (a player, another dinosaur), down to graze, by the driver's nod, the turn
//    shared along the neck, the head reaching first and the neck following;
//  - waves the tail: a sway with the stride, a slow swish at rest, a lag behind turns, each bone a little behind the one
//    before; raises it when alert;
//  - opens the jaw (chewing while it grazes, a bellow), blinks, lies down, wobbles when stunned, rears.
// All visual: nothing here is sent; each PC animates what its driver placed. Math is System.Numerics (plain managed code:
// every UnityEngine method called from a plugin is a call into the game), and Unity types are touched only to read and set
// transforms. Far from the camera it does less (no ground rays beyond NearM, every 4th frame beyond FarM).
using System;
using System.Collections.Generic;
using UnityEngine;
using SV = System.Numerics.Vector3;
using SQ = System.Numerics.Quaternion;

namespace WinterWalk
{
    // what a creature is doing, from its driver
    internal struct Drive
    {
        public float speed;        // m/s along its heading (negative: backing)
        public float turn;         // degrees a second
        public int act;            // Act.*
        public bool hasLook; public Vector3 look;      // a point in the world to look at
        public float headPitch, headYaw;               // extra, degrees (+ pitch is down)
        public float tailPitch, tailYaw;
        public float jaw;          // 0..1 open (beyond chewing)
        public float rear;         // degrees, the front lifted (pivoting at the hips)
        public float paw;          // 0..1 the left forefoot raised and struck forward
        public float alert;        // 0..1: head up, tail up
        public float time;         // seconds (the network clock: idle motions agree between PCs)
        public int seed;
    }

    internal static class Act
    {
        public const int Walk = 0, Graze = 1, Look = 2, Lie = 3, Stunned = 4, Out = 5, Shake = 6, Bellow = 7;
    }

    internal sealed class QuadRig
    {
        public static float NearM = 45f, FarM = 160f;
        public static bool Off;                       // for tests: the rig does nothing (the bones stay at rest)

        readonly Transform root, body, hips, spine, chest, skull, jaw, lidL, lidR;
        readonly Transform[] neck, tail;
        readonly Transform[] upper = new Transform[4], lower = new Transform[4], foot = new Transform[4];      // FL, FR, BL, BR
        readonly SV[] dirU = new SV[4], dirL = new SV[4], ankleRest = new SV[4], pole = new SV[4];
        readonly float[] lenU = new float[4], lenL = new float[4];
        readonly SQ lidRestL, lidRestR;
        readonly SV hipsAt, bodyRest;
        readonly float legLen, neckDown;
        public readonly float Size;                   // the hips' height: the creature's scale for gaits
        // state
        float phase, speedSm, turnSm, gaitSm, lieSm, stunSm, rearSm, alertSm, jawSm, grazeSm, shakeSm, nextBlink = -1f, blinkAt = -10f, lastT = -1f;
        readonly float[] footDy = new float[4], neckP, neckY, tailP, tailY;
        float headYawSm, headPitchSm, grazeP; int frame;
        public string Info() => FormattableString.Invariant($"feet dy {footDy[0]:0.00} {footDy[1]:0.00} {footDy[2]:0.00} {footDy[3]:0.00}, lie {lieSm:0.00}, stun {stunSm:0.00}, rear {rearSm:0.0}, gait {gaitSm:0.00}, speed {speedSm:0.00}, body {body.localPosition.y:0.00}, graze {grazeP:0.0}, size {Size:0.00}, leg {legLen:0.00}, lens {lenU[0]:0.00}+{lenL[0]:0.00} {lenU[2]:0.00}+{lenL[2]:0.00}");

        public bool Valid => root != null && body != null && hips != null && upper[0] != null;
        public Transform Spine => spine;
        public Transform Skull => skull;

        internal static Transform Deep(Transform t, string name)
        {
            if (t.name == name) return t;
            for (int i = 0; i < t.childCount; i++) { Transform f = Deep(t.GetChild(i), name); if (f != null) return f; }
            return null;
        }
        internal static SV P(Vector3 v) => new SV(v.x, v.y, v.z);
        internal static SQ Q(Quaternion q) => new SQ(q.x, q.y, q.z, q.w);
        internal static Vector3 U(SV v) { Vector3 r = default; r.x = v.X; r.y = v.Y; r.z = v.Z; return r; }
        internal static Quaternion U(SQ q) { Quaternion r = default; r.x = q.X; r.y = q.Y; r.z = q.Z; r.w = q.W; return r; }
        internal static SQ Euler(float x, float y, float z) => SQ.CreateFromYawPitchRoll(y * Mathf.Deg2Rad, x * Mathf.Deg2Rad, z * Mathf.Deg2Rad);
        internal static SV Rot(SQ q, SV v) => SV.Transform(v, q);
        internal static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;
        internal static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        internal static float Smooth(float a, float b, float x) { float t = Clamp01((x - a) / (b - a)); return t * t * (3f - 2f * t); }
        internal static float Ease(float cur, float target, float rate, float dt) => cur + (target - cur) * (1f - (float)Math.Exp(-rate * dt));
        internal static float Frac(float x) => x - (float)Math.Floor(x);
        internal static SQ FromTo(SV a, SV b)
        {
            a = SV.Normalize(a); b = SV.Normalize(b);
            float d = SV.Dot(a, b);
            if (d > 0.99999f) return SQ.Identity;
            if (d < -0.99999f) { SV ax = SV.Cross(SV.UnitX, a); if (ax.LengthSquared() < 1e-6f) ax = SV.Cross(SV.UnitY, a); return SQ.CreateFromAxisAngle(SV.Normalize(ax), (float)Math.PI); }
            SV c = SV.Cross(a, b);
            return SQ.Normalize(new SQ(c.X, c.Y, c.Z, 1f + d));
        }

        QuadRig(Transform root)
        {
            this.root = root;
            body = root.Find("Body");
            if (body == null) return;
            hips = Deep(body, "Hips"); spine = Deep(body, "Spine"); chest = Deep(body, "Chest");
            skull = Deep(body, "Skull"); jaw = Deep(body, "Jaw"); lidL = Deep(body, "Lid L"); lidR = Deep(body, "Lid R");
            var nk = new List<Transform>(); for (int i = 1; i < 9; i++) { Transform t = Deep(body, "Neck " + i); if (t == null) break; nk.Add(t); }
            var tl = new List<Transform>(); for (int i = 1; i < 12; i++) { Transform t = Deep(body, "Tail " + i); if (t == null) break; tl.Add(t); }
            neck = nk.ToArray(); tail = tl.ToArray();
            neckP = new float[neck.Length + 1]; neckY = new float[neck.Length + 1]; tailP = new float[tail.Length]; tailY = new float[tail.Length];
            string[] tags = { "FL", "FR", "BL", "BR" };
            Vector3 rootPos = root.position; Quaternion rootInv = Quaternion.Inverse(root.rotation);
            Vector3 lossy = root.lossyScale;
            float scale = Math.Abs(lossy.x) > 1e-4f ? lossy.x : 1f;
            for (int i = 0; i < 4; i++)
            {
                upper[i] = Deep(body, "Upper " + tags[i]); lower[i] = Deep(body, "Lower " + tags[i]); foot[i] = Deep(body, "Foot " + tags[i]);
                if (upper[i] == null || lower[i] == null || foot[i] == null) { upper[0] = null; return; }
                Vector3 lp = lower[i].localPosition, fp = foot[i].localPosition;
                dirU[i] = SV.Normalize(P(lp)); dirL[i] = SV.Normalize(P(fp));
                lenU[i] = lp.magnitude * scale; lenL[i] = fp.magnitude * scale;
                Vector3 a = rootInv * (foot[i].position - rootPos) / scale;      // the ankle at rest, in creature space (unscaled)
                ankleRest[i] = P(a);
                // knees bend the way they are bent at rest (hind forward, front back), a little outward
                Vector3 h = rootInv * (upper[i].position - rootPos) / scale, k = rootInv * (lower[i].position - rootPos) / scale;
                SV line = SV.Normalize(P(a - h)), off = P(k - h);
                SV bend = off - line * SV.Dot(off, line);
                pole[i] = bend.LengthSquared() > 1e-6f ? SV.Normalize(bend + new SV(h.x * 0.15f, 0f, 0f)) : new SV(0f, 0f, i < 2 ? -1f : 1f);
            }
            if (lidL != null) lidRestL = Q(lidL.localRotation);
            if (lidR != null) lidRestR = Q(lidR.localRotation);
            hipsAt = P(rootInv * (hips.position - rootPos) / scale);
            bodyRest = P(body.localPosition);
            Size = hipsAt.Y;
            legLen = (lenU[2] + lenL[2]) / scale;
            // how far the head must drop to graze: its height (a long neck bends a long way down)
            neckDown = skull != null ? Clamp((rootInv * (skull.position - rootPos) / scale).y / Size, 0.6f, 2.4f) : 1f;
        }

        public static QuadRig Find(Transform root) { var r = new QuadRig(root); return r.Valid ? r : null; }

        // the creature's camera distance decides how much is done
        public void Animate(in Drive d, float dt, Vector3 cam)
        {
            if (Off || !Valid || dt <= 0f) return;
            Vector3 rp = root.position;
            float cx = cam.x - rp.x, cy = cam.y - rp.y, cz = cam.z - rp.z;
            float dist = (float)Math.Sqrt(cx * cx + cy * cy + cz * cz);
            frame++;
            if (dist > FarM * 3f) return;
            if (dist > FarM) { if (frame % 4 != 0) return; dt *= 4f; }
            dt = Math.Min(dt, 0.2f);
            bool near = dist < NearM;
            float t = d.time;
            SQ rootRot = Q(root.rotation);
            SV rootPos = P(rp);
            float scale = root.lossyScale.x;

            // ---- pace ----
            speedSm = Ease(speedSm, d.speed, 5f, dt);
            turnSm = Ease(turnSm, d.turn, 4f, dt);
            float spd = Math.Abs(speedSm) / scale;
            float walk = Size * 0.55f;      // a walk's natural pace for this size
            gaitSm = Ease(gaitSm, Smooth(walk * 1.5f, walk * 2.8f, spd), 2.5f, dt);
            float strideLen = (1.1f + 0.9f * gaitSm) * legLen;
            float amp = Smooth(0.04f, 0.45f, spd + Math.Abs(turnSm) * 0.004f * Size);
            phase += (speedSm >= 0f ? 1f : -1f) * Math.Max(spd, Math.Abs(turnSm) * 0.006f * Size) * dt / strideLen;
            bool lying = d.act == Act.Lie;
            lieSm = Ease(lieSm, lying ? 1f : 0f, 1.6f, dt);
            stunSm = Ease(stunSm, d.act == Act.Stunned ? 1f : 0f, 4f, dt);
            rearSm = Ease(rearSm, d.rear, 7f, dt);
            alertSm = Ease(alertSm, d.alert, 3f, dt);
            grazeSm = Ease(grazeSm, d.act == Act.Graze ? 1f : 0f, 1.5f, dt);
            shakeSm = Ease(shakeSm, d.act == Act.Shake ? 1f : 0f, 6f, dt);
            bool limp = d.act == Act.Out;

            // ---- the body: bob, sway, slope, rear, lying, a stun's wobble ----
            float duty = 0.68f - 0.2f * gaitSm;
            float bob = (float)Math.Cos(phase * Math.PI * 4.0) * 0.022f * Size * amp * (1f + gaitSm);
            float sway = (float)Math.Sin(phase * Math.PI * 2.0) * (2.2f - gaitSm) * amp;
            float slope = 0f, lift = 0f;
            if (near && !limp)
            {
                float front = (footDy[0] + footDy[1]) * 0.5f, back = (footDy[2] + footDy[3]) * 0.5f;
                float span = ankleRest[0].Z - ankleRest[2].Z;
                slope = (float)Math.Atan2(back - front, Math.Max(0.5f, span) * scale) * Mathf.Rad2Deg;
                lift = (front + back) * 0.5f;
            }
            float wobble = stunSm * ((float)Math.Sin(t * 3.1) * 6f) + shakeSm * (float)Math.Sin(t * 26.0) * 8f;      // a stagger; a shake like a wet dog's
            float breathe = (float)Math.Sin(t * 1.4 + d.seed) * 0.6f * (1f - amp);
            // pitch about the hips: rearing (front up), the slope
            float pitch = -rearSm + slope * 0.8f + grazeSm * (neckDown > 1.5f ? 5f : 2f);      // (stooping to graze, the front dips)
            SQ bodyRot = Euler(pitch, 0f, sway * 0.6f + wobble);
            SV pivot = hipsAt;
            SV bodyPos = pivot - Rot(bodyRot, pivot) + new SV(0f, bob + lift / scale - lieSm * legLen * 0.6f, 0f);
            body.localPosition = U(new SV(bodyRest.X + bodyPos.X, bodyRest.Y + bodyPos.Y, bodyRest.Z + bodyPos.Z));
            body.localRotation = U(bodyRot);
            float bend = Clamp(turnSm * 0.12f, -14f, 14f) * (1f - lieSm * 0.5f);
            hips.localRotation = U(Euler(0f, -bend * 0.35f, -sway * 0.3f));
            if (spine != null) spine.localRotation = U(Euler(breathe * 0.3f, bend * 0.45f, 0f));
            if (chest != null) chest.localRotation = U(Euler(-breathe * 0.4f, bend * 0.45f, sway * 0.2f));

            // ---- legs ----
            float[] offWalk = { 0.25f, 0.75f, 0f, 0.5f }, offTrot = { 0f, 0.5f, 0.5f, 0f };
            for (int i = 0; i < 4; i++)
            {
                SV target;
                float tilt = 0f;
                if (limp)
                {
                    // out cold: legs loose, a little bent
                    upper[i].localRotation = U(Euler(i < 2 ? 18f : -14f, 0f, 0f));
                    lower[i].localRotation = U(Euler(i < 2 ? -30f : 26f, 0f, 0f));
                    foot[i].localRotation = U(SQ.Identity);
                    continue;
                }
                float off = offWalk[i] + (offTrot[i] - offWalk[i]) * gaitSm;
                float u = Frac(phase + off);
                float dz, up = 0f;
                // a foot on the ground moves back under the body as far as the body goes while it is down (duty x stride), so
                // it stays planted; in the air it comes forward as far again
                float reach = strideLen * duty * amp;
                if (u < duty) { float s = u / duty; dz = (0.5f - s) * reach; }
                else
                {
                    float w = (u - duty) / (1f - duty), ws = w * w * (3f - 2f * w);
                    dz = (ws - 0.5f) * reach;
                    up = (float)Math.Sin(w * Math.PI) * Size * (0.11f + 0.06f * gaitSm) * amp;
                    tilt = (float)Math.Sin(w * Math.PI * 2.0) * 22f * amp;
                }
                SV a = ankleRest[i];
                SV local = new SV(a.X * (1f + stunSm * 0.25f), a.Y + up, a.Z + dz);
                if (lieSm > 0.01f) local = SV.Lerp(local, new SV(a.X * 1.25f, a.Y * 0.6f, a.Z + (i < 2 ? 0.25f : -0.35f) * Size), lieSm);
                if (i == 0 && d.paw > 0.01f) local = SV.Lerp(local, new SV(a.X * 0.8f, a.Y + Size * 0.55f, a.Z + Size * 0.55f), d.paw);
                if (i < 2 && rearSm > 4f) local = SV.Lerp(local, new SV(a.X, a.Y + Size * 0.35f, a.Z + Size * 0.15f), Clamp01((rearSm - 4f) / 10f));
                target = rootPos + Rot(rootRot, local * scale);
                // the ground under the foot (near the camera; the root stands on the ground under the middle)
                if (near && !(i < 2 && rearSm > 4f) && !(i == 0 && d.paw > 0.1f))
                {
                    Vector3 o = default; o.x = target.X; o.y = rp.y + 2.5f * scale; o.z = target.Z;
                    float dy = 0f;
                    if (Physics.Raycast(o, Vector3.down, out RaycastHit hit, 6f * scale, 1 << 10, QueryTriggerInteraction.Ignore)) dy = Clamp(hit.point.y - rp.y, -1.2f * scale, 1.2f * scale);
                    footDy[i] = Ease(footDy[i], dy, 12f, dt);
                    target.Y += footDy[i];
                }
                else footDy[i] = Ease(footDy[i], 0f, 4f, dt);
                Solve(i, target, rootRot, tilt + pitch * 0.5f);
            }

            // ---- neck and head ----
            if (neck.Length > 0)
            {
                float yaw = d.headYaw, pit = d.headPitch;
                if (d.hasLook && skull != null)
                {
                    SV to = Rot(SQ.Conjugate(rootRot), P(d.look) - P(skull.position));
                    float ly = (float)Math.Atan2(to.X, to.Z) * Mathf.Rad2Deg;
                    float lp = -(float)Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)) * Mathf.Rad2Deg;
                    yaw += Clamp(ly, -75f, 75f); pit += Clamp(lp, -35f, 45f);
                }
                // grazing: the head down to the ground, the neck bending from its base (shared out separately, below);
                // idle: a slow look about
                float graze = grazeSm * 68f * neckDown;
                yaw += (1f - grazeSm) * (float)Math.Sin(t * 0.37 + d.seed) * 10f * (1f - amp * 0.7f) + grazeSm * (float)Math.Sin(t * 0.8 + d.seed) * 6f;
                if (d.act == Act.Look && !d.hasLook) yaw += (float)Math.Sin(t * 0.9 + d.seed * 1.7) * 35f;      // a look round
                yaw += shakeSm * (float)Math.Sin(t * 26.0 + 1.0) * 14f;
                pit -= alertSm * 14f + stunSm * -20f + lieSm * -8f;
                pit += (float)Math.Sin(phase * Math.PI * 4.0) * 3f * amp;      // a nod with each step
                headYawSm = Ease(headYawSm, Clamp(yaw, -85f, 85f), 3.5f, dt);
                headPitchSm = Ease(headPitchSm, Clamp(pit, -55f, 95f), 3f, dt);
                grazeP = Ease(grazeP, graze, 1.6f, dt);
                int n = neck.Length;
                for (int k = 0; k <= n; k++)
                {
                    // a look is shared along the neck with more towards the head (the head reaches first, the base follows);
                    // a stoop to graze with more at the base, and a quarter in the head to point the muzzle down
                    float share = (k + 1f) / ((n + 1f) * (n + 2f) / 2f);
                    // (most at the base: a long neck reaches the ground only by swinging down from the shoulders)
                    float stoop = k < n ? 0.88f * (float)Math.Pow(0.45, k) * 0.55f / (1f - (float)Math.Pow(0.45, n)) : 0.12f;
                    float rate = 2.5f + 4f * k / Math.Max(1, n);
                    neckY[k] = Ease(neckY[k], headYawSm * share, rate, dt);
                    neckP[k] = Ease(neckP[k], headPitchSm * share + grazeP * stoop, rate, dt);
                    Transform b = k < n ? neck[k] : skull;
                    if (b != null) b.localRotation = U(Euler(neckP[k], neckY[k], 0f));
                }
            }

            // ---- tail ----
            for (int k = 0; k < tail.Length; k++)
            {
                float f = (k + 1f) / tail.Length;
                float swing = (float)Math.Sin((phase - k * 0.09f) * Math.PI * 2.0) * 7f * amp
                            + (float)Math.Sin(t * 1.3 + k * 0.55 + d.seed) * 4.5f * (1f - amp)
                            - Clamp(turnSm * 0.05f, -9f, 9f) + d.tailYaw / tail.Length;
                float droop = (1.5f - alertSm * 5f - gaitSm * 2f + lieSm * 4f + (limp ? 6f : 0f)) + d.tailPitch / tail.Length;
                float rate = 6f - 3.5f * f;
                tailY[k] = Ease(tailY[k], swing, rate, dt);
                tailP[k] = Ease(tailP[k], droop, rate, dt);
                tail[k].localRotation = U(Euler(tailP[k], tailY[k], 0f));
            }

            // ---- jaw and eyes ----
            if (jaw != null)
            {
                float chew = grazeSm * (0.5f + 0.5f * (float)Math.Sin(t * 7.5)) * 0.35f;
                float bellow = d.act == Act.Bellow ? 1f : 0f;
                jawSm = Ease(jawSm, Math.Max(Math.Max(chew, bellow), d.jaw), 10f, dt);
                jaw.localRotation = U(Euler(jawSm * 24f, 0f, 0f));
            }
            if (lidL != null && lidR != null)
            {
                if (nextBlink < 0f || t < lastT - 1f) nextBlink = t + 1f + Frac(d.seed * 0.618f) * 3f;
                if (t >= nextBlink) { blinkAt = t; nextBlink = t + 2.4f + Frac((float)Math.Sin(t * 12.9898 + d.seed) * 43758.5f) * 4f; }
                float b = t - blinkAt < 0.16f ? 1f : 0f;
                if (limp || d.act == Act.Lie && lieSm > 0.9f && Frac(t * 0.05f + d.seed * 0.3f) < 0.6f) b = 1f;      // out cold; dozing, now and then
                if (stunSm > 0.5f) b = Math.Max(b, 0.55f);
                float ang = b * 72f;
                lidL.localRotation = U(lidRestL * Euler(ang, 0f, 0f));
                lidR.localRotation = U(lidRestR * Euler(ang, 0f, 0f));
            }
            lastT = t;
        }

        // two-bone IK: the leg's ankle onto 'target' (world), the knee bent towards its pole; the foot kept flat
        void Solve(int i, SV target, SQ rootRot, float footTilt)
            => SolveLeg(upper[i], lower[i], foot[i], lenU[i], lenL[i], dirU[i], dirL[i], pole[i], i < 2 ? -1f : 1f, target, rootRot, rootRot * Euler(footTilt, 0f, 0f));

        // (shared with the baby T-rex's two legs: BipedRig.cs)
        internal static void SolveLeg(Transform upper, Transform lower, Transform foot, float l1, float l2, SV dirU, SV dirL, SV pole, float bend, SV target, SQ rootRot, SQ footRot)
        {
            SV h = P(upper.position);
            SQ parent = Q(upper.parent.rotation);
            SV dir = target - h;
            float dist = dir.Length();
            if (dist < 1e-4f) return;
            dir /= dist;
            float dd = Clamp(dist, (l1 + l2) * 0.3f, (l1 + l2) * 0.995f);
            float cosA = Clamp((l1 * l1 + dd * dd - l2 * l2) / (2f * l1 * dd), -1f, 1f);
            float sinA = (float)Math.Sqrt(1f - cosA * cosA);
            SV pw = Rot(rootRot, pole);
            SV perp = pw - dir * SV.Dot(pw, dir);
            if (perp.LengthSquared() < 1e-6f) perp = Rot(rootRot, new SV(0f, 0f, bend)); else perp = SV.Normalize(perp);
            SV knee = h + (dir * cosA + perp * sinA) * l1;
            SV end = h + dir * dd;
            SQ upRot = FromTo(Rot(parent, dirU), knee - h) * parent;
            upper.rotation = U(upRot);
            SQ loRot = FromTo(Rot(upRot, dirL), end - knee) * upRot;
            lower.rotation = U(loRot);
            foot.rotation = U(footRot);
        }
    }
}
