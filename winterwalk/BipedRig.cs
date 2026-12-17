// Winter Walk: an animator for the ice island's baby T-rex (2026-12-17; its body: IceIslandPuzzle.Rex.cs, what it does: IcePuzzles.Rex.cs), as QuadRig
// (CreatureRig.cs) is for the four-legged: two legs with planted feet, a waddle that turns into a bouncing run, a head that looks at whoever is there and
// tips to one side, a tail that balances and wags, arms that do their best, a hat that swings after the head, hops for joy, sitting down, and sleep curled
// up with the tail round it. All visual, each PC for itself; System.Numerics maths, Unity types only to read and set transforms.
using System;
using System.Collections.Generic;
using UnityEngine;
using static WinterWalk.QuadRig;
using SV = System.Numerics.Vector3;
using SQ = System.Numerics.Quaternion;

namespace WinterWalk
{
    internal struct RexDrive
    {
        public float speed, turn;                      // m/s along its heading; degrees a second
        public bool asleep, sitting, joy, petted;      // (petted: it leans into the hand and wriggles; joy: it hops)
        public bool hasLook; public Vector3 look;
        public float jaw, time;
    }

    internal sealed class BipedRig
    {
        public static float SleepDrop = 0.4f, SleepPitch = 2f, SleepRoll = 16f, SleepNeck1 = 80f, SleepNeck2 = 45f, SleepHead = -5f, SleepTurn = 1f, SleepTail = -20f, SleepTail2 = -2f, SleepHatX, SleepHatY = 100f, SleepHatZ;      // (asleep: how it lies; live)
        readonly Transform root, body, hips, spine, chest, neck1, neck2, skull, jaw, lidL, lidR, hat;
        readonly Transform[] tail = new Transform[5], arm = new Transform[2], hand = new Transform[2], thigh = new Transform[2], shank = new Transform[2], foot = new Transform[2];
        readonly SV[] dirU = new SV[2], dirL = new SV[2], ankle = new SV[2], pole = new SV[2];
        readonly float[] lenU = new float[2], lenL = new float[2], footDy = new float[2];
        readonly SQ lidRestL, lidRestR; readonly SV hipsAt;
        float phase, speedSm, turnSm, gait, sleep, sit, joy, pet, yawSm, pitchSm, tipSm, jawSm, blinkAt = -9f, nextBlink = -1f, hatP, hatR, hatVP, hatVR; readonly float[] tailY = new float[5], tailP = new float[5];
        Vector3 lastSkull; bool haveSkull;
        public float Asleep => sleep;
        public Transform Skull => skull;
        public bool Valid => skull != null && foot[0] != null && foot[1] != null && tail[4] != null;

        BipedRig(Transform r)
        {
            root = r; body = r.Find("Body"); if (body == null) return;
            hips = Deep(body, "Hips"); spine = Deep(body, "Spine"); chest = Deep(body, "Chest"); neck1 = Deep(body, "Neck 1"); neck2 = Deep(body, "Neck 2"); jaw = Deep(body, "Jaw"); hat = Deep(body, "Hat Tip"); lidL = Deep(body, "Lid L"); lidR = Deep(body, "Lid R");
            if (lidL != null) lidRestL = Q(lidL.localRotation); if (lidR != null) lidRestR = Q(lidR.localRotation);
            Vector3 rp = r.position; Quaternion inv = Quaternion.Inverse(r.rotation);
            for (int i = 0; i < 5; i++) tail[i] = Deep(body, "Tail " + (i + 1));
            for (int i = 0; i < 2; i++)
            {
                string lr = i == 0 ? "L" : "R"; arm[i] = Deep(body, "Arm " + lr); hand[i] = Deep(body, "Hand " + lr); thigh[i] = Deep(body, "Thigh " + lr); shank[i] = Deep(body, "Shank " + lr); foot[i] = Deep(body, "Foot " + lr);
                if (thigh[i] == null || shank[i] == null || foot[i] == null) return;
                Vector3 lp = shank[i].localPosition, fp = foot[i].localPosition; dirU[i] = SV.Normalize(P(lp)); dirL[i] = SV.Normalize(P(fp)); lenU[i] = lp.magnitude; lenL[i] = fp.magnitude;
                Vector3 h = inv * (thigh[i].position - rp), k = inv * (shank[i].position - rp), a = inv * (foot[i].position - rp); ankle[i] = P(a);
                SV line = SV.Normalize(P(a - h)), off = P(k - h); pole[i] = SV.Normalize(off - line * SV.Dot(off, line));
            }
            hipsAt = P(inv * (hips.position - rp)); skull = Deep(body, "Skull");
        }
        public static BipedRig Find(Transform r) { var b = new BipedRig(r); return b.Valid ? b : null; }

        static void Turn(Transform t, float x, float y, float z) { if (t != null) t.localRotation = U(Euler(x, y, z)); }

        public void Animate(in RexDrive d, float dt)
        {
            if (!Valid || dt <= 0f) return;
            dt = Math.Min(dt, 0.1f); float t = d.time; const float Tau = 6.2831853f; float S(float x) => (float)Math.Sin(x);
            SQ rootRot = Q(root.rotation); SV rootPos = P(root.position);
            speedSm = Ease(speedSm, d.speed, 9f, dt); turnSm = Ease(turnSm, d.turn, 6f, dt); gait = Ease(gait, Smooth(0.8f, 2.4f, speedSm), 4f, dt);
            sleep = Ease(sleep, d.asleep ? 1f : 0f, d.asleep ? 1.3f : 3.2f, dt); sit = Ease(sit, d.sitting && !d.asleep && !d.joy ? 1f : 0f, 3f, dt); joy = Ease(joy, d.joy ? 1f : 0f, 8f, dt); pet = Ease(pet, d.petted ? 1f : 0f, 5f, dt);
            float amp = Smooth(0.05f, 0.5f, speedSm + Math.Abs(turnSm) * 0.004f), stride = 0.52f + 0.68f * gait, duty = 0.64f - 0.2f * gait, awake = 1f - sleep;
            phase = Frac(phase + Math.Max(speedSm, Math.Abs(turnSm) * 0.0035f) * dt / stride);

            // hops: up fast, squashed for a moment as it lands
            float beat = Frac(t * 2.1f), hop = joy * 0.19f * Math.Max(0f, S(beat / 0.72f * (float)Math.PI)) * (beat < 0.72f ? 1f : 0f), squash = joy * (beat > 0.72f ? S((beat - 0.72f) / 0.28f * (float)Math.PI) : 0f) * 0.06f;
            float breath = S(t * Tau / 3.4f), bounce = Math.Abs(S(phase * Tau)) * (0.012f + 0.045f * gait) * amp, wriggle = pet * S(t * 13f);
            float pitch = 9f * gait * amp - 34f * sit + SleepPitch * sleep - 9f * joy * S(beat * Tau), roll = S(phase * Tau) * (7.5f - 3f * gait) * amp + wriggle * 5f + SleepRoll * sleep, yaw = S(phase * Tau) * 6f * amp + wriggle * 4f;
            SQ rot = Euler(pitch, yaw * 0.5f, roll);
            float drop = SleepDrop * sleep + 0.2f * sit + squash;
            SV at = hipsAt - Rot(rot, hipsAt) + new SV(0f, hop + bounce - drop + breath * 0.005f * sleep, 0f);
            body.localPosition = U(at); body.localRotation = U(rot);
            float bend = Clamp(turnSm * 0.1f, -16f, 16f);
            Turn(hips, 0f, -bend * 0.3f, 0f); Turn(spine, breath * (0.8f + 1.4f * sleep) + 6f * sit, bend * 0.4f - yaw * 0.4f, 0f); Turn(chest, -breath * (0.6f + sleep) + 10f * sit - 3f * sleep, bend * 0.4f - yaw * 0.5f, -roll * 0.35f * awake);

            // the legs: each foot stays where it is put down and goes back under the body; in the air it is lifted and swung ahead
            for (int i = 0; i < 2; i++)
            {
                float u = Frac(phase + (i == 0 ? 0f : 0.5f)), reach = stride * duty * amp, dz, up = 0f, tilt = 0f;
                if (u < duty) dz = (0.5f - u / duty) * reach;
                else { float w = (u - duty) / (1f - duty), e = w * w * (3f - 2f * w); dz = (e - 0.5f) * reach; up = S(w * (float)Math.PI) * (0.07f + 0.09f * gait) * amp; tilt = (S(w * Tau) * 26f + (w < 0.5f ? 16f : 0f)) * amp; }
                SV a = ankle[i], to = new SV(a.X * (1f + 0.35f * sleep + 0.25f * sit), a.Y + up + hop * 1.12f, a.Z + dz + 0.13f * sit + 0.1f * sleep);
                tilt += joy * hop * 120f;
                SV target = rootPos + Rot(rootRot, to); float dy = 0f;
                if (hop < 0.02f) { Vector3 o = default; o.x = target.X; o.y = rootPos.Y + 0.7f; o.z = target.Z; if (Physics.Raycast(o, Vector3.down, out RaycastHit hit, 1.2f, 1 << 10, QueryTriggerInteraction.Ignore)) dy = Clamp(hit.point.y - rootPos.Y, -0.3f, 0.3f); }
                footDy[i] = Ease(footDy[i], dy, 14f, dt); target.Y += footDy[i];
                SolveLeg(thigh[i], shank[i], foot[i], lenU[i], lenL[i], dirU[i], dirL[i], pole[i], 1f, target, rootRot, rootRot * Euler(tilt - 18f * sit, (i == 0 ? -1f : 1f) * (6f + 12f * sit), 0f));
            }

            // the head: at whoever it looks at, tipped to one side now and then; asleep, laid round along the body
            float ly = S(t * 0.43f) * 22f * awake * (1f - amp), lp = S(t * 0.31f + 1f) * 6f * awake;
            if (d.hasLook && awake > 0.3f)
            {
                SV to = Rot(SQ.Conjugate(rootRot), P(d.look) - P(skull.position));
                ly = Clamp((float)Math.Atan2(to.X, to.Z) * Mathf.Rad2Deg, -105f, 105f); lp = Clamp(-(float)Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z)) * Mathf.Rad2Deg, -48f, 35f);
            }
            float tip = d.hasLook && awake > 0.5f ? 17f * Smooth(0.35f, 0.8f, S(t * 0.7f)) - 14f * Smooth(0.4f, 0.85f, S(t * 0.47f + 2f)) : 0f;
            yawSm = Ease(yawSm, ly - yaw * 0.6f, 6f, dt); pitchSm = Ease(pitchSm, lp - pitch * 0.85f, 6f, dt); tipSm = Ease(tipSm, tip * (1f - amp) + pet * 12f, 4f, dt);
            float nod = S(phase * 2f * Tau + 0.6f) * 4f * amp + joy * S(beat * Tau) * 10f - pet * 10f; float w1 = awake, w2 = sleep;
            Turn(neck1, (pitchSm * 0.25f + nod * 0.4f) * w1 + SleepNeck1 * w2, yawSm * 0.28f * w1 + 34f * SleepTurn * w2, 0f); Turn(neck2, (pitchSm * 0.3f - nod * 0.3f) * w1 + SleepNeck2 * w2, yawSm * 0.3f * w1 + 38f * SleepTurn * w2, tipSm * 0.4f); Turn(skull, (pitchSm * 0.45f - nod * 0.4f) * w1 + SleepHead * w2, yawSm * 0.42f * w1 + 24f * SleepTurn * w2, tipSm * 0.6f - 10f * w2);

            // the tail: a counterweight to the waddle, wagging when it is glad, curled round it in its sleep
            float glad = Math.Max(Math.Max(joy, pet), 0.35f * sit);
            for (int k = 0; k < 5; k++)
            {
                float y = -S((phase - k * 0.07f) * Tau) * 7f * amp + S(t * 1.1f - k * 0.5f) * 5f * awake * (1f - amp) + glad * S(t * 15f - k * 0.55f) * 15f - bend * 0.35f, p = -2f * amp + 5f * sit * (k < 2 ? 1f : -0.6f) - 3f * glad;
                tailY[k] = Ease(tailY[k], y * awake - 33f * sleep, 18f - 2f * k, dt); tailP[k] = Ease(tailP[k], p * awake + (k == 0 ? SleepTail : SleepTail2) * sleep, 10f, dt); Turn(tail[k], tailP[k], tailY[k], 0f);
            }
            // the arms: pumping when it runs, flapping when it hops, folded in its sleep
            for (int i = 0; i < 2; i++)
            {
                float s = i == 0 ? -1f : 1f, flap = joy * (S(t * 24f + i) * 34f - 34f), pump = S(phase * Tau + i * (float)Math.PI) * 26f * amp * (0.4f + 0.6f * gait);
                Turn(arm[i], pump + flap - 12f * sit + 22f * sleep + S(t * 1.7f + i * 2f) * 5f * awake, 0f, s * (joy * 24f + 4f)); Turn(hand[i], -8f * awake + S(t * 2.3f + i) * 8f * awake + flap * 0.4f + pump * 0.3f, 0f, 0f);
            }

            jawSm = Ease(jawSm, Math.Max(d.jaw, Math.Max(0.12f * gait * amp * (0.6f + 0.4f * S(phase * 2f * Tau)), 0.3f * joy)), 16f, dt); Turn(jaw, jawSm * 27f, 0f, 0f);
            if (nextBlink < 0f || t < blinkAt - 1f) nextBlink = t + 2f;
            if (t >= nextBlink) { blinkAt = t; nextBlink = t + 1.6f + Frac(S(t * 12.9898f) * 43758.5f) * 3.6f; }
            float shut = Math.Max(Math.Max(t - blinkAt < 0.13f && t >= blinkAt ? 1f : 0f, Smooth(0.35f, 0.8f, sleep)), pet * 0.8f), lid = shut * 84f;
            if (lidL != null) lidL.localRotation = U(lidRestL * Euler(lid, 0f, 0f)); if (lidR != null) lidR.localRotation = U(lidRestR * Euler(lid, 0f, 0f));

            // the hat's end swings after the head (a weight on a spring)
            Vector3 sp = skull.position;
            if (haveSkull)
            {
                SV v = Rot(SQ.Conjugate(rootRot), P(sp - lastSkull)) / dt; if (v.LengthSquared() > 100f) v = SV.Zero;
                hatVP += ((-hatP) * 130f - hatVP * 9f - v.Y * 900f - v.Z * 160f) * dt; hatVR += ((-hatR) * 130f - hatVR * 9f + v.X * 420f + turnSm * 2.2f) * dt; hatP = Clamp(hatP + hatVP * dt, -38f, 46f); hatR = Clamp(hatR + hatVR * dt, -42f, 42f); Turn(hat, -hatP * 0.7f + SleepHatX * sleep, SleepHatY * sleep, hatR - hatP * 0.5f + SleepHatZ * sleep);
            }
            lastSkull = sp; haveSkull = true;
        }
    }
}
